namespace Tetris.Core;

/// <summary>方块形状工厂：从字符画或矩阵创建形状，并生成四个旋转状态。</summary>
public static class TetrominoFactory
{
    /// <summary>用字符画定义基础朝向。<c>#</c> 表示实心格，其余字符表示空格。</summary>
    public static TetrominoShape FromRows(string name, int colorIndex, params string[] rows)
    {
        if (rows is null || rows.Length == 0)
        {
            throw new ArgumentException("方块行定义不能为空。", nameof(rows));
        }

        var size = rows[0].Length;
        if (size < 2)
        {
            throw new ArgumentException("方块尺寸至少为 2。", nameof(rows));
        }

        var matrix = new bool[size, size];
        for (var r = 0; r < size; r++)
        {
            if (rows[r].Length != size)
            {
                throw new ArgumentException($"第 {r} 行长度应为 {size}。", nameof(rows));
            }

            for (var c = 0; c < size; c++)
            {
                matrix[r, c] = rows[r][c] == '#';
            }
        }

        return new TetrominoShape(name, colorIndex, size, ExpandRotations(matrix));
    }

    /// <summary>把 1 到 4 个旋转矩阵补齐为 4 个（对矩阵做顺时针旋转）。</summary>
    public static IReadOnlyList<bool[,]> ExpandRotations(bool[,] baseMatrix)
    {
        var result = new List<bool[,]> { (bool[,])baseMatrix.Clone() };
        while (result.Count < 4)
        {
            result.Add(RotateClockwise(result[^1]));
        }

        return result;
    }

    /// <summary>把方阵顺时针旋转 90°。</summary>
    public static bool[,] RotateClockwise(bool[,] matrix)
    {
        var n = matrix.GetLength(0);
        var rotated = new bool[n, n];
        for (var r = 0; r < n; r++)
        {
            for (var c = 0; c < n; c++)
            {
                rotated[r, c] = matrix[n - 1 - c, r];
            }
        }

        return rotated;
    }
}

/// <summary>默认的 7 种俄罗斯方块形状。</summary>
public static class DefaultTetrominoes
{
    public static IReadOnlyList<TetrominoShape> Create()
    {
        return new[]
        {
            TetrominoFactory.FromRows("I", 1, "....", "####", "....", "...."),
            TetrominoFactory.FromRows("J", 2, "#..", "###", "..."),
            TetrominoFactory.FromRows("L", 3, "..#", "###", "..."),
            TetrominoFactory.FromRows("O", 4, "##", "##"),
            TetrominoFactory.FromRows("S", 5, ".##", "##.", "..."),
            TetrominoFactory.FromRows("T", 6, ".#.", "###", "..."),
            TetrominoFactory.FromRows("Z", 7, "##.", ".##", "..."),
        };
    }
}

/// <summary>形状目录。渲染与游戏逻辑只依赖该目录，新增形状时无需修改游戏核心代码。</summary>
public sealed class TetrominoCatalog : IEnumerable<TetrominoShape>
{
    private readonly TetrominoShape[] _shapes;
    private readonly Dictionary<string, int> _indexByName;

    public TetrominoCatalog(IEnumerable<TetrominoShape> shapes)
    {
        _shapes = shapes?.ToArray() ?? throw new ArgumentNullException(nameof(shapes));
        if (_shapes.Length == 0)
        {
            throw new ArgumentException("形状目录不能为空。", nameof(shapes));
        }

        _indexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < _shapes.Length; i++)
        {
            var shape = _shapes[i] ?? throw new ArgumentException("形状不能为 null。", nameof(shapes));
            if (!_indexByName.TryAdd(shape.Name, i))
            {
                throw new ArgumentException($"形状名称重复：{shape.Name}。", nameof(shapes));
            }
        }
    }

    /// <summary>默认目录：I、J、L、O、S、T、Z。</summary>
    public static TetrominoCatalog Default { get; } = new(DefaultTetrominoes.Create());

    public int Count => _shapes.Length;

    public TetrominoShape this[int index]
    {
        get
        {
            if ((uint)index >= (uint)_shapes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _shapes[index];
        }
    }

    public bool TryGet(string name, out TetrominoShape shape)
    {
        if (name is not null && _indexByName.TryGetValue(name, out var index))
        {
            shape = _shapes[index];
            return true;
        }

        shape = null!;
        return false;
    }

    /// <summary>按名称覆盖已有形状或追加新形状，返回新目录（不修改原目录）。</summary>
    public TetrominoCatalog Merge(IEnumerable<TetrominoShape> overrides)
    {
        if (overrides is null)
        {
            return this;
        }

        var list = _shapes.ToList();
        foreach (var shape in overrides)
        {
            if (shape is null)
            {
                continue;
            }

            var existing = list.FindIndex(s => string.Equals(s.Name, shape.Name, StringComparison.OrdinalIgnoreCase));
            if (existing >= 0)
            {
                list[existing] = shape;
            }
            else
            {
                list.Add(shape);
            }
        }

        return new TetrominoCatalog(list);
    }

    public IEnumerator<TetrominoShape> GetEnumerator() => ((IEnumerable<TetrominoShape>)_shapes).GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
