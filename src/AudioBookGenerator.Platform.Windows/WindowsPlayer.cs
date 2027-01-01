using System.Runtime.InteropServices;

namespace AudioBookGenerator.Platform.Windows;

public sealed partial class WindowsPlayer : ISoundPlayer
{
    private const uint Async = 0x1;
    private const uint NoDefaultSound = 0x2;
    private const uint FileName = 0x20000;

    public void Play(string wavFile) => PlaySound(wavFile, 0, Async | NoDefaultSound | FileName);

    public void StopSound() => PlaySound(sound: null, 0, 0);

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial void PlaySound(string? sound, nint module, uint flags);
}
