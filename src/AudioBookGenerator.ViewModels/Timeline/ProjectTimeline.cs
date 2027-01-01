using AudioBookGenerator.Core.Stories;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>The chapters and the events of the open project, which the pages share.</summary>
internal sealed class ProjectTimeline(IProjectStore store)
{
    private string? _project;
    private StoryTimeline _story = new();

    public event EventHandler? Changed;

    /// <summary>All chapters, in the order of the books.</summary>
    public IReadOnlyList<ChapterRef> Chapters { get; private set; } = [];

    public IReadOnlyList<TimeGroup> Groups => TimeGroups.Of(_story, Chapters);

    /// <exception cref="DataException">A file cannot be read.</exception>
    public void Load(string? project)
    {
        _project = project;
        Chapters = project is null
            ? []
            : [.. store.GetBooks(project).SelectMany(b => store.GetChapterTitles(project, b).Select(t => new ChapterRef(b.Title, t)))];

        _story = project is null ? new StoryTimeline() : store.GetTimeline(project);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <exception cref="DataException">The change cannot be saved; then the timeline stays as it was.</exception>
    public void Change(Func<StoryTimeline, StoryTimeline> change)
    {
        StoryTimeline changed = change(_story);
        if (_project is null || changed == _story)
        {
            return;
        }

        store.SaveTimeline(_project, changed);
        _story = changed;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
