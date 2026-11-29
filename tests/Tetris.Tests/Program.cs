using System.Globalization;
using System.Reflection;
using Xunit;

namespace Tetris.Tests;

/// <summary>
/// 零依赖测试运行器：扫描程序集中的 [Fact] / [Theory]/[InlineData] 方法并执行。
/// 联网后改用官方 xUnit 时可直接删除本文件。
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        var filter = args.Length > 0 ? args[0] : null;
        var cases = Discover(filter);

        if (cases.Count == 0)
        {
            Console.WriteLine("没有找到任何测试用例。");
            return 1;
        }

        var passed = 0;
        var failed = 0;
        var failures = new List<string>();

        Console.WriteLine($"运行 {cases.Count} 个测试...");
        foreach (var testCase in cases)
        {
            var instance = testCase.Method.IsStatic ? null : Activator.CreateInstance(testCase.Type);
            try
            {
                testCase.Method.Invoke(instance, testCase.Arguments);
                passed++;
                Console.WriteLine($"  PASS  {testCase.Name}");
            }
            catch (TargetInvocationException ex)
            {
                failed++;
                var inner = ex.InnerException ?? ex;
                failures.Add($"{testCase.Name}{Environment.NewLine}{inner}");
                Console.WriteLine($"  FAIL  {testCase.Name}：{inner.Message}");
            }
            catch (Exception ex)
            {
                failed++;
                failures.Add($"{testCase.Name}{Environment.NewLine}{ex}");
                Console.WriteLine($"  ERROR {testCase.Name}：{ex.Message}");
            }
            finally
            {
                if (instance is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        Console.WriteLine();
        if (failures.Count > 0)
        {
            Console.WriteLine("失败详情：");
            foreach (var failure in failures)
            {
                Console.WriteLine($"--- {failure}");
            }

            Console.WriteLine();
        }

        Console.WriteLine($"结果：通过 {passed}，失败 {failed}，共 {passed + failed}。");
        return failed == 0 ? 0 : 1;
    }

    private sealed record TestCase(Type Type, MethodInfo Method, object?[] Arguments, string Name);

    private static List<TestCase> Discover(string? filter)
    {
        var cases = new List<TestCase>();
        var types = typeof(Program).Assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract && !type.IsNested)
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var type in types)
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                         .OrderBy(method => method.Name, StringComparer.Ordinal))
            {
                var name = $"{type.Name}.{method.Name}";
                if (filter is not null && !name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (method.GetCustomAttribute<FactAttribute>() is not null)
                {
                    cases.Add(new TestCase(type, method, Array.Empty<object?>(), name));
                }
                else if (method.GetCustomAttribute<TheoryAttribute>() is not null)
                {
                    var rows = method.GetCustomAttributes<InlineDataAttribute>().ToList();
                    for (var i = 0; i < rows.Count; i++)
                    {
                        cases.Add(new TestCase(type, method, Bind(method, rows[i].Data), $"{name}[{i}]"));
                    }
                }
            }
        }

        return cases;
    }

    private static object?[] Bind(MethodInfo method, object?[] data)
    {
        var parameters = method.GetParameters();
        if (parameters.Length != data.Length)
        {
            throw new InvalidOperationException(
                $"{method.DeclaringType?.Name}.{method.Name} 的参数个数与 InlineData 不一致。");
        }

        var arguments = new object?[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            var target = parameters[i].ParameterType;
            var value = data[i];
            if (value is null)
            {
                arguments[i] = null;
                continue;
            }

            if (target.IsInstanceOfType(value))
            {
                arguments[i] = value;
            }
            else
            {
                var underlying = Nullable.GetUnderlyingType(target) ?? target;
                arguments[i] = Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
            }
        }

        return arguments;
    }
}
