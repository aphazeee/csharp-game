using NUnit.Framework;
using Game.Model;

namespace Game.Tests;

[TestFixture]
public class GameModelTests
{
    [Test]
    public void Move_AllowsFloorAndBlocksWallAndOutOfBounds()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1); // Start at (2, 5)

        Assert.That(model.Move(Direction.Right), Is.True);
        Assert.That(model.PlayerX, Is.EqualTo(3));
        Assert.That(model.PlayerY, Is.EqualTo(5));

        // (4, 5) is an interior Wall on Level 1
        Assert.That(model.Move(Direction.Right), Is.False);
        Assert.That(model.PlayerX, Is.EqualTo(3));
        Assert.That(model.FacingDirection, Is.EqualTo(Direction.Right));

        // Move to (1, 1) and check outer border wall at (0, 1) and (1, 0)
        while (model.Move(Direction.Left)) { }
        while (model.Move(Direction.Up)) { }
        int xAtCorner = model.PlayerX;
        int yAtCorner = model.PlayerY;
        Assert.That(model.Move(Direction.Left), Is.False);
        Assert.That(model.Move(Direction.Up), Is.False);
        Assert.That(model.PlayerX, Is.EqualTo(xAtCorner));
        Assert.That(model.PlayerY, Is.EqualTo(yAtCorner));
    }

    [Test]
    public void Interact_FacingAwayFromDepot_Fails_TurningToFaceDepot_PicksUp()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1); // AntivirusDepot at (1, 6), player at (2, 5)

        model.Move(Direction.Down); // (2, 6), facing Down
        model.Turn(Direction.Right); // Facing away from depot at (1, 6)

        Assert.That(model.Interact(), Is.False);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));
        Assert.That(model.FloatingHint, Does.Contain("лицом"));

        // Turn to face the depot at (1, 6)
        model.Turn(Direction.Left);
        Assert.That(model.FacingDirection, Is.EqualTo(Direction.Left));
        Assert.That(model.Interact(), Is.True);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.Antivirus));
    }

    [Test]
    public void Interact_PicksUpFromDepotAndDropsOnFloorInFront()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1); // AntivirusDepot at (1, 6), player at (2, 5)

        model.Move(Direction.Down); // (2, 6)
        model.Move(Direction.Left); // Blocked by depot (1, 6), FacingDirection = Left
        Assert.That(model.Interact(), Is.True);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.Antivirus));

        // Turn Right to face floor (3, 6) and drop item there
        model.Turn(Direction.Right);
        Assert.That(model.Interact(), Is.True);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));
        Assert.That(model.Map.GetCell(3, 6)!.FloorItem, Is.EqualTo(ItemType.Antivirus));

        // Pick it back up while facing (3, 6)
        Assert.That(model.Interact(), Is.True);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.Antivirus));
        Assert.That(model.Map.GetCell(3, 6)!.FloorItem, Is.EqualTo(ItemType.None));
    }

    [Test]
    public void Interact_ApplyingAntivirusToAttackedServer_IsolatesAndScores()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1); // SRV-01 at (7, 2) is UnderAttack

        // Stand at (2, 6) facing AntivirusDepot (1, 6) and pick up Antivirus
        model.Move(Direction.Down);
        model.Move(Direction.Left); // Facing Left
        model.Interact();
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.Antivirus));

        // Walk to (6, 2) adjacent to SRV-01 (7, 2)
        model.Move(Direction.Up); // (2, 5)
        model.Move(Direction.Up); // (2, 4)
        for (int i = 0; i < 4; i++) model.Move(Direction.Right); // (6, 4)
        model.Move(Direction.Up); // (6, 3)
        model.Move(Direction.Up); // (6, 2)
        model.Move(Direction.Right); // Blocked by SRV-01 (7, 2), FacingDirection = Right

        int scoreBefore = model.Score;
        Assert.That(model.Interact(), Is.True);

        var srv = model.Map.GetCell(7, 2)!.Server!;
        Assert.That(srv.State, Is.EqualTo(ServerState.Isolated));
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));
        Assert.That(model.Score, Is.GreaterThan(scoreBefore));
    }

    [Test]
    public void Interact_ApplyingCryptoKeyToLockedGate_UnlocksGate()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(2); // KeyDepot at (1, 1), Gate at (5, 2)
        model.ApplyStabilityDamage(20.0);

        // Move from (2, 4) to (2, 1) facing Left toward KeyDepot (1, 1)
        for (int i = 0; i < 3; i++) model.Move(Direction.Up); // (2, 1)
        model.Turn(Direction.Left);
        model.Interact();
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.CryptoKey));

        // Move to (4, 2) facing (5, 2), avoiding SRV-01 at (3, 2)
        model.Move(Direction.Down); // (2, 2)
        model.Move(Direction.Down); // (2, 3)
        model.Move(Direction.Right); // (3, 3)
        model.Move(Direction.Right); // (4, 3)
        model.Move(Direction.Up); // (4, 2)
        model.Turn(Direction.Right); // Facing locked gate (5, 2)

        var gate = model.Map.GetCell(5, 2)!.Gate!;
        Assert.That(gate.IsLocked, Is.True);

        Assert.That(model.Interact(), Is.True);
        Assert.That(gate.IsLocked, Is.False);
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));
        Assert.That(model.Map.IsWalkable(5, 2), Is.True);
        Assert.That(model.Stability, Is.EqualTo(85.0));
    }

    [Test]
    public void Interact_ApplyingBatteryToLowPowerServer_RestoresNormalState()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(3); // BatteryDepot at (4, 6), SRV-01 at (3, 2) is LowPower

        // Move from (2, 3) to (3, 6) facing Right toward BatteryDepot (4, 6)
        for (int i = 0; i < 3; i++) model.Move(Direction.Down); // (2, 6)
        model.Move(Direction.Right); // (3, 6)
        model.Turn(Direction.Right);
        model.Interact();
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.Battery));

        // Move to (3, 3) facing SRV-01 at (3, 2), avoiding SRV-02 at (3, 5)
        model.Move(Direction.Left); // (2, 6)
        for (int i = 0; i < 3; i++) model.Move(Direction.Up); // (2, 3)
        model.Move(Direction.Right); // (3, 3)
        model.Turn(Direction.Up); // Facing SRV-01 (3, 2)

        var srv = model.Map.GetCell(3, 2)!.Server!;
        Assert.That(srv.State, Is.EqualTo(ServerState.LowPower));

        Assert.That(model.Interact(), Is.True);
        Assert.That(srv.State, Is.EqualTo(ServerState.Normal));
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));
    }

    [Test]
    public void StabilityZeroOrTimeout_SetsLevelFailed_AndRestartRestoresLevel()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(2);

        model.ApplyStabilityDamage(100.0);
        model.Update(0.05);
        Assert.That(model.State, Is.EqualTo(GameState.LevelFailed));

        model.RestartLevel();
        Assert.That(model.State, Is.EqualTo(GameState.Playing));
        Assert.That(model.LevelNumber, Is.EqualTo(2));
        Assert.That(model.Stability, Is.EqualTo(100.0));
        Assert.That(model.RemainingSeconds, Is.EqualTo(model.TimeLimitSeconds));
        Assert.That(model.CarriedItem, Is.EqualTo(ItemType.None));

        // Also check timeout
        model.Update(model.TimeLimitSeconds + 1.0);
        Assert.That(model.State, Is.EqualTo(GameState.LevelFailed));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void LoadLevel_SupportsAllFiveLevelsWithValidLayout(int levelNumber)
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(levelNumber);

        Assert.That(model.State, Is.EqualTo(GameState.Playing));
        Assert.That(model.LevelNumber, Is.EqualTo(levelNumber));
        Assert.That(model.TargetActions, Is.GreaterThan(0));
        Assert.That(model.Map.Servers.Count, Is.GreaterThan(0));
        Assert.That(model.Map.IsWalkable(model.PlayerX, model.PlayerY), Is.True);
    }

    [Test]
    public void LoadLevel_InvalidNumber_ThrowsInsteadOfSelectingAnotherLevel()
    {
        var model = new GameModel(seed: 1);

        Assert.That(() => model.LoadLevel(0), Throws.TypeOf<ArgumentOutOfRangeException>());
        Assert.That(() => model.LoadLevel(6), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void AdvanceToNextLevel_ChangesLevelOnlyAfterVictory()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1);

        model.AdvanceToNextLevel();

        Assert.That(model.LevelNumber, Is.EqualTo(1));
        Assert.That(model.State, Is.EqualTo(GameState.Playing));
    }

    [Test]
    public void ApplyStabilityDamage_ToZero_FailsImmediately()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1);

        model.ApplyStabilityDamage(model.Stability);

        Assert.That(model.State, Is.EqualTo(GameState.LevelFailed));
    }

    [Test]
    public void MultipleThreats_UseDiminishingStabilityDrain()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(3);

        model.Update(1.0);

        Assert.That(model.Stability, Is.EqualTo(92.79).Within(0.001));
        Assert.That(model.State, Is.EqualTo(GameState.Playing));
    }

    [Test]
    public void LevelFive_FirstGateLeadsToSecondGateCorridor()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(5);

        model.Move(Direction.Right); // (3, 4)
        model.Move(Direction.Up); // (3, 3)
        model.Move(Direction.Up); // (3, 2)
        model.Move(Direction.Up); // (3, 1)
        model.Move(Direction.Left); // (2, 1)
        model.Turn(Direction.Left);
        Assert.That(model.Interact(), Is.True); // Берём первый ключ.

        model.Move(Direction.Right); // (3, 1)
        model.Move(Direction.Down); // (3, 2)
        model.Turn(Direction.Right);
        Assert.That(model.Interact(), Is.True); // Открываем GATE-1.

        Assert.That(model.Move(Direction.Right), Is.True); // (4, 2)
        Assert.That(model.Move(Direction.Right), Is.True); // (5, 2)
        Assert.That(model.Move(Direction.Right), Is.True); // (6, 2)
        Assert.That(model.Move(Direction.Down), Is.True); // (6, 3)
        Assert.That(model.Move(Direction.Down), Is.True); // (6, 4)
        Assert.That(model.Map.GetCell(6, 5)!.Gate!.IsLocked, Is.True);
        Assert.That(model.Map.IsWalkable(7, 4), Is.False);
    }

    [Test]
    public void LevelFive_HasPlayableDifficultySettings()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(5);

        Assert.That(model.TimeLimitSeconds, Is.EqualTo(120.0));
        Assert.That(model.TargetActions, Is.EqualTo(5));
        Assert.That(model.Map.Servers.Count(server => server.State == ServerState.UnderAttack), Is.EqualTo(1));
        Assert.That(model.Map.Servers.Count(server => server.State == ServerState.LowPower), Is.EqualTo(1));
    }
}
