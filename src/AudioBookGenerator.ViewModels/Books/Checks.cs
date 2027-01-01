namespace AudioBookGenerator.ViewModels.Books;

internal static class Checks
{
    /// <summary>The state of the box above some boxes: null when only a part of them is checked.</summary>
    public static bool? Of(int isChecked, int all)
    {
        if (isChecked == 0)
        {
            return false;
        }

        return isChecked == all ? true : null;
    }
}
