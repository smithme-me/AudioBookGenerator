using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The voice that comes with the app.</summary>
public sealed class NarratorVoiceTests
{
    private const string Project = "The Lanterns";

    private static readonly byte[] s_recording = [1, 2, 3];

    private readonly FakeProjectStore _projects = new();
    private readonly FakeAudioStore _audio = new();
    private readonly NarratorVoice _voice;

    public NarratorVoiceTests()
    {
        _projects.CreateProject(Project);
        _voice = new NarratorVoice(_projects, _audio, () => s_recording);
    }

    private Character Narrator => Assert.Single(_projects.GetCharacters(Project));

    private bool Ensure() => _voice.Ensure(Project, _projects.GetCharacters(Project));

    [Fact]
    public void A_new_project_gets_the_narrator_with_the_recording()
    {
        Assert.True(Ensure());

        VoiceTake take = Assert.Single(Narrator.Voices);
        Assert.True(take.IsUsed);
        Assert.Equal(Narrator.Get(CharacterField.VoiceDescription), take.Description);
        Assert.Equal(s_recording, _audio.Takes[take.Id]);
    }

    [Fact]
    public void A_narrator_with_a_voice_stays_as_it_is()
    {
        Ensure();
        Character before = Narrator;

        Assert.False(Ensure());

        Assert.Same(before, Narrator);
        Assert.Single(_audio.Takes);
    }

    [Fact]
    public void A_narrator_without_a_sample_gets_the_voice_again()
    {
        Ensure();
        _projects.SaveCharacter(Project, Narrator with { Voices = [] });

        Assert.True(Ensure());

        Assert.Single(Narrator.Voices);
    }

    [Fact]
    public void A_voice_that_the_user_described_is_not_replaced()
    {
        _projects.SaveCharacter(Project, SampleBook.Character("Narrator", (CharacterField.VoiceDescription, "A deep voice.")));

        Assert.False(Ensure());

        Assert.Empty(Narrator.Voices);
    }
}
