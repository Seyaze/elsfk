using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class HighScoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "tetris-highscore-tests-" + Guid.NewGuid().ToString("N"));

    public HighScoreTests()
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
            // 临时目录清理失败不影响测试结论。
        }
    }

    [Fact]
    public void SaveThenLoadReturnsScore()
    {
        var path = Path.Combine(_directory, "highscore.xml");
        var store = new HighScoreStore(path);

        Assert.True(store.Save(1234));
        Assert.True(File.Exists(path));
        Assert.Contains("<Score>1234</Score>", File.ReadAllText(path));

        var reloaded = new HighScoreStore(path).Load();
        Assert.Equal(1234, reloaded);
    }

    [Fact]
    public void MissingFileReturnsZero()
    {
        var store = new HighScoreStore(Path.Combine(_directory, "missing.xml"));
        Assert.Equal(0, store.Load());
        Assert.Null(store.LastError);
    }

    [Fact]
    public void CorruptFileIsQuarantinedAndReturnsZero()
    {
        var path = Path.Combine(_directory, "highscore.xml");
        File.WriteAllText(path, "<HighScore><Score>not-a-number</Score></HighScore>");

        var store = new HighScoreStore(path);
        var loaded = store.Load();

        Assert.Equal(0, loaded);
        Assert.NotNull(store.LastWarning);
        Assert.False(File.Exists(path));
        Assert.Single(Directory.GetFiles(_directory, "*.corrupt-*"));
    }

    [Fact]
    public void EmptyFileIsTreatedAsCorrupt()
    {
        var path = Path.Combine(_directory, "highscore.xml");
        File.WriteAllText(path, string.Empty);

        var store = new HighScoreStore(path);
        Assert.Equal(0, store.Load());
        Assert.NotNull(store.LastWarning);
    }

    [Fact]
    public void SaveKeepsLargerExistingScore()
    {
        var path = Path.Combine(_directory, "highscore.xml");
        var store = new HighScoreStore(path);

        Assert.True(store.Save(500));
        Assert.True(store.Save(100));
        Assert.Equal(500, new HighScoreStore(path).Load());
    }

    [Fact]
    public void LockedPrimaryFallsBackToSecondaryPath()
    {
        var primary = Path.Combine(_directory, "highscore.xml");
        var fallback = Path.Combine(_directory, "backup", "highscore.xml");
        File.WriteAllText(primary, "<HighScore><Score>50</Score></HighScore>");

        var store = new HighScoreStore(primary, fallback);
        using (new FileStream(primary, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.True(store.Save(321));
        }

        Assert.True(File.Exists(fallback));
        Assert.Equal(321, new HighScoreStore(fallback).Load());
    }

    [Fact]
    public void LockedPathsReturnFalseWithoutThrowing()
    {
        var first = Path.Combine(_directory, "a.xml");
        var second = Path.Combine(_directory, "b.xml");
        File.WriteAllText(first, "<HighScore><Score>1</Score></HighScore>");
        File.WriteAllText(second, "<HighScore><Score>2</Score></HighScore>");

        var store = new HighScoreStore(first, second);
        using var firstLock = new FileStream(first, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using var secondLock = new FileStream(second, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.False(store.Save(10));
        Assert.NotNull(store.LastError);
        Assert.DoesNotContain("Unhandled", store.LastError!);
    }

    [Fact]
    public void SaveCreatesMissingDirectory()
    {
        var path = Path.Combine(_directory, "nested", "deeper", "highscore.xml");
        var store = new HighScoreStore(path);

        Assert.True(store.Save(42));
        Assert.Equal(42, store.Load());
    }

    [Fact]
    public void InvalidPathReturnsFalseWithoutThrowing()
    {
        var store = new HighScoreStore(Path.Combine(_directory, "bad\0name.xml"));
        Assert.False(store.Save(10));
        Assert.NotNull(store.LastError);
    }

    [Fact]
    public void LoadPicksMaximumAcrossPaths()
    {
        var primary = Path.Combine(_directory, "highscore.xml");
        var fallback = Path.Combine(_directory, "backup.xml");
        File.WriteAllText(primary, "<HighScore><Score>400</Score></HighScore>");
        File.WriteAllText(fallback, "<HighScore><Score>900</Score></HighScore>");

        var store = new HighScoreStore(primary, fallback);
        Assert.Equal(900, store.Load());
    }

    [Fact]
    public void LargeScoreRoundTrips()
    {
        var path = Path.Combine(_directory, "highscore.xml");
        var store = new HighScoreStore(path);

        Assert.True(store.Save(int.MaxValue));
        Assert.Equal(int.MaxValue, new HighScoreStore(path).Load());
    }

    [Fact]
    public void SaveRejectsNegativeScore()
    {
        var store = new HighScoreStore(Path.Combine(_directory, "highscore.xml"));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.Save(-1));
    }
}
