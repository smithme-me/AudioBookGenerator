namespace AudioBookGenerator.Cli;

/// <summary>What the user typed. Without a project, the tool only shows the chapters.</summary>
internal sealed record Options(string File, string? Project, string? Title, string? Library)
{
    /// <summary>Null when the arguments are not complete or not known.</summary>
    public static Options? Parse(IReadOnlyList<string> args)
    {
        bool hasFile = args.Count > 0 && !args[0].StartsWith("--", StringComparison.Ordinal);
        if (!hasFile || args.Count % 2 == 0)
        {
            return null;
        }

        Options? options = new(args[0], Project: null, Title: null, Library: null);
        foreach (string[] pair in args.Skip(1).Chunk(2))
        {
            options = options?.With(pair[0], pair[1]);
        }

        return options;
    }

    private Options? With(string name, string value) => name switch
    {
        "--project" => this with { Project = value },
        "--title" => this with { Title = value },
        "--library" => this with { Library = value },
        _ => null,
    };
}
