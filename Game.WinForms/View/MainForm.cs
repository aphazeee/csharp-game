using Game.Model;

namespace Game.WinForms.View;

/// <summary>
/// Главное окно игры «Смена» с компактной верхней HUD-панелью и холстом сетки.
/// </summary>
public sealed class MainForm : Form
{
    private readonly DoubleBufferedPanel _canvasPanel;
    private readonly Label _stabilityLabel;
    private readonly Label _goalLabel;
    private readonly Label _scoreLabel;
    private readonly Label _timerLabel;
    private readonly Label _carriedLabel;
    private readonly Button _pauseButton;
    private readonly Button _restartButton;
    private readonly Button _soundButton;

    /// <summary>Панель отрисовки игрового поля с двойной буферизацией.</summary>
    public Panel CanvasPanel => _canvasPanel;

    /// <summary>Событие нажатия кнопки паузы.</summary>
    public event Action? PauseClicked;

    /// <summary>Событие нажатия кнопки рестарта текущего уровня.</summary>
    public event Action? RestartClicked;

    /// <summary>Событие переключения звука.</summary>
    public event Action? SoundToggleClicked;

    /// <summary>
    /// Инициализирует главное окно, верхний HUD и холст сетки.
    /// </summary>
    public MainForm()
    {
        Text = "Игра";
        MinimumSize = new Size(1180, 720);
        Size = new Size(1220, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = SystemFonts.DefaultFont;
        DoubleBuffered = true;
        KeyPreview = true;

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 44,
            BackColor = Theme.HudBg,
            Padding = new Padding(6, 4, 6, 4)
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 820,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _stabilityLabel = CreateHudLabel("СТАБ: 100%", Theme.Safe, 105);
        _goalLabel = CreateHudLabel("ЦЕЛЬ: 0/4", Theme.Warning, 92);
        _scoreLabel = CreateHudLabel("ОЧКИ: 0", Theme.TextPrimary, 92);
        _timerLabel = CreateHudLabel("ВРЕМЯ: 75s", Theme.TextPrimary, 98);
        _carriedLabel = CreateHudLabel("РУКИ: ПУСТО", Theme.Player, 210);

        leftFlow.Controls.Add(_stabilityLabel);
        leftFlow.Controls.Add(_goalLabel);
        leftFlow.Controls.Add(_scoreLabel);
        leftFlow.Controls.Add(_timerLabel);
        leftFlow.Controls.Add(_carriedLabel);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 310,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _soundButton = CreateHudButton("Звук [M]", 78);
        _soundButton.Click += (_, _) => SoundToggleClicked?.Invoke();
        _restartButton = CreateHudButton("Рестарт [Ctrl+R]", 122);
        _restartButton.Click += (_, _) => RestartClicked?.Invoke();
        _pauseButton = CreateHudButton("Пауза [P]", 80);
        _pauseButton.Click += (_, _) => PauseClicked?.Invoke();

        rightFlow.Controls.Add(_soundButton);
        rightFlow.Controls.Add(_restartButton);
        rightFlow.Controls.Add(_pauseButton);

        topBar.Controls.Add(leftFlow);
        topBar.Controls.Add(rightFlow);

        _canvasPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Background
        };

        Controls.Add(_canvasPanel);
        Controls.Add(topBar);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.R))
        {
            RestartClicked?.Invoke();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Обновляет элементы HUD по текущему состоянию модели.</summary>
    public void UpdateHud(GameModel model, bool isMuted)
    {
        int stab = (int)Math.Round(model.Stability);
        _stabilityLabel.Text = $"СТАБ: {stab}%";
        _stabilityLabel.ForeColor = stab > 55 ? Theme.Safe : stab > 25 ? Theme.Warning : Theme.Attack;

        _goalLabel.Text = $"ЦЕЛЬ: {model.ActionsCompleted}/{model.TargetActions}";
        _scoreLabel.Text = $"ОЧКИ: {model.Score}";
        _timerLabel.Text = $"ВРЕМЯ: {Math.Ceiling(model.RemainingSeconds):0}s";
        _timerLabel.ForeColor = model.RemainingSeconds <= 15 ? Theme.Attack : Theme.TextPrimary;

        _carriedLabel.Text = model.CarriedItem switch
        {
            ItemType.Antivirus => "РУКИ: АНТИВИРУС",
            ItemType.CryptoKey => "РУКИ: КЛЮЧ",
            ItemType.Battery => "РУКИ: БАТАРЕЯ ИБП",
            _ => "РУКИ: ПУСТО"
        };
        _carriedLabel.ForeColor = model.CarriedItem switch
        {
            ItemType.Antivirus => Theme.Quarantine,
            ItemType.CryptoKey => Theme.Warning,
            ItemType.Battery => Theme.Safe,
            _ => Theme.TextSecondary
        };

        _pauseButton.Text = model.State == GameState.Paused ? "Пуск [P]" : "Пауза [P]";
        _soundButton.Text = isMuted ? "Звук:OFF" : "Звук [M]";
    }

    private static Button CreateHudButton(string text, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 28,
        FlatStyle = FlatStyle.Standard,
        BackColor = Theme.HudBg,
        ForeColor = Theme.TextPrimary,
        Font = Theme.UiBold,
        UseVisualStyleBackColor = false,
        Margin = new Padding(3),
        TabStop = false
    };

    private static Label CreateHudLabel(string text, Color color, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 28,
        Font = Theme.MonoRegular,
        ForeColor = color,
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(10, 4, 0, 0)
    };

    private sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
