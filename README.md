# 俄罗斯方块 TETRIS（C# 大作业）

一个用 C# / .NET 编写的 12 列 × 16 行俄罗斯方块。核心规则与界面完全分离，支持 XML 最高分持久化、启发式 AI 自动演示、JSON 形状/计分扩展，并附带 83 个核心逻辑测试。

![运行画面](docs/screenshots/gameplay.png)

## 目录

- [功能](#功能)
- [运行环境](#运行环境)
- [构建与运行](#构建与运行)
- [操作说明](#操作说明)
- [规则与实现](#规则与实现)
- [最高分存档](#最高分存档)
- [扩展功能](#扩展功能)
- [异常处理与演示步骤](#异常处理与演示步骤)
- [测试](#测试)
- [项目结构](#项目结构)
- [已知限制](#已知限制)
- [AI 使用声明](#ai-使用声明)

## 功能

**核心功能**

- 12 列 × 16 行棋盘，7 种标准方块，7-bag 随机；
- 左右移动、软降、硬降、顺时针/逆时针旋转、贴墙/贴地踢墙；
- 消行、下落加速（等级）、暂停/继续、重新开始、游戏结束判定；
- 显示十六进制分数、等级、已消行数、下一个方块、最高分与幽灵落点；
- 计分严格按需求：一次消除 k 行得 `100 × k` 分；
- 最高分保存为 XML，程序启动时自动读取；
- 游戏状态可脱离界面创建、深复制（`GameState.Clone()`）。

**可选扩展（两项）**

- **AI 自动玩家**：启发式评估所有旋转 × 列，模拟落子后按总高度、空洞、凹凸度、消行数、井深评分；`Tab` 切换自动演示。
- **JSON 可扩展架构**：通过 `config/tetrominoes.json` 新增/覆盖方块形状、计分表与重力参数，不修改核心代码。

**工程与健壮性**

- 游戏逻辑、渲染、输入、测试分层；
- 83 个单元测试（官方 xUnit v3），全部通过；
- 存档缺失、损坏、被占用、只读目录、非法配置、窗口缩放、快速按键、非法命令行参数均有降级处理；
- 无界面自检、演示、状态快照与性能基准模式，便于自动化验收。

## 运行环境

- **.NET 10 SDK**（已在 10.0.404 上构建、测试和发布；`global.json` 要求 10.0.100 或更高的 feature band）。
- Windows 10/11 控制台（Windows Terminal 或 cmd/PowerShell 均可）；建议启用 UTF-8 与 ANSI 颜色，程序会在不支持颜色时自动降级为无色文本。
- 主程序（Core/Console）不依赖第三方 NuGet 包；测试工程使用官方 xUnit v3（含 Microsoft.Testing.Platform）。

安装 .NET 10 SDK：<https://dotnet.microsoft.com/download/dotnet/10.0>。安装后 `dotnet --version` 应显示 `10.0.x`。

## 构建与运行

在仓库根目录执行：

```powershell
# 构建（受限环境中如果解决方案级并行还原失败，加 -m:1）
dotnet build Tetris.sln -m:1

# 交互游戏
dotnet run --project src/Tetris.Console
```

也可以直接运行编译后的程序：

```powershell
dotnet run --project src/Tetris.Console -- --no-menu
```

### 无界面模式（用于验收/演示/截图）

```powershell
# 自检：核心规则、AI、渲染、存档、配置、参数
dotnet run --project src/Tetris.Console -- --selftest

# AI 演示 40 个方块，并把最终画面保存为文本
dotnet run --project src/Tetris.Console -- --demo --pieces 40 --seed 42 --out docs/demo-frame.txt

# 同时导出带 ANSI 颜色的真实整帧，再渲染成终端风格截图
dotnet run --project src/Tetris.Console -- --demo --pieces 40 --seed 42 --ansi-out docs/demo-frame.ansi
python tools/ansi_frame_to_png.py docs/demo-frame.ansi docs/screenshots/gameplay.png

# 输出 JSON 统计数据（分数、消行、等级、AI 平均耗时）
dotnet run --project src/Tetris.Console -- --simulate --pieces 500 --seed 20261201

# 性能基准（Update 单次耗时、AI 单次决策耗时）
dotnet run --project src/Tetris.Console -- --benchmark --iterations 20000
```

## 操作说明

| 按键 | 功能 |
| --- | --- |
| ← → / A D | 左右移动 |
| ↑ / X / W | 顺时针旋转 |
| Z | 逆时针旋转 |
| ↓ / S | 软降一格 |
| 空格 | 硬降到底并固定 |
| P | 暂停 / 继续 |
| R | 重新开始 |
| Tab | 切换 AI 自动演示 |
| Esc | 退出 |

## 规则与实现

- **棋盘**：固定 12 列 × 16 行。
- **随机**：7-bag。随机数使用可保存状态的 xorshift，复制 `GameState` 后随机序列可继续独立推进。
- **旋转**：每个形状有 4 个旋转状态；旋转失败时依次尝试原地、左右 1 格、左右 2 格、上、下偏移，仍失败则保持原状。
- **计分**：`score += 100 × k`；不额外奖励硬降或软降，保证计分规则与需求一致。
- **等级**：`level = 1 + floor(lines / 10)`。
- **速度**：`interval = max(90 ms, 800 ms × 0.85^(level-1))`。
- **幽灵落点**：用灰色 `░░` 显示当前方块硬降后的位置。
- **时间**：`Stopwatch` 驱动；单帧时间钳制在 0.25 秒内，避免窗口拖动或系统休眠后一次性掉落多格。

## 最高分存档

- 主路径：**程序所在目录** 的 `highscore.xml`。
- 备用路径：`%LOCALAPPDATA%\Tetris\highscore.xml`（主目录只读或写入失败时使用）。
- 文件格式：

```xml
<?xml version="1.0" encoding="utf-8"?>
<HighScore version="1">
  <Score>16400</Score>
  <AchievedAt>2026-12-01T13:00:00.0000000+08:00</AchievedAt>
</HighScore>
```

- 写入方式：同目录临时文件 → 原子移动；失败重试 3 次；再失败尝试备用路径；仍失败只在界面提示，不崩溃。
- 损坏处理：解析失败时把文件重命名为 `highscore.xml.corrupt-yyyyMMddHHmmss` 备份，然后按 0 分继续。
- 其他：读取时取主/备路径中的最大值；保存前读取磁盘旧值并取较大者，避免多开时把高分改小。

## 扩展功能

### AI 自动玩家

- 枚举当前方块的所有旋转与所有合法列；
- 在棋盘副本上硬降、固定、消行；
- 评估：消行 `+760`、总高度 `-510`、空洞 `-356`、凹凸 `-184`、井深 `-60`；
- AI 只输出“目标旋转 + 目标列”，通过 `AiMover` 调用正常的旋转、移动、硬降接口执行，保证计分与消行仍走真实规则。

### JSON 配置

默认配置文件：`config/tetrominoes.json`。`rotations` 按“每个旋转的基础朝向、共 size 行”填写，加载器会自动补齐 4 个旋转状态。

```json
{
  "shapes": [
    { "name": "X", "color": 10, "size": 3, "rotations": [".#.", "###", ".#."] }
  ],
  "scoring": { "perLine": 100 },
  "linesPerLevel": 10,
  "gravity": { "baseMs": 800, "factor": 0.85, "minMs": 90 }
}
```

- 支持 `scoring.linesToPoints` 表驱动计分（例如 1/2/3/4 行分别给分）；
- 配置文件缺失、JSON 非法、形状尺寸错误时会回退默认配置并在启动页显示警告；
- 示例：`config/custom-shapes.example.json`（新增 X、U 形和表驱动计分）。

```powershell
dotnet run --project src/Tetris.Console -- --config config/custom-shapes.example.json
```

## 异常处理与演示步骤

建议录屏时演示以下场景（对应评分点“异常处理与稳定性”）：

1. **删除存档**：退出游戏，删除程序目录的 `highscore.xml`，重新启动，最高分显示 0，游戏正常。
2. **损坏存档**：把 `highscore.xml` 内容改成 `not xml` 或 `<HighScore><Score>abc</Score></HighScore>`，启动后按 0 分继续，并生成 `highscore.xml.corrupt-*` 备份。
3. **文件被占用**：游戏运行中另开进程独占 `highscore.xml`，结束时最高分保存失败只提示，不崩溃；关闭占用后下次可正常保存。
4. **只读目录**：把游戏复制到只读目录，最高分写入自动回退到 `%LOCALAPPDATA%\Tetris`。
5. **窗口缩放**：把窗口缩小到 62×26 以下，显示调整提示；放大后自动恢复。
6. **快速连按/同时按键**：连续快速按方向键、P、R、Tab，程序不崩溃，暂停键有 250 ms 去抖。
7. **非法参数**：执行 `dotnet run --project src/Tetris.Console -- --pieces 0`，输出参数错误与帮助，退出码 2。

## 测试

- 83 个用例，覆盖棋盘、旋转/踢墙、消行、计分、等级、会话计时、状态复制、随机序列、XML 存档异常、AI、JSON 配置。
- 测试使用官方 **xUnit v3**（`xunit.v3` 4.0.3），测试工程本身是可执行的 MTP 测试应用；`dotnet run` 会直接启动 xUnit 的 in-process runner。
- 推荐命令（`global.json` 已启用新的 MTP `dotnet test` 模式）：

```powershell
dotnet test
# 或
dotnet run --project tests/Tetris.Tests -c Release
```

- 如果终端不支持 MTP 的命名管道（部分受限沙箱），直接使用 `dotnet run` 即可；这是 xUnit v3 自带的运行方式，不需要 testhost。

## 项目结构

```text
.
├─ Tetris.sln
├─ global.json                       # .NET 10 SDK 约束 + MTP dotnet test 配置
├─ config/
│  ├─ tetrominoes.json              # 默认形状 / 计分 / 重力配置
│  └─ custom-shapes.example.json    # 新增 X、U 形与表驱动计分示例
├─ src/
│  ├─ Tetris.Core/                  # 纯逻辑类库（无界面依赖）
│  │  ├─ Board.cs                   # 12×16 棋盘、碰撞、消行
│  │  ├─ TetrominoShape/Catalog.cs  # 形状与旋转
│  │  ├─ PieceBag.cs / Rng.cs       # 可复制的 7-bag 随机
│  │  ├─ GameState.cs               # 可 Clone 的完整状态
│  │  ├─ GameSession.cs             # 输入/时间 → 状态变化
│  │  ├─ GameRules.cs               # 计分、等级、速度
│  │  ├─ HighScoreStore.cs          # XML 存档与异常处理
│  │  ├─ GameSettings.cs            # JSON 配置加载
│  │  └─ AiPlayer.cs                # 启发式 AI
│  └─ Tetris.Console/               # 控制台界面与入口
│     ├─ Program.cs / App.cs        # 参数解析与模式分发
│     ├─ InteractiveGame.cs         # 主循环、输入、暂停、结束
│     ├─ ConsoleRenderer.cs         # 纯文本整帧渲染
│     ├─ Simulation.cs              # 演示 / 基准
│     ├─ SnapshotWriter.cs          # 状态 JSON（截图用）
│     └─ SelfTest.cs                # 无界面自检
├─ tests/Tetris.Tests/              # 83 个官方 xUnit v3 测试
├─ docs/
│  ├─ 研究报告.md                   # 报告源文
│  ├─ 课程设计报告.docx             # 提交用报告
│  ├─ screenshots/                  # 运行截图与架构图
│  └─ demo-frame.txt / .ansi        # --demo 导出的纯文本 / 彩色整帧
├─ tools/
│  ├─ build_report_docx.py          # 由 Markdown 生成报告
│  ├─ ansi_frame_to_png.py          # 把实际 ANSI 整帧渲染为终端截图
│  ├─ fetch_nuget_packages.py       # 受限环境下递归下载测试包（可选）
│  └─ render_screenshots.py         # 生成架构图（旧示意图代码已弃用）
├─ publish/                         # dotnet publish 产物（不提交 Git）
├─ AI使用声明.md
└─ README.md
```

## 构建与发布

```powershell
# 发布（框架依赖，目标机需安装 .NET 10 运行时）
dotnet publish src/Tetris.Console -c Release -o publish

# 运行
publish/Tetris.Console.exe
```

`publish/` 会包含 `config/` 配置文件；首次运行会在该目录创建 `highscore.xml`。报告中给出 `dotnet publish` 产物路径与运行方式。

## 已知限制

- 必须使用 .NET 10 SDK/运行时；只安装 .NET 8 时 `global.json` 会提示找不到匹配 SDK。
- AI 为单步启发式，没有搜索和下一个方块预览，复杂堆叠下可能短视。
- 界面为控制台；没有网络对战、回放、SQLite 排行榜等其他扩展。
- 开发日志的提交时间集中在交付当天；如需满足“至少 4 个不同日期”的形式要求，应在后续继续按功能提交（仓库已按功能拆分提交）。

## AI 使用声明

本项目使用 AI 工具辅助开发，详见 [AI使用声明.md](AI使用声明.md) 与报告附录。提交前请按自己的实际审查与修改情况核对声明内容。
