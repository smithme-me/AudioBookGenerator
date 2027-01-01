using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The type of the audio files. Without ffmpeg, which the user installs, the only choice is WAV.</summary>
public sealed partial class AudioFormatViewModel : ObservableObject
{
    private readonly AudioConverter _converter;
    private readonly Action _save;

    /// <summary>Null until the app has looked for it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChange), nameof(IsMissing))]
    private bool? _hasFfmpeg;

    internal AudioFormatViewModel(AudioFormat format, AudioConverter converter, Action save)
    {
        Format = Enum.IsDefined(format) ? format : AudioFormat.Wav;
        _converter = converter;
        _save = save;
    }

    /// <summary>In the order of <see cref="AudioFormat"/>, so <see cref="Index"/> is the enum value.</summary>
    public IReadOnlyList<string> Formats { get; } = [.. Enum.GetValues<AudioFormat>().Select(f => f.ToString().ToUpperInvariant())];

    public int Index
    {
        get => (int)Format;
        set
        {
            var format = (AudioFormat)value;
            if (Enum.IsDefined(format) && format != Format)
            {
                Format = format;
                _save();
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanChange));
            }
        }
    }

    /// <summary>Also true without ffmpeg while the choice needs it, so that the user can go back to WAV.</summary>
    public bool CanChange => HasFfmpeg == true || Format != AudioFormat.Wav;

    public bool IsMissing => HasFfmpeg == false;

    internal AudioFormat Format { get; private set; }

    /// <summary>At each look at the tab: the user can install ffmpeg while the app runs.</summary>
    [RelayCommand]
    private async Task LookAsync() => HasFfmpeg = await _converter.IsInstalledAsync(CancellationToken.None);
}
