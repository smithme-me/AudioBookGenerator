using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels;

/// <summary>How much the text model thinks for one job.</summary>
public sealed class ThinkingViewModel : ObservableObject
{
    private readonly Action _save;

    internal ThinkingViewModel(ModelJob job, ThinkingLevel level, Action save)
    {
        Job = job;
        Level = Enum.IsDefined(level) ? level : ThinkingLevel.ModelDefault;
        _save = save;
    }

    public string Title => Job switch
    {
        ModelJob.FindCharacters => "Find characters",
        ModelJob.ReadAboutCharacter => "Read about a character",
        ModelJob.ReadEveryWord => "Read every word",
        ModelJob.WriteProfile => "Write a profile",
        ModelJob.FindSpeakers => "Find who speaks",
        _ => "Test the model",
    };

    /// <summary>In the order of <see cref="ThinkingLevel"/>, so <see cref="Index"/> is the enum value.</summary>
    public IReadOnlyList<string> Levels { get; } = ["Model default", "Minimal", "Low", "Medium", "High"];

    public int Index
    {
        get => (int)Level;
        set
        {
            var level = (ThinkingLevel)value;
            if (Enum.IsDefined(level) && level != Level)
            {
                Level = level;
                _save();
                OnPropertyChanged();
            }
        }
    }

    internal ModelJob Job { get; }

    internal ThinkingLevel Level { get; private set; }
}
