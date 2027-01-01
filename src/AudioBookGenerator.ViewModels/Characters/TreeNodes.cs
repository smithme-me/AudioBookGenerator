using System.Collections.ObjectModel;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>Changes only the nodes that differ: a node that leaves the tree, also for a moment, loses its selection and focus.</summary>
internal static class TreeNodes
{
    public static void Show<T>(ObservableCollection<T> shown, IReadOnlyList<T> wanted) where T : class
    {
        foreach (T gone in shown.Except(wanted).ToArray())
        {
            shown.Remove(gone);
        }

        for (int i = 0; i < wanted.Count; i++)
        {
            if (i < shown.Count && shown[i] == wanted[i])
            {
                continue;
            }

            shown.Remove(wanted[i]);
            shown.Insert(i, wanted[i]);
        }
    }
}
