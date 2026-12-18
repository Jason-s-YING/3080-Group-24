using Osmos.Core.Commands;
using Osmos.Core.Engine;
using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.States;

namespace Osmos.Tests.Engine;

[TestFixture]
public sealed class GameStateTests
{
    [Test]
    public void T13_LifecycleStatesAndRestart()
    {
        var engine = new GameEngine();

        Assert.That(engine.CurrentState.Name, Is.EqualTo("Menu"));

        engine.EnqueueCommand(new StartGameCommand());
        engine.Update(0.0);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));

        engine.CurrentState.TogglePause(engine);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Paused"));
        engine.CurrentState.TogglePause(engine);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));

        engine.DebugSetPlayerRadius(UniverseConfig.Default.VictoryRadius);
        engine.UpdateFixedStep(UniverseConfig.Default.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Victory"));

        engine.CurrentState.Restart(engine);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));
        Assert.That(engine.World.Player, Is.Not.Null);
        Assert.That(engine.World.Player!.Radius, Is.EqualTo(30.0).Within(1e-9));

        engine.DebugDestroyPlayer();
        engine.UpdateFixedStep(UniverseConfig.Default.FixedDt);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Defeat"));

        engine.CurrentState.Restart(engine);
        Assert.That(engine.CurrentState.Name, Is.EqualTo("Playing"));
        Assert.That(engine.World.Orbs.Count(o => o.Kind == OrbKind.Enemy), Is.EqualTo(38));
    }

    [Test]
    public void PlayingEjectCommand_ReducesPlayerMass()
    {
        var engine = new GameEngine();
        engine.EnqueueCommand(new StartGameCommand());
        engine.Update(0.0);
        Assert.That(engine.CurrentState, Is.SameAs(PlayingState.Instance));

        engine.EnqueueCommand(new EjectPropulsionCommand(new Vector2D(500.0, 0.0)));
        double massBefore = engine.World.Player!.Mass;
        engine.UpdateFixedStep(UniverseConfig.Default.FixedDt);
        Assert.That(engine.World.Player.Mass, Is.LessThan(massBefore));
    }
}
