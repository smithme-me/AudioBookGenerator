using AudioBookGenerator.Data;

namespace AudioBookGenerator.ViewModels.Characters;

public sealed class FactViewModel
{
    internal FactViewModel(Fact fact)
    {
        Value = fact.Value;
        Quote = $"\u201c{fact.Quote}\u201d";
        Source = $"{fact.Chapter.Book}, {fact.Chapter.Chapter}";
    }

    public string Value { get; }

    public string Quote { get; }

    public string Source { get; }
}
