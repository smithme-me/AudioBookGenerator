namespace AudioBookGenerator.Platform;

/// <summary>Runs other programs, without a window. A cancel ends the program.</summary>
public interface IPrograms
{
    /// <summary>A program that the user installed, such as <c>ffmpeg</c>.</summary>
    Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken);

    /// <summary>A program that comes with the app: its path in the folder of the app, without the extension that the OS needs.</summary>
    /// <param name="program">The path, with "/".</param>
    /// <param name="arguments">Other programs of the user can read them, so they hold no secret.</param>
    /// <param name="input">What the program reads from its standard input.</param>
    /// <param name="cancellationToken">Ends the program.</param>
    Task<ProgramResult> RunOwnAsync(string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken);
}
