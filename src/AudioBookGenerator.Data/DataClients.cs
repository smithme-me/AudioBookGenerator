using AudioBookGenerator.Data.Books;
using AudioBookGenerator.Data.Library;
using AudioBookGenerator.Data.Models;
using AudioBookGenerator.Data.Recordings;
using AudioBookGenerator.Data.Servers;
using AudioBookGenerator.Data.Speech;
using AudioBookGenerator.Data.Tools;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Data;

/// <summary>The data sources of one session. The only public way to create them; tests construct it with fakes.</summary>
public sealed class DataClients(
    IProjectStore projects,
    IAudioStore audio,
    IBookReader books,
    IRecordingReader recordings,
    ILanguageModel model,
    ISpeechModel speech,
    IServerManager servers)
{
    public IProjectStore Projects { get; } = projects;

    public IAudioStore Audio { get; } = audio;

    public IBookReader Books { get; } = books;

    public IRecordingReader Recordings { get; } = recordings;

    public ILanguageModel Model { get; } = model;

    public ISpeechModel Speech { get; } = speech;

    public IServerManager Servers { get; } = servers;

    /// <param name="libraryFolder">Asked for at each use, because the user can change it.</param>
    /// <param name="workFolder">For large files that the app can make again.</param>
    /// <param name="programs">Runs the tools that send the requests to the models, and ffmpeg.</param>
    public static DataClients Create(Func<string> libraryFolder, string workFolder, IPrograms programs)
    {
        var folders = new Folders(libraryFolder);
        return new DataClients(
            new FileProjectStore(folders),
            new FileAudioStore(folders, workFolder),
            new BookReader(),
            new RecordingReader(programs, workFolder),
            new LanguageModel(new Tool(programs, LanguageModel.Program), new Ollama(programs, TimeProvider.System)),
            new SpeechModel(new Tool(programs, SpeechModel.Program), workFolder, TimeProvider.System),
            new ServerManager(new Tool(programs, ServerManager.Program), new Tool(programs, ServerManager.AppProgram)));
    }
}
