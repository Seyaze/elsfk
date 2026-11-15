namespace Tetris.Core;

/// <summary>
/// 可复制的确定性伪随机数生成器（xorshift64*）。
/// 游戏状态复制后，后续的随机序列与原状态保持一致。
/// </summary>
public sealed class Rng
{
    private const ulong NonZeroSeed = 0x9E3779B97F4A7C15UL;
    private ulong _state;

    public Rng(int seed)
    {
        _state = SeedToState(seed);
    }

    private Rng(ulong state)
    {
        _state = state == 0 ? NonZeroSeed : state;
    }

    public Rng Clone() => new(_state);

    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive));
        }

        return (int)(NextUInt32() % (uint)maxExclusive);
    }

    public uint NextUInt32()
    {
        var x = _state;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        _state = x;
        return (uint)((x * 2685821657736338717UL) >> 32);
    }

    private static ulong SeedToState(int seed)
    {
        unchecked
        {
            var state = ((uint)seed * 0x9E3779B97F4A7C15UL) + 0xBF58476D1CE4E5B9UL;
            return state == 0 ? NonZeroSeed : state;
        }
    }
}
