using System.Globalization;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>A speaker with a line in the graph.</summary>
/// <param name="Number">The place among all speakers, also the hidden ones. The narrator is 0.</param>
/// <param name="Name">The name.</param>
/// <param name="HasVoice">False gives a dotted line.</param>
/// <param name="IsInUse">True for a line with a color: the speaker has a voice, or tells a chapter.</param>
/// <param name="Uses">How often the books name the character; null when that is not known.</param>
/// <param name="Level">From 1 for a one-off to 4 for a main character; 0 when that is not known.</param>
/// <param name="OtherNames">The other words for the character in the books.</param>
public sealed record LaneViewModel(int Number, string Name, bool HasVoice, bool IsInUse, int? Uses, int Level, string OtherNames)
{
    public string LevelText => SpeakerZone.NameOf(Level);

    public string UsesText => Uses switch
    {
        null => "",
        1 => "1 time",
        { } uses => uses.ToString("N0", CultureInfo.CurrentCulture) + " times",
    };
}
