using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>Another character, with a check mark when it takes part in an event.</summary>
public sealed class PersonViewModel : ObservableObject
{
    private readonly Action<string, bool> _change;
    private bool _isChecked;

    internal PersonViewModel(string name, bool isChecked, Action<string, bool> change)
    {
        Name = name;
        _isChecked = isChecked;
        _change = change;
    }

    public string Name { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value))
            {
                _change(Name, value);
            }
        }
    }
}
