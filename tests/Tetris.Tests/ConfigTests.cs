using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class ConfigTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "tetris-config-tests-" + Guid.NewGuid().ToString("N"));

    public ConfigTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch
        {
            // 忽略清理失败。
        }
    }

    [Fact]
    public void DefaultSettingsFollowRequirements()
    {
        var settings = GameSettings.CreateDefault();
        Assert.Equal(7, settings.Catalog.Count);
        Assert.Equal(100, settings.Rules.ScoreRule.ScoreFor(1));
        Assert.Equal(400, settings.Rules.ScoreRule.ScoreFor(4));
        Assert.Equal(2, settings.Rules.LevelFor(10));
        Assert.Equal(800, settings.Rules.DropIntervalMilliseconds(1), 0.001);
    }

    [Fact]
    public void PerLineScoreCanBeOverridden()
    {
        var result = GameSettings.LoadFromJson("""{ "scoring": { "perLine": 50 } }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(100, result.Settings.Rules.ScoreRule.ScoreFor(2));
        Assert.Equal(50, result.Settings.Rules.ScoreRule.ScoreFor(1));
    }

    [Fact]
    public void TableScoringCanBeConfigured()
    {
        var result = GameSettings.LoadFromJson(
            """{ "scoring": { "linesToPoints": { "1": 100, "2": 300, "4": 1000 } } }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(300, result.Settings.Rules.ScoreRule.ScoreFor(2));
        Assert.Equal(1000, result.Settings.Rules.ScoreRule.ScoreFor(4));
    }

    [Fact]
    public void CustomShapeIsAppendedWithoutChangingCore()
    {
        var result = GameSettings.LoadFromJson(
            """
            {
              "shapes": [
                { "name": "X", "color": 8, "size": 3, "rotations": [".#.", "###", ".#."] }
              ]
            }
            """,
            "custom.json");

        Assert.Empty(result.Warnings);
        Assert.Equal(8, result.Settings.Catalog.Count);
        Assert.True(result.Settings.Catalog.TryGet("X", out var shape));
        Assert.Equal(4, shape.RotationCount);
        Assert.True(shape.IsFilled(0, 1, 1));
        Assert.True(shape.IsFilled(0, 0, 1));
        Assert.True(shape.IsFilled(0, 2, 1));
        Assert.False(shape.IsFilled(0, 0, 0));
    }

    [Fact]
    public void CustomShapeCanBeUsedInGame()
    {
        var result = GameSettings.LoadFromJson(
            """{ "shapes": [ { "name": "X", "color": 8, "size": 3, "rotations": [".#.", "###", ".#."] } ] }""");
        var catalog = result.Settings.Catalog;
        var index = Enumerable.Range(0, catalog.Count).Single(i => catalog[i].Name == "X");

        var state = GameState.Create(catalog, result.Settings.Rules, seed: 99);
        state.Current = new Piece(index, 0, 4, 0);
        var session = new GameSession(state);
        session.HardDrop();

        Assert.Equal(5, TestKit.CountFilled(state.Board));
    }

    [Fact]
    public void InvalidJsonFallsBackToDefaults()
    {
        var result = GameSettings.LoadFromJson("{ not valid json", "broken.json");

        Assert.NotEmpty(result.Warnings);
        Assert.Equal(7, result.Settings.Catalog.Count);
        Assert.Equal(100, result.Settings.Rules.ScoreRule.ScoreFor(1));
    }

    [Fact]
    public void InvalidShapeIsSkippedWithWarning()
    {
        var result = GameSettings.LoadFromJson(
            """{ "shapes": [ { "name": "Bad", "size": 3, "rotations": ["..#", "##"] } ] }""");

        Assert.NotEmpty(result.Warnings);
        Assert.Equal(7, result.Settings.Catalog.Count);
        Assert.False(result.Settings.Catalog.TryGet("Bad", out _));
    }

    [Fact]
    public void GravityCanBeConfigured()
    {
        var result = GameSettings.LoadFromJson(
            """{ "gravity": { "baseMs": 1000, "factor": 0.9, "minMs": 100 }, "linesPerLevel": 5 }""");

        Assert.Empty(result.Warnings);
        Assert.Equal(1000, result.Settings.Rules.DropIntervalMilliseconds(1), 0.001);
        Assert.Equal(900, result.Settings.Rules.DropIntervalMilliseconds(2), 0.001);
        Assert.Equal(2, result.Settings.Rules.LevelFor(5));
    }

    [Fact]
    public void OutOfRangeGravityFallsBackWithWarning()
    {
        var result = GameSettings.LoadFromJson(
            """{ "gravity": { "baseMs": 5, "factor": 2.0, "minMs": 1 } }""");

        Assert.NotEmpty(result.Warnings);
        Assert.Equal(800, result.Settings.Rules.DropIntervalMilliseconds(1), 0.001);
    }

    [Fact]
    public void MissingConfigFileUsesDefaultsWithWarning()
    {
        var path = Path.Combine(_directory, "missing.json");
        var result = GameSettings.LoadFromFile(path);

        Assert.NotEmpty(result.Warnings);
        Assert.Equal(7, result.Settings.Catalog.Count);
    }

    [Fact]
    public void ConfigFileRoundTrip()
    {
        var path = Path.Combine(_directory, "tetrominoes.json");
        File.WriteAllText(path, """{ "scoring": { "perLine": 200 } }""");

        var result = GameSettings.LoadFromFile(path);

        Assert.Empty(result.Warnings);
        Assert.Equal(200, result.Settings.Rules.ScoreRule.ScoreFor(1));
    }

    [Fact]
    public void DuplicateShapeNamesAreRejectedByCatalog()
    {
        var shape = TetrominoFactory.FromRows("I", 1, "....", "####", "....", "....");
        Assert.Throws<ArgumentException>(() => new TetrominoCatalog(new[] { shape, shape }));
    }
}
