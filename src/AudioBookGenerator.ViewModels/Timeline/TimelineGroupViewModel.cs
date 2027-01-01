using System.Collections.ObjectModel;
using AudioBookGenerator.ViewModels.Characters;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>A book, or the events without a place in one, over its rows.</summary>
public sealed class TimelineGroupViewModel : ObservableObject
{
    internal TimelineGroupViewModel(string title, IEnumerable<TimelineRowViewModel> rows)
    {
        Title = title;
        Rows = [.. rows];
    }

    public string Title { get; }

    /// <summary>Never empty.</summary>
    public ObservableCollection<TimelineRowViewModel> Rows { get; }

    /// <summary>True when an event can go above the first row.</summary>
    public bool CanAdd => Rows[0].CanAddBeside;

    /// <summary>
    /// Takes what is saved now. A row that shows the same stays, because the user can be typing in it, or clicking a button of
    /// it: a text is saved in the middle of that click.
    /// </summary>
    internal void Follow(TimelineGroupViewModel saved)
    {
        List<TimelineRowViewModel> known = [.. Rows];
        HashSet<TimelineRowKey> keys = [.. saved.Rows.Select(r => r.Key)];
        List<TimelineRowViewModel> rows = [];
        foreach (TimelineRowViewModel row in saved.Rows)
        {
            // The event of a saved text is a new one, so its row has only the text to know it by.
            TimelineRowViewModel? same = known.Find(k => k.Key == row.Key) ?? known.Find(k => !keys.Contains(k.Key) && k.Shown == row.Shown);
            if (same is not null && same.Shown == row.Shown)
            {
                known.Remove(same);
                same.Follow(row);
                rows.Add(same);
            }
            else
            {
                rows.Add(row);
            }
        }

        TreeNodes.Show(Rows, rows);
        OnPropertyChanged(nameof(CanAdd));
    }
}
