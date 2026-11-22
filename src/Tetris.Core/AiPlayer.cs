namespace Tetris.Core;

/// <summary>AI 选定的落点：目标旋转状态与目标列（方块矩阵左上角的 X 坐标）。</summary>
public readonly record struct AiMove(int Rotation, int TargetX);

/// <summary>
/// 传统启发式 AI：枚举当前方块所有旋转 × 水平位置，
/// 模拟硬降、消行后，用“总高度、空洞、凹凸度、消行数”评分，选择得分最高的落点。
/// 不依赖界面，可单独测试。
/// </summary>
public sealed class AiPlayer
{
    // 经典启发式权重（Dellacherie/El-Tetris 风格），用整数避免浮点抖动。
    private const double LinesWeight = 760;
    private const double HeightWeight = -510;
    private const double HolesWeight = -356;
    private const double BumpinessWeight = -184;
    private const double WellWeight = -60;

    /// <summary>为当前方块选择最佳落点；没有活动方块时返回 null。</summary>
    public AiMove? FindBestMove(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.GameOver || state.Current is not { } piece)
        {
            return null;
        }

        var shape = state.Catalog[piece.ShapeIndex];
        AiMove? best = null;
        var bestScore = double.NegativeInfinity;

        for (var rotation = 0; rotation < shape.RotationCount; rotation++)
        {
            var matrix = shape.GetRotation(rotation);
            if (!HasAnyFilledCell(matrix))
            {
                continue;
            }

            for (var x = -shape.Size + 1; x < state.Board.Width; x++)
            {
                if (!state.Board.CanPlace(shape, rotation, x, 0))
                {
                    continue;
                }

                var landingY = state.Board.FindDropY(shape, rotation, x, 0);
                var simulated = state.Board.Clone();
                simulated.Lock(shape, rotation, x, landingY, shape.ColorIndex);
                var cleared = simulated.ClearFullLines();

                var score = Evaluate(simulated, cleared);
                if (score > bestScore + 1e-9)
                {
                    bestScore = score;
                    best = new AiMove(rotation, x);
                }
            }
        }

        return best;
    }

    /// <summary>在副本上模拟一步 AI 落子，不修改原状态。</summary>
    public GameState? SimulateMove(GameState state, AiMove move)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Current is not { } piece || state.GameOver)
        {
            return null;
        }

        var shape = state.Catalog[piece.ShapeIndex];
        if (!state.Board.CanPlace(shape, move.Rotation, move.TargetX, 0))
        {
            return null;
        }

        var clone = state.Clone();
        var landingY = clone.Board.FindDropY(shape, move.Rotation, move.TargetX, 0);
        clone.Current = new Piece(piece.ShapeIndex, move.Rotation, move.TargetX, landingY);
        var session = new GameSession(clone);
        session.HardDrop();
        return clone;
    }

    private static bool HasAnyFilledCell(bool[,] matrix)
    {
        foreach (var cell in matrix)
        {
            if (cell)
            {
                return true;
            }
        }

        return false;
    }

    private static double Evaluate(Board board, int clearedLines)
    {
        var height = board.Height;
        var width = board.Width;
        var columnHeights = new int[width];
        var holes = 0;

        for (var x = 0; x < width; x++)
        {
            var seenBlock = false;
            var top = height;
            for (var y = 0; y < height; y++)
            {
                if (board[x, y] != 0)
                {
                    if (!seenBlock)
                    {
                        top = y;
                        seenBlock = true;
                    }
                }
                else if (seenBlock)
                {
                    holes++;
                }
            }

            columnHeights[x] = height - top;
        }

        var aggregateHeight = 0;
        var bumpiness = 0;
        var wells = 0;
        for (var x = 0; x < width; x++)
        {
            aggregateHeight += columnHeights[x];
            if (x + 1 < width)
            {
                bumpiness += Math.Abs(columnHeights[x] - columnHeights[x + 1]);
            }

            var left = x == 0 ? height : columnHeights[x - 1];
            var right = x == width - 1 ? height : columnHeights[x + 1];
            var wellDepth = Math.Min(left, right) - columnHeights[x];
            if (wellDepth > 0)
            {
                wells += wellDepth;
            }
        }

        return (clearedLines * LinesWeight)
               + (aggregateHeight * HeightWeight)
               + (holes * HolesWeight)
               + (bumpiness * BumpinessWeight)
               + (wells * WellWeight);
    }
}

/// <summary>把 AI 选出的落点通过正常游戏操作执行，确保仍走碰撞、消行、计分逻辑。</summary>
public static class AiMover
{
    public static bool Apply(GameSession session, AiMove move)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.State.GameOver || session.State.Current is not { } piece)
        {
            return false;
        }

        var shape = session.State.Catalog[piece.ShapeIndex];

        // 旋转到目标状态；遇到踢墙时位置可能变化，再统一调整水平位置。
        var rotationGuard = 0;
        while (session.State.Current is { } current
               && current.Rotation != shape.NormalizeRotation(move.Rotation)
               && rotationGuard++ < 4)
        {
            if (!session.TryRotate(clockwise: true))
            {
                break;
            }
        }

        var moveGuard = 0;
        while (session.State.Current is { } current && moveGuard++ < 32)
        {
            var delta = move.TargetX - current.X;
            if (delta == 0)
            {
                break;
            }

            if (!session.TryMove(Math.Sign(delta)))
            {
                break;
            }
        }

        return session.HardDrop() >= 0;
    }
}
