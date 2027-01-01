namespace AudioBookGenerator.Platform;

/// <summary>Plays with a program of the OS that takes the file as its argument.</summary>
internal sealed class CommandPlayer(IPrograms programs, string program) : ISoundPlayer, IDisposable
{
    private CancellationTokenSource _playing = new();

    public void Play(string wavFile)
    {
        StopSound();
        programs.RunAsync(program, [wavFile], _playing.Token);
    }

    public void StopSound()
    {
        _playing.Cancel();
        _playing.Dispose();
        _playing = new CancellationTokenSource();
    }

    public void Dispose() => _playing.Dispose();
}
