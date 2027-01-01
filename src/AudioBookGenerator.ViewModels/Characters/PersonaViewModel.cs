using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A persona in the tree, below its character. It keeps its node, and so its selection, when it gets another name.</summary>
public sealed partial class PersonaViewModel : ObservableObject, ICastNode
{
    [ObservableProperty]
    private string _name;

    internal PersonaViewModel(CharacterViewModel profile, string name)
    {
        Profile = profile;
        _name = name;
    }

    public CharacterViewModel Profile { get; }

    /// <summary>Only for a sample of its own. A persona without one speaks with the voice of its character.</summary>
    public bool HasSample => Profile.HasSampleOf(Name);

    internal void ShowSample() => OnPropertyChanged(nameof(HasSample));

    [RelayCommand]
    private Task RenameAsync() => Profile.RenamePersonaAsync(this);

    [RelayCommand]
    private Task DeleteAsync() => Profile.DeletePersonaAsync(this);
}
