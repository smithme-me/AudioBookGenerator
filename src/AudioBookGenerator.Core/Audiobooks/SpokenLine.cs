using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>What the speech model says in one piece.</summary>
/// <param name="Id">Of the words and the voice, so that a line is made again only when its sound changes.</param>
/// <param name="Voice">The sample that it speaks like.</param>
/// <param name="Settings">How the sample speaks.</param>
/// <param name="Text">The words.</param>
/// <param name="Pause">The silence after it.</param>
internal sealed record SpokenLine(string Id, VoiceClip Voice, VoiceSettings Settings, string Text, TimeSpan Pause);
