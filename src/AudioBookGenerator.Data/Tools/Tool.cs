using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Data.Tools;

/// <summary>A console program that comes with the app, and that sends the requests for it.</summary>
/// <param name="programs">Runs it.</param>
/// <param name="path">Its path in the folder of the app.</param>
internal sealed class Tool(IPrograms programs, string path)
{
    private const int LongestMessage = 300;

    /// <summary>The exit code of the tools of AiTaskCli when the network or the time limit gives no response.</summary>
    private const int NoResponse = 5;

    /// <summary>Wrong arguments, no key, and an answer that still breaks its schema after the retries.</summary>
    private static readonly int[] s_finalCodes = [2, 3, 8];

    /// <returns>The standard output.</returns>
    /// <exception cref="DataException">The program failed.</exception>
    /// <exception cref="HttpRequestException">The program got no response.</exception>
    public async Task<string> RunAsync(IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
    {
        ProgramResult result = await programs.RunOwnAsync(path, arguments, input, cancellationToken);
        return result.ExitCode switch
        {
            0 => result.Output,
            ProgramResult.NotFound => throw Problem($"The program {path} is missing. Install the app again.", isFinal: true),
            NoResponse => throw new HttpRequestException(Describe(result.Error)),
            _ => throw Problem(Describe(result.Error), s_finalCodes.Contains(result.ExitCode)),
        };
    }

    /// <summary>As the other method, for a program that writes JSON.</summary>
    public async Task<T> RunAsync<T>(IReadOnlyList<string> arguments, string input, JsonTypeInfo<T> type, CancellationToken cancellationToken)
        where T : class
    {
        string output = await RunAsync(arguments, input, cancellationToken);
        try
        {
            return JsonSerializer.Deserialize(output, type) ?? throw Problem($"The program {path} gave an empty answer.", isFinal: false);
        }
        catch (JsonException ex)
        {
            throw new DataException($"The program {path} gave an answer that the app cannot read.", ex);
        }
    }

    /// <summary>AiTaskCli marks its message. The other tools first write what they do, so their last line has the reason.</summary>
    private string Describe(string error)
    {
        const string Label = "error: ";
        int start = error.IndexOf(Label, StringComparison.Ordinal);
        string message = start < 0 ? error[(error.LastIndexOf('\n') + 1)..] : error[(start + Label.Length)..];
        if (message.Length == 0)
        {
            return $"The program {path} failed without a message.";
        }

        return message.Length > LongestMessage ? message[..LongestMessage] : message;
    }

    private static DataException Problem(string message, bool isFinal) => new(message, innerException: null) { IsFinal = isFinal };
}
