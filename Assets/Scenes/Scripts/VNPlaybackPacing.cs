public enum VNPlaybackAction { None, FinishTyping, Advance }

// Dialogue timing is independent of the UI so opening a panel cannot accumulate
// a backlog of advances, and reaching choices can never select an option.
public sealed class VNPlaybackPacing
{
    public bool AutoEnabled { get; private set; }
    public bool SkipEnabled { get; private set; }
    float elapsed;

    public void ToggleAuto(bool canAdvance)
    {
        if (!canAdvance && !AutoEnabled) return;
        AutoEnabled = !AutoEnabled;
        SkipEnabled = false;
        ResetWait();
    }
    public void ToggleSkip(bool canAdvance)
    {
        if (!canAdvance && !SkipEnabled) return;
        SkipEnabled = !SkipEnabled;
        AutoEnabled = false;
        ResetWait();
    }
    public void ResetWait() { elapsed = 0f; }
    public void Stop() { AutoEnabled = false; SkipEnabled = false; ResetWait(); }

    public VNPlaybackAction Tick(bool canAdvance, bool atChoices, bool blocked, bool typing,
        float delta, float autoDelay, float skipDelay)
    {
        if (atChoices) SkipEnabled = false;
        if (!canAdvance || atChoices || blocked || (!AutoEnabled && !SkipEnabled))
        {
            ResetWait();
            return VNPlaybackAction.None;
        }
        if (typing)
        {
            ResetWait();
            return SkipEnabled ? VNPlaybackAction.FinishTyping : VNPlaybackAction.None;
        }
        elapsed += System.Math.Max(0f, delta);
        float delay = SkipEnabled ? System.Math.Max(0.05f, skipDelay) : System.Math.Max(0.1f, autoDelay);
        if (elapsed < delay) return VNPlaybackAction.None;
        ResetWait();
        return VNPlaybackAction.Advance;
    }
}
