namespace Game.UI
{
    /// <summary>
    /// Optional on a hub tab root, beside <see cref="IScreenPanel"/>: a tab that can refuse to open (the Map tab with no
    /// map carried, spec-map-tab). <see cref="UIScreenManager"/> asks it before opening (root still inactive) and on every
    /// strip refresh (root possibly open), shows the refusal as a NOT POSSIBLE toast, greys the tab's word while it
    /// refuses and closes the open tab when it starts refusing. It must work in both states.
    /// </summary>
    public interface ITabGate
    {
        /// <summary>True when the tab may open; otherwise <paramref name="refusal"/> is the toast line (the hero's words).</summary>
        bool CanOpen(out string refusal);
    }
}
