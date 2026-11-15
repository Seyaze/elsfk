namespace Tetris.Core;

/// <summary>
/// 完整游戏状态：棋盘、当前方块、随机序列、分数、等级等。
/// 不依赖控制台，可独立创建，也可以整体深复制用于 AI 试算或回放。
/// </summary>
public sealed class GameState
{
    private GameState(
        TetrominoCatalog catalog,
        GameRules rules,
        Board board,
        PieceBag bag,
        int seed)
    {
        Catalog = catalog;
        Rules = rules;
        Board = board;
        Bag = bag;
        Seed = seed;
    }

    /// <summary>创建新游戏并生成第一个方块。</summary>
    public static GameState Create(
        TetrominoCatalog? catalog = null,
        GameRules? rules = null,
        int seed = 0)
    {
        catalog ??= TetrominoCatalog.Default;
        rules ??= GameRules.Default;
        var state = new GameState(catalog, rules, new Board(), new PieceBag(catalog.Count, seed), seed);
        state.SpawnNextPiece();
        return state;
    }

    public TetrominoCatalog Catalog { get; }

    public GameRules Rules { get; }

    public Board Board { get; }

    public PieceBag Bag { get; }

    public int Seed { get; }

    public Piece? Current { get; internal set; }

    public int Score { get; internal set; }

    public int LinesCleared { get; internal set; }

    public int Level { get; internal set; } = 1;

    public bool GameOver { get; internal set; }

    /// <summary>已经生成过的方块数量（包括当前方块）。</summary>
    public int SpawnedPieces { get; internal set; }

    /// <summary>接下来将出现的方块预览。</summary>
    public IReadOnlyList<int> NextPieces(int count) => Bag.Peek(count);

    /// <summary>当前方块正下方的落点 Y（幽灵方块），没有当前方块时返回 null。</summary>
    public int? GhostY
    {
        get
        {
            if (Current is not { } piece || GameOver)
            {
                return null;
            }

            var shape = Catalog[piece.ShapeIndex];
            if (!Board.CanPlace(shape, piece.Rotation, piece.X, piece.Y))
            {
                return null;
            }

            return Board.FindDropY(shape, piece.Rotation, piece.X, piece.Y);
        }
    }

    /// <summary>深复制状态；复制后可独立修改，不再影响原状态。</summary>
    public GameState Clone()
    {
        var clone = new GameState(Catalog, Rules, Board.Clone(), Bag.Clone(), Seed)
        {
            Current = Current,
            Score = Score,
            LinesCleared = LinesCleared,
            Level = Level,
            GameOver = GameOver,
            SpawnedPieces = SpawnedPieces,
        };
        return clone;
    }

    /// <summary>从随机袋取出下一个方块并放到顶部中央；若顶部已满则判定游戏结束。</summary>
    internal bool SpawnNextPiece()
    {
        if (GameOver)
        {
            return false;
        }

        var shapeIndex = Bag.Next();
        var shape = Catalog[shapeIndex];
        var x = (Board.Width - shape.Size) / 2;
        var candidate = new Piece(shapeIndex, 0, x, 0);

        if (!Board.CanPlace(shape, candidate.Rotation, candidate.X, candidate.Y))
        {
            Current = null;
            GameOver = true;
            return false;
        }

        Current = candidate;
        SpawnedPieces++;
        return true;
    }
}
