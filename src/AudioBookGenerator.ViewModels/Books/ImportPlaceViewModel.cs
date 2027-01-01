using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Books;

/// <summary>The empty place after the last book, which imports the next one.</summary>
public sealed class ImportPlaceViewModel : IShelfItem
{
    internal ImportPlaceViewModel(IAsyncRelayCommand importCommand)
    {
        ImportCommand = importCommand;
    }

    public string Title => "Add";

    public IAsyncRelayCommand ImportCommand { get; }
}
