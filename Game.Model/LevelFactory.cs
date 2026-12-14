namespace Game.Model;

/// <summary>
/// Описание параметров и карты одного игрового уровня.
/// </summary>
public sealed class LevelDefinition
{
    /// <summary>Номер уровня.</summary>
    public int LevelNumber { get; }

    /// <summary>Название уровня.</summary>
    public string Title { get; }

    /// <summary>Лимит времени на уровень в секундах.</summary>
    public double TimeLimitSeconds { get; }

    /// <summary>Количество успешных действий, необходимое для завершения уровня.</summary>
    public int TargetActions { get; }

    /// <summary>Начальная координата X игрока.</summary>
    public int StartX { get; }

    /// <summary>Начальная координата Y игрока.</summary>
    public int StartY { get; }

    /// <summary>Интервал появления новых угроз на серверах (в секундах).</summary>
    public double ThreatIntervalSeconds { get; }

    /// <summary>Разрешены ли угрозы просадки питания на данном уровне.</summary>
    public bool AllowLowPowerThreats { get; }

    /// <summary>Сгенерированная карта уровня.</summary>
    public GridMap Map { get; }

    /// <summary>
    /// Создаёт описание уровня с заданными параметрами и картой.
    /// </summary>
    public LevelDefinition(
        int levelNumber,
        string title,
        double timeLimitSeconds,
        int targetActions,
        int startX,
        int startY,
        double threatIntervalSeconds,
        bool allowLowPowerThreats,
        GridMap map)
    {
        LevelNumber = levelNumber;
        Title = title;
        TimeLimitSeconds = timeLimitSeconds;
        TargetActions = targetActions;
        StartX = startX;
        StartY = startY;
        ThreatIntervalSeconds = threatIntervalSeconds;
        AllowLowPowerThreats = allowLowPowerThreats;
        Map = map;
    }
}

/// <summary>
/// Фабрика генерации уровней кампании (1..5).
/// </summary>
public static class LevelFactory
{
    /// <summary>Общее количество уровней в игре.</summary>
    public const int TotalLevels = 5;

    /// <summary>
    /// Создаёт и возвращает уровень по его номеру (1..5).
    /// </summary>
    public static LevelDefinition CreateLevel(int levelNumber)
    {
        return levelNumber switch
        {
            1 => CreateLevel1(),
            2 => CreateLevel2(),
            3 => CreateLevel3(),
            4 => CreateLevel4(),
            5 => CreateLevel5(),
            _ => throw new ArgumentOutOfRangeException(nameof(levelNumber), "Номер уровня должен быть 1..5.")
        };
    }

    /// <summary>
    /// Метод для создания базовой карты с границами стен (10x8).
    /// </summary>
    /// <returns>Объект класса GridMap - карта уровня</returns>
    private static GridMap CreateBorderedMap()
    {
        var map = new GridMap(10, 8);
        for (int x = 0; x < map.Width; x++)
        {
            map.Cells[x, 0].Type = CellType.Wall;
            map.Cells[x, map.Height - 1].Type = CellType.Wall;
        }
        for (int y = 0; y < map.Height; y++)
        {
            map.Cells[0, y].Type = CellType.Wall;
            map.Cells[map.Width - 1, y].Type = CellType.Wall;
        }
        return map;
    }

    private static void AddServer(GridMap map, int x, int y, string name, ServerState state = ServerState.Normal)
    {
        var server = new ServerNode(x, y, name, state);
        map.Cells[x, y].Type = CellType.ServerNode;
        map.Cells[x, y].Server = server;
        map.Servers.Add(server);
    }

    private static void AddGate(GridMap map, int x, int y, string name, bool isLocked = true)
    {
        var gate = new GateNode(x, y, name, isLocked);
        map.Cells[x, y].Type = CellType.GateNode;
        map.Cells[x, y].Gate = gate;
        map.Gates.Add(gate);
    }

    private static LevelDefinition CreateLevel1()
    {
        var map = CreateBorderedMap();
        // Внутренние стойки серверов.
        map.Cells[4, 2].Type = CellType.Wall;
        map.Cells[4, 3].Type = CellType.Wall;
        map.Cells[4, 5].Type = CellType.Wall;

        // Склад антивирусов.
        map.Cells[1, 6].Type = CellType.AntivirusDepot;

        // Серверы.
        AddServer(map, 7, 2, "SRV-01", ServerState.UnderAttack);
        AddServer(map, 7, 5, "SRV-02", ServerState.Normal);
        AddServer(map, 2, 2, "SRV-03", ServerState.Normal);
        AddServer(map, 8, 3, "SRV-04", ServerState.Normal);

        return new LevelDefinition(
            1, "Изоляция угроз", 75.0, targetActions: 4,
            startX: 2, startY: 5,
            threatIntervalSeconds: 7.5, allowLowPowerThreats: false, map);
    }

    private static LevelDefinition CreateLevel2()
    {
        var map = CreateBorderedMap();
        // Перегородка с двумя запертыми шлюзами.
        for (int y = 1; y <= 6; y++)
        {
            map.Cells[5, y].Type = CellType.Wall;
        }
        AddGate(map, 5, 2, "GATE-A", isLocked: true);
        AddGate(map, 5, 5, "GATE-B", isLocked: true);

        // Склады.
        map.Cells[1, 1].Type = CellType.KeyDepot;
        map.Cells[1, 6].Type = CellType.AntivirusDepot;

        // Серверы.
        AddServer(map, 3, 2, "SRV-01", ServerState.UnderAttack);
        AddServer(map, 7, 2, "SRV-02", ServerState.Normal);
        AddServer(map, 7, 5, "SRV-03", ServerState.UnderAttack);
        AddServer(map, 8, 3, "SRV-04", ServerState.Normal);

        return new LevelDefinition(
            2, "Ключи доступа", 90.0, targetActions: 5,
            startX: 2, startY: 4,
            threatIntervalSeconds: 8.0, allowLowPowerThreats: false, map);
    }

    private static LevelDefinition CreateLevel3()
    {
        var map = CreateBorderedMap();
        // Перегородка с запертым шлюзом.
        map.Cells[5, 1].Type = CellType.Wall;
        map.Cells[5, 2].Type = CellType.Wall;
        AddGate(map, 5, 3, "CORE-GATE", isLocked: true);
        map.Cells[5, 4].Type = CellType.Wall;
        map.Cells[5, 5].Type = CellType.Wall;

        // Склады.
        map.Cells[1, 1].Type = CellType.KeyDepot;
        map.Cells[1, 6].Type = CellType.AntivirusDepot;
        map.Cells[4, 6].Type = CellType.BatteryDepot;

        // Серверы.
        AddServer(map, 3, 2, "SRV-01", ServerState.LowPower);
        AddServer(map, 3, 5, "SRV-02", ServerState.UnderAttack);
        AddServer(map, 7, 2, "SRV-03", ServerState.UnderAttack);
        AddServer(map, 8, 5, "SRV-04", ServerState.LowPower);

        return new LevelDefinition(
            3, "Полная смена", 90.0, targetActions: 6,
            startX: 2, startY: 3,
            threatIntervalSeconds: 6.5, allowLowPowerThreats: true, map);
    }

    private static LevelDefinition CreateLevel4()
    {
        var map = CreateBorderedMap();
        // коридоры серверной.
        map.Cells[3, 2].Type = CellType.Wall;
        map.Cells[3, 3].Type = CellType.Wall;
        map.Cells[3, 5].Type = CellType.Wall;
        map.Cells[6, 2].Type = CellType.Wall;
        map.Cells[6, 4].Type = CellType.Wall;
        map.Cells[6, 5].Type = CellType.Wall;

        // Склады.
        map.Cells[1, 6].Type = CellType.AntivirusDepot;
        map.Cells[8, 6].Type = CellType.BatteryDepot;

        // Серверы.
        AddServer(map, 2, 2, "SRV-01", ServerState.UnderAttack);
        AddServer(map, 4, 4, "SRV-02", ServerState.LowPower);
        AddServer(map, 5, 2, "SRV-03", ServerState.Normal);
        AddServer(map, 7, 2, "SRV-04", ServerState.UnderAttack);
        AddServer(map, 7, 5, "SRV-05", ServerState.LowPower);

        return new LevelDefinition(
            4, "Эскалация", 80.0, targetActions: 7,
            startX: 2, startY: 5,
            threatIntervalSeconds: 5.5, allowLowPowerThreats: true, map);
    }

    private static LevelDefinition CreateLevel5()
    {
        var map = CreateBorderedMap();
        //  перегородка с двумя запертыми шлюзами.
        for (int y = 1; y <= 6; y++)
            map.Cells[4, y].Type = CellType.Wall;
        AddGate(map, 4, 2, "GATE-1", isLocked: true);

        map.Cells[6, 1].Type = CellType.Wall;
        map.Cells[7, 4].Type = CellType.Wall;
        AddGate(map, 6, 5, "GATE-2", isLocked: true);
        map.Cells[6, 6].Type = CellType.Wall;

        // Склады.
        map.Cells[1, 1].Type = CellType.KeyDepot;
        map.Cells[1, 6].Type = CellType.AntivirusDepot;
        map.Cells[3, 6].Type = CellType.BatteryDepot;

        // Серверы.
        AddServer(map, 2, 3, "SRV-01", ServerState.UnderAttack);
        AddServer(map, 5, 3, "SRV-02", ServerState.Normal);
        AddServer(map, 8, 2, "SRV-03", ServerState.Normal);
        AddServer(map, 8, 5, "SRV-04", ServerState.LowPower);
        AddServer(map, 7, 3, "SRV-05", ServerState.Normal);

        return new LevelDefinition(
            5, "Критический контур", 120.0, targetActions: 5,
            startX: 2, startY: 4,
            threatIntervalSeconds: 8.0, allowLowPowerThreats: true, map);
    }
}
