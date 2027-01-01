using System.Globalization;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels;

/// <summary>A question of the user to the text model of the settings, to see if the model works.</summary>
public sealed partial class ModelTestViewModel(ILanguageModel model, SpeechHost host, Func<ModelServer> server) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private string? _prompt;

    [ObservableProperty]
    private string? _answer;

    /// <summary>Who answered, or what is wrong.</summary>
    [ObservableProperty]
    private string? _message;

    private bool CanSend() => !string.IsNullOrWhiteSpace(Prompt);

    [RelayCommand(CanExecute = nameof(CanSend), IncludeCancelCommand = true)]
    private async Task SendAsync(CancellationToken cancellationToken)
    {
        // The user can choose another model before the answer arrives.
        ModelServer asked = server();
        Answer = null;
        if (asked.Model.Length == 0)
        {
            Message = "Choose a model first.";
            return;
        }

        Message = null;
        long start = TimeProvider.System.GetTimestamp();
        try
        {
            using IDisposable? reservation = host.ReserveFor(asked);
            Answer = await model.SendAsync(asked, Prompt?.Trim() ?? "", cancellationToken);
            double seconds = TimeProvider.System.GetElapsedTime(start).TotalSeconds;
            Message = string.Create(CultureInfo.CurrentCulture, $"{asked.Model} answered in {seconds:0.0} seconds.");
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Message = Errors.Describe(ex);
        }
    }
}
