using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("linux")]

namespace AudioBookGenerator.Platform.Linux;

/// <summary>The secrets are kept for this run only.</summary>
public sealed class LinuxPlatform(PlatformPaths paths) : IPlatform
{
    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FileErrorLog(paths.LogsDirectory, TimeProvider.System);

    public IPrograms Programs { get; } = new ProcessPrograms(extension: "");

    public ISoundPlayer Player => field ??= new CommandPlayer(Programs, "aplay");

    /// <summary>Few Linux desktops blur a see-through window, so the window stays solid.</summary>
    public bool TransparencyEffects => false;
}
