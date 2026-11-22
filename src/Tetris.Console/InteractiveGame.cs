using System.Diagnostics;
using Tetris.Core;

namespace Tetris.App;

/// <summary>
/// 交互式控制台游戏。
/// 输入与渲染都集中在这里；游戏规则全部由 Tetris.Core 的 GameSession 处理。
/// 控制台 API 的异常（窗口过小、非交互输入等）会被捕获，不会导致程序崩溃。
/// </summary>
internal sealed class InteractiveGame
{
    private readonly GameSettings _settings;
    private readonly HighScoreStore _store;
    private readonly ConsoleRenderer _renderer;
    private readonly AiPlayer _ai = new();
    private readonly UiStatus _ui;
    private readonly Stopwatch _clock = new();
    private readonly bool _showMenu;
    private readonly IReadOnlyList<string> _configWarnings;

    private GameSession _session;
    private int _highScore;
    private int _seed;

    private double _lastTick;
    private double _lastRender = -1;
    private double _nextAiAt;
    private double _lastPauseToggle;
    private double _messageUntil;
    private bool _paused;
    private bool _aiEnabled;
    private bool _quit;
    private bool _gameOverHandled;
    private string? _message;
    private bool _dirty = true;
    private bool _needsClear = true;
    private (int Width, int Height) _smallSize;

    public InteractiveGame(
        GameSettings settings,
        HighScoreStore store,
        int seed,
        bool useAnsi,
        bool showMenu,
        IReadOnlyList<string> configWarnings)
    {
        _settings = settings;
        _store = store;
        _seed = seed;
        _showMenu = showMenu;
        _configWarnings = configWarnings;
        _highScore = store.Load();
        _session = CreateSession(seed);
        _renderer = new ConsoleRenderer(settings.Catalog);
        _ui = new UiStatus { UseAnsi = useAnsi, HighScore = _highScore };
    }

    public int Run()
    {
        if (Console.IsInputRedirected)
        {
            Console.WriteLine("交互模式需要终端输入；无界面演示请使用 --demo / --simulate。");
            return 2;
        }

        try
        {
            if (_showMenu && !ShowStartScreen())
            {
                return 0;
            }

            Console.CursorVisible = false;
            _clock.Start();
            _lastTick = _clock.Elapsed.TotalSeconds;

            while (!_quit)
            {
                Tick();
                Thread.Sleep(5);
            }

            SaveOnExit();
            PrintSummary();
            return 0;
        }
        finally
        {
            try
            {
                Console.CursorVisible = true;
            }
            catch
            {
                // 某些宿主不支持光标控制，忽略即可。
            }
        }
    }

    private GameSession CreateSession(int seed) =>
        GameSession.CreateNew(_settings.Catalog, _settings.Rules, seed);

    private void Tick()
    {
        var now = _clock.Elapsed.TotalSeconds;
        PollInput(now);

        var delta = Math.Clamp(now - _lastTick, 0, 0.25);
        _lastTick = now;

        if (!_paused && !_session.State.GameOver)
        {
            if (_aiEnabled && _session.State.Current is not null && now >= _nextAiAt)
            {
                DoAiStep();
                _nextAiAt = now + 0.09;
            }

            _session.Update(delta);
        }

        if (_session.State.GameOver)
        {
            HandleGameOver(now);
        }

        if (now - _lastRender >= 0.033 || _dirty)
        {
            Render(now);
            _lastRender = now;
            _dirty = false;
        }

        if (_message is not null && now >= _messageUntil)
        {
            _message = null;
            _dirty = true;
        }
    }

    private void PollInput(double now)
    {
        try
        {
            var processed = 0;
            while (processed < 12 && Console.KeyAvailable)
            {
                var key = Console.ReadKey(intercept: true);
                HandleKey(key, now);
                processed++;
            }
        }
        catch (InvalidOperationException)
        {
            // 输入被重定向或终端不支持，忽略本帧即可。
        }
        catch (IOException)
        {
            // 终端暂时不可用，下一帧再试。
        }
    }

    private void HandleKey(ConsoleKeyInfo key, double now)
    {
        switch (key.Key)
        {
            case ConsoleKey.Escape:
                _quit = true;
                return;

            case ConsoleKey.P:
                if (_session.State.GameOver)
                {
                    return;
                }

                if (now - _lastPauseToggle < 0.25)
                {
                    return;
                }

                _lastPauseToggle = now;
                _paused = !_paused;
                SetMessage(_paused ? "已暂停" : "继续游戏", now);
                return;

            case ConsoleKey.R:
                Restart(now);
                return;

            case ConsoleKey.Tab:
                _aiEnabled = !_aiEnabled;
                _nextAiAt = now;
                SetMessage(_aiEnabled ? "AI 自动演示已开启" : "AI 自动演示已关闭", now);
                return;

            case ConsoleKey.LeftArrow:
            case ConsoleKey.A:
                Manual(() => _session.TryMove(-1), now);
                return;

            case ConsoleKey.RightArrow:
            case ConsoleKey.D:
                Manual(() => _session.TryMove(1), now);
                return;

            case ConsoleKey.UpArrow:
            case ConsoleKey.W:
            case ConsoleKey.X:
                Manual(() => _session.TryRotate(clockwise: true), now);
                return;

            case ConsoleKey.Z:
                Manual(() => _session.TryRotate(clockwise: false), now);
                return;

            case ConsoleKey.DownArrow:
            case ConsoleKey.S:
                Manual(() => _session.SoftDrop(), now);
                return;

            case ConsoleKey.Spacebar:
                Manual(() => _session.HardDrop(), now);
                return;
        }
    }

    private void Manual(Action action, double now)
    {
        if (_paused || _session.State.GameOver)
        {
            return;
        }

        if (_aiEnabled)
        {
            _aiEnabled = false;
            SetMessage("已切换为手动操作", now);
        }

        action();
        _dirty = true;
    }

    private void DoAiStep()
    {
        var move = _ai.FindBestMove(_session.State);
        if (move is not null)
        {
            AiMover.Apply(_session, move.Value);
        }
    }

    private void Restart(double now)
    {
        _seed = Random.Shared.Next();
        _session = CreateSession(_seed);
        _paused = false;
        _aiEnabled = false;
        _gameOverHandled = false;
        _nextAiAt = now;
        SetMessage("新游戏开始", now);
    }

    private void HandleGameOver(double now)
    {
        if (_gameOverHandled)
        {
            return;
        }

        _gameOverHandled = true;
        _aiEnabled = false;

        var score = _session.State.Score;
        if (score <= _highScore)
        {
            return;
        }

        _highScore = score;
        _ui.HighScore = score;

        if (_store.Save(score))
        {
            SetMessage($"新纪录 0x{score:X}，已写入存档", now);
        }
        else
        {
            SetMessage("新纪录，但保存失败：" + (_store.LastError ?? "未知错误"), now);
        }
    }

    private void SaveOnExit()
    {
        if (_session.State.Score > _highScore)
        {
            _highScore = _session.State.Score;
            _ui.HighScore = _highScore;
            _store.Save(_highScore);
        }
    }

    private void SetMessage(string message, double now)
    {
        _message = message;
        _messageUntil = now + 4;
        _dirty = true;
    }

    private void Render(double now)
    {
        try
        {
            var width = Console.WindowWidth;
            var height = Console.WindowHeight;
            if (width < ConsoleRenderer.MinWidth || height < ConsoleRenderer.MinHeight)
            {
                ShowResizeHint(width, height);
                return;
            }

            if (_needsClear)
            {
                Console.Clear();
                _needsClear = false;
                _smallSize = default;
            }

            _ui.Paused = _paused;
            _ui.AiEnabled = _aiEnabled;
            _ui.HighScore = _highScore;
            _ui.Message = _message;

            var frame = _renderer.Render(_session.State, _ui);
            var lines = frame.Split('\n');
            var frameWidth = lines.Max(TextUtil.DisplayWidth);
            if (frameWidth > width - 1 || lines.Length > height - 1)
            {
                ShowResizeHint(width, height);
                return;
            }

            Console.SetCursorPosition(0, 0);
            Console.Write(frame);
        }
        catch (IOException)
        {
            // 窗口被关闭/切走时可能抛出，忽略并等待下一帧。
        }
        catch (ArgumentOutOfRangeException)
        {
            // 窗口尺寸在读取后立即变化，忽略本帧。
        }
        catch (InvalidOperationException)
        {
            // 输出被重定向等场景。
        }
    }

    private void ShowResizeHint(int width, int height)
    {
        if (_smallSize == (width, height))
        {
            return;
        }

        _smallSize = (width, height);
        _needsClear = true;
        try
        {
            Console.Clear();
            Console.WriteLine($"窗口太小（当前 {width} × {height}），请调整到至少 {ConsoleRenderer.MinWidth} × {ConsoleRenderer.MinHeight}。");
            Console.WriteLine("调整后会自动恢复游戏画面。");
        }
        catch (IOException)
        {
            // 忽略。
        }
        catch (ArgumentOutOfRangeException)
        {
            // 忽略。
        }
    }

    private bool ShowStartScreen()
    {
        Console.CursorVisible = true;
        Console.Clear();
        Console.WriteLine("  ╔══════════════════════════════════════════╗");
        Console.WriteLine("  ║        俄罗斯方块  TETRIS  .NET 8        ║");
        Console.WriteLine("  ╚══════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("  12 列 × 16 行，消行得分 100 × k，每 10 行升一级。");
        Console.WriteLine();
        Console.WriteLine("  ← → 移动      ↑ / X 顺时针旋转    Z 逆时针旋转");
        Console.WriteLine("  ↓ 软降        空格 硬降           P 暂停 / 继续");
        Console.WriteLine("  R 重新开始    Tab AI 自动演示     Esc 退出");
        Console.WriteLine();
        Console.WriteLine($"  最高分：0x{_highScore:X}（{_highScore}）");
        Console.WriteLine($"  存档：{_store.PrimaryPath}");
        foreach (var warning in _configWarnings)
        {
            Console.WriteLine("  [配置] " + warning);
        }

        if (_store.LastWarning is not null)
        {
            Console.WriteLine("  [存档] " + _store.LastWarning);
        }

        Console.WriteLine();
        Console.WriteLine("  按 Enter 开始，Esc 退出。");
        return Console.ReadKey(intercept: true).Key == ConsoleKey.Enter;
    }

    private void PrintSummary()
    {
        try
        {
            Console.CursorVisible = true;
            Console.Clear();
            var state = _session.State;
            Console.WriteLine($"本局结束：得分 0x{state.Score:X}（{state.Score}），消行 {state.LinesCleared}，等级 {state.Level}。");
            Console.WriteLine($"历史最高分：0x{_highScore:X}（{_highScore}）。");
            Console.WriteLine($"存档路径：{_store.PrimaryPath}");
            Console.WriteLine(_store.LastError is null ? "高分存档未报告错误。" : "最高分保存失败：" + _store.LastError);
        }
        catch (IOException)
        {
            // 终端不可用时忽略。
        }
    }
}
