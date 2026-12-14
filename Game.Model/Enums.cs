namespace Game.Model;

/// <summary>
/// Направление движения и взгляда на сетке.
/// </summary>
public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

/// <summary>
/// Тип клетки игрового поля.
/// </summary>
public enum CellType
{
    Floor,
    Wall,
    AntivirusDepot,
    KeyDepot,
    BatteryDepot,
    ServerNode,
    GateNode
}

/// <summary>
/// Тип переносимого предмета в руках игрока или на полу.
/// </summary>
public enum ItemType
{
    None,
    Antivirus,
    CryptoKey,
    Battery
}

/// <summary>
/// Состояние серверного узла.
/// </summary>
public enum ServerState
{
    Normal,
    UnderAttack,
    LowPower,
    Isolated
}

/// <summary>
/// Текущее состояние игровой сессии.
/// </summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    LevelCleared,
    LevelFailed,
    AllLevelsCleared
}

/// <summary>
/// Типы звуковых сигналов, запрашиваемых моделью.
/// </summary>
public enum SoundCue
{
    Step,
    Pickup,
    Drop,
    Success,
    Alert,
    LevelClear
}
