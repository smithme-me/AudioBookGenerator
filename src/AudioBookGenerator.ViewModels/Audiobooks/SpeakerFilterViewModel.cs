using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>Which speakers have a line in the graph. The boxes decide; the slider checks many of them in one step.</summary>
public sealed partial class SpeakerFilterViewModel : ObservableObject
{
    private readonly Action _changed;
    private SpeakerViewModel[] _all = [];

    /// <summary>From the one-offs to the main characters, and in each level from few uses to many. So each step changes a line.</summary>
    private (int Level, int Uses)[] _steps = [];

    /// <summary>Null until the books have their lists of characters.</summary>
    private (int Level, int Uses)? _lowest;

    /// <summary>Null for no upper limit.</summary>
    private (int Level, int Uses)? _highest;

    private bool _isShowingState;

    /// <summary>Searches the lists. The graph keeps its lines.</summary>
    [ObservableProperty]
    private string _searchText = "";

    internal SpeakerFilterViewModel(Action changed)
    {
        _changed = changed;
        Voiced = new SpeakerGroupViewModel("With a voice", OnChanged);
        Voiceless = new SpeakerGroupViewModel("Without a voice", OnChanged);
    }

    public SpeakerGroupViewModel Voiced { get; }

    public SpeakerGroupViewModel Voiceless { get; }

    public string Label
    {
        get
        {
            int shown = _all.Count(s => s.IsShown);
            return shown == _all.Length ? "All speakers" : $"{shown} of {_all.Length} speakers";
        }
    }

    public bool HasSteps => _steps.Length > 1;

    public double LastStep => Math.Max(0, _steps.Length - 1);

    /// <summary>
    /// The left handle of the slider. The characters between the two handles show, and the others do not, with a voice or
    /// without one. A handle that meets the other one takes it along.
    /// </summary>
    public double From
    {
        get => _lowest is { } lowest ? Math.Min(LastStep, _steps.Count(s => s.CompareTo(lowest) < 0)) : 0;
        set => Move(value, From, step => (step, Math.Max(step, (int)To)));
    }

    /// <summary>The right handle of the slider.</summary>
    public double To
    {
        get => _highest is { } highest ? Math.Max(0, _steps.Count(s => s.CompareTo(highest) <= 0) - 1) : LastStep;
        set => Move(value, To, step => (Math.Min(step, (int)From), step));
    }

    public string RangeLabel
    {
        get
        {
            if (!HasSteps)
            {
                return "";
            }

            (int level, int uses) = _steps[(int)From];
            (int topLevel, int topUses) = _steps[(int)To];
            string first = SpeakerZone.NameOf(level);
            if (_highest is null)
            {
                return $"{first} ({TextOf(uses)} times) or higher";
            }

            return level == topLevel
                ? $"{first} ({TextOf(uses)} to {TextOf(topUses)} times)"
                : $"{first} ({TextOf(uses)}) to {SpeakerZone.NameOf(topLevel)} ({TextOf(topUses)} times)";
        }
    }

    /// <summary>What the parts of the slider mean, from the left.</summary>
    public IReadOnlyList<SpeakerZone> Zones { get; private set; } = [];

    partial void OnSearchTextChanged(string value) => ShowGroups();

    [RelayCommand]
    private void ShowAll()
    {
        foreach (SpeakerViewModel speaker in _all)
        {
            speaker.Set(isShown: true);
        }

        _lowest = _steps.Length > 0 ? _steps[0] : null;
        _highest = null;
        OnChanged();
    }

    /// <summary>Only the characters of this level.</summary>
    [RelayCommand]
    private void ShowZone(SpeakerZone zone) => SetRange(zone.First, zone.Last);

    internal IReadOnlyList<LaneViewModel> GetShown() => [.. _all.Where(s => s.IsShown).Select(s => s.Lane)];

    internal void Forget()
    {
        _all = [];
        _lowest = null;
        _highest = null;
        SearchText = "";
    }

    internal void Show(IReadOnlyList<LaneViewModel> lanes)
    {
        _steps = [.. lanes.Where(l => l.Uses is not null).Select(StepOf).Distinct().Order()];
        IEnumerable<IGrouping<int, int>> places = _steps.Select((s, i) => (s.Level, Place: i)).GroupBy(s => s.Level, s => s.Place);
        Zones = [.. places.Select(p => new SpeakerZone(p.Key, p.Min(), p.Max()))];

        // A series can name hundreds of characters, so at first only the voices and the most important level show.
        _lowest ??= Zones.Count == 0 ? null : _steps[Zones[^1].First];
        var known = _all.DistinctBy(s => s.Lane.Name).ToDictionary(s => s.Lane.Name, StringComparer.Ordinal);
        _all = [.. lanes.Select(l => SpeakerOf(l, known.GetValueOrDefault(l.Name)))];
        ShowGroups();
        ShowState();
    }

    /// <summary>The same object while nothing changed, so that the open list keeps its rows.</summary>
    private SpeakerViewModel SpeakerOf(LaneViewModel lane, SpeakerViewModel? known)
    {
        if (known?.Lane == lane)
        {
            return known;
        }

        // A hidden character that gets a voice or a chapter shows, because the user just worked on it.
        bool isNowInUse = lane.IsInUse && known?.Lane.IsInUse != true;
        bool isShown = known?.IsShown ?? (lane.Uses is null || IsInRange(lane));
        return new SpeakerViewModel(lane, isNowInUse || isShown, OnChanged);
    }

    private static (int Level, int Uses) StepOf(LaneViewModel lane) => (lane.Level, lane.Uses ?? 0);

    private static string TextOf(int uses) => uses.ToString("N0", CultureInfo.CurrentCulture);

    private bool IsInRange(LaneViewModel lane)
    {
        (int, int) step = StepOf(lane);
        return _lowest is { } lowest && step.CompareTo(lowest) >= 0 && step.CompareTo(_highest ?? (int.MaxValue, int.MaxValue)) <= 0;
    }

    private void Move(double value, double before, Func<int, (int From, int To)> rangeOf)
    {
        int step = (int)Math.Round(value);
        if (_isShowingState || step == (int)before)
        {
            return;
        }

        if (step >= 0 && step < _steps.Length)
        {
            (int from, int to) = rangeOf(step);
            SetRange(from, to);
        }
    }

    private void SetRange(int from, int to)
    {
        _lowest = _steps[from];
        _highest = to == _steps.Length - 1 ? null : _steps[to];
        foreach (SpeakerViewModel speaker in _all.Where(s => s.Lane.Uses is not null))
        {
            speaker.Set(IsInRange(speaker.Lane));
        }

        OnChanged();
    }

    private void OnChanged()
    {
        ShowState();
        _changed();
    }

    private void ShowState()
    {
        Voiced.ShowCheck();
        Voiceless.ShowCheck();
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(Zones));
        OnPropertyChanged(nameof(RangeLabel));

        // A slider cuts a place that is after its end, and writes that back, which is no choice of the user.
        _isShowingState = true;
        ShowHandles();
        OnPropertyChanged(nameof(LastStep));
        ShowHandles();
        _isShowingState = false;
    }

    private void ShowHandles()
    {
        OnPropertyChanged(nameof(From));
        OnPropertyChanged(nameof(To));
    }

    private void ShowGroups()
    {
        SpeakerViewModel[] found = [.. _all.Where(s => IsFound(s.Lane.Name) || IsFound(s.Lane.OtherNames))];
        Voiced.Show([.. found.Where(s => s.Lane.HasVoice)]);
        Voiceless.Show([.. found.Where(s => !s.Lane.HasVoice)]);
    }

    private bool IsFound(string names) => names.Contains(SearchText.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
