namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The part of the slider with the characters of one level.</summary>
/// <param name="Level">From 1 for a one-off to 4 for a main character.</param>
/// <param name="First">The lowest step.</param>
/// <param name="Last">The highest step.</param>
public sealed record SpeakerZone(int Level, int First, int Last)
{
    public string Name => NameOf(Level);

    internal static string NameOf(int level) => level switch
    {
        1 => "One-off",
        2 => "Minor",
        3 => "Side",
        4 => "Main",
        _ => "",
    };
}
