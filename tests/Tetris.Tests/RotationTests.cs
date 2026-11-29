using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class RotationTests
{
    [Fact]
    public void EveryDefaultShapeHasFourRotationStates()
    {
        foreach (var shape in TetrominoCatalog.Default)
        {
            Assert.Equal(4, shape.RotationCount);
        }
    }

    [Fact]
    public void RotatingTProducesExpectedOrientation()
    {
        var tShape = TetrominoCatalog.Default[TestKit.T];
        var rotated = tShape.GetRotation(1);

        Assert.True(rotated[0, 1]);
        Assert.True(rotated[1, 1]);
        Assert.True(rotated[1, 2]);
        Assert.True(rotated[2, 1]);
        Assert.False(rotated[0, 0]);
        Assert.False(rotated[0, 2]);
    }

    [Fact]
    public void RotationInOpenSpaceSucceeds()
    {
        var session = TestKit.NewSession(seed: 10);
        var piece = TestKit.SetPiece(session, TestKit.T, 0, 4, 8);

        Assert.True(session.TryRotate(clockwise: true));
        Assert.Equal(piece.Rotation + 1, session.State.Current!.Value.Rotation);
        Assert.Equal(piece.X, session.State.Current!.Value.X);
    }

    [Fact]
    public void FloorKickLiftsIPieceUp()
    {
        var session = TestKit.NewSession(seed: 11);
        TestKit.SetPiece(session, TestKit.I, 0, 4, 13);

        Assert.True(session.TryRotate(clockwise: true));
        var current = session.State.Current!.Value;
        Assert.Equal(1, current.Rotation);
        Assert.Equal(12, current.Y);
    }

    [Fact]
    public void WallKickShiftsPieceAwayFromObstacle()
    {
        var session = TestKit.NewSession(seed: 12);
        TestKit.SetPiece(session, TestKit.T, 0, 5, 8);
        session.State.Board[6, 10] = 9;

        Assert.True(session.TryRotate(clockwise: true));
        var current = session.State.Current!.Value;
        Assert.Equal(1, current.Rotation);
        Assert.Equal(4, current.X);
    }

    [Fact]
    public void FullyBlockedRotationKeepsPieceUnchanged()
    {
        var session = TestKit.NewSession(seed: 13);
        var original = TestKit.SetPiece(session, TestKit.T, 0, 4, 4);
        var shape = session.State.Catalog[original.ShapeIndex];

        for (var x = 0; x < session.State.Board.Width; x++)
        {
            for (var y = 0; y < session.State.Board.Height; y++)
            {
                session.State.Board[x, y] = 9;
            }
        }

        foreach (var (row, col) in FilledCells(shape, original.Rotation))
        {
            session.State.Board[original.X + col, original.Y + row] = 0;
        }

        Assert.False(session.TryRotate(clockwise: true));
        Assert.Equal(original.Rotation, session.State.Current!.Value.Rotation);
        Assert.Equal(original.X, session.State.Current!.Value.X);
        Assert.Equal(original.Y, session.State.Current!.Value.Y);
    }

    [Fact]
    public void ORotationDoesNotChangeOccupiedCells()
    {
        var session = TestKit.NewSession(seed: 14);
        var original = TestKit.SetPiece(session, TestKit.O, 0, 5, 0);
        var shape = session.State.Catalog[original.ShapeIndex];

        Assert.True(session.TryRotate(clockwise: true));
        var current = session.State.Current!.Value;
        Assert.Equal(1, current.Rotation);

        var before = FilledCells(shape, 0).Select(p => (p.Row, p.Col)).OrderBy(p => p).ToList();
        var after = FilledCells(shape, 1).Select(p => (p.Row, p.Col)).OrderBy(p => p).ToList();
        Assert.Equal(before.Count, after.Count);
        for (var i = 0; i < before.Count; i++)
        {
            Assert.Equal(before[i], after[i]);
        }
    }

    [Fact]
    public void CounterClockwiseRotationWorks()
    {
        var session = TestKit.NewSession(seed: 15);
        TestKit.SetPiece(session, TestKit.T, 0, 4, 8);

        Assert.True(session.TryRotate(clockwise: false));
        Assert.Equal(3, session.State.Current!.Value.Rotation);
    }

    private static List<(int Row, int Col)> FilledCells(TetrominoShape shape, int rotation)
    {
        var matrix = shape.GetRotation(rotation);
        var cells = new List<(int Row, int Col)>();
        for (var row = 0; row < shape.Size; row++)
        {
            for (var col = 0; col < shape.Size; col++)
            {
                if (matrix[row, col])
                {
                    cells.Add((row, col));
                }
            }
        }

        return cells;
    }
}
