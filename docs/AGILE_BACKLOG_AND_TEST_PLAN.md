# IERG3080 Osmos (`F1O`) — Agile Backlog & NUnit Testing Plan

> **Document Status**: Version 1.0 — Agile Backlog & Testing Plan  
> **Target Deadline**: 28 Dec 2026 (Course Submission)

---

## 1. Agile Methodology Plan (`lec10_meth` p32–62, `lecB_meth` p34–68)

Following **Scrum + XP engineering practices** taught in `lec10_meth` & `lecB_meth` (User Stories, Scrum Task Board, Burndown tracking, TDD, Simple Design, Refactoring, Small Releases, and Continuous Integration), development is organized into **three iterative Sprints** backed by Git branches:

| Sprint | Focus | Small Release Deliverable | Git Branch | Target Points |
|---|---|---|---|---|
| **Sprint 1** | Core Physics, Domain Model & GoF Patterns | `Osmos.Core` (`net8.0`) + `Osmos.Tests` (NUnit green) | `feat/core-physics` $\to$ `main` | 21 pts |
| **Sprint 2** | Playable WPF View, Flyweight Renderer & HUD | `Osmos.Wpf` (`net8.0-windows`) playable F1O loop | `feat/wpf-ui` $\to$ `main` | 11 pts |
| **Sprint 3** | Robustness, ERB1004 Release, 5-Page Report & Video | `win-x64` self-contained `.exe` + PDF + 1-min video | `chore/release-packaging` $\to$ `main` | 8 pts |

### Scrum Task Board & Burndown Baseline
- **Board Columns**: `Backlog` $\to$ `In Progress` $\to$ `Verified (NUnit / CI)` $\to$ `Done`.
- **Burndown Trajectory** (Total = `40` Story Points):
  - Start of Sprint 1: `40 pts` remaining
  - End of Sprint 1 (`US-01`..`US-06`): `19 pts` remaining
  - End of Sprint 2 (`US-07`..`US-10`): `8 pts` remaining
  - End of Sprint 3 (`US-11`..`US-12`): `0 pts` remaining

### Definition of Done (DoD)
1. Solution builds in `Release` with zero errors/warnings (`dotnet build -c Release`).
2. All NUnit unit/integration/regression tests pass (`dotnet test`) with zero skipped assertions.
3. Physics constants match `docs/PHYSICS_AND_GAMEPLAY_SPEC.md` (`R_univ = 1000`, `mu = 1.2e6`, `dt = 1/120`, `alpha = 0.04`, `r_sun = 90`, `r_p0 = 30`, `r_win = 80`).
4. Changes are committed atomically with User Story tags (`[US-01]`, etc.) for Agile traceability.

---

## 2. Product Backlog (`US-01` – `US-12`)

| ID | User Story | Acceptance Criteria | Points | Sprint | Owner |
|---|---|---|---|---|---|
| `US-01` | Initialize Blue Player, Static Orange Sun, and Seeded Purple/Red Enemies | Static Sun at `(0,0)` ($r_{\text{sun}}=90$); Player at $R_p=420, r_{p0}=30$; 38 non-overlapping enemies (`Seed=3080`) | 3 | 1 | Core Team |
| `US-02` | Maintain stable initial circular orbits under unidirectional solar gravity | Radial drift $< 0.1\%$ over $60\text{ s}$ with `VelocityVerletIntegrator`; zero inter-orb gravity | 5 | 1 | Core Team |
| `US-03` | Continuous collision absorption with exact conservation of momentum | Tangent overlap geometry; $\vec{v}_A' = (m_A\vec{v}_A + \Delta m\vec{v}_B)/(m_A+\Delta m)$; Sun static | 5 | 1 | Core Team |
| `US-04` | Left-click split ejection (4%) toward cursor with recoil and anti-self-absorption | Total momentum invariant; `EnemyOrb` spawns at $1.5\text{ wu}$ gap; ignored if $r_p \le 6.0\text{ wu}$ | 3 | 1 | Core Team |
| `US-05` | Continuous absorption at the circular universe boundary | Erosion when $d + r > 1000\text{ wu}$; destroyed when $r' \le 2.0\text{ wu}$; player loss triggers defeat | 2 | 1 | Core Team |
| `US-06` | Clean state transitions (`Menu`, `Playing`, `Paused`, `Victory`, `Defeat`) | Singleton `IGameState` transitions; victory at $r_p \ge 80$; restart restores initial state | 3 | 1 | Core Team |
| `US-07` | Mouse-wheel zoom with bijective world/screen aiming | $z \in [0.35, 3.0]$ (`z_0 = 0.45`); `ScreenToWorld(WorldToScreen(p)) == p` | 2 | 2 | Core / UI Team |
| `US-08` | Smooth 60 FPS WPF canvas using Flyweight brushes & pooled visuals | `OrbBrushFlyweight` + reused `Ellipse` shapes; Purple ($m_e < m_p$) / Red ($m_e \ge m_p$) live update | 5 | 2 | UI/UX Team |
| `US-09` | Live HUD displaying current size, victory threshold, progress, and zoom | Driven via `IGameEventBus` (`Observer`) with zero WPF references in `Osmos.Core` | 2 | 2 | UI/UX Team |
| `US-10` | Start, Pause, Victory, and Defeat overlays with quick restart | Keyboard (`Space`/`Esc`, `R`) & buttons respond cleanly in matching states | 2 | 2 | UI/UX Team |
| `US-11` | Robustness against extreme inputs (click spam, zero-vector click, resize) | Zero `NaN`/`Infinity`, frame-delta clamp $\Delta t_{\max} = 0.05\text{ s}$ | 3 | 3 | QA Team |
| `US-12` | Standalone ERB1004 `.exe`, 5-page PDF report, and 1-min winning video | `win-x64` self-contained build verified; 5-page PDF (no code); 1-min video | 5 | 3 | Release & Demo |

---

## 3. Automated NUnit Test Matrix (`lec9_testing` Taxonomy)

Framework: **NUnit 4** (`[TestFixture]`, `[SetUp]`, `[Test]`, `[TestCase]`, Visual Studio Test Explorer compatible per `lec9_testing` p47–65).

| Test ID | `lec9_testing` Category | Test Case | Quantitative Pass Criterion |
|---|---|---|---|
| `T-01` | **Integration / Regression** | Verlet Circular Orbit Stability (`60s`) | Single orb at $R_0 = 420\text{ wu}$ over $7200$ steps has $\max \| \|\vec{p}\| - R_0 \| / R_0 < 0.001$ ($0.1\%$) |
| `T-02` | **White-Box / Strategy** | Verlet vs. Explicit Euler Drift Benchmark | Compare `VelocityVerletIntegrator` vs. `ExplicitEulerIntegrator` over $60\text{ s}$; Verlet drift $\ll$ Euler drift *(measured values recorded after Sprint 1 run)* |
| `T-03` | **Black-Box (Specification)** | Zero Inter-Orb Gravity | Two nearby non-sun orbs experience only central solar acceleration; zero mutual pull |
| `T-04` | **Black-Box (Specification)** | Sun Static Invariance | Fast orb absorbed by `SunOrb` leaves Sun $\vec{p} = (0,0)$, $\vec{v} = (0,0)$ invariant |
| `T-05` | **White-Box / Physics** | Momentum Conservation on Absorption | Total linear momentum $\|\vec{P}_{\text{after}} - \vec{P}_{\text{before}}\| < 10^{-9}$ and mass sum invariant |
| `T-06` | **Black-Box (Boundary Value)** | Continuous Partial Tangent Absorption | For $d \in (\sqrt{S}, r_A+r_B)$, both orbs remain active with $r_A' + r_B' = d$ and $r_A'^2 + r_B'^2 = S$ |
| `T-07` | **Black-Box (Boundary Value)** | Complete Absorption Threshold | When $r_B' \le 2.0\text{ wu}$ or $d \le \sqrt{S}$, minor orb `IsDestroyed == true` and mass transfers fully |
| `T-08` | **Black-Box (Specification)** | Left-Click Propulsion & Recoil | $\alpha = 0.04$ split exact; $\Delta \vec{v}_p$ opposite aim; total $\vec{P}$ error $< 10^{-9}$ |
| `T-09` | **Integration** | Anti-Self-Absorption Clearance | After ejection + $10$ ticks, spawned `EnemyOrb` clears player by $1.5\text{ wu}$ and is NOT re-absorbed |
| `T-10` | **Negative Test** | Click-Spam & Zero-Vector Guards | Eject when $r_p \le 6.0\text{ wu}$ or cursor == player center is ignored safely; zero `NaN` |
| `T-11` | **Black-Box (Boundary Value)** | Universe Boundary Erosion & Removal | Orb with $d + r > 1000\text{ wu}$ shrinks to $1000 - d$ and is destroyed if $r' \le 2.0\text{ wu}$ |
| `T-12` | **Data-Driven (`[TestCase]`)** | Enemy Threat Classification | `EnemyOrb.GetThreatRelativeTo` returns `SmallerPrey` (Purple) strictly for $m_e < m_p$, `LargerHazard` (Red) for $m_e \ge m_p$ |
| `T-13` | **State Transition Testing** | Lifecycle States & Restart | `Menu` $\to$ `Playing` $\leftrightarrow$ `Paused` $\to$ `Victory` ($r_p \ge 80$) / `Defeat`; restart resets stage cleanly |
| `T-14` | **Black-Box (Boundary Value)** | `Camera2D` Zoom Clamp & Bijection | Wheel scrolls clamp $z \in [0.35, 3.0]$; `ScreenToWorld(WorldToScreen(p))` error $< 10^{-9}$ |
| `T-15` | **Integration / UX** | High-Zoom Player Focus Tracking | At $z \le 0.45$, camera stays at `(0,0)`; at $z = 2.0$, camera converges within `1.0 wu` of player while preserving bijection |

---

## 4. Measured Automated Verification Results

Executed via `dotnet test tests/Osmos.Tests/Osmos.Tests.csproj -c Release --verbosity normal` (`.NET 8`, NUnit 4.2.2 / NUnit3TestAdapter 4.6.0):

- **Solution Build (`Release`)**: `0 Warning(s)`, `0 Error(s)` across `Osmos.Core`, `Osmos.Wpf` (`net8.0-windows`), and `Osmos.Tests`.
- **NUnit Suite**: **21+ / 21+ passed** (`T-01`–`T-15`, including 3 `[TestCase]` rows in `T-12`, `Camera2D` T-14/T-15 + wheel step helper, plus `StageBuilder_F1O_*` and `StageBuilder_Random_*` for Big R=4000 / 150–180 enemies).
- **Measured `T-02` Integrator Benchmark ($60\text{ s}$ at $R_0 = 420\text{ wu}$, $\Delta t = 1/120\text{ s}$)**:
  - `VelocityVerletIntegrator`: max relative radial drift = `5.623941e-7` (**`0.000056%`**)
  - `ExplicitEulerIntegrator`: max relative radial drift = `1.439397e-2` (**`1.439397%`**, $\approx 25{,}594\times$ larger drift than Verlet)

---

## 5. Manual, Ergonomic & Installation Tests (`lec9_testing` p37–39, ERB1004)

| Check ID | `lec9_testing` Category | Scenario & Verification Steps on Windows / ERB1004 |
|---|---|---|
| `M-01` | **Installation Test** | Copy `publish/OsmosF1O-Win64` to an ERB1004 desktop and launch `Osmos.Wpf.exe` with zero extra SDKs |
| `M-02` | **System Test** | Start F1O and leave mouse untouched for $30\text{ s}$; verify circular orbits remain visually stable around Sun |
| `M-03` | **Ergonomic / UI Test** | Click in 8 directions; verify smooth recoil opposite cursor and ejected orbs behave as enemies |
| `M-04` | **System Test** | Observe live Purple $\leftrightarrow$ Red color flip as player shrinks below or grows above enemy orbs |
| `M-05` | **Ergonomic / UI Test** | Scroll mouse wheel to min/max zoom extremes and verify accurate left-click aiming at any zoom |
| `M-06` | **Negative / Boundary Test** | Push player into universe boundary or larger Red orb; verify gradual absorption and Defeat overlay |
| `M-07` | **Negative / Robustness Test** | Pause (`Space`/`Esc`), resize window, drag titlebar, spam clicks at center; verify zero freeze/crash |
| `M-08` | **Acceptance Test** | Reach $r_p \ge 80.0\text{ wu}$ within ~45–60s; verify Victory overlay and record 1-min demo video |
