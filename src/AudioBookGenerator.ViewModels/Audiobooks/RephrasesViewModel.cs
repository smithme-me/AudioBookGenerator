using System.Collections.ObjectModel;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>The drawer with the words that the voices of a project say in another spelling. A change is saved at once.</summary>
public sealed partial class RephrasesViewModel : ObservableObject
{
    private readonly IProjectStore _store;
    private string? _project;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string? _error;

    /// <summary>False when the file cannot be read: a save would then replace what is in it.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand))]
    private bool _canAdd;

    internal RephrasesViewModel(IProjectStore store) => _store = store;

    public ObservableCollection<RephraseViewModel> Rows { get; } = [];

    internal void Open(string? project)
    {
        _project = project;
        if (IsOpen)
        {
            Load();
        }
    }

    [RelayCommand]
    private void Toggle()
    {
        IsOpen = !IsOpen;
        if (IsOpen)
        {
            Load();
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void Add() => Rows.Add(new RephraseViewModel("", "", Save));

    [RelayCommand]
    private void Delete(RephraseViewModel row)
    {
        Rows.Remove(row);
        Save();
    }

    private void Load()
    {
        Rows.Clear();
        CanAdd = false;
        Try(project =>
        {
            foreach (Rephrase rephrase in _store.GetRephrases(project))
            {
                Rows.Add(new RephraseViewModel(rephrase.Text, rephrase.Spoken, Save));
            }

            CanAdd = true;
        });
    }

    private void Save() => Try(project =>
    {
        IEnumerable<Rephrase> rephrases = Rows.Where(r => r.IsComplete).Select(r => new Rephrase(r.Text, r.Spoken));
        _store.SaveRephrases(project, [.. rephrases]);
    });

    private void Try(Action<string> action)
    {
        Error = null;
        if (_project is not { } project)
        {
            return;
        }

        try
        {
            action(project);
        }
        catch (DataException ex)
        {
            Error = ex.Message;
        }
    }
}
