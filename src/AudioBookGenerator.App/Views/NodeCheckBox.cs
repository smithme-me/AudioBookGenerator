using Avalonia.Controls;

namespace AudioBookGenerator.App.Views;

/// <summary>The box of a tree node. Two quick clicks change it two times, and do not open or close the node.</summary>
internal sealed class NodeCheckBox : CheckBox
{
    public NodeCheckBox() => DoubleTapped += (_, e) => e.Handled = true;

    protected override Type StyleKeyOverride => typeof(CheckBox);
}
