using AudioBookGenerator.ViewModels.Audiobooks;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The groups, the slider and the search of the filter for the speakers.</summary>
public sealed class SpeakerFilterTests
{
    private readonly SpeakerFilterViewModel _filter;
    private int _changes;

    public SpeakerFilterTests() => _filter = new SpeakerFilterViewModel(() => _changes++);

    private string Shown => string.Join(" ", _filter.GetShown().Select(l => l.Name));

    private static LaneViewModel Voiced(string name, int number) => new(number, name, HasVoice: true, IsInUse: true, Uses: null, Level: 0, "");

    private static LaneViewModel Voiceless(string name, int? uses, int level) =>
        new(9, name, HasVoice: false, IsInUse: false, uses, level, "Other " + name);

    private void ShowFour() =>
        _filter.Show([Voiced("Malin", 1), Voiceless("Kell", 40, 4), Voiceless("Bea", 7, 3), Voiceless("Tomas", 7, 3), Voiceless("Edgar", 90, 1)]);

    [Fact]
    public void At_first_the_voices_and_the_most_important_level_show()
    {
        LaneViewModel[] many = [.. Enumerable.Range(1, 200).Select(i => Voiceless($"Person {i}", 1000 - i, i <= 12 ? 3 : 2))];

        _filter.Show([Voiced("Malin", 1), Voiceless("Profile", uses: null, level: 0), .. many]);

        Assert.Equal(14, _filter.GetShown().Count);
        Assert.Equal("Person 12", _filter.GetShown()[^1].Name);
        Assert.Equal("Side (988 times) or higher", _filter.RangeLabel);
        Assert.Equal("14 of 202 speakers", _filter.Label);
        Assert.Equal([new SpeakerZone(2, 0, 187), new SpeakerZone(3, 188, 199)], _filter.Zones);
        Assert.Equal(["Minor", "Side"], _filter.Zones.Select(z => z.Name));
    }

    [Fact]
    public void The_slider_goes_from_the_one_offs_to_the_main_characters_and_keeps_a_voice_without_a_number()
    {
        ShowFour();
        Assert.Equal((2, 2, "Malin Kell"), (_filter.From, _filter.LastStep, Shown));
        Assert.Equal("Main (40 times) or higher", _filter.RangeLabel);

        _filter.From = 1;
        Assert.Equal("Malin Kell Bea Tomas", Shown);
        Assert.Equal("Side (7 times) or higher", _filter.RangeLabel);

        // Edgar has the most uses, but all in one chapter.
        _filter.From = 0;
        Assert.Equal("Malin Kell Bea Tomas Edgar", Shown);
        Assert.Equal("One-off (90 times) or higher", _filter.RangeLabel);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void The_right_handle_hides_the_more_important_characters()
    {
        ShowFour();
        _filter.From = 0;

        _filter.To = 1;
        Assert.Equal("Malin Bea Tomas Edgar", Shown);
        Assert.Equal("One-off (90) to Side (7 times)", _filter.RangeLabel);

        _filter.To = 2;
        Assert.Equal("Malin Kell Bea Tomas Edgar", Shown);
        Assert.Equal("One-off (90 times) or higher", _filter.RangeLabel);
    }

    [Fact]
    public void The_slider_applies_to_a_character_with_a_voice_too()
    {
        LaneViewModel joel = Voiced("Joel", 2) with { Uses = 12, Level = 3 };
        _filter.Show([Voiced("Narrator", 0), joel, Voiceless("Kell", 40, 4), Voiceless("Bea", 7, 2)]);
        Assert.Equal("Narrator Joel Kell", Shown);

        _filter.ShowZoneCommand.Execute(_filter.Zones.Single(z => z.Name == "Minor"));
        Assert.Equal("Narrator Bea", Shown);

        _filter.ShowZoneCommand.Execute(_filter.Zones.Single(z => z.Name == "Side"));
        Assert.Equal("Narrator Joel", Shown);
    }

    [Fact]
    public void A_handle_takes_the_other_one_along()
    {
        ShowFour();

        _filter.To = 0;
        Assert.Equal((0, 0, "Malin Edgar"), (_filter.From, _filter.To, Shown));

        _filter.From = 1;
        Assert.Equal((1, 1, "Malin Bea Tomas"), (_filter.From, _filter.To, Shown));
    }

    [Fact]
    public void A_click_on_a_zone_shows_only_its_level()
    {
        _filter.Show([Voiced("Malin", 1), Voiceless("Kell", 40, 4), Voiceless("Bea", 9, 2), Voiceless("Tomas", 7, 2), Voiceless("Edgar", 2, 1)]);

        _filter.ShowZoneCommand.Execute(_filter.Zones.Single(z => z.Name == "Minor"));

        Assert.Equal("Malin Bea Tomas", Shown);
        Assert.Equal("Minor (7 to 9 times)", _filter.RangeLabel);
        Assert.Equal(1, _changes);

        _filter.ShowAllCommand.Execute(null);
        Assert.Equal((0, 3), (_filter.From, _filter.To));
    }

    [Fact]
    public void The_range_keeps_its_characters_when_the_list_changes()
    {
        ShowFour();
        _filter.From = 0;
        _filter.To = 1;

        _filter.Show([Voiced("Malin", 1), Voiceless("Kell", 40, 4), Voiceless("New", 5, 3), Voiceless("Bea", 7, 3), Voiceless("Edgar", 90, 1)]);

        Assert.Equal("Malin New Bea Edgar", Shown);
        Assert.Equal((0, 2, 3), (_filter.From, _filter.To, _filter.LastStep));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(1.6)]
    public void A_place_outside_the_steps_or_near_the_old_one_changes_nothing(double step)
    {
        ShowFour();

        _filter.From = step;

        Assert.Equal((2, 0), (_filter.From, _changes));
    }

    [Fact]
    public void Without_a_number_of_uses_there_is_no_slider()
    {
        _filter.Show([Voiced("Malin", 1), Voiceless("Kell", uses: null, level: 0)]);

        Assert.Equal((false, 0, 0, ""), (_filter.HasSteps, _filter.From, _filter.LastStep, _filter.RangeLabel));
        Assert.Equal("Malin Kell", Shown);
    }

    [Fact]
    public void The_box_of_a_group_shows_and_hides_the_whole_group_with_one_change()
    {
        ShowFour();
        _filter.From = 0;
        Assert.Equal(("With a voice (1)", "Without a voice (4)"), (_filter.Voiced.Title, _filter.Voiceless.Title));

        _filter.Voiceless.IsChecked = false;
        Assert.Equal(("Malin", 2), (Shown, _changes));

        _filter.Voiceless.Speakers[0].IsShown = true;
        Assert.Null(_filter.Voiceless.IsChecked);

        _filter.Voiceless.IsChecked = false;
        Assert.Equal("Malin Kell Bea Tomas Edgar", Shown);

        _filter.Voiced.IsChecked = false;
        Assert.Equal("Kell Bea Tomas Edgar", Shown);
    }

    [Fact]
    public void A_search_finds_all_names_and_its_box_changes_only_what_it_finds()
    {
        ShowFour();

        _filter.SearchText = " other BEA ";
        Assert.Equal("Bea", Assert.Single(_filter.Voiceless.Speakers).Lane.Name);
        Assert.True(_filter.Voiced.IsEmpty);
        Assert.Equal("Malin Kell", Shown);

        _filter.Voiceless.IsChecked = true;
        Assert.Equal("Malin Kell Bea", Shown);

        _filter.SearchText = "";
        Assert.Equal(4, _filter.Voiceless.Speakers.Count);
    }

    [Fact]
    public void A_choice_stays_and_a_new_voice_shows()
    {
        ShowFour();
        SpeakerViewModel kell = _filter.Voiceless.Speakers[0];

        _filter.Show([Voiced("Malin", 1), Voiced("Bea", 2), Voiceless("Kell", 40, 4), Voiceless("Tomas", 7, 3), Voiceless("New", 3, 2)]);

        Assert.Equal("Malin Bea Kell", Shown);
        Assert.Same(kell, _filter.Voiceless.Speakers[0]);
    }
}
