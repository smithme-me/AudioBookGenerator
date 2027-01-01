using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

public sealed record AudiobookRequest(
    string Project, Book Book, IReadOnlyList<ChapterText> Chapters, ModelServer Model, SpeechServers Speech, AudioFormat Format);
