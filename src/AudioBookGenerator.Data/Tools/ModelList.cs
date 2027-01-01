namespace AudioBookGenerator.Data.Tools;

/// <summary>What the command <c>models</c> of an AiTaskCli tool writes.</summary>
internal sealed record ModelList(IReadOnlyList<ModelList.ModelEntry>? Models)
{
    internal sealed record ModelEntry(string? Id);

    public IEnumerable<string> Ids => (Models ?? []).Select(m => m.Id).OfType<string>();
}
