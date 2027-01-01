namespace AudioBookGenerator.Data.Tests;

/// <summary>A new folder with a random name; <see cref="Dispose"/> deletes only this folder.</summary>
internal sealed class TemporaryFolder : IDisposable
{
    public TemporaryFolder() => Directory.CreateDirectory(FullPath);

    public string FullPath { get; } = Path.Combine(Path.GetTempPath(), "AudioBookGenerator.Tests", Guid.NewGuid().ToString("N"));

    public string PathOf(params string[] parts) => Path.Combine([FullPath, .. parts]);

    public void Dispose() => Directory.Delete(FullPath, recursive: true);
}
