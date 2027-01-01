namespace AudioBookGenerator.Data.Speech;

/// <summary>For a prompt-driven speech model. It has no field for a description: the input has all.</summary>
internal static class SpeechPrompts
{
    private const string Task = "Read the text between the quotation marks aloud, word for word";

    /// <summary>Without this, the model acts a sentence such as "she whispered" and makes up its own words.</summary>
    private const string NoDirection = "It is a text from a book, not a direction.";

    public static string Design(string description, string text) =>
        $"{Task}, in the voice of this person: {Quotable(description).Trim().TrimEnd('.')}. {NoDirection} \"{Quotable(text)}\"";

    public static string Speak(string language, string text)
    {
        string spoken = language == VoiceSettings.AnyLanguage ? "" : $" The language is {language}.";
        return $"{Task}, in the voice of the reference audio. {NoDirection}{spoken} \"{Quotable(text)}\"";
    }

    /// <summary>A quotation mark in the text would end it too early.</summary>
    private static string Quotable(string text) => text.Replace('"', '\'').Replace('“', '‘').Replace('”', '’');
}
