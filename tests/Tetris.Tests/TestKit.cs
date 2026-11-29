using Tetris.Core;

namespace Tetris.Tests;

internal static class TestKit
{
    public const int I = 0;
    public const int J = 1;
    public const int L = 2;
    public const int O = 3;
    public const int S = 4;
    public const int T = 5;
    public const int Z = 6;

    public static GameSession NewSession(int seed = 1, GameRules? rules = null, TetrominoCatalog? catalog = null)
    {
        return GameSession.CreateNew(catalog ?? TetrominoCatalog.Default, rules ?? GameRules.Default, seed);
    }

    public static void FillRow(Board board, int y, int exceptX = -1, int color = 9)
    {
        for (var x = 0; x < board.Width; x++)
        {
            if (x != exceptX)
            {
                board[x, y] = color;
            }
        }
    }

    public static Piece SetPiece(GameSession session, int shapeIndex, int rotation, int x, int y)
    {
        var piece = new Piece(shapeIndex, rotation, x, y);
        session.State.Current = piece;
        return piece;
    }

    public static string Snapshot(Board board)
    {
        var builder = new System.Text.StringBuilder();
        for (var y = 0; y < board.Height; y++)
        {
            for (var x = 0; x < board.Width; x++)
            {
                builder.Append(board[x, y]).Append(',');
            }

            builder.Append(';');
        }

        return builder.ToString();
    }

    public static int CountFilled(Board board)
    {
        var count = 0;
        for (var x = 0; x < board.Width; x++)
        {
            for (var y = 0; y < board.Height; y++)
            {
                if (board[x, y] != 0)
                {
                    count++;
                }
            }
        }

        return count;
    }

    public static bool IsBoardValid(Board board)
    {
        for (var x = 0; x < board.Width; x++)
        {
            for (var y = 0; y < board.Height; y++)
            {
                if (board[x, y] < 0 || board[x, y] > 15)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
