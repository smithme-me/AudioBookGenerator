using System.Runtime.Versioning;
using Microsoft.Win32;

[assembly: SupportedOSPlatform("windows")]

namespace AudioBookGenerator.Platform.Windows;

public sealed class WindowsPlatform(PlatformPaths paths) : IPlatform
{
    public ISecretStore Secrets { get; } = new DpapiSecretStore(Path.Combine(paths.DataDirectory, "Secrets"));

    public IErrorLog ErrorLog { get; } = new FileErrorLog(paths.LogsDirectory, TimeProvider.System);

    public IPrograms Programs { get; } = new ProcessPrograms(".exe");

    public ISoundPlayer Player { get; } = new WindowsPlayer();

    /// <summary>The "Transparency effects" switch in Windows Settings, Personalization, Colors.</summary>
    public bool TransparencyEffects =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) is not 0;
}
