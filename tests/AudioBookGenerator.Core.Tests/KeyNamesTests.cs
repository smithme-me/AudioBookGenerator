using AudioBookGenerator.Core.Settings;

namespace AudioBookGenerator.Core.Tests;

public sealed class KeyNamesTests
{
    [Theory]
    [InlineData("app1", true)]
    [InlineData("my.app_2-x", true)]
    [InlineData("", false)]
    [InlineData("App", false)]
    [InlineData("a b", false)]
    [InlineData("é", false)]
    [InlineData("a/b", false)]
    [InlineData("a\nb", false)]
    public void A_name_has_the_characters_that_the_tool_permits(string name, bool isValid) =>
        Assert.Equal(isValid, KeyNames.IsValid(name));

    [Fact]
    public void A_name_has_at_most_64_characters()
    {
        Assert.True(KeyNames.IsValid(new string('a', 64)));
        Assert.False(KeyNames.IsValid(new string('a', 65)));
    }

    [Fact]
    public void An_empty_name_goes_back_to_the_default_key()
    {
        IReadOnlyDictionary<string, string>? names = KeyNames.With(names: null, "google", "app1");
        Assert.Equal(("app1", ""), (KeyNames.Of(names, "google"), KeyNames.Of(names, "openai")));

        Assert.Null(KeyNames.With(names, "google", ""));
    }
}
