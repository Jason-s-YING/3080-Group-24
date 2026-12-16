# Lecture Technique → Code Map

Brief mapping from IERG3080 lecture notes to this solution (Sprint 1–2).

## Methodologies (`lec10_meth`, `lecB_meth`)

| Lecture idea | Where applied |
|---|---|
| Scrum sprints + user stories + DoD | `docs/AGILE_BACKLOG_AND_TEST_PLAN.md` (US-01…US-12, Sprint 1/2/3) |
| XP: small releases, TDD, simple design, continuous integration | Core → Tests green → WPF playable loop; NUnit before/with features |
| XP stories / estimation | Story points & burndown in backlog §1 |
| Working software over docs | Playable `Osmos.Wpf` is the Sprint 2 release |

## Design patterns (`lecA_pattern` MVC case study + GoF)

| Pattern | Location |
|---|---|
| **MVC** (Model / View / Controller) | `GameEngine` + events = Model; `Osmos.Wpf` = View; mouse/keys enqueue Commands = Controller |
| **Observer** | `IGameEventBus` / `GameEventBus` → HUD & canvas subscribe (`HudUpdatedEvent`, `GameSnapshot`) |
| **Strategy** | `IPhysicsIntegrator` (`VelocityVerletIntegrator`, `ExplicitEulerIntegrator`); `IAbsorptionPolicy` |
| **State** (singletons) | `IGameState` + `Menu`/`Playing`/`Paused`/`Victory`/`Defeat` |
| **Abstract Factory** | `IOrbFactory` / `DefaultOrbFactory` |
| **Template Method** | `OrbBase.ApplyAbsorption` / kinematics hooks (`SunOrb` static) |
| **Command** | `IGameCommand` queue drained in `GameEngine` (`Eject`/`Zoom`/`Start`/`Pause`/`Restart`) |
| **Flyweight** | `OrbBrushFlyweight` shared brushes in WPF (US-08) |
| **Object pool** (Flyweight companion) | Reused `Ellipse` visuals in `OrbVisualPool` |

## Testing (`lec9_testing`)

| Taxonomy | Tests |
|---|---|
| Black-box / boundary | T-06, T-07, T-11, **T-14** (`Camera2DTests`) |
| White-box / strategy | T-02 (Verlet vs Euler) |
| Integration / regression | T-01, T-09, **T-15** |
| State transition | T-13 |
| Data-driven `[TestCase]` | T-12 |
| Negative | T-10 |
| NUnit attributes | `[TestFixture]`, `[SetUp]`, `[Test]`, `[TestCase]` throughout `Osmos.Tests` |
