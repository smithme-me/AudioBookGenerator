using AudioBookGenerator.Data.Library;

namespace AudioBookGenerator.Data.Tests;

/// <summary>Names only: these tests touch no file, because a name that is wrong could reach a real folder.</summary>
public sealed class FileNamesTests
{
    [Theory]
    [InlineData("Malin", "Malin")]
    [InlineData("  Lord   Rowan ", "Lord Rowan")]
    [InlineData("PART ONE: EMBERS", "PART ONE EMBERS")]
    [InlineData("../../etc", "etc")]
    [InlineData("Who?", "Who")]
    [InlineData("The end...", "The end")]
    [InlineData("???", "Untitled")]
    [InlineData("", "Untitled")]
    [InlineData("a\nb\tc", "a b c")]
    [InlineData("con", "con_")]
    [InlineData("NUL.txt", "NUL.txt_")]
    [InlineData("Déjà Vu", "Déjà Vu")]
    public void A_text_becomes_a_name_that_each_OS_accepts(string text, string name) => Assert.Equal(name, FileNames.Safe(text));

    [Fact]
    public void A_long_text_is_cut() => Assert.Equal(80, FileNames.Safe(new string('x', 500)).Length);

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("../other")]
    [InlineData("a\\b")]
    [InlineData("/etc")]
    [InlineData("C:")]
    [InlineData("")]
    public void A_name_that_could_leave_the_folder_is_refused(string name) => Assert.Throws<DataException>(() => FileNames.Check(name));

    [Theory]
    [InlineData("Malin", "Malin", true)]
    [InlineData("malin", "Malin", true)]
    [InlineData("Malin (2)", "Malin", true)]
    [InlineData("Malina", "Malin", false)]
    [InlineData("Joel", "Malin", false)]
    public void A_folder_stays_while_it_fits_the_name(string folder, string text, bool fits) => Assert.Equal(fits, FileNames.IsFor(folder, text));
}
