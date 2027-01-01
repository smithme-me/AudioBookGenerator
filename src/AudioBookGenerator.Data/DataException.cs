namespace AudioBookGenerator.Data;

/// <summary>A source refused or failed a request. The message goes to the user, so it holds no secret.</summary>
public sealed class DataException(string message, Exception? innerException) : Exception(message, innerException)
{
    /// <summary>The same request would fail again, or the source already tried it more than once.</summary>
    public bool IsFinal { get; init; }
}
