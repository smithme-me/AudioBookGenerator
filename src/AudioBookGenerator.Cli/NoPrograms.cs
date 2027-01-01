using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Cli;

/// <summary>This tool asks no model, so it comes without the programs that do.</summary>
internal sealed class NoPrograms : IPrograms
{
    private static readonly ProgramResult s_missing = new(ProgramResult.NotFound, Output: "", Error: "");

    public Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        Task.FromResult(s_missing);

    public Task<ProgramResult> RunOwnAsync(
        string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken) => Task.FromResult(s_missing);
}
