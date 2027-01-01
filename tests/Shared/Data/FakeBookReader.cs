using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Gives the same text for each path, unless a test sets the text of a path.</summary>
internal sealed class FakeBookReader : IBookReader
{
    public SourceText Source { get; set; } = new("Stone Lantern", "");

    public IReadOnlyDictionary<string, SourceText> Files { get; set; } = new Dictionary<string, SourceText>(StringComparer.Ordinal);

    /// <summary>Thrown by the next calls for a path without its own text.</summary>
    public Exception? Error { get; set; }

    public IReadOnlyList<string> Extensions { get; } = ["txt"];

    public Task<SourceText> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (Files.TryGetValue(path, out SourceText? text))
        {
            return Task.FromResult(text);
        }

        return Error is null ? Task.FromResult(Source) : Task.FromException<SourceText>(Error);
    }
}
