using System.Collections.ObjectModel;
using System.ComponentModel;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Books;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Casting;

/// <summary>The characters that the checked books name. The user checks the ones that get a profile.</summary>
public sealed partial class CastViewModel : ObservableObject
{
    /// <summary>The model needs minutes for each character, and a book can name a hundred.</summary>
    private const int CheckedAtFirst = 10;

    private bool _isSetting;

    /// <summary>The row that the list marks.</summary>
    [ObservableProperty]
    private CastRowViewModel? _selected;

    internal CastViewModel()
    {
    }

    public ObservableCollection<CastRowViewModel> Rows { get; } = [];

    public bool IsEmpty => Rows.Count == 0;

    /// <summary>For all characters. Null when only some of them are checked. The next click then checks all of them.</summary>
    public bool? IsChecked
    {
        get => Checks.Of(GetChecked().Count, Rows.Count);
        set
        {
            bool isChecked = IsChecked is null || value == true;
            SetChecks(_ => isChecked);
        }
    }

    public string Label => $"{GetChecked().Count} of {(Rows.Count == 1 ? "1 character" : $"{Rows.Count} characters")}";

    internal IReadOnlyList<CastName> GetChecked() => [.. Rows.Where(r => r.IsChecked).Select(r => r.Character)];

    /// <summary>
    /// Checks the most used characters that have no profile yet. A character that was in the list keeps its check, until it gets
    /// its profile.
    /// </summary>
    internal void Show(IReadOnlyList<CastName> cast, IReadOnlyList<Character> characters)
    {
        string? selected = Selected?.Name;
        var before = Rows.DistinctBy(r => r.Name).ToDictionary(r => (r.Name, r.HasProfile), r => r.IsChecked);
        Rows.Clear();
        string[] names = [.. cast.Select(c => c.Name)];
        foreach (CastName name in cast)
        {
            Rows.Add(new CastRowViewModel(name, Names.FindSaved(characters, name.Name, name.Keys, names) is not null));
        }

        foreach (CastRowViewModel row in Rows.Where(r => !r.HasProfile).Take(CheckedAtFirst))
        {
            row.IsChecked = true;
        }

        foreach (CastRowViewModel row in Rows)
        {
            row.IsChecked = before.GetValueOrDefault((row.Name, row.HasProfile), row.IsChecked);
            row.PropertyChanged += OnRowChanged;
        }

        Selected = Rows.FirstOrDefault(r => r.Name == selected);
        OnPropertyChanged(nameof(IsEmpty));
        ShowChecks();
    }

    /// <summary>
    /// Checks only these characters, and marks a single one. False when the list does not have all of them. A main name can be
    /// different without some of the books.
    /// </summary>
    internal bool Select(IReadOnlyList<string> names)
    {
        var found = new HashSet<CastRowViewModel>();
        foreach (string name in names)
        {
            // Two characters can have the same name.
            CastRowViewModel? row = Rows.FirstOrDefault(r => r.Name == name && !found.Contains(r))
                ?? Rows.FirstOrDefault(r => r.Character.Keys.Contains(name));

            if (row is not null)
            {
                found.Add(row);
            }
        }

        Selected = found.Count == 1 ? found.Single() : null;
        SetChecks(found.Contains);
        return found.Count == names.Count;
    }

    /// <summary>One notice for all rows.</summary>
    private void SetChecks(Func<CastRowViewModel, bool> isChecked)
    {
        _isSetting = true;
        foreach (CastRowViewModel row in Rows)
        {
            row.IsChecked = isChecked(row);
        }

        _isSetting = false;
        ShowChecks();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CastRowViewModel.IsChecked) && !_isSetting)
        {
            ShowChecks();
        }
    }

    private void ShowChecks()
    {
        OnPropertyChanged(nameof(IsChecked));
        OnPropertyChanged(nameof(Label));
    }
}
