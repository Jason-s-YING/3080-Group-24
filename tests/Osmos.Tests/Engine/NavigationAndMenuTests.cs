using Osmos.Core.Commands;
using Osmos.Core.Engine;
using Osmos.Core.Models;
using Osmos.Core.Stage;

namespace Osmos.Tests.Engine;

[TestFixture]
public sealed class NavigationAndMenuTests
{
    [Test]
    public void ReturnToMenu_WorksFromPlayingPausedVictoryAndDefeat()
    {
        var engine = new GameEngine();

        // Playing -> Menu
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));

        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(UniverseConfig.Default.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));

        // Paused -> Menu
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        engine.EnqueueCommand(new TogglePauseCommand());
        engine.Update(UniverseConfig.Default.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Paused"));

        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));

        // Victory -> Menu
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        engine.DebugSetPlayerRadius(engine.Config.VictoryRadius);
        engine.UpdateFixedStep(engine.Config.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Victory"));

        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));

        // Defeat -> Menu
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        engine.DebugDestroyPlayer();
        engine.UpdateFixedStep(engine.Config.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Defeat"));

        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));
    }

    [Test]
    public void SwitchBetweenF1OAndRandomViaMenu_RebuildsMatchingUniverseConfig()
    {
        var engine = new GameEngine();

        // Start F1O
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        Assert.That(engine.StageMode, Is.EqualTo(StageMode.F1O));
        Assert.That(engine.Config.UniverseRadius, Is.EqualTo(UniverseConfig.F1O.UniverseRadius));
        Assert.That(engine.World.Orbs.Count(o => o.Kind == OrbKind.Enemy), Is.EqualTo(38));

        // Return to Menu and switch to Random (Big)
        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(engine.Config.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));

        engine.EnqueueCommand(new StartGameCommand(StageMode.Random));
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));
        Assert.That(engine.StageMode, Is.EqualTo(StageMode.Random));
        Assert.That(engine.Config.UniverseRadius, Is.EqualTo(UniverseConfig.Big.UniverseRadius));

        // Return to Menu and switch back to F1O
        engine.EnqueueCommand(new ReturnToMenuCommand());
        engine.Update(engine.Config.FixedDt);
        engine.EnqueueCommand(new StartGameCommand(StageMode.F1O));
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));
        Assert.That(engine.StageMode, Is.EqualTo(StageMode.F1O));
        Assert.That(engine.Config.UniverseRadius, Is.EqualTo(UniverseConfig.F1O.UniverseRadius));
        Assert.That(engine.World.Orbs.Count(o => o.Kind == OrbKind.Enemy), Is.EqualTo(38));
    }
}
