using System.Collections.ObjectModel;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels;

/// <summary>A provider of models in the settings.</summary>
public sealed partial class ProviderViewModel(string id) : ObservableObject
{
    /// <summary>True until the list of the keys says something else.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    private bool _hasKey = true;

    public string Id { get; } = id;

    /// <summary>A server of the user has an address and needs no key.</summary>
    public bool IsOwnServer => ModelProvider.IsOwnServer(Id);

    public string Label => HasKey || IsOwnServer ? Id : $"{Id} (no key)";

    /// <summary>What the user must do first; null when the provider is ready.</summary>
    internal string? Missing =>
        HasKey || IsOwnServer ? null : $"There is no key for {Id} on this computer. Press the key button to add one.";

    /// <summary>Keeps the rows that are there: the list control would lose its selection.</summary>
    internal static void Fill(ObservableCollection<ProviderViewModel> rows, IReadOnlyList<ModelProvider> found)
    {
        for (int i = 0; i < found.Count; i++)
        {
            ProviderViewModel? row = rows.FirstOrDefault(p => p.Id == found[i].Id);
            if (row is null)
            {
                row = new ProviderViewModel(found[i].Id);
                rows.Insert(Math.Min(i, rows.Count), row);
            }

            row.HasKey = found[i].HasKey;
        }
    }
}
