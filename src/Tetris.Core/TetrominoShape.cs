namespace Tetris.Core;

/// <summary>
/// 方块形状的不可变定义。每个形状由若干正交旋转状态组成，
/// 状态矩阵大小为 <see cref="Size"/> × <see cref="Size"/>，坐标为 [row, column]。
/// </summary>
public sealed class TetrominoShape
{
    private readonly bool[][,] _rotations;

    public TetrominoShape(string name, int colorIndex, int size, IEnumerable<bool[,]> rotations)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("形状名称不能为空。", nameof(name));
        }

        if (size < 2 || size > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "形状边长必须在 2 到 8 之间。");
        }

        if (colorIndex < 0 || colorIndex > 15)
        {
            throw new ArgumentOutOfRangeException(nameof(colorIndex), colorIndex, "颜色索引必须在 0 到 15 之间。");
        }

        var states = rotations?.ToArray() ?? throw new ArgumentNullException(nameof(rotations));
        if (states.Length == 0)
        {
            throw new ArgumentException("形状至少需要一个旋转状态。", nameof(rotations));
        }

        _rotations = new bool[states.Length][,];
        for (var i = 0; i < states.Length; i++)
        {
            var matrix = states[i] ?? throw new ArgumentException("旋转状态不能为 null。", nameof(rotations));
            if (matrix.GetLength(0) != size || matrix.GetLength(1) != size)
            {
                throw new ArgumentException($"旋转状态 {i} 必须是 {size}×{size} 的矩阵。", nameof(rotations));
            }

            var filled = false;
            foreach (var cell in matrix)
            {
                filled |= cell;
            }

            if (!filled)
            {
                throw new ArgumentException($"旋转状态 {i} 不包含任何方块。", nameof(rotations));
            }

            _rotations[i] = (bool[,])matrix.Clone();
        }

        Name = name.Trim();
        ColorIndex = colorIndex;
        Size = size;
    }

    /// <summary>形状名称（如 I、O、T）。</summary>
    public string Name { get; }

    /// <summary>渲染用颜色索引（1–15）。</summary>
    public int ColorIndex { get; }

    /// <summary>旋转矩阵的边长。</summary>
    public int Size { get; }

    /// <summary>可用的旋转状态数量（通常为 4）。</summary>
    public int RotationCount => _rotations.Length;

    /// <summary>按旋转序号取得矩阵；序号会对旋转数量取模，负数同样安全。</summary>
    /// <remarks>返回的是内部矩阵，调用方不得修改。</remarks>
    public bool[,] GetRotation(int rotation) => _rotations[NormalizeRotation(rotation)];

    /// <summary>判断某个旋转状态下的指定格子是否被填充。</summary>
    public bool IsFilled(int rotation, int row, int column)
    {
        if (row < 0 || row >= Size || column < 0 || column >= Size)
        {
            return false;
        }

        return _rotations[NormalizeRotation(rotation)][row, column];
    }

    /// <summary>把任意整数旋转序号归一化到 [0, RotationCount) 范围。</summary>
    public int NormalizeRotation(int rotation)
    {
        var mod = rotation % _rotations.Length;
        return mod < 0 ? mod + _rotations.Length : mod;
    }

    /// <summary>返回下一个旋转状态的序号（顺时针）。</summary>
    public int NextRotation(int rotation) => NormalizeRotation(rotation + 1);

    public override string ToString() => $"TetrominoShape({Name}, {Size}×{Size}, {RotationCount} rotations)";
}
