namespace Game.Model;

/// <summary>
/// Главная модель игры: управляет состоянием уровня, игроком, угрозами и счётом.
/// </summary>
public sealed class GameModel
{
    // Константы для расчёта потери стабильности сети при угрозах
    private const double UnderAttackDrainPerSecond = 4.2;
    private const double LowPowerDrainPerSecond = 2.6;
    private const double StabilityRecoveryPerAction = 5.0;
    private static readonly double[] ThreatLoadMultipliers = { 1.0, 0.5, 0.25, 0.1 };

    private readonly Random _random;
    private LevelDefinition _currentLevel = null!;
    private double _threatTimer;
    private double _hintTimer;

    /// <summary>Текущее состояние игры.</summary>
    public GameState State { get; private set; } = GameState.MainMenu;

    /// <summary>Номер активного уровня (1-5).</summary>
    public int LevelNumber { get; private set; } = 1;

    /// <summary>Название активного уровня.</summary>
    public string LevelTitle => _currentLevel.Title;

    /// <summary>Лимит времени активного уровня в секундах.</summary>
    public double TimeLimitSeconds => _currentLevel.TimeLimitSeconds;

    /// <summary>Оставшееся время уровня в секундах.</summary>
    public double RemainingSeconds { get; private set; }

    /// <summary>Стабильность сети (0..100%).</summary>
    public double Stability { get; private set; } = 100.0;

    /// <summary>Суммарный счёт текущей игровой сессии.</summary>
    public int Score { get; private set; }

    /// <summary>Количество выполненных целевых действий на уровне.</summary>
    public int ActionsCompleted { get; private set; }

    /// <summary>Целевое количество действий для завершения уровня.</summary>
    public int TargetActions => _currentLevel.TargetActions;

    /// <summary>Текущая координата X игрока.</summary>
    public int PlayerX { get; private set; }

    /// <summary>Текущая координата Y игрока.</summary>
    public int PlayerY { get; private set; }

    /// <summary>Направление взгляда и рук игрока.</summary>
    public Direction FacingDirection { get; private set; } = Direction.Right;

    /// <summary>Предмет, который игрок держит в руках.</summary>
    public ItemType CarriedItem { get; private set; } = ItemType.None;

    /// <summary>Таймер лёгкой анимации шага для отрисовки.</summary>
    public double StepAnimationTimer { get; private set; }

    /// <summary>Карта текущего уровня.</summary>
    public GridMap Map => _currentLevel.Map;

    /// <summary>Набор номеров уже пройденных уровней.</summary>
    public HashSet<int> ClearedLevels { get; } = new();

    /// <summary>Таймер эффекта дрожания камеры при тревоге/сбое.</summary>
    public double ScreenShakeTimer { get; private set; }

    /// <summary>Короткая контекстная подсказка для игрока.</summary>
    public string FloatingHint { get; private set; } = string.Empty;

    /// <summary>Событие, уведомляющее подписчиков об изменении состояния игры.</summary>
    public event Action? StateChanged;

    /// <summary>Событие запроса воспроизведения звукового сигнала.</summary>
    public event Action<SoundCue>? SoundRequested;

    /// <summary>
    /// Инициализирует модель игры и загружает первый уровень в режиме главного меню.
    /// </summary>
    public GameModel(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
        LoadLevelInternal(1, GameState.MainMenu);
    }

    /// <summary>Запускает игру с первого уровня.</summary>
    public void StartGame()
    {
        LoadLevel(1);
    }

    /// <summary>Загружает указанный уровень (1..5) и запускает симуляцию.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Номер уровня не входит в диапазон от 1 до 5.</exception>
    public void LoadLevel(int levelNumber)
    {
        LoadLevelInternal(levelNumber, GameState.Playing);
        ShowHint($"Уровень {LevelNumber}: {LevelTitle}");
    }

    /// <summary>Перезапускает только текущий уровень с сохранением прогресса других уровней.</summary>
    public void RestartLevel()
    {
        LoadLevelInternal(LevelNumber, GameState.Playing);
        ShowHint($"Уровень {LevelNumber} перезапущен");
    }

    /// <summary>Переходит к следующему уровню после победы или завершает кампанию.</summary>
    public void AdvanceToNextLevel()
    {
        if (State != GameState.LevelCleared)
            return;

        if (LevelNumber < LevelFactory.TotalLevels)
            LoadLevel(LevelNumber + 1);
        else
        {
            State = GameState.AllLevelsCleared;
            NotifyStateChanged();
        }
    }

    /// <summary>Переключает состояние паузы между Playing и Paused.</summary>
    public void TogglePause()
    {
        if (State == GameState.Playing)
            State = GameState.Paused;
        else if (State == GameState.Paused)
            State = GameState.Playing;
        else
            return;

        NotifyStateChanged();
    }

    /// <summary>Поворачивает игрока на месте в указанном направлении.</summary>
    public void Turn(Direction direction)
    {
        if (State == GameState.Playing && FacingDirection != direction)
        {
            FacingDirection = direction;
            NotifyStateChanged();
        }
    }

    /// <summary>Поворачивает игрока и пытается сделать шаг на соседнюю клетку.</summary>
    public bool Move(Direction direction)
    {
        if (State != GameState.Playing)
            return false;

        FacingDirection = direction;
        var (dx, dy) = GetDelta(direction);
        int nx = PlayerX + dx;
        int ny = PlayerY + dy;

        if (!Map.IsWalkable(nx, ny))
        {
            NotifyStateChanged();
            return false;
        }

        PlayerX = nx;
        PlayerY = ny;
        StepAnimationTimer = 0.14;
        EmitSound(SoundCue.Step);
        NotifyStateChanged();
        return true;
    }

    /// <summary>Обрабатывает клик по клетке: взаимодействует с соседним объектом или делает шаг к цели.</summary>
    public void MoveTowardsOrInteract(int targetX, int targetY)
    {
        if (State != GameState.Playing || !Map.IsInBounds(targetX, targetY))
            return;

        int dx = targetX - PlayerX;
        int dy = targetY - PlayerY;

        if (dx == 0 && dy == 0)
        {
            Interact();
            return;
        }

        // Если цель находится на соседней клетке, повернуться и попытаться взаимодействовать или сделать шаг
        if (Math.Abs(dx) + Math.Abs(dy) == 1)
        {
            Direction dir = dx == 1 ? Direction.Right : dx == -1 ? Direction.Left : dy == 1 ? Direction.Down : Direction.Up;
            FacingDirection = dir;
            NotifyStateChanged();
            var cell = Map.GetCell(targetX, targetY)!;
            if (!cell.IsWalkable || cell.FloorItem != ItemType.None)
            {
                Interact();
                return;
            }
            Move(dir);
            return;
        }

        // Иначе выбираем направление движения, отдавая предпочтение оси с большим смещением
        var candidates = new List<Direction>();
        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            if (dx != 0) candidates.Add(dx > 0 ? Direction.Right : Direction.Left);
            if (dy != 0) candidates.Add(dy > 0 ? Direction.Down : Direction.Up);
        }
        else
        {
            if (dy != 0) candidates.Add(dy > 0 ? Direction.Down : Direction.Up);
            if (dx != 0) candidates.Add(dx > 0 ? Direction.Right : Direction.Left);
        }

        foreach (var dir in candidates)
        {
            if (Move(dir))
                return;
        }
    }

    /// <summary>Выполняет подбор, применение или сброс предмета строго по направлению взгляда FacingDirection.</summary>
    public bool Interact()
    {
        if (State != GameState.Playing)
            return false;

        var (dx, dy) = GetDelta(FacingDirection);
        var facingCell = Map.GetCell(PlayerX + dx, PlayerY + dy);

        if (CarriedItem == ItemType.None)
        {
            if (facingCell is not null && TryPickUpFromCell(facingCell))
                return true;

            if (HasNearbyInteractable(PlayerX, PlayerY))
            {
                ShowHint("Повернитесь лицом к объекту!");
                EmitSound(SoundCue.Drop);
            }
            return false;
        }

        // При наличии предмета в руках, пытаемся применить его к объекту перед игроком
        if (facingCell is not null && TryApplyItemToCell(facingCell))
            return true;

        if (facingCell is not null && facingCell.Type is CellType.AntivirusDepot or CellType.KeyDepot or CellType.BatteryDepot)
        {
            CarriedItem = ItemType.None;
            ShowHint("Предмет возвращён на склад");
            EmitSound(SoundCue.Drop);
            return true;
        }

        if (HasNearbyInteractable(PlayerX, PlayerY, forApply: true))
        {
            ShowHint("Повернитесь лицом к объекту!");
            EmitSound(SoundCue.Drop);
            return false;
        }

        if (facingCell is not null && facingCell.Type == CellType.Floor && facingCell.FloorItem == ItemType.None)
        {
            facingCell.FloorItem = CarriedItem;
            CarriedItem = ItemType.None;
            ShowHint("Предмет оставлен на полу");
            EmitSound(SoundCue.Drop);
            return true;
        }

        return false;
    }

    /// <summary>Обновляет таймеры, состояния серверов, угрозы и стабильность сети за шаг deltaTime.</summary>
    public void Update(double deltaTime)
    {
        if (deltaTime <= 0)
            return;

        if (ScreenShakeTimer > 0)
            ScreenShakeTimer = Math.Max(0.0, ScreenShakeTimer - deltaTime);

        if (StepAnimationTimer > 0)
            StepAnimationTimer = Math.Max(0.0, StepAnimationTimer - deltaTime);

        if (_hintTimer > 0)
        {
            _hintTimer = Math.Max(0.0, _hintTimer - deltaTime);
            if (_hintTimer == 0)
                FloatingHint = string.Empty;
        }

        if (State != GameState.Playing)
        {
            NotifyStateChanged();
            return;
        }

        RemainingSeconds = Math.Max(0.0, RemainingSeconds - deltaTime);

        // Обновляет состояние изолированных серверов и таймеры их изоляции
        foreach (var server in Map.Servers)
        {
            if (server.State == ServerState.Isolated)
            {
                server.IsolatedTimer -= deltaTime;
                if (server.IsolatedTimer <= 0)
                    server.State = ServerState.Normal;
            }
        }

        // Периодическое возникновение случайных угроз на серверах
        _threatTimer += deltaTime;
        if (_threatTimer >= _currentLevel.ThreatIntervalSeconds)
        {
            _threatTimer = 0.0;
            TriggerRandomThreat();
        }

        double drainPerSecond = CalculateThreatDrainPerSecond();

        if (drainPerSecond > 0)
            Stability = Math.Max(0.0, Stability - drainPerSecond * deltaTime);

        if (Stability <= 0.0 || RemainingSeconds <= 0.0)
        {
            Stability = Math.Max(0.0, Stability);
            ScreenShakeTimer = 0.3;
            State = GameState.LevelFailed;
            EmitSound(SoundCue.Alert);
            NotifyStateChanged();
            return;
        }

        CheckLevelVictory();
        NotifyStateChanged();
    }

    /// <summary>
    /// Метод для нанесения урона стабильности сети. Если стабильность падает до нуля, уровень считается проваленным.
    /// </summary>
    /// <param name="amount">Величина урона, нанесенного стабильности сети.</param>
    public void ApplyStabilityDamage(double amount)
    {
        if (amount <= 0 || State != GameState.Playing)
            return;

        Stability = Math.Max(0.0, Stability - amount);
        ScreenShakeTimer = Math.Max(ScreenShakeTimer, 0.25);

        if (Stability <= 0.0)
            FailLevel();
        else
            NotifyStateChanged();
    }

    /// <summary>
    /// Метод для подбора предмета с пола или из склада, если игрок не держит предмет в руках.
    /// </summary>
    /// <param name="cell">Клетка, с которой нужно подобрать предмет.</param>
    /// <returns>Логическое значение, указывающее, был ли предмет подобран.</returns>
    private bool TryPickUpFromCell(Cell cell)
    {
        ItemType? depotItem = cell.Type switch
        {
            CellType.AntivirusDepot => ItemType.Antivirus,
            CellType.KeyDepot => ItemType.CryptoKey,
            CellType.BatteryDepot => ItemType.Battery,
            _ => null
        };

        if (depotItem.HasValue)
        {
            CarriedItem = depotItem.Value;
            ShowHint($"Взято: {GetItemName(CarriedItem)}");
            EmitSound(SoundCue.Pickup);
            return true;
        }

        if (cell.FloorItem != ItemType.None)
        {
            CarriedItem = cell.FloorItem;
            cell.FloorItem = ItemType.None;
            ShowHint($"Подобрано: {GetItemName(CarriedItem)}");
            EmitSound(SoundCue.Pickup);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Метод для расчета скорости истощения стабильности сети от активных угроз.
    /// </summary>
    /// <returns>Скорость истощения стабильности сети.</returns>
    private double CalculateThreatDrainPerSecond()
    {
        var activeThreats = Map.Servers
            .Select(server => server.State switch
            {
                ServerState.UnderAttack => UnderAttackDrainPerSecond,
                ServerState.LowPower => LowPowerDrainPerSecond,
                _ => 0.0
            })
            .Where(drain => drain > 0.0)
            .OrderByDescending(drain => drain)
            .ToList();

        double totalDrain = 0.0;
        for (int i = 0; i < activeThreats.Count; i++)
        {
            double multiplier = i < ThreatLoadMultipliers.Length
                ? ThreatLoadMultipliers[i]
                : ThreatLoadMultipliers[^1];
            totalDrain += activeThreats[i] * multiplier;
        }

        return totalDrain;
    }

    /// <summary>
    /// Метод для применения предмета к клетке, если игрок держит предмет в руках.
    /// </summary>
    /// <param name="cell">Клетка, к которой нужно применить предмет.</param>
    /// <returns>Логическое значение, указывающее, был ли предмет применен.</returns>
    private bool TryApplyItemToCell(Cell cell)
    {
        if (CarriedItem == ItemType.Antivirus &&
            cell.Type == CellType.ServerNode &&
            cell.Server is { State: ServerState.UnderAttack })
        {
            cell.Server.State = ServerState.Isolated;
            cell.Server.IsolatedTimer = 6.0;
            CarriedItem = ItemType.None;
            Score += 100;
            ActionsCompleted++;
            RestoreStabilityAfterAction();
            ShowHint($"+100 {cell.Server.Name} изолирован!");
            EmitSound(SoundCue.Success);
            CheckLevelVictory();
            return true;
        }

        if (CarriedItem == ItemType.CryptoKey &&
            cell.Type == CellType.GateNode &&
            cell.Gate is { IsLocked: true })
        {
            cell.Gate.IsLocked = false;
            CarriedItem = ItemType.None;
            Score += 120;
            ActionsCompleted++;
            RestoreStabilityAfterAction();
            ShowHint($"+120 Шлюз {cell.Gate.Name} открыт!");
            EmitSound(SoundCue.Success);
            CheckLevelVictory();
            return true;
        }

        if (CarriedItem == ItemType.Battery &&
            cell.Type == CellType.ServerNode &&
            cell.Server is { State: ServerState.LowPower })
        {
            cell.Server.State = ServerState.Normal;
            CarriedItem = ItemType.None;
            Score += 100;
            ActionsCompleted++;
            RestoreStabilityAfterAction();
            ShowHint($"+100 Питание {cell.Server.Name} восстановлено!");
            EmitSound(SoundCue.Success);
            CheckLevelVictory();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Метод для восстановления стабильности сети после успешного действия игрока.
    /// Увеличивает стабильность на фиксированное значение, но не превышает 100%.
    /// </summary>
    private void RestoreStabilityAfterAction()
    {
        Stability = Math.Min(100.0, Stability + StabilityRecoveryPerAction);
    }

    /// <summary>
    /// Метод для случайного выбора сервера в нормальном состоянии и генерации на нём угрозы.
    /// </summary>
    private void TriggerRandomThreat()
    {
        var normalServers = Map.Servers.Where(s => s.State == ServerState.Normal).ToList();
        if (normalServers.Count == 0)
            return;

        var target = normalServers[_random.Next(normalServers.Count)];
        bool spawnLowPower = _currentLevel.AllowLowPowerThreats && _random.NextDouble() < 0.45;
        target.State = spawnLowPower ? ServerState.LowPower : ServerState.UnderAttack;
        ScreenShakeTimer = Math.Max(ScreenShakeTimer, 0.16);
        ShowHint(spawnLowPower ? $"Просадка питания: {target.Name}!" : $"Атака на {target.Name}!");
        EmitSound(SoundCue.Alert);
    }

    /// <summary>
    /// Метод для проверки выполнения условий победы на уровне. 
    /// Если количество выполненных действий достигает целевого значения, уровень считается пройденным.
    /// </summary>
    private void CheckLevelVictory()
    {
        if (State != GameState.Playing)
            return;

        if (ActionsCompleted >= TargetActions)
        {
            ClearedLevels.Add(LevelNumber);
            Score += 250;
            EmitSound(SoundCue.LevelClear);

            if (LevelNumber >= LevelFactory.TotalLevels && ClearedLevels.Count >= LevelFactory.TotalLevels)
                State = GameState.AllLevelsCleared;
            else
                State = GameState.LevelCleared;

            NotifyStateChanged();
        }
    }

    /// <summary>
    /// Метод для внутренней загрузки уровня с заданным номером и состоянием игры.
    /// </summary>
    /// <param name="levelNumber">Номер уровня</param>
    /// <param name="state">Состояние игры</param>
    private void LoadLevelInternal(int levelNumber, GameState state)
    {
        _currentLevel = LevelFactory.CreateLevel(levelNumber);
        LevelNumber = _currentLevel.LevelNumber;
        RemainingSeconds = _currentLevel.TimeLimitSeconds;
        Stability = 100.0;
        ActionsCompleted = 0;
        PlayerX = _currentLevel.StartX;
        PlayerY = _currentLevel.StartY;
        FacingDirection = Direction.Right;
        CarriedItem = ItemType.None;
        _threatTimer = 0.0;
        ScreenShakeTimer = 0.0;
        StepAnimationTimer = 0.0;
        _hintTimer = 0.0;
        FloatingHint = string.Empty;
        State = state;
        NotifyStateChanged();
    }

    /// <summary>
    /// Метод для обработки провала уровня.
    /// </summary>
    private void FailLevel()
    {
        if (State != GameState.Playing)
            return;

        Stability = Math.Max(0.0, Stability);
        RemainingSeconds = Math.Max(0.0, RemainingSeconds);
        ScreenShakeTimer = Math.Max(ScreenShakeTimer, 0.3);
        State = GameState.LevelFailed;
        EmitSound(SoundCue.Alert);
        NotifyStateChanged();
    }

    /// <summary>
    /// Метод для проверки наличия взаимодействуемых объектов рядом с заданной клеткой.
    /// </summary>
    /// <param name="x">Координата X</param>
    /// <param name="y">Координата Y</param>
    /// <param name="forApply">Флаг для проверки применения действия</param>
    /// <returns>True, если есть взаимодействуемые объекты, иначе False</returns>
    private bool HasNearbyInteractable(int x, int y, bool forApply = false)
    {
        foreach (var adj in GetAdjacentCells(x, y))
        {
            if (!forApply && (adj.Type is CellType.AntivirusDepot or CellType.KeyDepot or CellType.BatteryDepot || adj.FloorItem != ItemType.None))
                return true;

            if (forApply && ((adj.Type == CellType.ServerNode && adj.Server is { State: ServerState.UnderAttack or ServerState.LowPower }) ||
                             (adj.Type == CellType.GateNode && adj.Gate is { IsLocked: true })))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Метод для получения соседних клеток вокруг заданной координаты (x, y).
    /// </summary>
    /// <param name="x">Координата X</param>
    /// <param name="y">Координата Y</param>
    /// <returns>Поток соседних клеток</returns>
    private IEnumerable<Cell> GetAdjacentCells(int x, int y)
    {
        if (Map.GetCell(x + 1, y) is { } r) yield return r;
        if (Map.GetCell(x - 1, y) is { } l) yield return l;
        if (Map.GetCell(x, y + 1) is { } d) yield return d;
        if (Map.GetCell(x, y - 1) is { } u) yield return u;
    }

    /// <summary>
    /// Метод для получения смещения (dx, dy) в зависимости от направления движения.
    /// </summary>
    /// <param name="direction">Направление движения</param>
    /// <returns>Смещение (dx, dy)</returns>
    private static (int dx, int dy) GetDelta(Direction direction) => direction switch
    {
        Direction.Up => (0, -1),
        Direction.Down => (0, 1),
        Direction.Left => (-1, 0),
        Direction.Right => (1, 0),
        _ => (0, 0)
    };

    /// <summary>
    /// Метод для получения названия предмета в зависимости от его типа.
    /// </summary>
    /// <param name="item">Тип предмета</param>
    /// <returns>Название предмета</returns>
    private static string GetItemName(ItemType item) => item switch
    {
        ItemType.Antivirus => "Антивирус",
        ItemType.CryptoKey => "Крипто-ключ",
        ItemType.Battery => "Батарея ИБП",
        _ => ""
    };

    /// <summary>
    /// Метод для отображения подсказки.
    /// </summary>
    /// <param name="text">Текст подсказки</param>
    private void ShowHint(string text)
    {
        FloatingHint = text;
        _hintTimer = 2.6;
        NotifyStateChanged();
    }

    /// <summary>
    /// Метод для уведомления подписчиков о изменении состояния игры.
    /// </summary>
    private void NotifyStateChanged() => StateChanged?.Invoke();

    /// <summary>
    /// Метод для воспроизведения звукового сигнала. 
    /// Вызывает событие SoundRequested с указанным звуковым сигналом.
    /// </summary>
    /// <param name="cue">Звуковой сигнал</param>
    private void EmitSound(SoundCue cue) => SoundRequested?.Invoke(cue);
}
