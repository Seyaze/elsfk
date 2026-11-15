namespace Tetris.Core;

/// <summary>
/// 游戏过程控制器：把输入动作（移动、旋转、下坠）与时间流逝映射为状态变化，
/// 并负责固定方块、消行、计分、升级、生成下一个方块和结束判定。
/// 控制台界面只负责“喂时间”和“喂按键”，不包含任何规则逻辑。
/// </summary>
public sealed class GameSession
{
    private static readonly (int Dx, int Dy)[] RotationKicks =
    {
        (0, 0),
        (-1, 0),
        (1, 0),
        (-2, 0),
        (2, 0),
        (0, -1),
        (0, 1),
    };

    private double _fallAccumulatorMs;

    public GameSession(GameState state)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
    }

    public GameState State { get; }

    public static GameSession CreateNew(TetrominoCatalog catalog, GameRules rules, int seed) =>
        new(GameState.Create(catalog, rules, seed));

    /// <summary>当前等级下每下落一格的间隔（毫秒）。</summary>
    public double DropIntervalMs => State.Rules.DropIntervalMilliseconds(State.Level);

    /// <summary>距离下一次自动下落已经累计的时间（毫秒）。</summary>
    public double FallAccumulatorMs => _fallAccumulatorMs;

    /// <summary>水平移动一格；被墙或方块挡住时返回 false 且状态不变。</summary>
    public bool TryMove(int dx)
    {
        if (Math.Abs(dx) > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(dx), "每次只能移动一格。");
        }

        if (dx == 0 || State.GameOver || State.Current is not { } piece)
        {
            return false;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        if (!State.Board.CanPlace(shape, piece.Rotation, piece.X + dx, piece.Y))
        {
            return false;
        }

        State.Current = piece.Moved(dx, 0);
        return true;
    }

    /// <summary>旋转方块（带简易踢墙/踢地补偿），失败时保持原状态。</summary>
    public bool TryRotate(bool clockwise)
    {
        if (State.GameOver || State.Current is not { } piece)
        {
            return false;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        var targetRotation = shape.NormalizeRotation(piece.Rotation + (clockwise ? 1 : -1));

        foreach (var (dx, dy) in RotationKicks)
        {
            var x = piece.X + dx;
            var y = piece.Y + dy;
            if (State.Board.CanPlace(shape, targetRotation, x, y))
            {
                State.Current = piece with { Rotation = targetRotation, X = x, Y = y };
                return true;
            }
        }

        return false;
    }

    /// <summary>软降一格；落地时返回 false，方块会在下一次自动下落时固定。</summary>
    public bool SoftDrop()
    {
        if (State.GameOver || State.Current is not { } piece)
        {
            return false;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        if (!State.Board.CanPlace(shape, piece.Rotation, piece.X, piece.Y + 1))
        {
            return false;
        }

        State.Current = piece.Moved(0, 1);
        return true;
    }

    /// <summary>硬降到底并立即固定，返回下落的格数。</summary>
    public int HardDrop()
    {
        if (State.GameOver || State.Current is not { } piece)
        {
            return 0;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        var targetY = State.Board.FindDropY(shape, piece.Rotation, piece.X, piece.Y);
        var distance = targetY - piece.Y;
        State.Current = piece with { Y = targetY };
        LockCurrentPiece();
        return distance;
    }

    /// <summary>推进游戏时间；每累计一个下落间隔自动下移一格，落地则固定并生成新方块。</summary>
    public void Update(double deltaSeconds)
    {
        if (State.GameOver || State.Current is null || double.IsNaN(deltaSeconds) || deltaSeconds <= 0)
        {
            return;
        }

        // 防止窗口拖动、系统休眠后一次性掉落多格造成“瞬间结束”。
        var clamped = Math.Min(deltaSeconds, 0.25);
        _fallAccumulatorMs += clamped * 1000.0;

        var guard = 0;
        while (!State.GameOver && State.Current is not null && _fallAccumulatorMs >= DropIntervalMs)
        {
            _fallAccumulatorMs -= DropIntervalMs;

            if (!TryStepDown())
            {
                LockCurrentPiece();
                break;
            }

            if (++guard > 16)
            {
                // 理论上不会发生；用作防御，避免异常规则导致死循环。
                _fallAccumulatorMs = 0;
                break;
            }
        }
    }

    private bool TryStepDown()
    {
        if (State.Current is not { } piece)
        {
            return false;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        if (!State.Board.CanPlace(shape, piece.Rotation, piece.X, piece.Y + 1))
        {
            return false;
        }

        State.Current = piece.Moved(0, 1);
        return true;
    }

    private void LockCurrentPiece()
    {
        if (State.Current is not { } piece)
        {
            return;
        }

        var shape = State.Catalog[piece.ShapeIndex];
        State.Board.Lock(shape, piece.Rotation, piece.X, piece.Y, shape.ColorIndex);

        var cleared = State.Board.ClearFullLines();
        if (cleared > 0)
        {
            State.Score += State.Rules.ScoreRule.ScoreFor(cleared);
            State.LinesCleared += cleared;
            State.Level = State.Rules.LevelFor(State.LinesCleared);
        }

        State.Current = null;
        _fallAccumulatorMs = 0;
        State.SpawnNextPiece();
    }
}
