using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Exceptions;

namespace AudioBookGenerator.Data.Books;

/// <summary>
/// The text of a PDF with one column of text. The title is the name of the file: the title inside is often the name of a
/// template or a scan.
/// </summary>
internal static class PdfFile
{
    private const double WidthOfASpace = 0.25;

    public static SourceText Read(byte[] content, string title, CancellationToken cancellationToken)
    {
        try
        {
            using var document = PdfDocument.Open(content);
            var pages = new List<IReadOnlyList<PageLine>>();
            foreach (Page page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                pages.Add(LinesOf(page));
            }

            return new SourceText(title, Paragraphs.Join(PageText.Paragraphs(pages)));
        }
        catch (PdfDocumentEncryptedException ex)
        {
            throw new DataException("The PDF has a password. Save a copy without it first.", ex);
        }
        catch (Exception ex) when (ex is not (OperationCanceledException or DataException or OutOfMemoryException))
        {
            // The library has no common exception for a damaged file.
            throw new DataException($"The PDF could not be read: {ex.Message}", ex);
        }
    }

    private static List<PageLine> LinesOf(Page page)
    {
        var lines = new List<PageLine>();
        var words = new List<Word>();
        Letter[] spaces = [.. page.Letters.Where(l => string.IsNullOrWhiteSpace(l.Value))];
        foreach (Word word in page.GetWords().Where(w => w.TextOrientation == TextOrientation.Horizontal).OrderByDescending(BaselineOf))
        {
            if (words.Count > 0 && BaselineOf(words[0]) - BaselineOf(word) > SizeOf(words[0]) / 2)
            {
                lines.Add(LineOf(words, spaces));
                words.Clear();
            }

            words.Add(word);
        }

        if (words.Count > 0)
        {
            lines.Add(LineOf(words, spaces));
        }

        return lines;
    }

    private static PageLine LineOf(List<Word> words, Letter[] spaces)
    {
        Word[] inOrder = [.. words.OrderBy(w => w.BoundingBox.Left)];
        double size = inOrder.Max(SizeOf);
        double baseline = BaselineOf(inOrder[0]);
        double end = inOrder[^1].BoundingBox.Right - (size * WidthOfASpace);

        // The compatibility form makes 2 letters of a ligature such as "fi".
        string text = string.Join(' ', inOrder.Select(w => w.Text)).Normalize(NormalizationForm.FormKC);
        return new PageLine(text, inOrder[0].BoundingBox.Left, inOrder[^1].BoundingBox.Right, baseline, size)
        {
            FirstWord = inOrder[0].BoundingBox.Width + (size * WidthOfASpace),
            HasSpace = spaces.Any(s => s.StartBaseLine.X >= end && Math.Abs(s.StartBaseLine.Y - baseline) < size / 2),
        };
    }

    private static double BaselineOf(Word word) => word.Letters[0].StartBaseLine.Y;

    private static double SizeOf(Word word) => word.Letters[0].PointSize;
}
