using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class GameStateTests
{
    [Fact]
    public void CreateSpawnsPieceAndPreview()
    {
        var state = GameState.Create(seed: 100);

        Assert.NotNull(state.Current);
        Assert.False(state.GameOver);
        Assert.Equal(1, state.SpawnedPieces);
        Assert.Equal(1, state.Level);
        Assert.Equal(0, state.Score);
        Assert.Equal(4, state.NextPieces(4).Count);
    }

    [Fact]
    public void SameSeedProducesSamePieceSequence()
    {
        var first = GameState.Create(seed: 12345);
        var second = GameState.Create(seed: 12345);

        Assert.Equal(first.Current!.Value.ShapeIndex, second.Current!.Value.ShapeIndex);
        Assert.True(first.NextPieces(20).SequenceEqual(second.NextPieces(20)));
    }

    [Fact]
    public void DifferentSeedsProduceDifferentSequences()
    {
        var first = GameState.Create(seed: 1);
        var second = GameState.Create(seed: 2);

        Assert.NotEqual(first.NextPieces(20), second.NextPieces(20));
    }

    [Fact]
    public void CloneIsDeepCopy()
    {
        var original = GameState.Create(seed: 77);
        original.Score = 300;
        original.LinesCleared = 3;
        original.Level = 1;
        original.Board[0, 15] = 5;
        var clone = original.Clone();

        Assert.Equal(300, clone.Score);
        Assert.Equal(3, clone.LinesCleared);
        Assert.Equal(5, clone.Board[0, 15]);
        Assert.Equal(original.Current, clone.Current);

        clone.Board[0, 15] = 0;
        clone.Score = 999;
        clone.Current = null;

        Assert.Equal(5, original.Board[0, 15]);
        Assert.Equal(300, original.Score);
        Assert.NotNull(original.Current);
    }

    [Fact]
    public void ClonedBagContinuesIndependently()
    {
        var original = GameState.Create(seed: 88);
        var clone = original.Clone();

        var originalPreview = original.NextPieces(5).ToArray();
        var clonePreview = clone.NextPieces(5).ToArray();
        Assert.True(originalPreview.SequenceEqual(clonePreview));

        var session = new GameSession(clone);
        var firstClonePiece = clone.Current;
        session.HardDrop();

        Assert.Equal(firstClonePiece, original.Current);
        Assert.True(clonePreview.SequenceEqual(originalPreview));
    }

    [Fact]
    public void GhostYIsBelowCurrentPiece()
    {
        var state = GameState.Create(seed: 5);
        var piece = state.Current!.Value;
        var shape = state.Catalog[piece.ShapeIndex];
        var expected = state.Board.FindDropY(shape, piece.Rotation, piece.X, piece.Y);

        Assert.Equal(expected, state.GhostY);
    }

    [Fact]
    public void SpawnBlockedByFullStackEndsGame()
    {
        var state = GameState.Create(seed: 3);
        state.Current = null;
        for (var y = 0; y < 4; y++)
        {
            for (var x = 0; x < state.Board.Width; x++)
            {
                state.Board[x, y] = 9;
            }
        }

        var spawned = state.SpawnNextPiece();

        Assert.False(spawned);
        Assert.True(state.GameOver);
        Assert.Null(state.Current);
    }
}
