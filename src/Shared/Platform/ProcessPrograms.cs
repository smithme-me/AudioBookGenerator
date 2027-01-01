using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AudioBookGenerator.Platform;

/// <param name="extension">What the OS adds to the name of a program, such as <c>.exe</c>.</param>
internal sealed class ProcessPrograms(string extension) : IPrograms
{
    private static readonly UTF8Encoding s_utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunAsync(program, arguments, input: "", cancellationToken);

    public Task<ProgramResult> RunOwnAsync(
        string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken) =>
        RunAsync(PathOf(program + extension), arguments, input, cancellationToken);

    private static string PathOf(string file)
    {
        string beside = Path.Combine(AppContext.BaseDirectory, file);

        // A build for no special runtime keeps the programs of a package in a folder for each runtime.
        return File.Exists(beside)
            ? beside
            : Path.Combine(AppContext.BaseDirectory, "runtimes", RuntimeInformation.RuntimeIdentifier, "native", file);
    }

    private static async Task<ProgramResult> RunAsync(
        string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = s_utf8,
            StandardOutputEncoding = s_utf8,
            StandardErrorEncoding = s_utf8,
        };

        using var process = new Process();
        process.StartInfo = start;
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            return new ProgramResult(ProgramResult.NotFound, Output: "", ex.Message);
        }

        // Both are read to the end: a program stops when nobody takes what it writes.
        Task<string> output = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
        Task<string> error = process.StandardError.ReadToEndAsync(CancellationToken.None);
        try
        {
            await WriteAsync(process.StandardInput, input);
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return new ProgramResult(process.ExitCode, (await output).Trim(), (await error).Trim());
    }

    private static async Task WriteAsync(StreamWriter writer, string input)
    {
        try
        {
            await using (writer)
            {
                await writer.WriteAsync(input);
            }
        }
        catch (IOException)
        {
            // The program ended before it read all; its exit code tells why.
        }
    }
}
