using Game.Model;
using NUnit.Framework;

namespace Game.Tests;

[TestFixture]
public class GameModelObserverTests
{
    [Test]
    public void Move_NotifiesSubscribersAfterModelChanges()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1);
        int notifications = 0;
        model.StateChanged += () => notifications++;

        model.Move(Direction.Right);

        Assert.That(notifications, Is.EqualTo(1));
        Assert.That(model.PlayerX, Is.EqualTo(3));
    }

    [Test]
    public void Update_NotifiesSubscribersWhenGameTimersAdvance()
    {
        var model = new GameModel(seed: 1);
        model.LoadLevel(1);
        int notifications = 0;
        model.StateChanged += () => notifications++;
        double remainingBefore = model.RemainingSeconds;

        model.Update(0.1);

        Assert.That(notifications, Is.EqualTo(1));
        Assert.That(model.RemainingSeconds, Is.LessThan(remainingBefore));
    }
}
