using AudioBookGenerator.Platform;

namespace AudioBookGenerator.ViewModels.Tests;

internal sealed class FakePlatform(IPrograms programs, ISoundPlayer player) : IPlatform
{
    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FakeErrorLog();

    public IPrograms Programs { get; } = programs;

    public ISoundPlayer Player { get; } = player;

    public bool TransparencyEffects => false;
}
