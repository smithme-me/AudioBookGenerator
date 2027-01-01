using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>The settings of a voice in the audiobook, in the order of the page.</summary>
public static class VoiceDials
{
    public static IReadOnlyList<VoiceDial> All { get; } =
    [
        // The app stretches the finished sound, which is not natural far from 100%.
        new("Pace", "The speed of the speech. The pitch stays the same.", VoiceUnit.Percent, 70, 130, 5)
        {
            Get = s => s.Pace,
            Set = (s, v) => s with { Pace = v },
        },
        new("Volume", "How loud the voice is beside the other voices", VoiceUnit.Percent, 50, 150, 5)
        {
            Get = s => s.Volume,
            Set = (s, v) => s with { Volume = v },
        },
        new("Pause after a line", "The silence before the next speaker in the same paragraph", VoiceUnit.Milliseconds, 0, 3000, 50)
        {
            Get = s => s.PauseAfterLine,
            Set = (s, v) => s with { PauseAfterLine = v },
        },
        new("After a paragraph", "The silence after the last line of a paragraph", VoiceUnit.Milliseconds, 0, 3000, 50)
        {
            Get = s => s.PauseAfterParagraph,
            Set = (s, v) => s with { PauseAfterParagraph = v },
        },
        new("After a title", "The silence after the title of a chapter that this voice tells", VoiceUnit.Milliseconds, 0, 5000, 50)
        {
            Get = s => s.PauseAfterTitle,
            Set = (s, v) => s with { PauseAfterTitle = v },
        },
        new("Longest piece", "A longer line is spoken in pieces. The voice can change in a long piece.", VoiceUnit.Letters, 100, 400, 50)
        {
            Get = s => s.LongestPiece,
            Set = (s, v) => s with { LongestPiece = v },
        },
        new("Between pieces", "The silence between two pieces of a long line", VoiceUnit.Milliseconds, 0, 3000, 50)
        {
            Get = s => s.PauseInLine,
            Set = (s, v) => s with { PauseInLine = v },
        },
    ];

    /// <summary>The ones that Qwen3-TTS accepts. It refuses a line in another language.</summary>
    public static IReadOnlyList<string> Languages { get; } =
    [
        VoiceSettings.AnyLanguage, "Chinese", "English", "French", "German", "Italian", "Japanese", "Korean", "Portuguese", "Russian", "Spanish",
    ];

    /// <summary>The speech model needs the words of a sample to copy its style, and an imported one can be without them.</summary>
    public static bool CanCopyStyle(VoiceTake take) => !string.IsNullOrWhiteSpace(take.Text);

    /// <summary>The settings of the sample, or the standard ones, inside the limits.</summary>
    public static VoiceSettings Of(VoiceTake take)
    {
        VoiceSettings settings = take.Settings ?? new VoiceSettings();
        foreach (VoiceDial dial in All)
        {
            settings = dial.Set(settings, Math.Clamp(dial.Get(settings), dial.Minimum, dial.Maximum));
        }

        if (!CanCopyStyle(take))
        {
            settings = settings with { CopiesStyle = false };
        }

        return Languages.Contains(settings.Language) ? settings : settings with { Language = VoiceSettings.AnyLanguage };
    }
}
