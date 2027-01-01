using System.Globalization;
using AudioBookGenerator.Core.Voices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>One number of the voice, with a slider.</summary>
public sealed class VoiceDialViewModel : ObservableObject
{
    private readonly VoiceDial _dial;
    private readonly VoiceSettingsViewModel _owner;

    internal VoiceDialViewModel(VoiceDial dial, VoiceSettingsViewModel owner)
    {
        _dial = dial;
        _owner = owner;
    }

    public string Label => _dial.Label;

    public string Meaning => _dial.Meaning;

    public int Minimum => _dial.Minimum;

    public int Maximum => _dial.Maximum;

    public int Step => _dial.Step;

    public int Value
    {
        get => _dial.Get(_owner.Current);
        set => _owner.Change(_dial.Set(_owner.Current, Math.Clamp(value, Minimum, Maximum)));
    }

    public string ValueText => TextOf(_dial, Value);

    internal static string TextOf(VoiceDial dial, int value) => dial.Unit switch
    {
        VoiceUnit.Percent => $"{value.ToString(CultureInfo.CurrentCulture)}%",
        VoiceUnit.Milliseconds => $"{(value / 1000.0).ToString("0.00", CultureInfo.CurrentCulture)} s",
        _ => $"{value.ToString(CultureInfo.CurrentCulture)} letters",
    };

    internal void Refresh()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(ValueText));
    }
}
