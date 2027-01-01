namespace AudioBookGenerator.Data;

/// <summary>The text model that answers.</summary>
/// <param name="Provider">The id of a <see cref="ModelProvider"/>.</param>
/// <param name="Address">Only for a provider that is a server of the user. Empty for the one that the tools of this computer use.</param>
/// <param name="Model">The name that the provider has for it.</param>
public sealed record ModelServer(string Provider, string Address, string Model)
{
    /// <summary>Empty for the default key of the provider.</summary>
    public string KeyName { get; init; } = "";

    /// <summary>It uses the graphics card that the speech servers of the app need too, so only one of them can be there.</summary>
    public bool SharesCard { get; init; }

    /// <summary>A job that is not here has <see cref="ThinkingLevel.ModelDefault"/>.</summary>
    public IReadOnlyDictionary<ModelJob, ThinkingLevel> Thinking { get; init; } = new Dictionary<ModelJob, ThinkingLevel>();
}
