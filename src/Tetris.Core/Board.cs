namespace Tetris.Core;

/// <summary>
/// 游戏棋盘。只负责“格子 + 碰撞 + 消行”的纯数据操作，
/// 不包含任何控制台、计时器或输入代码，因此可以被单元测试直接构造。
/// </summary>
public sealed class Board
{
    public const int DefaultWidth = 12;
    public const int DefaultHeight = 16;

    private readonly int[,] _cells;

    public Board(int width = DefaultWidth, int height = DefaultHeight)
    {
        if (width <= 0 || width > 40)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "棋盘宽度必须在 1 到 40 之间。");
        }

        if (height <= 0 || height > 60)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "棋盘高度必须在 1 到 60 之间。");
        }

        Width = width;
        Height = height;
        _cells = new int[width, height];
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>读写单个格子。0 表示空，非 0 表示方块颜色索引。</summary>
    public int this[int x, int y]
    {
        get
        {
            EnsureInside(x, y);
            return _cells[x, y];
        }
        set
        {
            EnsureInside(x, y);
            _cells[x, y] = value;
        }
    }

    /// <summary>方块在指定位置是否完全位于棋盘内且不与已固定方块重叠。</summary>
    public bool CanPlace(TetrominoShape shape, int rotation, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(shape);
        var matrix = shape.GetRotation(rotation);
        for (var row = 0; row < shape.Size; row++)
        {
            for (var col = 0; col < shape.Size; col++)
            {
                if (!matrix[row, col])
                {
                    continue;
                }

                var boardX = x + col;
                var boardY = y + row;
                if (boardX < 0 || boardX >= Width || boardY < 0 || boardY >= Height)
                {
                    return false;
                }

                if (_cells[boardX, boardY] != 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>从 <paramref name="startY"/> 起向下落到最底的位置；调用前必须保证起始位置合法。</summary>
    public int FindDropY(TetrominoShape shape, int rotation, int x, int startY)
    {
        if (!CanPlace(shape, rotation, x, startY))
        {
            throw new ArgumentException("起始位置不合法。", nameof(startY));
        }

        var y = startY;
        while (CanPlace(shape, rotation, x, y + 1))
        {
            y++;
        }

        return y;
    }

    /// <summary>把方块写入棋盘（固定）。</summary>
    public void Lock(TetrominoShape shape, int rotation, int x, int y, int colorIndex)
    {
        ArgumentNullException.ThrowIfNull(shape);
        var matrix = shape.GetRotation(rotation);
        for (var row = 0; row < shape.Size; row++)
        {
            for (var col = 0; col < shape.Size; col++)
            {
                if (!matrix[row, col])
                {
                    continue;
                }

                var boardX = x + col;
                var boardY = y + row;
                if (boardX < 0 || boardX >= Width || boardY < 0 || boardY >= Height)
                {
                    throw new InvalidOperationException("方块越界，不能固定。");
                }

                _cells[boardX, boardY] = colorIndex;
            }
        }
    }

    public bool IsRowFull(int y)
    {
        if (y < 0 || y >= Height)
        {
            throw new ArgumentOutOfRangeException(nameof(y));
        }

        for (var x = 0; x < Width; x++)
        {
            if (_cells[x, y] == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>清除所有满行并让上方方块下落，返回清除的行数。</summary>
    public int ClearFullLines()
    {
        var cleared = 0;
        var writeY = Height - 1;

        for (var readY = Height - 1; readY >= 0; readY--)
        {
            if (IsRowFull(readY))
            {
                cleared++;
                continue;
            }

            if (writeY != readY)
            {
                for (var x = 0; x < Width; x++)
                {
                    _cells[x, writeY] = _cells[x, readY];
                }
            }

            writeY--;
        }

        for (; writeY >= 0; writeY--)
        {
            for (var x = 0; x < Width; x++)
            {
                _cells[x, writeY] = 0;
            }
        }

        return cleared;
    }

    /// <summary>清空棋盘。</summary>
    public void Clear()
    {
        Array.Clear(_cells, 0, _cells.Length);
    }

    /// <summary>深复制棋盘。</summary>
    public Board Clone()
    {
        var clone = new Board(Width, Height);
        Array.Copy(_cells, clone._cells, _cells.Length);
        return clone;
    }

    /// <summary>所有格子的颜色快照，主要用于渲染和测试断言。</summary>
    public int[,] ToArray() => (int[,])_cells.Clone();

    private void EnsureInside(int x, int y)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), $"坐标 ({x}, {y}) 超出棋盘范围。");
        }
    }
}
