namespace AudioBookGenerator.Data;

/// <summary>How much a text model thinks before it answers. The names are in the settings file.</summary>
public enum ThinkingLevel
{
    /// <summary>The request has no level, so the provider decides.</summary>
    ModelDefault,

    /// <summary>As little as the provider permits: some cannot turn it off.</summary>
    Minimal,
    Low,
    Medium,
    High,
}
