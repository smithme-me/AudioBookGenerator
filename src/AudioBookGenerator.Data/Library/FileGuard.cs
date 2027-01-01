namespace AudioBookGenerator.Data.Library;

/// <summary>Turns a file error into a <see cref="DataException"/> with a message for the user.</summary>
internal static class FileGuard
{
    public static void Run(string message, Action action) => Run(message, () =>
    {
        action();
        return true;
    });

    public static T Run<T>(string message, Func<T> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            throw new DataException($"{message}: {ex.Message}", ex);
        }
    }

    public static async Task<T> RunAsync<T>(string message, Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            throw new DataException($"{message}: {ex.Message}", ex);
        }
    }

    private static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException;
}
