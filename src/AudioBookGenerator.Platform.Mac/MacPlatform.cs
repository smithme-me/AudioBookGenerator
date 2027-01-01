using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("macos")]

namespace AudioBookGenerator.Platform.Mac;

/// <summary>The secrets are kept for this run only.</summary>
public sealed class MacPlatform(PlatformPaths paths) : IPlatform
{
    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FileErrorLog(paths.LogsDirectory, TimeProvider.System);

    public IPrograms Programs { get; } = new ProcessPrograms(extension: "");

    public ISoundPlayer Player => field ??= new CommandPlayer(Programs, "afplay");

    /// <summary>macOS blurs a see-through window, and turns the blur off itself when the user asks for less transparency.</summary>
    public bool TransparencyEffects => true;
}
