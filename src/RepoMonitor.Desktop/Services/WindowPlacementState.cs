namespace RepoMonitor.Desktop.Services;

public sealed class WindowPlacementState
{
    public double Left { get; set; }
    public double Top { get; set; }
    public bool IsAlwaysOnTop { get; set; }
    public bool IsPinned { get; set; }
}