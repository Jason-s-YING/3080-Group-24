# 代码修改与规范冲突说明文档

> 基准版本：`main` (`ba1814e`)  
> 修改原则：**仅在存在强实验规范冲突时修改原有代码并记录依据；其余功能优先以新增代码方式扩展，完整保留队友既有创作。**

---

## 一、强规范冲突与修改记录

### 1. 可吸收敌球（SmallerPrey）配色冲突：蓝色 → 紫色
- **原有实现**：在 `src/Osmos.Wpf/Rendering/OrbBrushFlyweight.cs` 中，`EnemyPrey`、`PreyFill`、`PreyAura`、`PreyRim`、`TrailPrey` 使用了蓝色系（`#5B8CFF` / `#6AA0FF` / `#2858D8`），参考了原版 Osmos 预告片视觉风格。
- **规范冲突依据**：
  - `Project Specification.pdf`（Page 2）明确规定：
    > *"Enemies that are smaller than the player are in **purple**, while those larger than the player are in **red**."*
  - `docs/PHYSICS_AND_GAMEPLAY_SPEC.md` §8.1 也约定了可吸收敌球为 **Purple (`#A855F7`)**。
  - 此外，蓝色敌球与蓝色玩家球（`#4AC4FF`）色相过于接近，不利于快速区分。
- **修改方式**：
  - 将 `EnemyPrey` 调整为 `#A855F7`，并将 `PreyFill`、`PreyAura`、`PreyRim`、`TrailPrey` 整体调整为同色系发光紫色径向渐变（高光 `#FAF0FF` → 亮紫 `#C084FC` → 主题紫 `#9333EA` → 深紫透明边缘 `#4C1D95`）。
  - **完整保留队友创作**：保留了队友设计的 `FreezeRadial` 径向渐变层次、外层光晕（`Aura`）、高亮描边（`Rim`）、运动尾迹（`Trail`）、`ThreatBrightness` 体型亮度差、`AbsorbGlitterFx`、`PropulsionFx`、`CameraPunch` 以及星空星云背景。

### 2. 主菜单默认入口与 `Enter` 快捷键冲突：`Random` → `F1O`
- **原有实现**：
  - `src/Osmos.Wpf/MainWindow.xaml` 将 `Start Random` 放在左侧并设为高亮 `PrimaryButton`，`Start F1O` 放在右侧作为次级按钮。
  - `src/Osmos.Wpf/ViewModels/GameViewModel.cs` 将 `StartCommand`（绑定 `Enter` 键）指向 `StageMode.Random`。
- **规范冲突依据**：
  - `Project Specification.pdf`（Page 1）指定课程验收关卡为 **`F1O - force reception 1`**。
  - `src/Osmos.Core/Commands/GameCommands.cs`（L29）原注释也明确说明：`Default StageMode.F1O keeps existing tests and Enter-key path.`
  - 若助教/评委打开程序直接按 `Enter` 或点击主按钮，会误入非课程规定的大地图随机模式（`R = 4000`）。
- **修改方式**：
  - 将 `Start F1O` 调整为左侧 `PrimaryButton`，并将 `StartCommand`（`Enter` 键）绑定回 `StageMode.F1O`。
  - **完整保留队友创作**：`Start Random` 按钮保留在主菜单右侧，队友开发的 `RandomStageBuilder`、`UniverseConfig.Big`（`R = 4000`）与长按连续喷射机制全部原样保留。

---

## 二、新增功能（无冲突扩展）

### 1. 返回主菜单功能（`ReturnToMenuCommand`）
解决原有版本进入任一模式后无法切回主菜单更换模式的问题：
- **新增命令**：`src/Osmos.Core/Commands/NavigationCommands.cs` 定义 `ReturnToMenuCommand : IGameCommand`（独立文件，不改原 `GameCommands.cs`）。
- **状态机扩展**：在 `src/Osmos.Core/States/IGameState.cs` 中通过 C# 默认接口方法新增 `ReturnToMenu(GameEngine engine)`，无需改动 5 个具体状态类；并在 `GameEngine.cs` 的命令派发分支中接入。
- **WPF 交互与快捷键**：
  - `GameViewModel.cs` 新增 `ResumeCommand` 与 `ReturnToMenuCommand`。
  - `MainWindow.xaml` 在 **Paused** 界面新增 `resume` + `main menu` 按钮，在 **Victory** 与 **Defeat** 界面新增 `main menu` 按钮。
  - `MainWindow.xaml.cs` 新增 `M` 快捷键返回主菜单，并在离开 `Playing` 状态时自动释放鼠标捕获（防止长按喷射状态残留）。

### 2. 新增 NUnit 单元测试
- 新增 `tests/Osmos.Tests/Engine/NavigationAndMenuTests.cs`，覆盖：
  - 从 `Playing`、`Paused`、`Victory`、`Defeat` 四个状态返回 `Menu` 的状态转换。
  - `F1O` ↔ `Menu` ↔ `Random (Big)` 模式切换时 `UniverseConfig`（`R = 1000` vs `R = 4000`）与敌球数量重建验证。
