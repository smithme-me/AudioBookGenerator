using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>The chapters to read, from one or more books, and the model that reads them.</summary>
/// <param name="Project">The project.</param>
/// <param name="Books">The books with their chapters.</param>
/// <param name="Characters">Only the parts about these are read; null to read every word for all characters, which takes hours.</param>
/// <param name="Server">The server of the model.</param>
public sealed record AnalysisRequest(
    string Project, IReadOnlyList<BookChapters> Books, IReadOnlyList<CastName>? Characters, ModelServer Server);
