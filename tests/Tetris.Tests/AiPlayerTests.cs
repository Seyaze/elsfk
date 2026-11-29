using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class AiPlayerTests
{
    [Fact]
    public void FindsMoveThatFitsOnBoard()
    {
        var session = TestKit.NewSession(seed: 40);
        var ai = new AiPlayer();

        var move = ai.FindBestMove(session.State);

        Assert.NotNull(move);
        var piece = session.State.Current!.Value;
        var shape = session.State.Catalog[piece.ShapeIndex];
        Assert.True(session.State.Board.CanPlace(shape, move!.Value.Rotation, move.Value.TargetX, 0));
    }

    [Fact]
    public void ReturnsNullWhenGameIsOver()
    {
        var state = GameState.Create(seed: 41);
        state.GameOver = true;
        Assert.Null(new AiPlayer().FindBestMove(state));
    }

    [Fact]
    public void SimulateMoveDoesNotMutateOriginalState()
    {
        var state = GameState.Create(seed: 42);
        var ai = new AiPlayer();
        var move = ai.FindBestMove(state);
        Assert.NotNull(move);

        var boardBefore = TestKit.Snapshot(state.Board);
        var scoreBefore = state.Score;
        var currentBefore = state.Current;

        var simulated = ai.SimulateMove(state, move!.Value);

        Assert.NotNull(simulated);
        Assert.Equal(boardBefore, TestKit.Snapshot(state.Board));
        Assert.Equal(scoreBefore, state.Score);
        Assert.Equal(currentBefore, state.Current);
    }

    [Fact]
    public void AiChoosesMoveThatClearsBottomRow()
    {
        var session = TestKit.NewSession(seed: 43);
        var board = session.State.Board;
        for (var x = 4; x < 12; x++)
        {
            board[x, 15] = 9;
        }

        TestKit.SetPiece(session, TestKit.I, 0, 5, 0);
        var ai = new AiPlayer();
        var move = ai.FindBestMove(session.State);

        Assert.NotNull(move);
        Assert.Equal(0, move!.Value.Rotation);
        Assert.Equal(0, move.Value.TargetX);

        var result = ai.SimulateMove(session.State, move.Value);
        Assert.NotNull(result);
        Assert.Equal(100, result!.Score);
        Assert.Equal(1, result.LinesCleared);
        Assert.Equal(0, TestKit.CountFilled(result.Board));
    }

    [Fact]
    public void AiIsDeterministicForSameState()
    {
        var state = GameState.Create(seed: 44);
        var ai = new AiPlayer();
        Assert.Equal(ai.FindBestMove(state), ai.FindBestMove(state));
    }

    [Fact]
    public void AiCanPlayHundredsOfPiecesWithoutCorruptingState()
    {
        var session = TestKit.NewSession(seed: 45);
        var ai = new AiPlayer();
        var moves = 0;

        while (!session.State.GameOver && moves < 300)
        {
            var move = ai.FindBestMove(session.State);
            Assert.NotNull(move);
            Assert.True(AiMover.Apply(session, move!.Value));
            moves++;

            Assert.True(TestKit.IsBoardValid(session.State.Board));
            Assert.Equal(session.State.LinesCleared * 100, session.State.Score);
            Assert.True(session.State.Level >= 1);
        }

        Assert.True(moves >= 50, $"AI 仅成功放置了 {moves} 个方块。");
    }

    [Fact]
    public void AiMoverLandsPieceAtTargetColumn()
    {
        var session = TestKit.NewSession(seed: 46);
        TestKit.SetPiece(session, TestKit.T, 0, 4, 0);
        var move = new AiMove(0, 7);

        Assert.True(AiMover.Apply(session, move));
        Assert.NotEqual(0, session.State.Board[7, 15]);
        Assert.NotEqual(0, session.State.Board[8, 15]);
        Assert.NotEqual(0, session.State.Board[9, 15]);
        Assert.Equal(0, session.State.Board[6, 15]);
    }
}
