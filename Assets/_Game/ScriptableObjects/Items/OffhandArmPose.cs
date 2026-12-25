namespace Game.Inventory
{
    /// <summary>
    /// Left-arm pose an off-hand item asks for (spec-sword-shield-take-combo): the <c>LeftArm</c> Animator layer holds it in
    /// idle and locomotion (actions play the clips' arm), while <see cref="None"/> always leaves the clips' own arm
    /// (empty hand). Append only: assets and the Animator's <c>OffhandArmPose</c> int store the value.
    /// <see cref="ShieldLowReady"/> (spec-shield-grip-categories): the forearm level across the front, a shield fixed to it
    /// upright and facing forward; the block clip keeps its own arm.
    /// </summary>
    public enum OffhandArmPose
    {
        None = 0,
        TorchHold = 1,
        ShieldLowReady = 2,
    }
}
