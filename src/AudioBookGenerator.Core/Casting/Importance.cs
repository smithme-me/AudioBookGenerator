namespace AudioBookGenerator.Core.Casting;

/// <summary>How much of the story is about a character, from low to high.</summary>
public enum Importance
{
    /// <summary>In one chapter only.</summary>
    OneOff = 1,

    /// <summary>Comes back, but seldom.</summary>
    Minor,

    Side,

    Main,
}
