# IERG3080 Osmos (`F1O - force reception 1`) — Physics & Gameplay Specification

> **Document Status**: Version 1.0 — Physics & Gameplay Specification  
> **Target Stage**: `F1O - force reception 1` (C# WPF on `.NET 8.0`)

---

## 1. Coordinate System, Units & Camera Transform

- **World Space**: 2D right-handed Cartesian plane measured in **world units (`wu`)**.
- **Origin**: The static Sun is permanently centered at $\vec{p}_{\text{sun}} = (0, 0)$.
- **Circular Universe**: Centered at $(0, 0)$ with radius $R_{\text{univ}} = 1000.0\text{ wu}$.
- **Camera2D Projection**:
  - Viewport center is $(W/2, H/2)$ in WPF screen pixels, corresponding to world camera center $\vec{c}$. At default overview zoom ($z \le z_0 = 0.45$), $\vec{c} = (0, 0)$ keeps the circular universe centered symmetrically around the Sun. At higher zoom levels ($z > z_0$), the focus smoothly blends toward the player position:
    $$\vec{c}_{\text{target}} = w(z)\,\vec{p}_{\text{player}}, \qquad w(z) = \text{clamp}\!\left(\frac{z - z_0}{1.2 - z_0},\, 0,\, 1\right)$$
    ensuring the player stays framed during close-quarters maneuvers while preserving exact bijective coordinate mapping.
  - Adaptive pixel scale $s_{\text{eff}}(z)$ maps the universe diameter (`2 * R_univ = 2000 wu`) cleanly to the smaller viewport dimension at `z = 1.0`, or using `fitScale = min(W, H) / (2 * R_univ)`:
    $$s_{\text{eff}}(z) = z \cdot \frac{\min(W, H)}{2 R_{\text{univ}}} \cdot 2.0 = z \cdot \frac{\min(W, H)}{R_{\text{univ}}}$$
    where zoom factor $z$ is clamped to $[z_{\min}, z_{\max}] = [0.35, 3.0]$ with default $z_0 = 0.45$ (framing a $2000\text{ wu}$ universe diameter inside $\sim 90\%$ of the viewport; wheel zoom steps multiply/divide by $1.12$):
    - **World $\to$ Screen** (note WPF `+Y` points downward while world `+Y` points upward, or both share screen `+Y` down; we adopt standard math `+Y` up in `Osmos.Core` and flip $Y$ at `Camera2D`):
      $$x_{\text{scr}} = \frac{W}{2} + (x_w - c_x) \cdot s_{\text{eff}}, \qquad y_{\text{scr}} = \frac{H}{2} - (y_w - c_y) \cdot s_{\text{eff}}$$
    - **Screen $\to$ World** (exact inverse):
      $$x_w = c_x + \frac{x_{\text{scr}} - W/2}{s_{\text{eff}}}, \qquad y_w = c_y - \frac{y_{\text{scr}} - H/2}{s_{\text{eff}}}$$
  - Bijection property: `ScreenToWorld(WorldToScreen(p)) == p` within floating-point precision ($< 10^{-9}\text{ wu}$).
  - Mouse wheel zoom step: `notch > 0` sets $z \leftarrow \min(z_{\max}, z \cdot 1.12)$; `notch < 0` sets $z \leftarrow \max(z_{\min}, z / 1.12)$.

---

## 2. Mass–Radius Law (2D Area Conservation)

All orbs are modeled as uniform-density 2D disks so visual area is strictly proportional to mass:

$$m = \pi r^2 \iff r = \sqrt{\frac{m}{\pi}}$$

Consequences:
1. Absorbing $\Delta m$ increases area additively ($r_{\text{new}} = \sqrt{(m + \Delta m)/\pi}$), preventing unrealistic explosive radius growth.
2. Splitting a fraction $\alpha$ of player mass scales radius by $\sqrt{1 - \alpha}$ for the player and $\sqrt{\alpha}$ for the ejected orb.

---

## 3. Unidirectional Solar Gravity & Static Sun

Per the project specification:
- The Sun generates gravitational attraction on all non-sun orbs toward $(0, 0)$.
- Non-sun orbs (Player and Enemies) exert **zero** gravitational force on each other or on the Sun.
- The Sun remains **permanently static** ($\vec{p}_{\text{sun}} = \vec{0}$, $\vec{v}_{\text{sun}} = \vec{0}$, $\vec{a}_{\text{sun}} = \vec{0}$) regardless of how many orbs it absorbs.
- **Constant Gravitational Parameter**: Define $\mu = G M_{\text{sun}} = 1.2 \times 10^6\text{ wu}^3/\text{s}^2$. When the Sun absorbs an orb, its visual mass/radius may grow (or stay capped/tracked via absorbed mass) while $\mu$ remains constant at $1.2 \times 10^6\text{ wu}^3/\text{s}^2$, ensuring unrelated enemies already in circular orbits do not abruptly spiral inward.
- Acceleration of any non-sun orb at position $\vec{p}$ with distance $d = \|\vec{p}\| = \sqrt{x^2 + y^2}$:

$$\vec{a}(\vec{p}) = -\frac{\mu}{\max(d, \epsilon_d)^3}\vec{p}, \qquad \epsilon_d = 1.0\text{ wu}$$

*(Note: $\epsilon_d$ guards against division by zero if an orb center ever approaches $(0, 0)$ before complete absorption.)*

---

## 4. Initial Stable Circular Orbits & Numerical Integration

### 4.1 Circular Orbit Initial Condition
At $t = 0$, every non-sun orb placed at radial distance $R_0 = \|\vec{p}_0\| > 0$ receives a tangential counter-clockwise velocity whose magnitude balances centripetal acceleration ($\frac{v_0^2}{R_0} = \frac{\mu}{R_0^2}$):

$$v_0 = \sqrt{\frac{\mu}{R_0}}, \qquad \hat{t} = \frac{(-y_0,\, x_0)}{R_0}, \qquad \vec{v}_0 = v_0 \hat{t}$$

### 4.2 Fixed-Timestep Loop & Symplectic Velocity Verlet
To guarantee frame-rate independence across different Windows/macOS hardware:
- Fixed physics step: $\Delta t = \frac{1}{120}\text{ s} \approx 0.0083333\text{ s}$.
- Frame elapsed time clamp: $\Delta t_{\text{frame}} \leftarrow \min(\Delta t_{\text{raw}}, 0.05\text{ s})$ to avoid "spiral of death" after window dragging or debugger pauses.
- **Primary Integrator (`VelocityVerletIntegrator`)** — 2nd-order symplectic integrator conserving orbital energy and angular momentum:

$$\vec{p}_{n+1} = \vec{p}_n + \vec{v}_n \Delta t + \frac{1}{2}\vec{a}(\vec{p}_n)\Delta t^2$$

$$\vec{v}_{n+1} = \vec{v}_n + \frac{1}{2}\Big(\vec{a}(\vec{p}_n) + \vec{a}(\vec{p}_{n+1})\Big)\Delta t$$

- **Comparison Baseline (`ExplicitEulerIntegrator`)**: Retained as an `IPhysicsIntegrator` strategy to demonstrate quantitatively in unit tests and the report why Explicit Euler spirals outward while Velocity Verlet stays bounded.
- **Acceptance Requirement**: Over $60\text{ s}$ ($7200$ steps) with no collisions, any undisturbed circular orbit must maintain radial drift:

$$\frac{\max_t |\|\vec{p}(t)\| - R_0|}{R_0} < 0.001 \quad (0.1\%)$$

---

## 5. Continuous Collision Absorption & Conservation of Momentum

When two active orbs $A$ and $B$ have center distance $d = \|\vec{p}_A - \vec{p}_B\| < r_A + r_B$:

1. **Absorber Selection**:
   - If either orb is the `SunOrb`, the Sun is always the absorber $A$.
   - Otherwise, the strictly larger mass is $A$; if $m_A == m_B$, tie-break deterministically by smaller `Id`.
2. **Exact Area-Conserving Tangent Overlap Resolution**:
   Let $S = r_A^2 + r_B^2$ (total conserved area divided by $\pi$).
   - **Complete Absorption Condition**: If $d \le \sqrt{S}$ (one circle cannot remain external/tangent while holding positive remaining area) or the post-step minor radius satisfies $r_B' \le r_{\min}$ ($r_{\min} = 2.0\text{ wu}$), then $B$ is **completely absorbed**:
     $$\Delta m = m_B, \qquad m_A' = m_A + m_B, \qquad m_B' = 0 \text{ (mark destroyed)}$$
   - **Partial Continuous Absorption**: Otherwise ($d > \sqrt{S}$ and $d < r_A + r_B$), solve the quadratic system $r_A' + r_B' = d$ and $r_A'^2 + r_B'^2 = S$:
     $$r_A' = \frac{d + \sqrt{2S - d^2}}{2}, \qquad r_B' = \frac{d - \sqrt{2S - d^2}}{2}$$
     Notice $2S - d^2 > S > 0$ because $d < r_A + r_B \implies d^2 < r_A^2 + r_B^2 + 2 r_A r_B \le 2S$. If $r_B' \le r_{\min}$, promote to complete absorption; otherwise transfer $\Delta m = \pi (r_B^2 - r_B'^2)$ during this step.
3. **Conservation of Momentum**:
   - If $A$ is `SunOrb`: $\vec{v}_{\text{sun}}' = \vec{0}$ (remains static).
   - Otherwise:
     $$\vec{v}_A' = \frac{m_A \vec{v}_A + \Delta m\,\vec{v}_B}{m_A + \Delta m}$$
     *(Orb $B$'s remaining velocity $\vec{v}_B$ stays unchanged during gradual transfer, keeping total linear momentum $(m_A + \Delta m)\vec{v}_A' + (m_B - \Delta m)\vec{v}_B = m_A \vec{v}_A + m_B \vec{v}_B$ exact.)*

---

## 6. Left-Click Propulsion, Recoil & Anti-Self-Absorption

When the player clicks the left mouse button at world target $\vec{p}_{\text{cursor}}$ while in `PlayingState`:

1. **Safety Guards**:
   - Ignore if player is destroyed or `CurrentState` is not `PlayingState`.
   - Ignore if $r_p \le r_{\text{min\_eject}}$ ($6.0\text{ wu}$) so rapid clicking never drives player mass to zero or NaN.
   - Let $\vec{\delta} = \vec{p}_{\text{cursor}} - \vec{p}_p$. Ignore if $\|\vec{\delta}\| < 10^{-3}\text{ wu}$.
   - Unit aim vector: $\hat{u} = \vec{\delta} / \|\vec{\delta}\|$.
2. **Mass Split**:
   With split fraction $\alpha = 0.04$:
   $$m_e = \alpha m_p, \qquad m_p' = (1 - \alpha) m_p$$
   $$r_e = \sqrt{\alpha}\,r_p, \qquad r_p' = \sqrt{1 - \alpha}\,r_p$$
3. **Momentum-Conserving Impulse**:
   With relative exhaust speed $v_{\text{eject}} = 260.0\text{ wu/s}$:
   $$\vec{v}_p' = \vec{v}_p - \alpha\,v_{\text{eject}}\,\hat{u}, \qquad \vec{v}_e = \vec{v}_p + (1 - \alpha)\,v_{\text{eject}}\,\hat{u}$$
   Verification of momentum conservation:
   $$m_p' \vec{v}_p' + m_e \vec{v}_e = (1-\alpha)m_p(\vec{v}_p - \alpha v_{\text{eject}}\hat{u}) + \alpha m_p(\vec{v}_p + (1-\alpha)v_{\text{eject}}\hat{u}) = m_p \vec{v}_p$$
4. **Anti-Self-Absorption Spawn Placement**:
   The split portion becomes an `EnemyOrb` placed cleanly outside the player's new perimeter:
   $$\vec{p}_e = \vec{p}_p + (r_p' + r_e + \delta_{\text{gap}})\,\hat{u}, \qquad \delta_{\text{gap}} = 1.5\text{ wu}$$
   Since $\|\vec{p}_e - \vec{p}_p\| = r_p' + r_e + 1.5 > r_p' + r_e$ and relative outward velocity is $v_{\text{eject}} > 0$, it will never be immediately re-absorbed by the player.

---

## 7. Circular Universe Boundary Absorption

For every non-sun orb with center distance $d = \|\vec{p}\|$ and radius $r$:
- If $d + r > R_{\text{univ}}$:
  - Continuous boundary erosion shrinks radius to remain tangent inside the universe circle:
    $$r' = \max(0,\, R_{\text{univ}} - d)$$
  - Update mass $m' = \pi (r')^2$.
  - If $r' \le r_{\min}$ ($2.0\text{ wu}$) or $d \ge R_{\text{univ}}$, the orb is completely absorbed by the boundary and marked destroyed.
  - Note: If the `PlayerOrb` is destroyed by boundary absorption, the game transitions immediately to `DefeatState`.

---

## 8. Color Rules, Win/Lose & `F1O` Stage Constants

### 8.1 Visual Color Classification
- **Player**: Blue (`#3B82F6` core / `#93C5FD` highlight)
- **Sun**: Orange (`#F97316` core / `#FDE047` glow)
- **Enemy**:
  - **Purple** (`#A855F7`) when strictly smaller than player ($m_e < m_p$) — safe to absorb.
  - **Red** (`#EF4444`) when greater than or equal to player ($m_e \ge m_p$) — dangerous.

### 8.2 Win / Lose Conditions
Evaluated at the end of every physics step while in `PlayingState`:
- **Defeat**: `Player == null || Player.IsDestroyed || Player.Radius <= r_min` $\implies$ transition to `DefeatState`.
- **Victory**: `Player.Radius >= r_win` ($80.0\text{ wu}$, equivalent to $m_{\text{win}} = \pi \cdot 80^2 \approx 20{,}106.2\text{ wu}^2$) $\implies$ transition to `VictoryState`.
  *(If victory and defeat were somehow met simultaneously, check defeat first if player was destroyed.)*

### 8.3 Stage `F1O - force reception 1` Constants Table

| Parameter | Symbol | Value | Unit | Notes |
|---|---|---|---|---|
| Universe radius | $R_{\text{univ}}$ | `1000.0` | `wu` | Circular boundary centered at `(0,0)` |
| Sun radius | $r_{\text{sun}}$ | `90.0` | `wu` | Static at `(0,0)` |
| Solar gravitational parameter | $\mu$ | `1.2e6` | `wu^3/s^2` | Constant; $v_0(420) \approx 53.45\text{ wu/s}$ |
| Softening radius | $\epsilon_d$ | `1.0` | `wu` | Prevents singularity at origin |
| Fixed physics step | $\Delta t$ | `1.0 / 120.0` | `s` | $120\text{ Hz}$ simulation |
| Frame delta clamp | $\Delta t_{\max}$ | `0.05` | `s` | Max frame time fed to accumulator |
| Minimum surviving radius | $r_{\min}$ | `2.0` | `wu` | Orbs $\le r_{\min}$ are fully absorbed |
| Player start orbital radius | $R_p$ | `420.0` | `wu` | Starts at $(420, 0)$ with $(0, +53.45)$ |
| Player start radius | $r_{p0}$ | `30.0` | `wu` | $m_{p0} \approx 2{,}827.4\text{ wu}^2$ |
| Victory threshold radius | $r_{\text{win}}$ | `80.0` | `wu` | $m_{\text{win}} \approx 20{,}106.2\text{ wu}^2$ |
| Ejection mass fraction | $\alpha$ | `0.04` | — | 4% of current player mass per click |
| Ejection relative speed | $v_{\text{eject}}$ | `260.0` | `wu/s` | Tuned for responsive recoil |
| Min ejectable player radius | $r_{\text{min\_eject}}$ | `6.0` | `wu` | Prevents click-spam collapse |
| Ejection spawn gap | $\delta_{\text{gap}}$ | `1.5` | `wu` | Anti-self-absorption clearance |
| Default camera zoom | $z_0$ | `0.45` | — | Frames full universe comfortably |
| Zoom clamp range | $[z_{\min}, z_{\max}]$ | `[0.35, 3.0]` | — | Wheel step factor `1.12` |
| Deterministic stage seed | `Seed` | `3080` | — | Reproducible concentric layout |

### 8.4 Deterministic `F1O` Enemy Ring Layout (`Seed = 3080`)
`ForceReceptionStageBuilder` places **38 enemy orbs** across 6 concentric rings ($R \in [200, 860]\text{ wu}$) with non-overlapping angular separation and circular orbital velocities $v_0 = \sqrt{\mu / R}$:
- **Inner & mid-inner rings ($R = 200, 290, 360\text{ wu}$)**: Mix of small purple prey ($r \in [9, 19]\text{ wu}$) and 3 medium red hazards ($r \in [25, 32]\text{ wu}$).
- **Player ring ($R = 420\text{ wu}$)**: Player at $\theta = 0$, plus well-separated prey/hazards around the ring.
- **Outer rings ($R = 540, 680, 820\text{ wu}$)**: Gradually larger orbs ($r \in [14, 42]\text{ wu}$) yielding total initial non-sun mass $> 1.6 \times m_{\text{win}}$ (targeting $\approx 2.2 \times m_{\text{win}}$), so skilled orbital transfers let a player reach $r_{\text{win}} = 80.0\text{ wu}$ reliably within **45–60 seconds** for the demonstration video.

### 8.5 Random / Big Arena (`UniverseConfig.Big`)
Primary play mode. Positions and orbit bands are **4×** course scale; **orb radii and $\mu$ are unchanged**.

| Parameter | Value | Notes |
|---|---|---|
| $R_{\text{univ}}$ | `4000` | $4 \times 1000$ |
| $\mu$ | `1.2e6` | Same as F1O; static sun (no growing-sun visuals) |
| Player start radius / victory | `30` / `80` | Unchanged |
| Player orbit annulus | $[1400, 2000]$ | $4 \times [350, 500]$ |
| Enemy count | $[150, 180]$ | Non-overlapping; circular $v_0$ |
| Enemy radii | $[9, 42]$ | **Radial size bias**: small near sun, large outer |
| Soft winnability | $\ge 1.6 \times m_{\text{win}}$ | Same mass budget as F1O |
| Camera $z_0$ / $[z_{\min}, z_{\max}]$ | `0.52` / `[0.28, 3.0]` | Retuned so R=4000 frames on load |

F1O (`UniverseConfig.F1O` / Seed=`3080`) remains the submission/test course-scale path.

---

## 9. Deterministic Fixed-Step Simulation Pipeline

Within `PlayingState.UpdateFixedStep(dt)`, `GameEngine` executes strictly in this order:
1. **Drain Input Commands** (`EjectPropulsionCommand`, `AdjustZoomCommand`, etc.).
2. **Integrate Physics** (`IPhysicsIntegrator.Step` over all active orbs; `SunOrb` remains stationary).
3. **Resolve Pairwise Absorptions** (`IAbsorptionPolicy.Resolve` over all active pairs $(i, j)$, marking fully absorbed orbs).
4. **Resolve Boundary Absorptions** (`BoundaryResolver.Resolve` against $R_{\text{univ}}$).
5. **Prune Destroyed Orbs** (remove destroyed orbs; emit `OrbAbsorbedEvent` notifications).
6. **Evaluate Win / Lose Conditions** (transition to `DefeatState` or `VictoryState` if triggered).
7. **Publish `GameSnapshot` & `HudUpdatedEvent`** to `IGameEventBus`.
