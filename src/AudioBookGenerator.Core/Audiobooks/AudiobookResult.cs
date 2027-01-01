namespace AudioBookGenerator.Core.Audiobooks;

/// <param name="Files">The audio of each chapter.</param>
/// <param name="NewVoices">The characters that got a voice from this run.</param>
/// <param name="IsConverted">False when ffmpeg could not make a file of the chosen type, so it is WAV.</param>
public sealed record AudiobookResult(IReadOnlyList<string> Files, IReadOnlyList<string> NewVoices, bool IsConverted);
