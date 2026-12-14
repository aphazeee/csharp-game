namespace Game.Model;

/// <summary>
/// Представляет серверный узел на сетке и его текущее состояние.
/// </summary>
public sealed class ServerNode
{
    /// <summary>Координата X на сетке.</summary>
    public int X { get; }

    /// <summary>Координата Y на сетке.</summary>
    public int Y { get; }

    /// <summary>Отображаемое имя сервера.</summary>
    public string Name { get; }

    /// <summary>Текущее состояние сервера.</summary>
    public ServerState State { get; set; }

    /// <summary>Оставшееся время изоляции (в секундах).</summary>
    public double IsolatedTimer { get; set; }

    /// <summary>
    /// Создаёт серверный узел с заданными координатами и начальным состоянием.
    /// </summary>
    public ServerNode(int x, int y, string name, ServerState initialState = ServerState.Normal)
    {
        X = x;
        Y = y;
        Name = name;
        State = initialState;
    }
}

/// <summary>
/// Представляет шлюз (дверь), который может быть заблокирован крипто-ключом.
/// </summary>
public sealed class GateNode
{
    /// <summary>Координата X на сетке.</summary>
    public int X { get; }

    /// <summary>Координата Y на сетке.</summary>
    public int Y { get; }

    /// <summary>Отображаемое имя шлюза.</summary>
    public string Name { get; }

    /// <summary>Признак блокировки шлюза.</summary>
    public bool IsLocked { get; set; }

    /// <summary>
    /// Создаёт шлюз с заданными координатами и состоянием блокировки.
    /// </summary>
    public GateNode(int x, int y, string name, bool isLocked = true)
    {
        X = x;
        Y = y;
        Name = name;
        IsLocked = isLocked;
    }
}

/// <summary>
/// Отдельная клетка сетки серверной комнаты.
/// </summary>
public sealed class Cell
{
    /// <summary>Координата X клетки.</summary>
    public int X { get; }

    /// <summary>Координата Y клетки.</summary>
    public int Y { get; }

    /// <summary>Тип клетки.</summary>
    public CellType Type { get; set; }

    /// <summary>Предмет, лежащий на полу клетки.</summary>
    public ItemType FloorItem { get; set; } = ItemType.None;

    /// <summary>Связанный серверный узел, если клетка является сервером.</summary>
    public ServerNode? Server { get; set; }

    /// <summary>Связанный шлюз, если клетка является шлюзом.</summary>
    public GateNode? Gate { get; set; }

    /// <summary>Возвращает true, если персонаж может встать на данную клетку.</summary>
    public bool IsWalkable => Type switch
    {
        CellType.Wall => false,
        CellType.ServerNode => false,
        CellType.AntivirusDepot => false,
        CellType.KeyDepot => false,
        CellType.BatteryDepot => false,
        CellType.GateNode => Gate is not null && !Gate.IsLocked,
        _ => true
    };

    /// <summary>
    /// Создаёт клетку сетки с указанными координатами и типом.
    /// </summary>
    public Cell(int x, int y, CellType type = CellType.Floor)
    {
        X = x;
        Y = y;
        Type = type;
    }
}

/// <summary>
/// Двумерная карта клеток серверной комнаты.
/// </summary>
public sealed class GridMap
{
    /// <summary>Ширина сетки в клетках.</summary>
    public int Width { get; }

    /// <summary>Высота сетки в клетках.</summary>
    public int Height { get; }

    /// <summary>Массив клеток сетки.</summary>
    public Cell[,] Cells { get; }

    /// <summary>Список всех серверов на карте.</summary>
    public List<ServerNode> Servers { get; } = new();

    /// <summary>Список всех шлюзов на карте.</summary>
    public List<GateNode> Gates { get; } = new();

    /// <summary>
    /// Создаёт пустую сетку указанного размера, заполненную клетками пола.
    /// </summary>
    public GridMap(int width = 10, int height = 8)
    {
        Width = width;
        Height = height;
        Cells = new Cell[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Cells[x, y] = new Cell(x, y, CellType.Floor);
            }
        }
    }

    /// <summary>Проверяет, находятся ли координаты в пределах сетки.</summary>
    public bool IsInBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    /// <summary>Возвращает клетку по координатам или null, если координаты вне границ.</summary>
    public Cell? GetCell(int x, int y) => IsInBounds(x, y) ? Cells[x, y] : null;

    /// <summary>Проверяет, проходима ли клетка с указанными координатами.</summary>
    public bool IsWalkable(int x, int y) => IsInBounds(x, y) && Cells[x, y].IsWalkable;
}
