namespace AudioBookGenerator.Data;

/// <summary>The text model that answers.</summary>
/// <param name="Provider">The id of a <see cref="ModelProvider"/>.</param>
/// <param name="Address">Only for a provider that is a server of the user.</param>
/// <param name="Model">The name that the provider has for it.</param>
public sealed record ModelServer(string Provider, string Address, string Model)
{
    /// <summary>Empty for the default key of the provider.</summary>
    public string KeyName { get; init; } = "";
}
