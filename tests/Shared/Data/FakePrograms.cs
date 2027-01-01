using System.Collections.Concurrent;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Tests;

/// <summary>Writes down each run, and ends at once with the result that the test sets.</summary>
internal sealed class FakePrograms : IPrograms
{
    /// <summary>The programs of the user, each with its arguments.</summary>
    public List<IReadOnlyList<string>> Runs { get; } = [];

    /// <summary>The programs of the app, with their arguments and their input.</summary>
    public ConcurrentQueue<(string Program, IReadOnlyList<string> Arguments, string Input)> OwnRuns { get; } = [];

    public ProgramResult Result { get; set; } = new(0, "", "");

    /// <summary>In place of <see cref="Result"/>, from the arguments of a program of the app.</summary>
    public Func<IReadOnlyList<string>, ProgramResult>? Answers { get; set; }

    /// <summary>In place of <see cref="Result"/>, from the arguments of a program of the user.</summary>
    public Func<IReadOnlyList<string>, ProgramResult>? UserAnswers { get; set; }

    public Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        Runs.Add([program, .. arguments]);
        return Task.FromResult(UserAnswers?.Invoke(arguments) ?? Result);
    }

    public Task<ProgramResult> RunOwnAsync(
        string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
    {
        OwnRuns.Enqueue((program, arguments, input));
        return Task.FromResult(Answers?.Invoke(arguments) ?? Result);
    }
}
