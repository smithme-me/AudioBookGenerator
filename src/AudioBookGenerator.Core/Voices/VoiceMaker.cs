using System.Security.Cryptography;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Makes a voice sample from a description or from a recording of the user.</summary>
public sealed class VoiceMaker(DataClients data, SpeechHost host)
{
    /// <summary>Short enough to type.</summary>
    private const int RandomSeeds = 1_000_000;

    /// <summary>In place of the id of a sample, while the user chooses a part of a recording.</summary>
    private const string Clip = "import";

    /// <summary>In place of the id of a sample. The next rehearsal replaces the file.</summary>
    private const string Rehearsal = "rehearsal";

    private readonly ISpeechModel _model = data.Speech;
    private readonly IAudioStore _store = data.Audio;
    private readonly VoiceReader _reader = new(data.Speech);

    /// <summary>The caller adds the sample to the profile: the user can edit the profile while the server starts.</summary>
    /// <exception cref="DataException">There is no speech server, or it refused.</exception>
    public async Task<VoiceTake> MakeAsync(
        SpeechServers servers,
        string project,
        Character character,
        string? persona,
        SampleRequest sample,
        Action starting,
        CancellationToken cancellationToken)
    {
        // Without a seed, the first voices after each start of the server are the same ones.
        int seed = sample.Seed ?? RandomNumberGenerator.GetInt32(RandomSeeds);
        string description = Takes.DescriptionOf(character, persona);
        SpeechEndpoint server = await host.EnsureAsync(servers, SpeechKind.Design, starting, cancellationToken);
        byte[] sound = await _model.DesignAsync(server, description, sample.Text, seed, cancellationToken);
        var take = new VoiceTake(Guid.NewGuid().ToString("N"), persona, description, sample.Text, IsUsed: true) { Seed = seed };
        _store.SaveTake(project, character.Id, take.Id, VoiceReader.Fit(server, sound));
        return take;
    }

    /// <exception cref="DataException">The file cannot be read, or is too short or silent.</exception>
    public async Task<Recording> ReadRecordingAsync(string path, CancellationToken cancellationToken)
    {
        // One second more shows that the file goes on.
        TimeSpan longest = Recording.Longest + TimeSpan.FromSeconds(1);
        byte[] file = await data.Recordings.ReadAsync(path, Wave.SpeechRate, longest, cancellationToken);
        return await Task.Run(() => Recording.Read(file), cancellationToken);
    }

    /// <summary>Keeps a part of a recording in a file, so that the user can hear it. <see cref="DeleteClip"/> deletes it.</summary>
    /// <returns>The WAV file.</returns>
    /// <exception cref="DataException">The file cannot be written.</exception>
    public string SaveClip(string project, string characterId, byte[] sound)
    {
        _store.SaveTake(project, characterId, Clip, sound);
        return _store.TakeFile(project, characterId, Clip);
    }

    /// <exception cref="DataException">The file cannot be deleted.</exception>
    public void DeleteClip(string project, string characterId) => _store.DeleteTake(project, characterId, Clip);

    /// <param name="project">The project.</param>
    /// <param name="characterId">The owner of the new sample.</param>
    /// <param name="persona">Null for the shared profile.</param>
    /// <param name="path">The file of the user, for the description.</param>
    /// <param name="sound">From <see cref="Recording.ToSample"/>.</param>
    /// <param name="words">What the recording says. Without them, the book takes over only the voice.</param>
    /// <exception cref="DataException">The recording cannot be written.</exception>
    public VoiceTake Import(string project, string characterId, string? persona, string path, byte[] sound, string words)
    {
        string text = string.Join(' ', words.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
        string id = Guid.NewGuid().ToString("N");
        var take = new VoiceTake(id, persona, $"Imported from {Path.GetFileName(path)}", text, IsUsed: true);
        _store.SaveTake(project, characterId, take.Id, sound);
        return take;
    }

    /// <summary>Says the words as the audiobook does, so that the user hears the settings of the sample.</summary>
    /// <returns>The WAV file.</returns>
    /// <exception cref="DataException">There is no speech server, or it refused.</exception>
    public async Task<string> RehearseAsync(
        SpeechServers servers,
        string project,
        string characterId,
        VoiceTake take,
        string text,
        Action starting,
        CancellationToken cancellationToken)
    {
        VoiceSettings settings = VoiceDials.Of(take);
        var clip = new VoiceClip(_store.ReadTake(project, characterId, take.Id), take.Text);
        SpeechEndpoint server = await host.EnsureAsync(servers, SpeechKind.Clone, starting, cancellationToken);

        var rephraser = new Rephraser(data.Projects.GetRephrases(project));
        var parts = new List<(Wave Sound, TimeSpan Pause)>();
        foreach (string piece in Sentences.Cut(text, settings.LongestPiece).Select(rephraser.Apply))
        {
            byte[] sound = await _reader.SayAsync(server, clip, settings, piece, cancellationToken);
            parts.Add((Wave.Read(sound).Polish(settings.Volume).AtPace(settings.Pace), TimeSpan.FromMilliseconds(settings.PauseInLine)));
        }

        _store.SaveTake(project, characterId, Rehearsal, Wave.Join(parts).ToFile());
        return _store.TakeFile(project, characterId, Rehearsal);
    }

    /// <summary>The same voice for someone else. It is a copy, so it stays when the first owner loses the sample.</summary>
    /// <exception cref="DataException">The recording cannot be read or written.</exception>
    public VoiceTake Copy(string project, string ownerId, VoiceTake take, Character character, string? persona)
    {
        VoiceTake copy = take with { Id = Guid.NewGuid().ToString("N"), Persona = persona };
        _store.SaveTake(project, character.Id, copy.Id, _store.ReadTake(project, ownerId, take.Id));
        if (take.HasPreview)
        {
            _store.SaveTake(project, character.Id, Takes.SoundOf(copy), _store.ReadTake(project, ownerId, Takes.SoundOf(take)));
        }

        return copy;
    }

    /// <summary>The same voice with other settings, as a new sample. Its sound is the last rehearsal.</summary>
    /// <exception cref="DataException">A recording cannot be read or written.</exception>
    public VoiceTake KeepRehearsal(string project, string characterId, VoiceTake take, VoiceSettings settings)
    {
        VoiceTake kept = take with { Id = Guid.NewGuid().ToString("N"), Settings = settings, HasPreview = true };
        _store.SaveTake(project, characterId, kept.Id, _store.ReadTake(project, characterId, take.Id));
        _store.SaveTake(project, characterId, Takes.SoundOf(kept), _store.ReadTake(project, characterId, Rehearsal));
        return kept;
    }

    /// <exception cref="DataException">A recording cannot be deleted.</exception>
    public void Delete(string project, string characterId, VoiceTake take)
    {
        if (take.HasPreview)
        {
            _store.DeleteTake(project, characterId, Takes.SoundOf(take));
        }

        _store.DeleteTake(project, characterId, take.Id);
    }
}
