using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>The dialog in which the user marks the best part of a recording, and types its words.</summary>
public sealed partial class SampleImportViewModel : ObservableObject
{
    private readonly Recording _recording;
    private readonly Action<byte[]> _play;
    private readonly Action _stop;

    private SampleRange _range;

    /// <summary>What the marked part says. Can be empty.</summary>
    [ObservableProperty]
    private string? _words = "";

    [ObservableProperty]
    private string? _error;

    /// <param name="name">The name of the file.</param>
    /// <param name="recording">The sound of the file.</param>
    /// <param name="play">Gets a WAV file; throws <see cref="DataException"/> when it cannot play it.</param>
    /// <param name="stop">Ends the sound.</param>
    public SampleImportViewModel(string name, Recording recording, Action<byte[]> play, Action stop)
    {
        Name = name;
        _recording = recording;
        _play = play;
        _stop = stop;
        _range = recording.FirstRange;
    }

    public event EventHandler? RequestClose;

    public string Name { get; }

    /// <summary>The level of each small part of the recording, from 0 to 1.</summary>
    public IReadOnlyList<float> Peaks => _recording.Peaks;

    /// <summary>In seconds, as the start and the end of the marked part.</summary>
    public double Length => _range.Length;

    public double Start
    {
        get => _range.Start;
        set => Change(_range.WithStart(value));
    }

    public double End
    {
        get => _range.End;
        set => Change(_range.WithEnd(value));
    }

    /// <summary>A text that is no time changes nothing.</summary>
    [AllowNull]
    public string StartText
    {
        get => TextOf(Start);
        set
        {
            if (value != StartText)
            {
                Change(SoundTime.Parse(value) is { } start ? _range.WithStart(start) : _range);
            }
        }
    }

    [AllowNull]
    public string EndText
    {
        get => TextOf(End);
        set
        {
            if (value != EndText)
            {
                Change(SoundTime.Parse(value) is { } end ? _range.WithEnd(end) : _range);
            }
        }
    }

    public string PartText => string.Create(CultureInfo.CurrentCulture, $"{End - Start:0.0} seconds");

    public static string Limits { get; } = $"Mark {SampleRange.Shortest} to {SampleRange.Longest} seconds of one voice, without music.";

    /// <summary>Null when the dialog shows the whole file.</summary>
    public string? Notice => _recording.IsCut ? $"The file is longer. This is its first part of {Recording.Longest.TotalMinutes} minutes." : null;

    /// <summary>The WAV file of the sample. Null until the user confirms.</summary>
    public byte[]? Result { get; private set; }

    public static string TextOf(double seconds) => SoundTime.Format(seconds);

    /// <summary>Moves the marked part, which keeps its length.</summary>
    public void MoveTo(double start) => Change(_range.MovedTo(start));

    private void Change(SampleRange range)
    {
        _range = range;
        OnPropertyChanged(nameof(Start));
        OnPropertyChanged(nameof(End));
        OnPropertyChanged(nameof(StartText));
        OnPropertyChanged(nameof(EndText));
        OnPropertyChanged(nameof(PartText));
    }

    [RelayCommand]
    private void Play()
    {
        Error = null;
        try
        {
            _play(_recording.Cut(_range));
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private void StopSound() => _stop();

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        Error = null;
        SampleRange range = _range;
        try
        {
            Result = await Task.Run(() => _recording.ToSample(range));
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, EventArgs.Empty);
}
