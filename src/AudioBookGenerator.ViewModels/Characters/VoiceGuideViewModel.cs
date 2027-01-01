using System.Globalization;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>The form with the parts of a voice. <c>change</c> gets them after each change of the user.</summary>
public sealed partial class VoiceGuideViewModel : ObservableObject
{
    private const string Any = "Any";
    private const string NoVoice = "No voice";
    private const int OldestAge = 999;

    private readonly Action<VoiceTraits> _change;
    private bool _isShowing;

    [ObservableProperty]
    private string _speaker = nameof(VoiceKind.Person);

    [ObservableProperty]
    private string _gender = Any;

    /// <summary>A text that is no age counts as no age.</summary>
    [ObservableProperty]
    private string? _age = "";

    [ObservableProperty]
    private string _mood = Any;

    [ObservableProperty]
    private string? _accent = "";

    [ObservableProperty]
    private string? _details = "";

    internal VoiceGuideViewModel(Action<VoiceTraits> change)
    {
        _change = change;
        PropertyChanged += (_, _) => Follow();
        foreach (VoiceFacetViewModel facet in Facets)
        {
            facet.PropertyChanged += (_, e) => FollowLevel(e.PropertyName);
        }
    }

    public static int LongestAccent => VoiceWriter.LongestAccent;

    public static int LongestDetails => VoiceWriter.LongestDetails;

    // Static, as the two lists below: with other rows for each character, a list control can write the value of the last character into this one.
    public static IReadOnlyList<string> Speakers { get; } =
        [nameof(VoiceKind.Person), nameof(VoiceKind.Machine), nameof(VoiceKind.Creature), NoVoice];

    public static IReadOnlyList<string> Genders { get; } = [Any, .. Enum.GetNames<VoiceGender>().Where(g => g != Any)];

    public static IReadOnlyList<string> Moods { get; } = [Any, .. VoiceWriter.Moods];

    public IReadOnlyList<VoiceFacetViewModel> Facets { get; } = [.. VoiceFacet.All.Select(f => new VoiceFacetViewModel(f))];

    /// <summary>Takes the saved parts without a new save.</summary>
    internal void Show(VoiceTraits traits)
    {
        _isShowing = true;
        Speaker = traits.Kind == VoiceKind.None ? NoVoice : traits.Kind.ToString();
        Gender = traits.Gender.ToString();
        Age = traits.Age?.ToString(CultureInfo.InvariantCulture) ?? "";
        Mood = Moods.Contains(traits.Mood) ? traits.Mood : Any;
        Accent = traits.Accent;
        Details = traits.Details;
        foreach (VoiceFacetViewModel facet in Facets)
        {
            facet.Level = facet.Facet.LevelIn(traits);
        }

        _isShowing = false;
    }

    [RelayCommand]
    private void Clear()
    {
        var empty = new VoiceTraits();
        Show(empty);
        _change(empty);
    }

    private void FollowLevel(string? property)
    {
        if (property == nameof(VoiceFacetViewModel.Level))
        {
            Follow();
        }
    }

    private void Follow()
    {
        if (!_isShowing)
        {
            _change(Traits());
        }
    }

    private VoiceTraits Traits()
    {
        bool hasAge = int.TryParse(Age, NumberStyles.None, CultureInfo.InvariantCulture, out int age) && age is > 0 and <= OldestAge;
        return new VoiceTraits
        {
            Kind = Enum.TryParse(Speaker, out VoiceKind kind) ? kind : VoiceKind.None,
            Gender = Enum.TryParse(Gender, out VoiceGender gender) ? gender : VoiceGender.Any,
            Age = hasAge ? age : null,
            Levels = Facets.ToDictionary(f => f.Facet.Quality, f => f.Level),
            Accent = Accent ?? "",
            Mood = Mood == Any ? "" : Mood,
            Details = Details ?? "",
        };
    }
}
