namespace Game.Combat
{
    /// <summary>A body that bleeds: the blood its hit effects are tinted with. On the same GO as its <see cref="IDamageable"/>.</summary>
    public interface IBloodSource
    {
        /// <summary>Null = the hit effect set's default blood.</summary>
        BloodSO Blood { get; }
    }
}
