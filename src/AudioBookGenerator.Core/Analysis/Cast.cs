using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>Joins what the passages say into one entry for each character, and that entry into the saved profile.</summary>
public static class Cast
{
    public static IReadOnlyList<CastMember> Join(IEnumerable<Sighting> sightings)
    {
        var members = new List<CastMember>();
        foreach (Sighting sighting in sightings)
        {
            int index = members.FindIndex(m => Names.AreSameCharacter(m.Name, m.Aliases, sighting.Name, sighting.Aliases));
            if (index < 0)
            {
                members.Add(new CastMember(sighting.Name, sighting.Aliases, WithoutRepeats(sighting.Facts), [sighting.Chapter])
                {
                    Scenes = ScenesOf(sighting),
                });
                continue;
            }

            CastMember member = members[index];
            members[index] = member with
            {
                Aliases = Names.Join(member.Name, member.Aliases, [sighting.Name, .. sighting.Aliases]),
                Facts = WithoutRepeats(member.Facts.Concat(sighting.Facts)),
                Chapters = [.. member.Chapters.Union([sighting.Chapter])],
                Scenes = [.. member.Scenes, .. ScenesOf(sighting)],
            };
        }

        return members;
    }

    /// <summary>A profile that the user edited keeps each text; the model only fills in its empty fields.</summary>
    public static Character Update(Character? saved, CastMember member, WrittenProfile profile)
    {
        IReadOnlyDictionary<CharacterField, string> written = profile.Fields;
        if (saved is null)
        {
            return Character.Named(member.Name) with
            {
                Aliases = member.Aliases,
                Fields = written,
                Facts = member.Facts,
                Voice = profile.Voice,
                Personas = profile.Personas,
                Chapters = member.Chapters,
                Scenes = member.Scenes,
            };
        }

        var fields = new Dictionary<CharacterField, string>(written);
        foreach ((CharacterField field, string text) in saved.Fields)
        {
            // No voice and no age is an answer too: an animal can have neither.
            bool isLeftOut = !fields.ContainsKey(field) && field is not (CharacterField.VoiceDescription or CharacterField.Age);
            if (saved.IsEdited || field == CharacterField.Notes || isLeftOut)
            {
                fields[field] = text;
            }
        }

        IReadOnlyList<string> aliases = Names.Join(saved.Name, saved.IsEdited ? saved.Aliases : [], [member.Name, .. member.Aliases]);
        return saved with
        {
            Aliases = aliases,
            Fields = fields,
            Voice = saved is { IsEdited: true, Voice: not null } ? saved.Voice : profile.Voice,
            Facts = member.Facts,
            Personas = saved.IsEdited ? AddTo(saved.Personas, profile.Personas) : profile.Personas,
            Chapters = member.Chapters,
            Scenes = JoinScenes(saved, member),
        };
    }

    /// <summary>The scenes that the user changed, with those of the book for the other chapters.</summary>
    internal static IReadOnlyList<Scene> JoinScenes(Character saved, CastMember member)
    {
        Scene[] edited = [.. saved.Scenes.Where(s => s.IsEdited)];
        return [.. edited, .. member.Scenes.Where(s => edited.All(e => e.Chapter != s.Chapter))];
    }

    private static Scene[] ScenesOf(Sighting sighting) => sighting.Scene is { Text.Length: > 0 } scene ? [scene] : [];

    /// <summary>The user's personas stay as they are, and get only the chapters that no persona has yet.</summary>
    private static IReadOnlyList<Persona> AddTo(IReadOnlyList<Persona> saved, IReadOnlyList<Persona> written)
    {
        HashSet<ChapterRef> known = [.. saved.SelectMany(p => p.Chapters)];

        IEnumerable<Persona> kept = saved.Select(p =>
        {
            IReadOnlyList<ChapterRef> found = written.FirstOrDefault(w => Names.AreSame(w.Name, p.Name))?.Chapters ?? [];
            return p with { Chapters = [.. p.Chapters, .. found.Where(c => !known.Contains(c))] };
        });

        return [.. kept, .. written.Where(w => !saved.Any(p => Names.AreSame(w.Name, p.Name)))];
    }

    private static IReadOnlyList<Fact> WithoutRepeats(IEnumerable<Fact> facts) => [.. facts.DistinctBy(f => (f.Field, Quotes.Normalize(f.Value)))];
}
