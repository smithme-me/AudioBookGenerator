using System.Globalization;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Casting;

/// <summary>A character that the books name, with a check mark for the next profiles.</summary>
public sealed partial class CastRowViewModel(CastName character, bool hasProfile) : ObservableObject
{
    [ObservableProperty]
    private bool _isChecked;

    internal CastName Character { get; } = character;

    public string Name => Character.Name;

    public bool IsAnimal => Character.IsAnimal;

    public bool HasProfile { get; } = hasProfile;

    /// <summary>The other words that mean this character in the books.</summary>
    public string OtherNames => string.Join(", ", Character.Keys.Concat(Character.Titles).Where(n => n != Name));

    /// <summary>For a list of characters to choose from.</summary>
    internal ChoiceItem Choice => new(Name, OtherNames.Length == 0 ? Uses : $"{OtherNames} \u00b7 {Uses}");

    public string Uses => Character.Count.ToString("N0", CultureInfo.CurrentCulture) + (Character.Count == 1 ? " time" : " times");
}
