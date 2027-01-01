using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>The voice that the narrator of each project has from the start. The recording comes with the app.</summary>
public sealed class NarratorVoice(IProjectStore projects, IAudioStore audio, Func<byte[]> recording)
{
    /// <summary>The words and the seed of the recording: the same description, words and seed give this voice again.</summary>
    private const string Words = "They call me Narrator. I have come a long way to stand here, and I do not mean to turn back now. "
        + "So tell me, what is it that you want? Speak up, I am listening.";

    private const int Seed = 238088;

    /// <summary>Gives false when nothing changed: the narrator has a sample, or the user described another voice.</summary>
    /// <exception cref="DataException">The profile or the recording cannot be saved.</exception>
    public bool Ensure(string project, IReadOnlyList<Character> characters)
    {
        Character narrator = Roles.Find(Roles.Narrator, characters);
        string description = Takes.DescriptionOf(narrator, persona: null);
        if (narrator.Voices.Count > 0 || description != Takes.DescriptionOf(Roles.Find(Roles.Narrator, []), persona: null))
        {
            return false;
        }

        // The recording is in the folder of the profile, which gets its name with the first save.
        Character saved = narrator.Id.Length > 0 ? narrator : projects.SaveCharacter(project, narrator);
        var take = new VoiceTake(Guid.NewGuid().ToString("N"), Persona: null, description, Words, IsUsed: true) { Seed = Seed };
        audio.SaveTake(project, saved.Id, take.Id, recording());
        projects.SaveCharacter(project, Takes.Add(saved, take));
        return true;
    }
}
