namespace Tetris.Core;

/// <summary>计分规则抽象。新增计分方式只需实现该接口（或通过 JSON 配置表驱动），无需改动游戏核心。</summary>
public interface IScoreRule
{
    string Name { get; }

    int ScoreFor(int clearedLines);
}

/// <summary>需求规定的计分方式：一次消除 k 行得 100 × k 分。</summary>
public sealed class LinearScoreRule : IScoreRule
{
    public LinearScoreRule(int pointsPerLine = 100)
    {
        if (pointsPerLine < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pointsPerLine));
        }

        PointsPerLine = pointsPerLine;
    }

    public int PointsPerLine { get; }

    public string Name => $"每行 {PointsPerLine} 分";

    public int ScoreFor(int clearedLines)
    {
        if (clearedLines < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(clearedLines));
        }

        return clearedLines * PointsPerLine;
    }
}

/// <summary>表驱动的计分规则，可通过 JSON 为不同消行数配置不同分数。</summary>
public sealed class TableScoreRule : IScoreRule
{
    private readonly IReadOnlyDictionary<int, int> _points;

    public TableScoreRule(IReadOnlyDictionary<int, int> points, int fallbackPerLine = 0)
    {
        ArgumentNullException.ThrowIfNull(points);
        _points = new Dictionary<int, int>(points);
        FallbackPerLine = fallbackPerLine;
        if (_points.Any(p => p.Key < 0 || p.Value < 0))
        {
            throw new ArgumentException("计分表不能包含负数。", nameof(points));
        }
    }

    public int FallbackPerLine { get; }

    public string Name => "表驱动计分";

    public int ScoreFor(int clearedLines)
    {
        if (clearedLines < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(clearedLines));
        }

        return _points.TryGetValue(clearedLines, out var score) ? score : clearedLines * FallbackPerLine;
    }
}

/// <summary>游戏规则集合：分数、等级与重力速度。所有规则都可以注入，便于测试和扩展。</summary>
public sealed class GameRules
{
    public static GameRules Default { get; } = new();

    public GameRules(
        IScoreRule? scoreRule = null,
        int linesPerLevel = 10,
        double baseDropMilliseconds = 800,
        double speedFactor = 0.85,
        double minDropMilliseconds = 90)
    {
        if (linesPerLevel <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(linesPerLevel));
        }

        if (baseDropMilliseconds < 20 || baseDropMilliseconds > 10_000)
        {
            throw new ArgumentOutOfRangeException(nameof(baseDropMilliseconds));
        }

        if (speedFactor <= 0.5 || speedFactor >= 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(speedFactor), "加速系数应在 (0.5, 1.0) 之间。");
        }

        if (minDropMilliseconds < 10 || minDropMilliseconds > baseDropMilliseconds)
        {
            throw new ArgumentOutOfRangeException(nameof(minDropMilliseconds), "最小下落间隔必须小于等于基础间隔。");
        }

        ScoreRule = scoreRule ?? new LinearScoreRule(100);
        LinesPerLevel = linesPerLevel;
        BaseDropMilliseconds = baseDropMilliseconds;
        SpeedFactor = speedFactor;
        MinDropMilliseconds = minDropMilliseconds;
    }

    public IScoreRule ScoreRule { get; }

    public int LinesPerLevel { get; }

    public double BaseDropMilliseconds { get; }

    public double SpeedFactor { get; }

    public double MinDropMilliseconds { get; }

    /// <summary>根据累计消行数计算等级：从 1 级开始，每消 <see cref="LinesPerLevel"/> 行升一级。</summary>
    public int LevelFor(int totalLines)
    {
        if (totalLines < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalLines));
        }

        return 1 + totalLines / LinesPerLevel;
    }

    /// <summary>当前等级下每下落一格所需毫秒数。</summary>
    public double DropIntervalMilliseconds(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level));
        }

        var interval = BaseDropMilliseconds * Math.Pow(SpeedFactor, level - 1);
        return Math.Max(MinDropMilliseconds, interval);
    }
}
