using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class ScoringTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 100)]
    [InlineData(2, 200)]
    [InlineData(3, 300)]
    [InlineData(4, 400)]
    public void LinearScoringIsOneHundredPerLine(int lines, int expected)
    {
        var rule = new LinearScoreRule(100);
        Assert.Equal(expected, rule.ScoreFor(lines));
    }

    [Fact]
    public void TableScoringUsesConfiguredValues()
    {
        var rule = new TableScoreRule(new Dictionary<int, int> { [1] = 100, [4] = 800 }, fallbackPerLine: 0);
        Assert.Equal(100, rule.ScoreFor(1));
        Assert.Equal(800, rule.ScoreFor(4));
        Assert.Equal(0, rule.ScoreFor(2));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(19, 2)]
    [InlineData(20, 3)]
    [InlineData(100, 11)]
    public void LevelIncreasesEveryTenLines(int lines, int expectedLevel)
    {
        Assert.Equal(expectedLevel, GameRules.Default.LevelFor(lines));
    }

    [Fact]
    public void GravityGetsFasterWithLevelButNeverBelowMinimum()
    {
        var rules = GameRules.Default;
        Assert.Equal(800, rules.DropIntervalMilliseconds(1), 0.001);
        Assert.Equal(680, rules.DropIntervalMilliseconds(2), 0.001);
        Assert.True(rules.DropIntervalMilliseconds(3) < rules.DropIntervalMilliseconds(2));
        Assert.True(rules.DropIntervalMilliseconds(50) >= rules.MinDropMilliseconds);
        Assert.Equal(rules.MinDropMilliseconds, rules.DropIntervalMilliseconds(50), 0.001);
    }

    [Fact]
    public void InvalidRulesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(linesPerLevel: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(baseDropMilliseconds: 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameRules(speedFactor: 1.2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new LinearScoreRule(-1));
    }

    [Fact]
    public void ScoringTwoLinesAddsTwoHundredPoints()
    {
        var session = TestKit.NewSession(seed: 21);
        for (var y = 14; y < 16; y++)
        {
            TestKit.FillRow(session.State.Board, y);
            session.State.Board[0, y] = 0;
            session.State.Board[1, y] = 0;
        }

        TestKit.SetPiece(session, TestKit.O, 0, 0, 14);
        session.HardDrop();

        Assert.Equal(200, session.State.Score);
        Assert.Equal(2, session.State.LinesCleared);
        Assert.Equal(1, session.State.Level);
    }

    [Fact]
    public void ReachingTenLinesRaisesLevel()
    {
        var session = TestKit.NewSession(seed: 22);
        session.State.LinesCleared = 9;
        for (var y = 14; y < 16; y++)
        {
            TestKit.FillRow(session.State.Board, y);
            session.State.Board[0, y] = 0;
            session.State.Board[1, y] = 0;
        }

        TestKit.SetPiece(session, TestKit.O, 0, 0, 14);

        session.HardDrop();

        Assert.Equal(11, session.State.LinesCleared);
        Assert.Equal(2, session.State.Level);
    }

    [Fact]
    public void HardDropWithoutClearingDoesNotScore()
    {
        var session = TestKit.NewSession(seed: 23);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 0);
        session.HardDrop();

        Assert.Equal(0, session.State.Score);
        Assert.Equal(0, session.State.LinesCleared);
    }
}
