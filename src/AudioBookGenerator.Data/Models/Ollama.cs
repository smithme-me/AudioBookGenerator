using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Data.Models;

/// <summary>The command of Ollama, which the user installs. It follows <c>OLLAMA_HOST</c>, as <c>ait-cli-llm</c> does without an address.</summary>
internal sealed class Ollama(IPrograms programs, TimeProvider time)
{
    private const string Program = "ollama";

    private static readonly TimeSpan s_longestUnload = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan s_look = TimeSpan.FromMilliseconds(500);

    /// <summary>Ends when the model is off the graphics card. Fails soft, also when that takes too long.</summary>
    public async Task UnloadAsync(string model, CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(s_longestUnload, time);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        try
        {
            if (await FindAsync(model, either.Token) is not { } loaded)
            {
                return;
            }

            ProgramResult stop = await programs.RunAsync(Program, ["stop", loaded], either.Token);
            while (stop.Succeeded && await FindAsync(model, either.Token) is not null)
            {
                await Task.Delay(s_look, time, either.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The speech server has its own message when the card has no room.
        }
    }

    /// <summary>The name that Ollama has for the model, or null when the model is not loaded.</summary>
    private async Task<string?> FindAsync(string model, CancellationToken cancellationToken)
    {
        ProgramResult list = await programs.RunAsync(Program, ["ps"], cancellationToken);
        return list.Succeeded ? list.Output.Split('\n').Skip(1).Select(NameIn).FirstOrDefault(n => IsSame(n, model)) : null;
    }

    private static string? NameIn(string row) => row.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    private static bool IsSame(string? name, string model) =>
        string.Equals(name, model, StringComparison.OrdinalIgnoreCase) || string.Equals(name, $"{model}:latest", StringComparison.OrdinalIgnoreCase);
}
