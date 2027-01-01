using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The names that the model gives to the wrong character.</summary>
public sealed class KnownNamesTests
{
    private static readonly KnownNames s_names = new(
    [
        new CastName("Malin", ["Malin", "Mali"], ["Scout"], IsAnimal: false, 9),
        new CastName("Flint", ["Flint"], [], IsAnimal: true, 5),
        new CastName("Lamin", ["Lamin"], [], IsAnimal: false, 2),
    ]);

    [Theory]
    [InlineData("Lamin", "Malin;Flint;Mark", "Mark")]
    [InlineData("Malin", "Mali;Scout Malin;the  FLINT", "Mali;Scout Malin")]
    [InlineData("Lamin", "Scout Malin;the scout Mali;Scout Lamin;Scout;the", "Scout Lamin;Scout;the")]
    [InlineData("Scout Malin", "Mali;Lamin", "Mali")]
    [InlineData("the woman", "Scout Malin;Scout Lamin;Ghost", "Ghost")]
    [InlineData("Malin", "", "")]
    [InlineData("the woman", "Malin;Mali;Ghost", "Malin;Mali;Ghost")]
    [InlineData("the woman", "Malin;Flint;Ghost", "Ghost")]
    [InlineData("the woman", " ;?", " ;?")]
    public void A_name_of_another_character_is_no_alias(string name, string aliases, string kept)
    {
        var sighting = new Sighting(name, aliases.Split(';', StringSplitOptions.RemoveEmptyEntries), SampleBook.Chapter("1"), []);

        Assert.Equal(kept, string.Join(';', s_names.Clean(sighting).Aliases));
    }

    [Fact]
    public void Without_a_list_the_aliases_stay()
    {
        var sighting = new Sighting("Malin", ["Flint"], SampleBook.Chapter("1"), []);

        Assert.Same(sighting, new KnownNames([]).Clean(sighting));
    }
}
