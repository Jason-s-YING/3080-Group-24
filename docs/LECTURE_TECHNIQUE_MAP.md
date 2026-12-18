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
| **MVVM + WPF `ICommand`** (lec5) | `GameViewModel` + `RelayCommand` for HUD text bindings and Start/Restart chrome; no MVP Presenter/`IView` |
| **Observer** | `IGameEventBus` / `GameEventBus` → ViewModel HUD + canvas subscribe (`HudUpdatedEvent`, `GameSnapshot`) |
| **Strategy** | `IPhysicsIntegrator` (`VelocityVerletIntegrator`, `ExplicitEulerIntegrator`); `IAbsorptionPolicy` |
| **State** (singletons) | `IGameState` + `Menu`/`Playing`/`Paused`/`Victory`/`Defeat` |
| **Abstract Factory** | `IOrbFactory` / `DefaultOrbFactory` |
| **Template Method** | `OrbBase.ApplyAbsorption` / kinematics hooks (`SunOrb` static) |
| **Command** | `IGameCommand` queue drained in `GameEngine` (`Eject`/`Zoom`/`Start`/`Pause`/`Restart`) |
| **Flyweight** | `OrbBrushFlyweight` shared brushes in WPF (US-08) |
| **Object pool** (Flyweight companion) | Reused `Ellipse` visuals in `OrbVisualPool` |

## Input / feel (Sprint 1 UX)

| Technique | Location |
|---|---|
| **Hold-to-eject** (pulsed, not charge-and-release) | `MainWindow` LMB capture; each pulse enqueues `EjectPropulsionCommand` toward cursor; α / momentum unchanged in Core |
| **Anti-spam cooldown** | `GameViewModel.EjectCooldownSeconds = 0.12`; Core still enforces `MinEjectableRadius` / `MinAimDistance` |
| **Eject VFX + camera punch** | `PropulsionFx` + WPF-only `CameraPunch` (`TranslateTransform`); no Core `Camera2D` mutation; no audio |
| **F1O + Random/Big stages** | `UniverseConfig.F1O` (R=1000, Seed=3080) vs `UniverseConfig.Big` (R=4000, 150–180 enemies, radial size bias); menu primary **Start Random**, F1O still available; Restart re-seeds only in Random |
| **Threat brightness** | Core `ThreatBrightness` (δ=\|ln(r_e/r_p)\|) → WPF `OrbVisualPool` enemy opacity; Purple/Red hues unchanged |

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
