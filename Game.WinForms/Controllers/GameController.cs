using System.Diagnostics;
using Game.Model;
using Game.WinForms.View;

namespace Game.WinForms.Controllers;

/// <summary>
/// Координирует взаимодействие модели, главного окна, рендерера и звуковых эффектов.
/// Обрабатывает пользовательский ввод и обновляет модель с помощью игрового таймера.
/// </summary>
public sealed class GameController : IDisposable
{
    private readonly GameModel _model;
    private readonly MainForm _view;
    private readonly GridRenderer _renderer;
    private readonly SoundEffects _sounds;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _stopwatch;
    private readonly Action<SoundCue> _soundRequestedHandler;
    private readonly Action _stateChangedHandler;
    private double _lastSeconds;
    private double _lastDelta = 0.016;

    /// <summary>
    /// Создаёт контроллер, подписывается на события модели и окна, запускает игровой таймер
    /// и отображает начальное состояние интерфейса.
    /// </summary>
    /// <param name="model">Модель, содержащая состояние и правила игры.</param>
    /// <param name="view">Главное окно, предоставляющее игровой интерфейс.</param>
    /// <param name="renderer">Компонент отрисовки игрового поля.</param>
    /// <param name="sounds">Компонент воспроизведения звуковых эффектов.</param>
    public GameController(GameModel model, MainForm view, GridRenderer renderer, SoundEffects sounds)
    {
        _model = model;
        _view = view;
        _renderer = renderer;
        _sounds = sounds;

        _soundRequestedHandler = cue => _sounds.Play(cue);
        _model.SoundRequested += _soundRequestedHandler;
        _stateChangedHandler = OnModelStateChanged;
        _model.StateChanged += _stateChangedHandler;

        _view.CanvasPanel.Paint += OnCanvasPaint;
        _view.CanvasPanel.MouseClick += OnCanvasMouseClick;
        _view.KeyDown += OnKeyDown;

        _view.PauseClicked += HandlePauseOrStart;
        _view.RestartClicked += () => _model.RestartLevel();
        _view.SoundToggleClicked += ToggleSound;

        _stopwatch = Stopwatch.StartNew();
        _lastSeconds = _stopwatch.Elapsed.TotalSeconds;

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTimerTick;
        _timer.Start();

        _view.UpdateHud(_model, _sounds.IsMuted);
    }

    /// <summary>
    /// Обновляет модель по прошедшему времени, ограничивая шаг обновления,
    /// чтобы снизить влияние задержек игрового цикла.
    /// </summary>
    /// <param name="sender">Источник события таймера.</param>
    /// <param name="e">Данные события.</param>
    private void OnTimerTick(object? sender, EventArgs e)
    {
        double now = _stopwatch.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _lastSeconds, 0.001, 0.05);
        _lastSeconds = now;
        _lastDelta = dt;

        _model.Update(dt);
    }

    /// <summary>
    /// Обновляет интерфейс и запрашивает перерисовку игрового поля
    /// после изменения состояния модели.
    /// </summary>
    private void OnModelStateChanged()
    {
        _view.UpdateHud(_model, _sounds.IsMuted);
        _view.CanvasPanel.Invalidate();
    }

    /// <summary>
    /// Отрисовывает игровое поле с учётом текущего состояния модели
    /// и последнего шага игрового цикла.
    /// </summary>
    /// <param name="sender">Источник события отрисовки.</param>
    /// <param name="e">Данные отрисовки, содержащие графический контекст.</param>
    private void OnCanvasPaint(object? sender, PaintEventArgs e)
    {
        _renderer.Render(e.Graphics, _view.CanvasPanel.ClientSize, _model, _lastDelta);
    }

    /// <summary>
    /// Обрабатывает щелчок по игровому полю: запускает или продолжает игру
    /// в зависимости от её состояния либо направляет персонажа к выбранной клетке.
    /// </summary>
    /// <param name="sender">Источник события щелчка.</param>
    /// <param name="e">Данные щелчка, включая координаты курсора.</param>
    private void OnCanvasMouseClick(object? sender, MouseEventArgs e)
    {
        if (_model.State == GameState.MainMenu)
        {
            _model.StartGame();
            return;
        }
        if (_model.State == GameState.LevelCleared)
        {
            _model.AdvanceToNextLevel();
            return;
        }
        if (_model.State == GameState.LevelFailed)
        {
            _model.RestartLevel();
            return;
        }
        if (_model.State != GameState.Playing)
            return;

        var cell = _renderer.HitTestCell(e.Location, _view.CanvasPanel.ClientSize, _model.Map);
        if (cell.HasValue)
        {
            _model.MoveTowardsOrInteract(cell.Value.x, cell.Value.y);
        }
    }

    /// <summary>
    /// Обрабатывает клавиатурный ввод для управления игрой, паузы,
    /// взаимодействия и звука.
    /// </summary>
    /// <param name="sender">Источник события клавиатуры.</param>
    /// <param name="e">Данные клавиши, включая её код и состояние Shift.</param>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Q && _model.State == GameState.Paused)
        {
            _view.Close();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.KeyCode is Keys.P or Keys.Escape)
        {
            HandlePauseOrStart();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.M)
        {
            ToggleSound();
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.W or Keys.Up)
        {
            if (e.Shift) _model.Turn(Direction.Up);
            else _model.Move(Direction.Up);
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.S or Keys.Down)
        {
            if (e.Shift) _model.Turn(Direction.Down);
            else _model.Move(Direction.Down);
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.A or Keys.Left)
        {
            if (e.Shift) _model.Turn(Direction.Left);
            else _model.Move(Direction.Left);
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.D or Keys.Right)
        {
            if (e.Shift) _model.Turn(Direction.Right);
            else _model.Move(Direction.Right);
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.E or Keys.Space or Keys.Enter)
        {
            HandleInteractOrAdvance();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <summary>
    /// Запускает игру из главного меню или переключает состояние паузы.
    /// </summary>
    private void HandlePauseOrStart()
    {
        if (_model.State == GameState.MainMenu)
            _model.StartGame();
        else
            _model.TogglePause();
    }

    /// <summary>
    /// Выполняет действие, соответствующее текущему состоянию игры:
    /// запускает игру, переходит на следующий уровень, перезапускает уровень
    /// или выполняет внутриигровое взаимодействие.
    /// </summary>
    private void HandleInteractOrAdvance()
    {
        if (_model.State == GameState.MainMenu)
            _model.StartGame();
        else if (_model.State == GameState.LevelCleared)
            _model.AdvanceToNextLevel();
        else if (_model.State == GameState.LevelFailed)
            _model.RestartLevel();
        else
            _model.Interact();
    }

    /// <summary>
    /// Переключает состояние звука и обновляет соответствующую индикацию интерфейса.
    /// </summary>
    private void ToggleSound()
    {
        _sounds.IsMuted = !_sounds.IsMuted;
        _view.UpdateHud(_model, _sounds.IsMuted);
    }

    /// <summary>
    /// Отписывается от событий модели, останавливает таймер
    /// и освобождает ресурсы контроллера и принадлежащих ему компонентов.
    /// </summary>
    public void Dispose()
    {
        _model.SoundRequested -= _soundRequestedHandler;
        _model.StateChanged -= _stateChangedHandler;
        _timer.Stop();
        _timer.Dispose();
        _renderer.Dispose();
        _sounds.Dispose();
    }
}