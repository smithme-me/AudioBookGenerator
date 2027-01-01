using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The boxes for a new API key and its name. The app keeps only the name.</summary>
/// <param name="usedName">The name of the key that the provider uses now; empty for the default key.</param>
/// <param name="save">Gets the name and the key. False when that did not work: the boxes then stay.</param>
public sealed partial class ApiKeyViewModel(Func<string> usedName, Func<string, string, Task<bool>> save) : ObservableObject
{
    /// <summary>Empty to use a key that is already saved with the name.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string? _text;

    /// <summary>Empty for the default key.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string? _name;

    [ObservableProperty]
    private bool _isOpen;

    private string TypedName => Name?.Trim() ?? "";

    internal void Close()
    {
        Text = null;
        IsOpen = false;
    }

    /// <summary>Saves the key. Without a key, it only looks for one with that name.</summary>
    /// <returns>What is wrong; null when the provider can use the key.</returns>
    internal static async Task<string?> StoreAsync(IModelKeys keys, string provider, string name, string key)
    {
        if (name.Length > 0 && !KeyNames.IsValid(name))
        {
            return "A key name can have only lowercase letters, digits and the characters . _ - and at most 64 of them.";
        }

        try
        {
            if (key.Length > 0)
            {
                await keys.SaveKeyAsync(provider, name, key, CancellationToken.None);
                return null;
            }

            // A server of the user can work without a key.
            bool needsKey = name.Length > 0 || !ModelProvider.IsOwnServer(provider);
            return needsKey && !await HasKeyAsync(keys, provider, name)
                ? $"There is no saved key with this name for {provider}. Paste the key too."
                : null;
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            return Errors.Describe(ex);
        }
    }

    private static async Task<bool> HasKeyAsync(IModelKeys keys, string provider, string name)
    {
        var names = new Dictionary<string, string> { [provider] = name };
        return (await keys.GetProvidersAsync(names, CancellationToken.None)).Any(p => p.Id == provider && p.HasKey);
    }

    [RelayCommand]
    private void Toggle()
    {
        Text = null;
        Name = usedName();
        IsOpen = !IsOpen;
    }

    private bool CanSave() => !string.IsNullOrWhiteSpace(Text) || TypedName != usedName();

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (await save(TypedName, Text?.Trim() ?? ""))
        {
            Close();
        }
    }
}
