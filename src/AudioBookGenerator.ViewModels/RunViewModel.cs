using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>The one long job that can run at a time, with its progress and its result. The window shows it below each page.</summary>
public sealed partial class RunViewModel : ObservableObject
{
    private readonly SettingsViewModel _settings;
    private Action? _stop;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle), nameof(IsVisible))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    private string? _status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible))]
    private string? _error;

    [ObservableProperty]
    private double _progress;

    internal RunViewModel(SettingsViewModel settings)
    {
        _settings = settings;
    }

    public bool IsIdle => !IsBusy;

    public bool IsVisible => IsBusy || Status is not null || Error is not null;

    private bool CanStop => IsBusy && _stop is not null;

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => _stop?.Invoke();

    [RelayCommand]
    internal void Clear()
    {
        Status = null;
        Error = null;
    }

    internal void Fail(string? message)
    {
        Status = null;
        Error = message;
    }

    /// <summary>Shows that step <paramref name="step"/> of <paramref name="steps"/> starts.</summary>
    internal void Report(string status, int step, int steps)
    {
        Status = status;
        Progress = 100.0 * (step - 1) / steps;
    }

    /// <summary>A short job that the user cannot stop. Its answer is the new status.</summary>
    internal async Task DoAsync(string status, Func<Task<string?>> work)
    {
        Clear();
        Status = status;
        Progress = 0;
        IsBusy = true;
        try
        {
            Status = await work();
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Fail(Errors.Describe(ex));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>A job for the text model. Gives false when it did not start, because the settings have no model.</summary>
    internal async Task<bool> AskModelAsync(Func<ModelServer, CancellationToken, Task<string>> work)
    {
        if (_settings.ModelName.Length == 0)
        {
            Fail("Choose a text model in the settings first (the gear at the top right).");
            return false;
        }

        using var stop = new CancellationTokenSource();
        Clear();
        Progress = 0;
        _stop = stop.Cancel;
        IsBusy = true;
        try
        {
            Status = await work(_settings.ModelServer, stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            Status = "Stopped. The next run continues at this place.";
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Status = "The run stopped. The next run continues at this place.";
            Error = Errors.Describe(ex);
        }
        finally
        {
            _stop = null;
            IsBusy = false;
        }

        return true;
    }
}
