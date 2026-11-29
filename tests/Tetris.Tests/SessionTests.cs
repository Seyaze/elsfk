using Tetris.Core;
using Xunit;

namespace Tetris.Tests;

public sealed class SessionTests
{
    [Fact]
    public void UpdateDropsPieceAfterDropInterval()
    {
        var session = TestKit.NewSession(seed: 30);
        TestKit.SetPiece(session, TestKit.I, 0, 4, 0);

        session.Update(0.25);
        session.Update(0.25);
        session.Update(0.25);
        Assert.Equal(0, session.State.Current!.Value.Y);

        session.Update(0.25);
        Assert.Equal(1, session.State.Current!.Value.Y);
    }

    [Fact]
    public void SoftDropMovesOneRow()
    {
        var session = TestKit.NewSession(seed: 31);
        TestKit.SetPiece(session, TestKit.I, 0, 4, 0);

        Assert.True(session.SoftDrop());
        Assert.Equal(1, session.State.Current!.Value.Y);
    }

    [Fact]
    public void SoftDropFailsAtFloor()
    {
        var session = TestKit.NewSession(seed: 32);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 14);

        Assert.False(session.SoftDrop());
        Assert.Equal(14, session.State.Current!.Value.Y);
    }

    [Fact]
    public void HorizontalMovementRespectsWalls()
    {
        var session = TestKit.NewSession(seed: 33);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 0);

        Assert.False(session.TryMove(-1));
        Assert.True(session.TryMove(1));
        Assert.Equal(1, session.State.Current!.Value.X);

        TestKit.SetPiece(session, TestKit.O, 0, 10, 0);
        Assert.False(session.TryMove(1));
    }

    [Fact]
    public void HardDropLocksPieceAndSpawnsNext()
    {
        var session = TestKit.NewSession(seed: 34);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 0);

        var distance = session.HardDrop();

        Assert.Equal(14, distance);
        Assert.Equal(4, TestKit.CountFilled(session.State.Board));
        Assert.Equal(2, session.State.SpawnedPieces);
        Assert.NotNull(session.State.Current);
        Assert.False(session.State.GameOver);
    }

    [Fact]
    public void RestingPieceLocksOnNextGravityTick()
    {
        var session = TestKit.NewSession(seed: 35);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 14);

        for (var i = 0; i < 4; i++)
        {
            session.Update(0.25);
        }

        Assert.Equal(4, TestKit.CountFilled(session.State.Board));
        Assert.Equal(2, session.State.SpawnedPieces);
    }

    [Fact]
    public void HugeDeltaIsClampedToAvoidInstantDeath()
    {
        var session = TestKit.NewSession(seed: 36);
        var start = session.State.Current!.Value;

        session.Update(10.0);

        Assert.Equal(start.Y, session.State.Current!.Value.Y);
    }

    [Fact]
    public void GameOverStopsFurtherUpdates()
    {
        var session = TestKit.NewSession(seed: 37);
        session.State.GameOver = true;
        var start = session.State.Current;

        session.Update(10.0);
        Assert.False(session.TryMove(1));
        Assert.False(session.TryRotate(true));
        Assert.False(session.SoftDrop());
        Assert.Equal(0, session.HardDrop());
        Assert.Equal(start, session.State.Current);
    }

    [Fact]
    public void MovingMoreThanOneCellIsRejected()
    {
        var session = TestKit.NewSession(seed: 38);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.TryMove(2));
    }

    [Fact]
    public void FallAccumulatorProgressesAndResetsAfterLock()
    {
        var session = TestKit.NewSession(seed: 39);
        TestKit.SetPiece(session, TestKit.O, 0, 0, 14);

        session.Update(0.25);
        session.Update(0.25);
        session.Update(0.25);
        Assert.Equal(750, session.FallAccumulatorMs, 0.001);

        session.Update(0.25);
        Assert.Equal(0, session.FallAccumulatorMs, 0.001);
    }
}
