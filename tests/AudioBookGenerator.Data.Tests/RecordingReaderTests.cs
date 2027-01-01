using AudioBookGenerator.Data.Recordings;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.Data.Tests;

public sealed class RecordingReaderTests : IDisposable
{
    private const int Rate = 24000;

    private static readonly TimeSpan s_longest = TimeSpan.FromSeconds(31);

    private readonly TemporaryFolder _folder = new();
    private readonly ConvertingPrograms _programs = new();
    private readonly RecordingReader _reader;

    public RecordingReaderTests() => _reader = new RecordingReader(_programs, WorkFolder);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string WorkFolder => _folder.PathOf("Speech");

    public void Dispose() => _folder.Dispose();

    /// <summary>Writes a sound to the last argument, as ffmpeg does.</summary>
    private sealed class ConvertingPrograms : IPrograms
    {
        public ProgramResult Result { get; set; } = new(0, "", "");

        public IReadOnlyList<string> Arguments { get; private set; } = [];

        public async Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
        {
            Assert.Equal("ffmpeg", program);
            Arguments = arguments;
            if (Result.ExitCode != ProgramResult.NotFound)
            {
                await File.WriteAllBytesAsync(arguments[^1], "converted"u8.ToArray(), cancellationToken);
            }

            return Result;
        }

        public Task<ProgramResult> RunOwnAsync(
            string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The reader uses no program of the app.");
    }

    private string Write(string name, string content)
    {
        string path = _folder.PathOf(name);
        File.WriteAllText(path, content);
        return path;
    }

    [Theory]
    [InlineData("voice.mp3")]
    [InlineData("VOICE.M4A")]
    [InlineData("voice.wav")]
    [InlineData("-y \u00e9 %d.flac")]
    public async Task Ffmpeg_converts_a_recording_and_its_file_goes(string name)
    {
        string path = Write(name, "original");

        byte[] sound = await _reader.ReadAsync(path, Rate, s_longest, Token);

        Assert.Equal("converted"u8.ToArray(), sound);
        Assert.Equal(path, _programs.Arguments[_programs.Arguments.ToList().IndexOf("-i") + 1]);
        Assert.Equal("24000", _programs.Arguments[_programs.Arguments.ToList().IndexOf("-ar") + 1]);
        Assert.Equal("31", _programs.Arguments[_programs.Arguments.ToList().IndexOf("-t") + 1]);
        Assert.Empty(Directory.GetFiles(WorkFolder));
    }

    [Fact]
    public async Task A_recording_cannot_make_ffmpeg_use_the_network()
    {
        await _reader.ReadAsync(Write("voice.mp3", "#EXTM3U"), Rate, s_longest, Token);

        List<string> arguments = [.. _programs.Arguments];
        int place = arguments.IndexOf("-protocol_whitelist");
        Assert.Equal("file", arguments[place + 1]);
        Assert.InRange(place, 0, arguments.IndexOf("-i"));
    }

    [Fact]
    public async Task A_file_that_ffmpeg_refuses_says_so_and_leaves_no_file()
    {
        _programs.Result = new ProgramResult(1, "", "Invalid data found");

        DataException error = await Assert.ThrowsAsync<DataException>(() => _reader.ReadAsync(Write("voice.mp3", "text"), Rate, s_longest, Token));

        Assert.Contains("no sound", error.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(WorkFolder));
    }

    [Fact]
    public async Task Without_ffmpeg_a_wav_file_is_read_as_it_is()
    {
        _programs.Result = new ProgramResult(ProgramResult.NotFound, "", "");

        Assert.Equal("original"u8.ToArray(), await _reader.ReadAsync(Write("voice.WAV", "original"), Rate, s_longest, Token));
    }

    [Fact]
    public async Task Without_ffmpeg_another_type_says_what_is_missing()
    {
        _programs.Result = new ProgramResult(ProgramResult.NotFound, "", "");

        DataException error = await Assert.ThrowsAsync<DataException>(() => _reader.ReadAsync(Write("voice.mp3", "x"), Rate, s_longest, Token));

        Assert.Contains("ffmpeg is not installed", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_ffmpeg_a_very_large_or_missing_wav_file_is_refused()
    {
        _programs.Result = new ProgramResult(ProgramResult.NotFound, "", "");
        string large = _folder.PathOf("large.wav");
        await using (FileStream stream = File.Create(large))
        {
            stream.SetLength(RecordingReader.LargestWav + 1);
        }

        await Assert.ThrowsAsync<DataException>(() => _reader.ReadAsync(large, Rate, s_longest, Token));
        await Assert.ThrowsAsync<DataException>(() => _reader.ReadAsync(_folder.PathOf("gone.wav"), Rate, s_longest, Token));
    }

    [Theory]
    [InlineData("film.mkv")]
    [InlineData("list.m3u8")]
    [InlineData("noextension")]
    public async Task Another_type_never_reaches_ffmpeg(string name)
    {
        await Assert.ThrowsAsync<DataException>(() => _reader.ReadAsync(_folder.PathOf(name), Rate, s_longest, Token));

        Assert.Empty(_programs.Arguments);
    }
}
