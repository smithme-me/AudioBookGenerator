using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A node of the tree beside the profile: a character, or a persona below its character.</summary>
public interface ICastNode
{
    string Name { get; }

    /// <summary>The profile that shows for the node.</summary>
    CharacterViewModel Profile { get; }

    IAsyncRelayCommand DeleteCommand { get; }
}
