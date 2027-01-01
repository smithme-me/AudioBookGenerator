using AudioBookGenerator.Core.Voices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>One axis of the voice chart, and its slider.</summary>
public sealed partial class VoiceFacetViewModel : ObservableObject
{
    /// <summary>The highest level, in the type that a slider needs.</summary>
    public const double SliderEnd = VoiceFacet.Highest;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Words), nameof(Tip))]
    private int _level = VoiceFacet.Middle;

    internal VoiceFacetViewModel(VoiceFacet facet) => Facet = facet;

    public static int MiddleLevel => VoiceFacet.Middle;

    public static int HighestLevel => VoiceFacet.Highest;

    public string Name => Facet.Quality.ToString();

    public string Low => Facet.Low;

    public string High => Facet.High;

    public string Words => Facet.Words[Math.Clamp(Level, 0, VoiceFacet.Highest)];

    /// <summary>For the slider.</summary>
    public string Tip => Level == VoiceFacet.Middle ? "In the middle, so not in the description" : Words;

    internal VoiceFacet Facet { get; }
}
