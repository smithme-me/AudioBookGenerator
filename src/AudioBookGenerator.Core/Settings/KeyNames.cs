namespace AudioBookGenerator.Core.Settings;

/// <summary>Which saved API key each provider uses. A provider without a name uses its default key.</summary>
public static class KeyNames
{
    private const int MaxLength = 64;

    /// <returns>Empty for the default key.</returns>
    public static string Of(IReadOnlyDictionary<string, string>? names, string provider) => names?.GetValueOrDefault(provider) ?? "";

    /// <param name="names">The names until now.</param>
    /// <param name="provider">The id.</param>
    /// <param name="name">Empty for the default key.</param>
    public static IReadOnlyDictionary<string, string>? With(IReadOnlyDictionary<string, string>? names, string provider, string name)
    {
        Dictionary<string, string> changed = new(names ?? new Dictionary<string, string>()) { [provider] = name };
        if (name.Length == 0)
        {
            changed.Remove(provider);
        }

        return changed.Count == 0 ? null : changed;
    }

    /// <summary>The rule of AiTaskCli.</summary>
    public static bool IsValid(string name) => name.Length is > 0 and <= MaxLength && name.All(IsAllowed);

    private static bool IsAllowed(char c) => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '_' or '-';
}
