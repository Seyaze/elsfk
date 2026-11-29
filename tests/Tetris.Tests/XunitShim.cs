// 说明：本机处于离线环境，无法从 NuGet 还原 xUnit/MSTest 包，因此这里实现了一个
// 与 xUnit 常用 API 兼容的极简测试框架（Fact/Theory/InlineData/Assert），
// 由 Program.cs 反射执行。联网后若要改用官方 xUnit，只需删除本文件与 Program.cs，
// 在 csproj 中加入 xunit 与 Microsoft.NET.Test.Sdk 包引用即可，测试代码无需改动。
using System.Collections;

namespace Xunit;

[AttributeUsage(AttributeTargets.Method)]
public sealed class FactAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class TheoryAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class InlineDataAttribute : Attribute
{
    public InlineDataAttribute(params object?[] data)
    {
        Data = data;
    }

    public object?[] Data { get; }
}

public sealed class XunitException : Exception
{
    public XunitException(string message) : base(message)
    {
    }
}

public static class Assert
{
    public static void True(bool condition, string? message = null)
    {
        if (!condition)
        {
            throw new XunitException(message ?? "断言失败：期望 true，实际 false。");
        }
    }

    public static void False(bool condition, string? message = null)
    {
        if (condition)
        {
            throw new XunitException(message ?? "断言失败：期望 false，实际 true。");
        }
    }

    public static void Equal<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new XunitException(message ?? $"断言失败：期望 {Format(expected)}，实际 {Format(actual)}。");
        }
    }

    public static void Equal(double expected, double actual, double tolerance)
    {
        if (double.IsNaN(actual) || Math.Abs(expected - actual) > tolerance)
        {
            throw new XunitException($"断言失败：期望 {expected} ± {tolerance}，实际 {actual}。");
        }
    }

    public static void NotEqual<T>(T expected, T actual, string? message = null)
    {
        if (EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new XunitException(message ?? $"断言失败：期望不等于 {Format(expected)}。");
        }
    }

    public static void Null(object? value, string? message = null)
    {
        if (value is not null)
        {
            throw new XunitException(message ?? $"断言失败：期望 null，实际 {Format(value)}。");
        }
    }

    public static void NotNull(object? value, string? message = null)
    {
        if (value is null)
        {
            throw new XunitException(message ?? "断言失败：期望非 null，实际 null。");
        }
    }

    public static void InRange<T>(T actual, T low, T high) where T : IComparable<T>
    {
        if (actual.CompareTo(low) < 0 || actual.CompareTo(high) > 0)
        {
            throw new XunitException($"断言失败：{actual} 不在 [{low}, {high}] 范围内。");
        }
    }

    public static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T expected)
        {
            return expected;
        }
        catch (Exception actual)
        {
            throw new XunitException($"断言失败：期望抛出 {typeof(T).Name}，实际抛出 {actual.GetType().Name}：{actual.Message}");
        }

        throw new XunitException($"断言失败：期望抛出 {typeof(T).Name}，但没有抛出异常。");
    }

    public static void Contains(string expectedSubstring, string actual)
    {
        if (!actual.Contains(expectedSubstring, StringComparison.Ordinal))
        {
            throw new XunitException($"断言失败：期望包含“{expectedSubstring}”，实际为“{actual}”。");
        }
    }

    public static void DoesNotContain(string unexpectedSubstring, string actual)
    {
        if (actual.Contains(unexpectedSubstring, StringComparison.Ordinal))
        {
            throw new XunitException($"断言失败：期望不包含“{unexpectedSubstring}”，实际为“{actual}”。");
        }
    }

    public static void Empty(IEnumerable collection)
    {
        var count = 0;
        foreach (var _ in collection)
        {
            count++;
        }

        if (count != 0)
        {
            throw new XunitException($"断言失败：期望空集合，实际有 {count} 个元素。");
        }
    }

    public static void NotEmpty(IEnumerable collection)
    {
        foreach (var _ in collection)
        {
            return;
        }

        throw new XunitException("断言失败：期望非空集合。");
    }

    public static void Single(IEnumerable collection)
    {
        var count = 0;
        foreach (var _ in collection)
        {
            count++;
            if (count > 1)
            {
                throw new XunitException("断言失败：期望恰好 1 个元素，实际多于 1 个。");
            }
        }

        if (count != 1)
        {
            throw new XunitException($"断言失败：期望恰好 1 个元素，实际 {count} 个。");
        }
    }

    private static string Format(object? value) => value switch
    {
        null => "null",
        string text => $"\"{text}\"",
        _ => value.ToString() ?? "null",
    };
}
