using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The choice of the server for one of the two speech models.</summary>
public sealed partial class SpeechServerViewModel : ObservableObject
{
    private readonly SpeechKind _kind;
    private readonly DataClients _data;
    private readonly Action _changed;
    private readonly Action _listServers;
    private readonly LatestRequest _findModels = new();
    private ProviderViewModel _provider;

    [ObservableProperty]
    private string? _message;

    /// <param name="kind">The model.</param>
    /// <param name="server">The saved choice.</param>
    /// <param name="data">For the providers, their models and their keys.</param>
    /// <param name="changed">Saves <see cref="Server"/>.</param>
    /// <param name="listServers">Asks TTS.ServerManager, and then calls <see cref="Show"/>.</param>
    internal SpeechServerViewModel(SpeechKind kind, SpeechServer server, DataClients data, Action changed, Action listServers)
    {
        _kind = kind;
        _data = data;
        _changed = changed;
        _listServers = listServers;
        Server = server;
        Names = server.Name.Length == 0 ? [] : [server.Name];
        Models = server.Model.Length == 0 ? [] : [server.Model];
        _provider = new ProviderViewModel(server.Provider);
        Providers = [_provider];
        Key = new ApiKeyViewModel(() => Server.KeyName, SaveKeyAsync);
    }

    internal SpeechServer Server { get; private set; }

    /// <summary>The servers of TTS.ServerManager that have the model.</summary>
    public ObservableCollection<string> Names { get; }

    public ObservableCollection<ProviderViewModel> Providers { get; }

    /// <summary>The list control sends null while its rows change; that is no choice of the user.</summary>
    [AllowNull]
    public ProviderViewModel Provider
    {
        get => _provider;
        set
        {
            if (value is not null && value != _provider)
            {
                _provider = value;
                Key.Close();
                Change(Server with { Provider = value.Id, Model = "" });
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProviderHint));
                Refresh();
            }
        }
    }

    /// <summary>Null for a server of the user.</summary>
    public string? ProviderHint =>
        Provider.IsOwnServer ? null : $"The text and the voice samples go to {Provider.Id}, which can ask money for each request.";

    /// <summary>The models of the provider that can do this job.</summary>
    public ObservableCollection<string> Models { get; }

    public ApiKeyViewModel Key { get; }

    /// <summary>One of <see cref="Names"/>, or a name that the user typed; empty lets the app choose.</summary>
    [AllowNull]
    public string Name
    {
        get => Server.Name;
        set => Change(Server with { Name = value?.Trim() ?? Server.Name });
    }

    /// <summary>One of <see cref="Models"/>, or a name that the user typed.</summary>
    [AllowNull]
    public string Model
    {
        get => Server.Model;
        set => Change(Server with { Model = value?.Trim() ?? Server.Model });
    }

    /// <summary>The check box. It stays when another provider hides it.</summary>
    public bool IsManaged
    {
        get => Server.IsManaged;
        set
        {
            if (value != IsManaged)
            {
                Key.Close();
                Change(Server with { IsManaged = value });
                Refresh();
            }
        }
    }

    public bool CanBeManaged => Server.CanBeManaged;

    public bool UsesManager => Server.UsesManager;

    public bool HasAddress => Provider.IsOwnServer && !UsesManager;

    [AllowNull]
    public string Address
    {
        get => Server.Address;
        set => Change(Server with { Address = value?.Trim() ?? "" });
    }

    internal void Show(IReadOnlyList<ListedServer> servers)
    {
        string[] names = [.. SpeechModels.Of(servers, _kind).Select(s => s.Name).Distinct()];
        Fill(Names, names, Name);
        Message = UsesManager ? MessageFor(names) : Message;
    }

    [RelayCommand]
    private async Task ListProvidersAsync()
    {
        try
        {
            ProviderViewModel.Fill(Providers, await _data.Speech.GetProvidersAsync(Server.KeyNames, CancellationToken.None));
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Message = Errors.Describe(ex);
            return;
        }

        if (!UsesManager)
        {
            await ListModelsAsync();
        }
    }

    /// <summary>Also picks a model when there is none.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ListModelsAsync()
    {
        Func<bool> isLatest = _findModels.Start();
        string? message = Provider.Missing;
        if (message is null)
        {
            try
            {
                IReadOnlyList<string> found = await _data.Speech.GetModelsAsync(Provider.Id, Address, Server.KeyName, CancellationToken.None);
                message = isLatest() ? ShowModels(found) : null;
            }
            catch (Exception ex) when (Errors.IsExpected(ex))
            {
                message = Errors.Describe(ex);
            }
        }

        Message = isLatest() && !UsesManager ? message : Message;
    }

    /// <returns>What is wrong; null when the model can do the job.</returns>
    private string? ShowModels(IReadOnlyList<string> found)
    {
        string[] usable = [.. found.Where(CanUse)];
        Fill(Models, usable, Model);
        Model = Model.Length == 0 ? usable.FirstOrDefault("") : Model;
        if (usable.Length == 0)
        {
            return $"{Provider.Id} has no model that can {SpeechModels.JobOf(_kind)}.";
        }

        bool isThere = usable.Contains(Model, StringComparer.OrdinalIgnoreCase);
        return isThere ? null : $"{Provider.Id} does not have {Model} for this. Choose another model.";
    }

    private bool CanUse(string model) => SpeechModels.CanUse(new SpeechEndpoint(Address, model) { Provider = Provider.Id }, _kind);

    private async Task<bool> SaveKeyAsync(string name, string key)
    {
        ProviderViewModel provider = Provider;
        if (await ApiKeyViewModel.StoreAsync(_data.Speech, provider.Id, name, key) is { } problem)
        {
            Message = problem;
            return false;
        }

        Change(Server with { KeyNames = KeyNames.With(Server.KeyNames, provider.Id, name) });
        provider.HasKey = true;
        await ListModelsAsync();
        return true;
    }

    /// <summary>The chosen row never leaves the list: the list control would clear its text.</summary>
    private static void Fill(ObservableCollection<string> rows, IReadOnlyList<string> found, string chosen)
    {
        foreach (string gone in rows.Where(r => r != chosen && !found.Contains(r)).ToList())
        {
            rows.Remove(gone);
        }

        foreach (string row in found.Where(f => !rows.Contains(f)).ToList())
        {
            rows.Add(row);
        }
    }

    private string? MessageFor(string[] names)
    {
        if (names.Length == 0)
        {
            return $"TTS.ServerManager has no server with the model {SpeechModels.NameOf(_kind)}. Open it to make one.";
        }

        bool isGone = Name.Length > 0 && !names.Contains(Name, StringComparer.OrdinalIgnoreCase);
        return isGone ? $"TTS.ServerManager has no server {Name} with the model {SpeechModels.NameOf(_kind)}. Choose another one." : null;
    }

    private void Refresh()
    {
        if (UsesManager)
        {
            _listServers();
        }
        else
        {
            ListModelsCommand.Execute(null);
        }
    }

    private void Change(SpeechServer server)
    {
        if (server != Server)
        {
            Server = server;
            Message = null;
            OnPropertyChanged(nameof(Name));
            OnPropertyChanged(nameof(Model));
            OnPropertyChanged(nameof(IsManaged));
            OnPropertyChanged(nameof(CanBeManaged));
            OnPropertyChanged(nameof(UsesManager));
            OnPropertyChanged(nameof(HasAddress));
            OnPropertyChanged(nameof(Address));
            _changed();
        }
    }
}
