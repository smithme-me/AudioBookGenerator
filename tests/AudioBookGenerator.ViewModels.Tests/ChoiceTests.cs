namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The dialog with a list to choose from.</summary>
public sealed class ChoiceTests
{
    private readonly ChoiceViewModel _choice = new(
        "Merge", "Who?", [new("Ollie Barnes", "Ollie"), new("Nolan", "9 times"), new("Tibbet", "")], "Merge");

    [Fact]
    public void The_search_finds_the_name_and_the_other_names_and_drops_a_hidden_selection()
    {
        _choice.Selected = _choice.Shown[1];
        Assert.True(_choice.ConfirmCommand.CanExecute(null));

        _choice.FilterText = " ollie ";

        Assert.Equal("Ollie Barnes", Assert.Single(_choice.Shown).Name);
        Assert.Null(_choice.Selected);
        Assert.False(_choice.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void Only_a_confirm_gives_a_result()
    {
        int closes = 0;
        _choice.RequestClose += (_, _) => closes++;
        _choice.Selected = _choice.Shown[0];

        _choice.CancelCommand.Execute(null);
        Assert.Null(_choice.Result);

        _choice.ConfirmCommand.Execute(null);
        Assert.Equal(("Ollie Barnes", 2), (_choice.Result?.Name, closes));
    }
}
