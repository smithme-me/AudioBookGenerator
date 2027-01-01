namespace AudioBookGenerator.Data.Servers;

/// <summary>What the command <c>list</c> writes.</summary>
internal sealed record ServerList(IReadOnlyList<ServerList.ServerEntry>? Servers)
{
    internal sealed record ServerEntry(string? Name, string? Address, string? Model, string? State);
}
