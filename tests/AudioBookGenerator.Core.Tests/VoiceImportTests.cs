using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>From an audio file of the user to a voice sample.</summary>
public sealed class VoiceImportTests
{
    private const int Rate = 8000;

    private readonly FakeAudioStore _audio = new();
    private readonly FakeRecordingReader _recordings = new();
    private readonly VoiceMaker _maker;

    public VoiceImportTests()
    {
        var speech = new FakeSpeechModel();
        var servers = new FakeServerManager(speech);
        var data = new DataClients(new FakeProjectStore(), _audio, new FakeBookReader(), _recordings, new FakeLanguageModel(), speech, servers);
        _maker = new VoiceMaker(data, new SpeechHost(speech, data.Model, servers, TimeProvider.System));
    }

    private static short[] Sound(double seconds, short level) => [.. Enumerable.Repeat(level, (int)(seconds * Rate))];

    private static Recording Read(params short[] samples) => Recording.Read(new Wave(Rate, samples).ToFile());

    private static (double Start, double End) Edges(SampleRange range) => (Math.Round(range.Start, 1), Math.Round(range.End, 1));

    [Fact]
    public async Task A_file_is_read_to_its_first_10_minutes()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        _recordings.Sound = new Wave(100, [.. Enumerable.Repeat((short)3000, 60_100)]).ToFile();

        Recording longer = await _maker.ReadRecordingAsync("voice.mp3", token);
        _recordings.Sound = new Wave(100, [.. Enumerable.Repeat((short)3000, 60_000)]).ToFile();
        Recording fits = await _maker.ReadRecordingAsync("voice.mp3", token);

        Assert.Equal((true, 600), (longer.IsCut, longer.FirstRange.Length));
        Assert.Equal((false, 600), (fits.IsCut, fits.FirstRange.Length));
    }

    [Fact]
    public void A_short_recording_is_marked_whole_and_a_long_one_from_its_first_sound()
    {
        Assert.Equal((0, 20), Edges(Read(Sound(20, 3000)).FirstRange));
        Assert.Equal((9.9, 24.9), Edges(Read([.. Sound(10, 50), .. Sound(40, 3000)]).FirstRange));
        Assert.Equal((25, 40), Edges(Read([.. Sound(38, 0), .. Sound(2, 3000)]).FirstRange));
    }

    [Fact]
    public void The_picture_shows_a_quiet_recording_as_high_as_a_loud_one()
    {
        IReadOnlyList<float> quiet = Read([.. Sound(2, 0), .. Sound(2, -500), .. Sound(2, 250)]).Peaks;

        Assert.Equal(600, quiet.Count);
        Assert.Equal((0f, 1f, 0.5f), (quiet[100], quiet[300], quiet[500]));
        Assert.Equal(1f, Read(Sound(4, short.MinValue)).Peaks[0]);
    }

    [Fact]
    public void A_sample_has_only_the_marked_part_without_silence_at_the_rate_of_the_speech_model()
    {
        Recording recording = Read([.. Sound(10, 3000), .. Sound(2, 0), .. Sound(4, 3000), .. Sound(2, 0), .. Sound(20, 3000)]);
        var range = new SampleRange(38, 11, 17);

        var heard = Wave.Read(recording.Cut(range));
        var sample = Wave.Read(recording.ToSample(range));

        Assert.Equal((Rate, 6), (heard.Rate, heard.Length.TotalSeconds));
        Assert.Equal(Wave.SpeechRate, sample.Rate);
        Assert.Equal(4, sample.Length.TotalSeconds, 0.2);
        Assert.Throws<DataException>(() => recording.ToSample(new SampleRange(38, 9, 12)));
    }

    [Fact]
    public void A_file_that_cannot_be_a_sample_is_refused()
    {
        Assert.Throws<DataException>(() => Read());
        Assert.Throws<DataException>(() => Read(Sound(2.9, 3000)));
        Assert.Throws<DataException>(() => Read(Sound(10, 0)));
        Assert.Throws<DataException>(() => Recording.Read("not a sound"u8.ToArray()));
        Assert.Throws<DataException>(() => Recording.Read(new Wave(int.MaxValue, Sound(10, 3000)).ToFile()));
    }

    [Theory]
    [InlineData(-5, 0, 20)]
    [InlineData(12, 12, 20)]
    [InlineData(19, 19, 22)]
    [InlineData(500, 97, 100)]
    public void The_start_stays_in_the_limits_and_pushes_the_end(double value, double start, double end) =>
        Assert.Equal((start, end), Edges(new SampleRange(100, 10, 20).WithStart(value)));

    [Theory]
    [InlineData(-5, 0, 3)]
    [InlineData(15, 10, 15)]
    [InlineData(11, 8, 11)]
    [InlineData(60, 30, 60)]
    [InlineData(500, 70, 100)]
    public void The_end_stays_in_the_limits_and_pulls_the_start(double value, double start, double end) =>
        Assert.Equal((start, end), Edges(new SampleRange(100, 10, 20).WithEnd(value)));

    [Fact]
    public void A_start_far_before_the_end_pulls_it_and_a_move_keeps_the_length()
    {
        var range = new SampleRange(100, 60, 80);

        Assert.Equal((10, 40), Edges(range.WithStart(10)));
        Assert.Equal((0, 20), Edges(range.MovedTo(-9)));
        Assert.Equal((80, 100), Edges(range.MovedTo(99)));
        Assert.Equal((0, 3.3), Edges(new SampleRange(3.3, 0, 3.3).MovedTo(2)));
    }

    [Fact]
    public void The_words_go_into_the_sample_on_one_line()
    {
        VoiceTake take = _maker.Import("The Lanterns", "Malin", "Herald", Path.Combine("folder", "My voice.mp3"), [1, 2], " Hello\r\n\tthere. ");

        Assert.Equal(new VoiceTake(take.Id, "Herald", "Imported from My voice.mp3", "Hello there.", IsUsed: true), take);
        Assert.Equal([1, 2], _audio.Takes[take.Id]);
        Assert.True(VoiceDials.Of(take).CopiesStyle);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \n ")]
    public void A_sample_without_its_words_gives_only_its_voice(string words)
    {
        VoiceTake take = _maker.Import("The Lanterns", "Malin", persona: null, "voice.mp3", [1], words);

        Assert.False(VoiceDials.Of(take).CopiesStyle);
        Assert.False(VoiceDials.Of(take with { Settings = new VoiceSettings { CopiesStyle = true } }).CopiesStyle);
    }
}
