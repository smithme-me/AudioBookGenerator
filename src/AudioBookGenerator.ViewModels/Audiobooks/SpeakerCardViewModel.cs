using AudioBookGenerator.Core.Audiobooks;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>What the graph tells about a speaker after a click on its line.</summary>
public sealed class SpeakerCardViewModel
{
    private readonly VoiceLane _speaker;

    internal SpeakerCardViewModel(LaneViewModel lane, VoiceLane speaker, int told, int chapters)
    {
        _speaker = speaker;
        Lane = lane;
        string tells = told == 0 ? "" : $"Tells {told} of {chapters} chapters";
        string isIn = speaker.Chapters.Count == 0 ? "" : $"In {speaker.Chapters.Count} of {chapters} chapters";
        string named = lane.Uses is null ? "" : $"Named {lane.UsesText} in the books";
        Facts = string.Join("\n", new[] { isIn, named, tells }.Where(f => f.Length > 0));
    }

    public LaneViewModel Lane { get; }

    public string Voice
    {
        get
        {
            if (HasVoice)
            {
                return "Has a voice";
            }

            return HasProfile ? "No voice yet" : "No profile and no voice yet";
        }
    }

    public string Facts { get; }

    public bool HasVoice => _speaker.HasVoice;

    public bool HasProfile => _speaker.HasProfile;

    public bool IsInBooks => _speaker.InBooks is not null;

    /// <summary>The name in the lists of the books, which can be different from the one on the profile.</summary>
    internal string? NameInBooks => _speaker.InBooks?.Cast.Name;
}
