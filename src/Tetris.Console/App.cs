using System.Text;
using System.Text.Json;
using Tetris.Core;

namespace Tetris.App;

internal static class App
{
    public static int Run(string[] args)
    {
        CliOptions options;
        try
        {
            options = CliOptions.Parse(args);
        }
        catch (CliException ex)
        {
            Console.Error.WriteLine("参数错误：" + ex.Message);
            Console.Error.WriteLine();
            CliOptions.PrintUsage();
            return 2;
        }

        if (options.Mode == RunMode.Help)
        {
            CliOptions.PrintUsage();
            return 0;
        }

        if (options.Mode == RunMode.SelfTest)
        {
            return SelfTest.Run();
        }

        var configPath = options.ConfigPath
                         ?? Path.Combine(AppContext.BaseDirectory, "config", "tetrominoes.json");
        var loaded = GameSettings.LoadFromFile(configPath);
        var settings = loaded.Settings;

        if (options.Mode is RunMode.Demo or RunMode.Simulate or RunMode.Benchmark)
        {
            foreach (var warning in loaded.Warnings)
            {
                Console.Error.WriteLine("[配置] " + warning);
            }
        }

        return options.Mode switch
        {
            RunMode.Demo => RunDemo(options, settings),
            RunMode.Simulate => RunSimulate(options, settings),
            RunMode.Benchmark => RunBenchmark(options, settings),
            _ => RunInteractive(options, settings, loaded.Warnings),
        };
    }

    private static int RunInteractive(CliOptions options, GameSettings settings, IReadOnlyList<string> warnings)
    {
        var (primary, fallback) = HighScoreStore.GetDefaultPaths();
        var store = string.IsNullOrWhiteSpace(options.DataPath)
            ? new HighScoreStore(primary, fallback)
            : new HighScoreStore(Path.GetFullPath(options.DataPath!));

        var useAnsi = !options.NoAnsi && Ansi.TryEnable();
        var seed = options.SeedSpecified ? options.Seed : Random.Shared.Next();
        var game = new InteractiveGame(settings, store, seed, useAnsi, showMenu: !options.NoMenu, warnings);
        return game.Run();
    }

    private static int RunDemo(CliOptions options, GameSettings settings)
    {
        var result = Simulation.RunAi(settings, options.Seed, options.Pieces);
        var renderer = new ConsoleRenderer(settings.Catalog);
        var state = result.Session.State;
        var frame = renderer.Render(state, new UiStatus { UseAnsi = false });

        if (!string.IsNullOrWhiteSpace(options.OutputPath))
        {
            var fullPath = Path.GetFullPath(options.OutputPath);
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, frame, new UTF8Encoding(false));
            Console.WriteLine($"画面已保存：{fullPath}");
        }
        else
        {
            Console.WriteLine(frame);
        }

        if (!string.IsNullOrWhiteSpace(options.AnsiOutputPath))
        {
            var ansiFrame = renderer.Render(state, new UiStatus { UseAnsi = true });
            var fullPath = Path.GetFullPath(options.AnsiOutputPath);
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, ansiFrame, new UTF8Encoding(false));
            Console.WriteLine($"ANSI 整帧已保存：{fullPath}");
        }

        if (!string.IsNullOrWhiteSpace(options.SnapshotPath))
        {
            SnapshotWriter.Save(state, options.SnapshotPath, highScore: state.Score, paused: false);
            Console.WriteLine($"状态快照已保存：{Path.GetFullPath(options.SnapshotPath)}");
        }

        Console.WriteLine(
            $"AI 演示：放置 {result.PiecesPlaced} 个方块，得分 0x{state.Score:X}（{state.Score}），" +
            $"消行 {state.LinesCleared}，等级 {state.Level}，游戏结束={state.GameOver}，" +
            $"AI 平均 {result.AverageAiMicroseconds:F1} µs/块。");
        return 0;
    }

    private static int RunSimulate(CliOptions options, GameSettings settings)
    {
        var result = Simulation.RunAi(settings, options.Seed, options.Pieces);
        Console.WriteLine(Simulation.StatsJson(result, options.Seed));
        return 0;
    }

    private static int RunBenchmark(CliOptions options, GameSettings settings)
    {
        var benchmark = Simulation.RunBenchmark(settings, options.Iterations);
        var payload = new
        {
            mode = "benchmark",
            updateCalls = benchmark.UpdateCalls,
            updateAverageMicroseconds = Math.Round(benchmark.UpdateAverageMicroseconds, 4),
            aiMoves = benchmark.AiMoves,
            aiAverageMicroseconds = Math.Round(benchmark.AiAverageMicroseconds, 2),
        };
        Console.WriteLine(JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
}
