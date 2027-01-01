using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>One text of the profile or of a persona, with the quotes from the book about it.</summary>
public sealed class FieldViewModel : ObservableObject
{
    private readonly FieldInfo _info;
    private readonly string? _persona;
    private readonly Action<CharacterField, string> _change;
    private string _text = "";

    internal FieldViewModel(FieldInfo info, Character character, string? persona, Action<CharacterField, string> change)
    {
        _info = info;
        _persona = persona;
        _change = change;
        Show(character);
    }

    public string Label => _info.Label;

    public string Meaning => _info.Meaning;

    public bool IsLong => _info.IsLong;

    /// <summary>In an empty box of a persona: the text that the persona gets from its character.</summary>
    public string Placeholder { get; private set; } = "";

    [AllowNull]
    public string Text
    {
        get => _text;
        set
        {
            if (SetProperty(ref _text, value ?? ""))
            {
                _change(_info.Field, _text);
            }
        }
    }

    public IReadOnlyList<FactViewModel> Facts { get; private set; } = [];

    public bool HasFacts => Facts.Count > 0;

    public string FactsLabel => Facts.Count == 1 ? "1 quote" : $"{Facts.Count} quotes";

    /// <summary>Takes the saved text without a new save. A text that did not change stays, with what the user types in it.</summary>
    internal void Show(Character character)
    {
        Persona? persona = Personas.Find(character, _persona);
        string shared = character.Get(_info.Field);
        SetProperty(ref _text, persona is null ? shared : persona.Fields.GetValueOrDefault(_info.Field, ""), nameof(Text));
        Placeholder = persona is null || shared.Length == 0 ? _info.Meaning : $"{character.Name}: {shared}";
        IEnumerable<Fact> facts = character.Facts.Where(f => f.Field == _info.Field);
        Facts = [.. facts.Where(f => persona?.Chapters.Contains(f.Chapter) ?? true).Select(f => new FactViewModel(f))];

        OnPropertyChanged(nameof(Placeholder));
        OnPropertyChanged(nameof(Facts));
        OnPropertyChanged(nameof(HasFacts));
        OnPropertyChanged(nameof(FactsLabel));
    }
}
