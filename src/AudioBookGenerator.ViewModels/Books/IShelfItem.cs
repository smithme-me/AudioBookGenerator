namespace AudioBookGenerator.ViewModels.Books;

/// <summary>A place on the Books page: a book, or the place for the next import.</summary>
public interface IShelfItem
{
    /// <summary>The text below the icon.</summary>
    string Title { get; }
}
