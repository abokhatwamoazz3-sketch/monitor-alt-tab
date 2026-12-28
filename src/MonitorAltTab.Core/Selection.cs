namespace MonitorAltTab.Core;

/// <summary>Which entry of the open switcher is highlighted. Moving past either end wraps round.</summary>
public sealed class Selection
{
    public int Count { get; }
    public int Index { get; private set; }

    /// <summary>Starts on the second window (the one used just before), like Alt+Tab,
    /// or on the first when the active window is not on this monitor or there is only one.</summary>
    public Selection(int count, bool firstIsActive = true)
    {
        Count = count;
        Index = count == 0 ? -1 : (count > 1 && firstIsActive ? 1 : 0);
    }

    public void Next() { if (Count > 0) Index = (Index + 1) % Count; }
    public void Previous() { if (Count > 0) Index = (Index - 1 + Count) % Count; }

    public void Set(int index)
    {
        if (index >= 0 && index < Count) Index = index;
    }
}
