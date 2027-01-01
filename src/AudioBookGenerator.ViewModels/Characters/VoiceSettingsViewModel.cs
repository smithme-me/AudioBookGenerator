using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A draft of how a sample speaks in the audiobook. The sample itself keeps its settings.</summary>
public sealed partial class VoiceSettingsViewModel : ObservableObject
{
    private readonly Action _changed;

    internal VoiceSettingsViewModel(Action changed)
    {
        _changed = changed;
        Dials = [.. VoiceDials.All.Select(d => new VoiceDialViewModel(d, this))];
    }

    public bool IsOpen => TakeId is not null;

    /// <summary>The name of the sample. The last one stays while the drawer slides shut.</summary>
    public string Title { get; private set; } = "";

    public IReadOnlyList<VoiceDialViewModel> Dials { get; }

    public IReadOnlyList<string> Languages { get; } = VoiceDials.Languages;

    /// <summary>A list that closes gives null, which changes nothing.</summary>
    [AllowNull]
    public string Language
    {
        get => Current.Language;
        set
        {
            if (value is not null)
            {
                Change(Current with { Language = value });
            }
        }
    }

    /// <summary>Off: the model takes only the voice from the sample, and the style from the text.</summary>
    public bool CopiesStyle
    {
        get => Current.CopiesStyle;
        set => Change(Current with { CopiesStyle = value });
    }

    /// <summary>False for an imported sample without its words.</summary>
    public bool CanCopyStyle { get; private set; } = true;

    internal string? TakeId { get; private set; }

    internal VoiceSettings Current { get; private set; } = new();

    internal void Open(VoiceTake take, string title)
    {
        TakeId = take.Id;
        Title = title;
        CanCopyStyle = VoiceDials.CanCopyStyle(take);
        Current = VoiceDials.Of(take);
        Refresh();
    }

    /// <summary>The number of a sample changes when an older one goes. Null closes the drawer: the sample itself is gone.</summary>
    internal void Follow(string? title)
    {
        if (title is null)
        {
            Close();
        }
        else
        {
            Title = title;
            OnPropertyChanged(nameof(Title));
        }
    }

    internal void Change(VoiceSettings settings)
    {
        if (IsOpen && settings != Current)
        {
            Current = settings;
            Refresh();
        }
    }

    /// <summary>What is not standard, such as "Pace 85%, English". Empty when all is.</summary>
    internal static string Describe(VoiceTake take)
    {
        VoiceSettings settings = VoiceDials.Of(take);
        var standard = new VoiceSettings();

        List<string> changes = [.. VoiceDials.All
            .Where(d => d.Get(settings) != d.Get(standard))
            .Select(d => $"{d.Label} {VoiceDialViewModel.TextOf(d, d.Get(settings))}")];

        if (settings.Language != standard.Language)
        {
            changes.Add(settings.Language);
        }

        if (!settings.CopiesStyle)
        {
            changes.Add("Voice only");
        }

        return string.Join(", ", changes);
    }

    [RelayCommand]
    private void Close()
    {
        TakeId = null;
        Refresh();
    }

    [RelayCommand]
    private void Reset() => Change(new VoiceSettings { CopiesStyle = CanCopyStyle });

    private void Refresh()
    {
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(CopiesStyle));
        OnPropertyChanged(nameof(CanCopyStyle));
        foreach (VoiceDialViewModel dial in Dials)
        {
            dial.Refresh();
        }

        _changed();
    }
}
