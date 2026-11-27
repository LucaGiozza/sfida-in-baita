using System.Reflection;
using System.Runtime.CompilerServices;

namespace BirthdayGame.Tests;

/// <summary>Mini framework di test senza dipendenze: si lancia con "dotnet run".</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAttribute : Attribute;

public sealed class AssertException(string message) : Exception(message);

public static class Assert
{
    public static void True(bool condition, string what = "", [CallerArgumentExpression(nameof(condition))] string expr = "")
    {
        if (!condition) throw new AssertException($"Atteso vero: {expr} {what}");
    }

    public static void False(bool condition, string what = "", [CallerArgumentExpression(nameof(condition))] string expr = "")
    {
        if (condition) throw new AssertException($"Atteso falso: {expr} {what}");
    }

    public static void Equal<T>(T expected, T actual, string what = "", [CallerArgumentExpression(nameof(actual))] string expr = "")
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new AssertException($"{expr}: atteso «{expected}», trovato «{actual}» {what}");
    }

    public static void Near(double expected, double actual, double tolerance, [CallerArgumentExpression(nameof(actual))] string expr = "")
    {
        if (Math.Abs(expected - actual) > tolerance)
            throw new AssertException($"{expr}: atteso {expected} ± {tolerance}, trovato {actual}");
    }

    public static T NotNull<T>(T? value, [CallerArgumentExpression(nameof(value))] string expr = "") where T : class
        => value ?? throw new AssertException($"Atteso non null: {expr}");

    public static void Null(object? value, [CallerArgumentExpression(nameof(value))] string expr = "")
    {
        if (value is not null) throw new AssertException($"Atteso null: {expr}, trovato {value}");
    }
}

public static class Runner
{
    public static int Main()
    {
        var tests = typeof(Runner).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(m => m.GetCustomAttribute<TestAttribute>() is not null)
            .OrderBy(m => m.DeclaringType!.Name).ThenBy(m => m.Name)
            .ToList();

        var failed = 0;
        foreach (var test in tests)
        {
            var name = $"{test.DeclaringType!.Name}.{test.Name}";
            try
            {
                test.Invoke(null, null);
                Console.WriteLine($"  ok    {name}");
            }
            catch (TargetInvocationException ex)
            {
                failed++;
                Console.WriteLine($"  FALLITO {name}\n          {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}");
            }
        }
        Console.WriteLine();
        Console.WriteLine(failed == 0
            ? $"Tutti i {tests.Count} test superati."
            : $"{failed} test falliti su {tests.Count}.");
        return failed == 0 ? 0 : 1;
    }
}
