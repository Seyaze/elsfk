namespace Tetris.Core;

/// <summary>当前活动方块的不可变快照。</summary>
public readonly record struct Piece(int ShapeIndex, int Rotation, int X, int Y)
{
    public Piece Moved(int dx, int dy) => this with { X = X + dx, Y = Y + dy };

    public Piece Rotated(int rotation) => this with { Rotation = rotation };
}
