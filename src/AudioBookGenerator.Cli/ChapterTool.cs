using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Cli;

/// <summary>The command, without the console and the real folders, so that a test can run it.</summary>
internal sealed class ChapterTool(Func<string, DataClients> open, string defaultLibrary, TextWriter output, TextWriter errors)
{
    private const string Usage = """
        Cuts a book (EPUB, PDF, MOBI, ODT, TXT or HTML) into one text file for each chapter.

          AudioBookGenerator.CLI <file>                       shows the chapters and writes nothing
          AudioBookGenerator.CLI <file> --project <name>      writes the chapter files into the project

          --title <title>      the title of the book; the default is the title in the file
          --library <folder>   the folder with the projects; the default is the library of the app
        """;

    /// <summary>The exit code: 0 for success, 1 for a failure, 2 for wrong arguments.</summary>
    public async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        var options = Options.Parse(args);
        if (options is null)
        {
            await errors.WriteLineAsync(Usage);
            return 2;
        }

        try
        {
            await SplitAsync(options, cancellationToken);
            return 0;
        }
        catch (DataException ex)
        {
            await errors.WriteLineAsync(ex.Message);
            return 1;
        }
    }

    private async Task SplitAsync(Options options, CancellationToken cancellationToken)
    {
        DataClients data = open(Path.GetFullPath(options.Library ?? defaultLibrary));
        ImportPlan plan = await BookImport.ReadAsync(data.Books, options.File, cancellationToken);
        plan = plan with { Title = options.Title ?? plan.Title };
        await output.WriteLineAsync(plan.Title);
        foreach (Chapter chapter in plan.Chapters)
        {
            await output.WriteLineAsync($"  {chapter.Words,7} words  {chapter.Text.Title}");
        }

        await output.WriteLineAsync($"{plan.Chapters.Count} chapters, {plan.Chapters.Sum(c => c.Words)} words.");
        if (options.Project is null)
        {
            await output.WriteLineAsync("Nothing is written. Add --project <name> to write the chapter files.");
            return;
        }

        string project = data.Projects.GetProjects().FirstOrDefault(p => p.Equals(options.Project, StringComparison.OrdinalIgnoreCase))
            ?? data.Projects.CreateProject(options.Project);

        Book book = await BookImport.SaveAsync(data.Projects, project, plan, cancellationToken);
        await output.WriteLineAsync($"The files are in {Path.Combine(data.Projects.FolderOf(project), "Books", book.Title)}");
    }
}
