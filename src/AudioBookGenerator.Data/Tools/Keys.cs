namespace AudioBookGenerator.Data.Tools;

/// <summary>The API keys in the key store of the OS. The tools of AiTaskCli share it, but each one knows only its own providers.</summary>
internal static class Keys
{
    private const string NoKey = "no key";

    /// <returns>Nothing for the default key: the tool refuses an empty name.</returns>
    public static string[] Argument(string keyName) => keyName.Length == 0 ? [] : [$"--key-name={keyName}"];

    /// <summary>For the JSON of a request, which leaves out null.</summary>
    public static string? Value(string keyName) => keyName.Length == 0 ? null : keyName;

    /// <summary>All providers of the tool, also those without a key.</summary>
    public static async Task<IReadOnlyList<ModelProvider>> ListAsync(
        Tool tool, IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken)
    {
        IReadOnlyList<ModelProvider> providers = await ListAsync(tool, keyName: "", cancellationToken);

        // The tool lists one name at a time.
        foreach (string name in (keyNames?.Values ?? []).Where(n => !string.IsNullOrEmpty(n)).Distinct())
        {
            IReadOnlyList<ModelProvider> named = await ListAsync(tool, name, cancellationToken);
            providers = [.. providers.Select(p => keyNames?.GetValueOrDefault(p.Id) == name ? named.FirstOrDefault(n => n.Id == p.Id) ?? p : p)];
        }

        return providers;
    }

    public static Task SaveAsync(Tool tool, string provider, string keyName, string key, CancellationToken cancellationToken) =>
        tool.RunAsync(["key", "set", provider, .. Argument(keyName)], key, cancellationToken);

    private static async Task<IReadOnlyList<ModelProvider>> ListAsync(Tool tool, string keyName, CancellationToken cancellationToken)
    {
        // Each line has the id, spaces, and where the key comes from.
        string list = await tool.RunAsync(["key", "list", .. Argument(keyName)], input: "", cancellationToken);
        return
        [
            .. list.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(parts => parts.Length == 2)
                .Select(parts => new ModelProvider(parts[0], parts[1] != NoKey)),
        ];
    }
}
