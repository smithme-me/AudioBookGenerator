namespace AudioBookGenerator.Data;

/// <summary>A character and the words that mean it in one book.</summary>
/// <param name="Name">The main name.</param>
/// <param name="Keys">Each of these always means this character, such as "Kell" and "Kellan".</param>
/// <param name="Titles">These mean the character only near one of its keys, such as "Captain" and "Cpt".</param>
/// <param name="IsAnimal">True for an animal or another creature.</param>
/// <param name="Count">The number of times that the book uses the keys.</param>
public sealed record CastName(string Name, IReadOnlyList<string> Keys, IReadOnlyList<string> Titles, bool IsAnimal, int Count);
