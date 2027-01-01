namespace AudioBookGenerator.Platform;

/// <summary>How a program ended, with what it wrote to its standard output and its error output.</summary>
public sealed record ProgramResult(int ExitCode, string Output, string Error)
{
    /// <summary>The exit code of a shell for a program that is not there.</summary>
    public const int NotFound = 127;

    public bool Succeeded => ExitCode == 0;
}
