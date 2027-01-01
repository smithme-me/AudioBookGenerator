using AudioBookGenerator.Data;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>What a profile needs from the page around it.</summary>
internal interface ICastPage
{
    /// <summary>All characters of the project, as they are now.</summary>
    IReadOnlyList<Character> Characters { get; }

    /// <summary>Selects a node of the tree, and shows its profile.</summary>
    void Select(ICastNode node);

    /// <summary>Tells the tree that another node is selected now.</summary>
    void ShowSelection();

    /// <summary>Deletes the character, after a question.</summary>
    Task DeleteAsync(CharacterViewModel row);

    /// <summary>Gives the profile as it is saved, or null when that failed.</summary>
    Character? Save(string project, Character character);

    /// <summary>Takes the new name to the events, which know a character by its name.</summary>
    void FollowName(string before, string after);
}
