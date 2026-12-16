namespace ParkMesh.Tests;

internal static class Assert
{
    public static void Equal<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new TestAssertionException(
                message ?? $"Expected <{expected}>, but got <{actual}>.");
        }
    }

    public static void True(bool condition, string message)
    {
        if (!condition)
        {
            throw new TestAssertionException(message);
        }
    }

    public static void False(bool condition, string message)
    {
        if (condition)
        {
            throw new TestAssertionException(message);
        }
    }

    public static TException Throws<TException>(Action action, string? message = null)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException ex)
        {
            return ex;
        }
        catch (Exception ex)
        {
            throw new TestAssertionException(
                message ?? $"Expected {typeof(TException).Name}, but threw {ex.GetType().Name}: {ex.Message}");
        }

        throw new TestAssertionException(
            message ?? $"Expected {typeof(TException).Name}, but no exception was thrown.");
    }
}

internal sealed class TestAssertionException : Exception
{
    public TestAssertionException(string message) : base(message)
    {
    }
}
