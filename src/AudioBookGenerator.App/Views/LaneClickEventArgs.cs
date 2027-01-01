using AudioBookGenerator.ViewModels.Audiobooks;

namespace AudioBookGenerator.App.Views;

internal sealed class LaneClickEventArgs(LaneViewModel lane) : EventArgs
{
    public LaneViewModel Lane { get; } = lane;
}
