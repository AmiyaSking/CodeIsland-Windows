namespace CodeIsland.WpfApp.Views;

/// <summary>
/// Owns the lifetime of HUD shell transitions. One transition may be in flight at a
/// time; renders and exit-state updates that arrive during it are folded into a
/// single deferred render instead of starting a second animation.
/// </summary>
internal sealed class HudMotionCoordinator
{
    private int _nextId;
    private int _activeId;
    private bool _inProgress;
    private bool _graceActive;
    private bool _defersVisualUpdates;
    private bool _renderPending;

    public bool IsInProgress => _inProgress;

    public bool IsProtected => _inProgress || _graceActive;

    public bool DefersVisualUpdates => _defersVisualUpdates;

    /// <summary>Starts a transition and returns its token.</summary>
    public int Begin()
    {
        _activeId = ++_nextId;
        _inProgress = true;
        _graceActive = false;
        _defersVisualUpdates = true;
        return _activeId;
    }

    /// <summary>True while <paramref name="transitionId"/> is the live transition.</summary>
    public bool IsCurrent(int transitionId) => _inProgress && transitionId == _activeId;

    /// <summary>Marks a transition complete and starts the short grace window.</summary>
    public void Complete(int transitionId)
    {
        if (transitionId != _activeId)
            return;

        _inProgress = false;
        _graceActive = true;
    }

    public void EndGrace() => _graceActive = false;

    /// <summary>Requests one deferred render while a transition is in flight.</summary>
    public bool TryDeferRender()
    {
        if (!_inProgress)
            return false;

        _renderPending = true;
        return true;
    }

    /// <summary>Takes and clears the deferred render flag.</summary>
    public bool ConsumeDeferredRender()
    {
        if (!_renderPending)
            return false;

        _renderPending = false;
        return true;
    }

    public void ReleaseVisualUpdateDeferral() => _defersVisualUpdates = false;

    /// <summary>Invalidates every in-flight transition, e.g. when the HUD is hidden.</summary>
    public void Reset()
    {
        _activeId = ++_nextId;
        _inProgress = false;
        _graceActive = false;
        _defersVisualUpdates = false;
        _renderPending = false;
    }
}
