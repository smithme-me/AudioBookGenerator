using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>A dialog in which the user chooses one line of a list that can be long.</summary>
public sealed partial class ChoiceViewModel(string title, string label, IReadOnlyList<ChoiceItem> items, string confirmText) : ObservableObject
{
    private readonly IReadOnlyList<ChoiceItem> _items = items;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Shown))]
    private string _filterText = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private ChoiceItem? _selected;

    public event EventHandler? RequestClose;

    public string Title { get; } = title;

    public string Label { get; } = label;

    public string ConfirmText { get; } = confirmText;

    public IReadOnlyList<ChoiceItem> Shown { get; private set; } = items;

    /// <summary>Null until the user confirms.</summary>
    public ChoiceItem? Result { get; private set; }

    private bool HasSelection => Selected is not null;

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void Confirm()
    {
        Result = Selected;
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, EventArgs.Empty);

    /// <summary>What the user does not see cannot be the answer.</summary>
    partial void OnFilterTextChanged(string value)
    {
        Shown = [.. _items.Where(i => Has(i.Name) || Has(i.Detail))];
        if (Selected is { } selected && !Shown.Contains(selected))
        {
            Selected = null;
        }
    }

    private bool Has(string text) => text.Contains(FilterText.Trim(), StringComparison.CurrentCultureIgnoreCase);
}
