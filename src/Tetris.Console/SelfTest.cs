using System.Text;
using Tetris.Core;

namespace Tetris.App;

/// <summary>无界面自检：验证核心玩法、AI、渲染、存档与配置在真实运行时可用。</summary>
internal static class SelfTest
{
    public static int Run()
    {
        var failures = 0;

        void Check(string name, Action action)
        {
            try
            {
                action();
                Console.WriteLine($"  PASS  {name}");
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine($"  FAIL  {name}：{ex.Message}");
            }
        }

        Console.WriteLine("Tetris 自检");

        Check("默认规则：7 种形状、100 分/行、10 行升级", () =>
        {
            var settings = GameSettings.CreateDefault();
            Assert(settings.Catalog.Count == 7);
            Assert(settings.Rules.ScoreRule.ScoreFor(4) == 400);
            Assert(settings.Rules.LevelFor(10) == 2);
            Assert(Math.Abs(settings.Rules.DropIntervalMilliseconds(1) - 800) < 0.001);
        });

        Check("AI 可以连续放置 100 个方块并保持计分一致", () =>
        {
            var settings = GameSettings.CreateDefault();
            var session = GameSession.CreateNew(settings.Catalog, settings.Rules, seed: 20261201);
            var ai = new AiPlayer();
            var count = 0;
            while (!session.State.GameOver && count < 100)
            {
                var move = ai.FindBestMove(session.State);
                if (move is null)
                {
                    break;
                }

                AiMover.Apply(session, move.Value);
                count++;
            }

            Assert(count >= 100);
            Assert(session.State.Score == session.State.LinesCleared * 100);
        });

        Check("渲染器输出包含棋盘、分数与下一个方块", () =>
        {
            var settings = GameSettings.CreateDefault();
            var state = GameState.Create(settings.Catalog, settings.Rules, seed: 7);
            var frame = new ConsoleRenderer(settings.Catalog).Render(state, new UiStatus { UseAnsi = false });
            Assert(frame.Contains("俄罗斯方块", StringComparison.Ordinal));
            Assert(frame.Contains("分数(十六进制)", StringComparison.Ordinal));
            Assert(frame.Contains("下一个", StringComparison.Ordinal));
        });

        Check("暂停覆盖层可见", () =>
        {
            var settings = GameSettings.CreateDefault();
            var state = GameState.Create(settings.Catalog, settings.Rules, seed: 8);
            var renderer = new ConsoleRenderer(settings.Catalog);
            Assert(renderer.Render(state, new UiStatus { Paused = true, UseAnsi = false }).Contains("已暂停", StringComparison.Ordinal));
        });

        Check("最高分 XML 往返读写", () =>
        {
            var path = Path.Combine(Path.GetTempPath(), "tetris-selftest-" + Guid.NewGuid().ToString("N"), "highscore.xml");
            try
            {
                var store = new HighScoreStore(path);
                Assert(store.Save(12345));
                Assert(new HighScoreStore(path).Load() == 12345);
            }
            finally
            {
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }

                    var directory = Path.GetDirectoryName(path);
                    if (directory is not null && Directory.Exists(directory))
                    {
                        Directory.Delete(directory, recursive: true);
                    }
                }
                catch
                {
                    // 清理失败不影响自检结果。
                }
            }
        });

        Check("JSON 可扩展形状与计分", () =>
        {
            var result = GameSettings.LoadFromJson(
                """{ "shapes": [ { "name": "X", "size": 3, "rotations": [".#.", "###", ".#."] } ], "scoring": { "perLine": 50 } }""");
            Assert(result.Settings.Catalog.Count == 8);
            Assert(result.Settings.Rules.ScoreRule.ScoreFor(2) == 100);
        });

        Check("损坏配置自动回退", () =>
        {
            var result = GameSettings.LoadFromJson("{ broken", "broken");
            Assert(result.Warnings.Count > 0);
            Assert(result.Settings.Catalog.Count == 7);
        });

        Check("参数解析拒绝非法值", () =>
        {
            try
            {
                CliOptions.Parse(new[] { "--pieces", "0" });
                throw new InvalidOperationException("应当拒绝 0 个方块。");
            }
            catch (CliException)
            {
                // 预期行为。
            }
        });

        Check("文本宽度计算支持中文与 ANSI", () =>
        {
            Assert(TextUtil.DisplayWidth("中文") == 4);
            Assert(TextUtil.DisplayWidth("\u001b[31m中文\u001b[0m") == 4);
            Assert(TextUtil.DisplayWidth("abc") == 3);
        });

        Console.WriteLine(failures == 0 ? "自检通过。" : $"自检失败：{failures} 项。");
        return failures == 0 ? 0 : 1;
    }

    private static void Assert(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("条件不成立。");
        }
    }
}
