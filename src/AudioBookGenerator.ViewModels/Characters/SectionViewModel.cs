using AudioBookGenerator.Core.Characters;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A part of the profile. The title is empty when the tab of the part says it.</summary>
public sealed class SectionViewModel
{
    internal SectionViewModel(FieldSection section, string title, IReadOnlyList<FieldViewModel> fields)
    {
        Section = section;
        Title = title;
        Fields = fields;
    }

    internal FieldSection Section { get; }

    public string Title { get; }

    public IReadOnlyList<FieldViewModel> Fields { get; }
}
