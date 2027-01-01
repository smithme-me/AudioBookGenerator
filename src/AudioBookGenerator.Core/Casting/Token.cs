namespace AudioBookGenerator.Core.Casting;

/// <summary>A word of a paragraph. <paramref name="IsStart"/> is true when any word would have a capital there.</summary>
internal sealed record Token(string Word, int Paragraph, int Position, int End, bool IsStart)
{
    public bool HasCapital { get; } = char.IsUpper(Word[0]) && Word.Any(char.IsLower);
}
