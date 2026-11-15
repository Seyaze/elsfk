namespace Tetris.Core;

/// <summary>
/// 7-bag 随机方块的确定性实现：每一轮把全部形状打乱后依次发放，
/// 因此不会长时间不出 I 形。状态可以通过 <see cref="Clone"/> 独立复制。
/// </summary>
public sealed class PieceBag
{
    private readonly int _shapeCount;
    private readonly Rng _rng;
    private readonly Queue<int> _queue = new();
    private readonly List<int> _scratch;

    public PieceBag(int shapeCount, int seed)
    {
        if (shapeCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(shapeCount));
        }

        _shapeCount = shapeCount;
        _rng = new Rng(seed);
        _scratch = new List<int>(shapeCount);
    }

    private PieceBag(int shapeCount, Rng rng, IEnumerable<int> upcoming)
    {
        _shapeCount = shapeCount;
        _rng = rng;
        _queue = new Queue<int>(upcoming);
        _scratch = new List<int>(shapeCount);
    }

    /// <summary>取出下一个方块。</summary>
    public int Next()
    {
        Ensure(1);
        return _queue.Dequeue();
    }

    /// <summary>查看接下来 <paramref name="count"/> 个方块（不消费）。</summary>
    public IReadOnlyList<int> Peek(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        Ensure(count);
        var result = new int[count];
        var i = 0;
        foreach (var item in _queue)
        {
            if (i == count)
            {
                break;
            }

            result[i++] = item;
        }

        return result;
    }

    /// <summary>深复制随机状态与待发放队列。</summary>
    public PieceBag Clone() => new(_shapeCount, _rng.Clone(), _queue);

    private void Ensure(int count)
    {
        while (_queue.Count < count)
        {
            Refill();
        }
    }

    private void Refill()
    {
        _scratch.Clear();
        for (var i = 0; i < _shapeCount; i++)
        {
            _scratch.Add(i);
        }

        for (var i = _scratch.Count - 1; i > 0; i--)
        {
            var j = _rng.NextInt(i + 1);
            (_scratch[i], _scratch[j]) = (_scratch[j], _scratch[i]);
        }

        foreach (var shape in _scratch)
        {
            _queue.Enqueue(shape);
        }
    }
}
