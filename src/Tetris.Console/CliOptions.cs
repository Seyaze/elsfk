namespace Tetris.App;

public enum RunMode
{
    Play,
    Demo,
    Simulate,
    Benchmark,
    SelfTest,
    Help,
}

public sealed class CliException : Exception
{
    public CliException(string message) : base(message)
    {
    }
}

/// <summary>命令行参数解析。参数错误会抛出 <see cref="CliException"/>，由 Program 统一友好提示。</summary>
public sealed class CliOptions
{
    public RunMode Mode { get; private set; } = RunMode.Play;

    public int Pieces { get; private set; } = 40;

    public int Seed { get; private set; } = 20261201;

    public bool SeedSpecified { get; private set; }

    public string? OutputPath { get; private set; }

    public string? AnsiOutputPath { get; private set; }

    public string? SnapshotPath { get; private set; }

    public string? ConfigPath { get; private set; }

    public string? DataPath { get; private set; }

    public int Iterations { get; private set; } = 20_000;

    public bool NoAnsi { get; private set; }

    public bool NoMenu { get; private set; }

    public static CliOptions Parse(string[] args)
    {
        var options = new CliOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--demo":
                    options.Mode = RunMode.Demo;
                    break;
                case "--simulate":
                    options.Mode = RunMode.Simulate;
                    break;
                case "--benchmark":
                    options.Mode = RunMode.Benchmark;
                    break;
                case "--selftest":
                    options.Mode = RunMode.SelfTest;
                    break;
                case "--help":
                case "-h":
                case "/?":
                    options.Mode = RunMode.Help;
                    break;
                case "--pieces":
                    options.Pieces = ParseInt(TakeValue(args, ref i, arg), arg, 1, 100_000);
                    break;
                case "--seed":
                    options.Seed = ParseInt(TakeValue(args, ref i, arg), arg, int.MinValue, int.MaxValue);
                    options.SeedSpecified = true;
                    break;
                case "--out":
                    options.OutputPath = TakeValue(args, ref i, arg);
                    break;
                case "--ansi-out":
                    options.AnsiOutputPath = TakeValue(args, ref i, arg);
                    break;
                case "--snapshot":
                    options.SnapshotPath = TakeValue(args, ref i, arg);
                    break;
                case "--config":
                    options.ConfigPath = TakeValue(args, ref i, arg);
                    break;
                case "--data":
                    options.DataPath = TakeValue(args, ref i, arg);
                    break;
                case "--iterations":
                    options.Iterations = ParseInt(TakeValue(args, ref i, arg), arg, 100, 10_000_000);
                    break;
                case "--no-ansi":
                    options.NoAnsi = true;
                    break;
                case "--no-menu":
                    options.NoMenu = true;
                    break;
                default:
                    throw new CliException($"未知参数：{arg}");
            }
        }

        return options;
    }

    public static void PrintUsage()
    {
        Console.WriteLine(
            """
            俄罗斯方块 TETRIS —— C# 大作业

            用法：
              dotnet run --project src/Tetris.Console           以交互方式开始游戏
              dotnet run --project src/Tetris.Console -- --demo --pieces 40 --seed 7 --out frame.txt
              dotnet run --project src/Tetris.Console -- --simulate --pieces 500 --seed 7
              dotnet run --project src/Tetris.Console -- --benchmark --iterations 20000
              dotnet run --project src/Tetris.Console -- --selftest

            选项：
              --pieces N        演示/模拟放置的方块数量（默认 40）
              --seed N          随机种子；不指定时交互模式使用随机种子
              --out PATH        把最终画面保存为 UTF-8 文本
              --ansi-out PATH   把带 ANSI 颜色的整帧保存为文本（终端截图用）
              --snapshot PATH   把最终游戏状态保存为 JSON（用于截图/分析）
              --config PATH     指定 JSON 配置文件（默认 config/tetrominoes.json）
              --data PATH       指定最高分 XML 路径
              --iterations N    基准测试的 Update 调用次数（默认 20000）
              --no-ansi         不输出 ANSI 颜色
              --no-menu         跳过开始菜单
              --help            显示本帮助

            操作：
              ← → / A D 移动    ↑ / X / W 旋转   Z 反向旋转
              ↓ / S 软降        空格 硬降        P 暂停
              R 重新开始        Tab 切换 AI 演示 Esc 退出
            """);
    }

    private static string TakeValue(string[] args, ref int index, string option)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new CliException($"参数 {option} 缺少取值。");
        }

        return args[++index];
    }

    private static int ParseInt(string text, string option, int min, int max)
    {
        if (!int.TryParse(text, out var value) || value < min || value > max)
        {
            throw new CliException($"参数 {option} 需要 {min}–{max} 的整数，实际为“{text}”。");
        }

        return value;
    }
}
