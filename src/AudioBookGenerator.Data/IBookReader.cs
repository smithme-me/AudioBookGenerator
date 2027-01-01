namespace AudioBookGenerator.Data;

public interface IBookReader
{
    /// <summary>The file types that it reads, such as <c>epub</c>.</summary>
    IReadOnlyList<string> Extensions { get; }

    /// <exception cref="DataException">The file cannot be read, or has no text.</exception>
    Task<SourceText> ReadAsync(string path, CancellationToken cancellationToken);
}
