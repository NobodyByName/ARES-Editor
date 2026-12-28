namespace Ares.Editor.App.Studio;

/// <summary>Which tab is open, and what it should show first.</summary>
public sealed class StudioNavigator
{
    /// <summary>Raised when another tab, or something else in the same tab, is opened.</summary>
    public event Action? Changed;

    /// <summary>The open tab.</summary>
    public StudioTab Current { get; private set; } = StudioTabs.All[0];

    /// <summary>What the tab should show first (an ARC's key, a quest's id), or null.</summary>
    public string? Target { get; private set; }

    /// <summary>Opens a tab.</summary>
    /// <param name="key">Its key.</param>
    /// <param name="target">What it should show first, or null.</param>
    public void Open(string key, string? target = null)
    {
        if (StudioTabs.All.FirstOrDefault(tab => tab.Key == key) is not { } found)
        {
            return;
        }

        Current = found;
        Target = target;
        Changed?.Invoke();
    }
}
