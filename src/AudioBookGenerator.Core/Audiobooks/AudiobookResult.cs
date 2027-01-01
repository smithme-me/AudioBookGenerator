namespace AudioBookGenerator.Core.Audiobooks;

/// <param name="Files">The audio of each chapter.</param>
/// <param name="NewVoices">The characters that got a voice from this run.</param>
/// <param name="IsCompressed">False when there is no ffmpeg, so the files are WAV.</param>
public sealed record AudiobookResult(IReadOnlyList<string> Files, IReadOnlyList<string> NewVoices, bool IsCompressed);
