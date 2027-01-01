using System.Text;
using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Cli;

internal static class Program
{
    public static Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string library = new SettingsStore(AppPaths.SettingsFile).Load().Library;
        var programs = new NoPrograms();
        var tool = new ChapterTool(Open, library, Console.Out, Console.Error);
        return tool.RunAsync(args, CancellationToken.None);

        DataClients Open(string folder) => DataClients.Create(() => folder, AppPaths.SpeechDirectory, programs);
    }
}
