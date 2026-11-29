using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class BoardTests
{
    [Fact]
    public void NewBoardIs12By16AndEmpty()
    {
        var board = new Board();
        Assert.Equal(12, board.Width);
        Assert.Equal(16, board.Height);
        for (var x = 0; x < board.Width; x++)
        {
            for (var y = 0; y < board.Height; y++)
            {
                Assert.Equal(0, board[x, y]);
            }
        }
    }

    [Fact]
    public void CanPlaceRejectsOutOfBounds()
    {
        var board = new Board();
        var iPiece = TetrominoCatalog.Default[TestKit.I];

        Assert.False(board.CanPlace(iPiece, 0, -1, 0));
        Assert.False(board.CanPlace(iPiece, 0, 9, 0));
        Assert.False(board.CanPlace(iPiece, 0, 4, 15));
        Assert.True(board.CanPlace(iPiece, 0, 8, 0));
        Assert.True(board.CanPlace(iPiece, 0, 0, 0));
    }

    [Fact]
    public void CanPlaceRejectsOverlap()
    {
        var board = new Board();
        board[5, 1] = 2;
        var iPiece = TetrominoCatalog.Default[TestKit.I];

        Assert.False(board.CanPlace(iPiece, 0, 4, 0));
        Assert.True(board.CanPlace(iPiece, 0, 4, 2));
    }

    [Fact]
    public void LockWritesShapeCellsWithColor()
    {
        var board = new Board();
        var oPiece = TetrominoCatalog.Default[TestKit.O];
        board.Lock(oPiece, 0, 3, 4, 4);

        Assert.Equal(4, board[3, 4]);
        Assert.Equal(4, board[4, 4]);
        Assert.Equal(4, board[3, 5]);
        Assert.Equal(4, board[4, 5]);
        Assert.Equal(4, TestKit.CountFilled(board));
    }

    [Fact]
    public void ClearFullLinesRemovesSingleRow()
    {
        var board = new Board();
        TestKit.FillRow(board, 15);

        var cleared = board.ClearFullLines();

        Assert.Equal(1, cleared);
        Assert.Equal(0, TestKit.CountFilled(board));
    }

    [Fact]
    public void ClearFullLinesCollapsesRowsAbove()
    {
        var board = new Board();
        TestKit.FillRow(board, 15);
        board[0, 14] = 2;
        board[5, 13] = 3;

        var cleared = board.ClearFullLines();

        Assert.Equal(1, cleared);
        Assert.Equal(2, board[0, 15]);
        Assert.Equal(3, board[5, 14]);
        Assert.Equal(0, board[0, 14]);
        Assert.Equal(0, board[5, 13]);
    }

    [Fact]
    public void ClearFullLinesHandlesFourRows()
    {
        var board = new Board();
        for (var y = 12; y < 16; y++)
        {
            TestKit.FillRow(board, y);
        }

        board[3, 11] = 7;

        var cleared = board.ClearFullLines();

        Assert.Equal(4, cleared);
        Assert.Equal(7, board[3, 15]);
        Assert.Equal(1, TestKit.CountFilled(board));
    }

    [Fact]
    public void CloneIsIndependent()
    {
        var board = new Board();
        board[0, 0] = 5;
        var clone = board.Clone();
        clone[0, 0] = 7;
        clone[1, 1] = 7;

        Assert.Equal(5, board[0, 0]);
        Assert.Equal(0, board[1, 1]);
        Assert.Equal(7, clone[1, 1]);
    }

    [Fact]
    public void IndexerRejectsOutOfRange()
    {
        var board = new Board();
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = board[12, 0]; });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = board[0, 16]; });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = board[-1, 0]; });
    }

    [Fact]
    public void FindDropYStopsOnFloorAndStack()
    {
        var board = new Board();
        var oPiece = TetrominoCatalog.Default[TestKit.O];
        Assert.Equal(14, board.FindDropY(oPiece, 0, 0, 0));

        board[0, 15] = 1;
        board[1, 15] = 1;
        var session = TestKit.NewSession();
        var piece = TestKit.SetPiece(session, TestKit.O, 0, 0, 0);
        Assert.Equal(13, board.FindDropY(oPiece, 0, piece.X, 0));
    }
}
