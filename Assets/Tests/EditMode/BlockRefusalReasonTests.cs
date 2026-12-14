using Game.Combat;
using NUnit.Framework;

/// <summary>
/// Edit Mode tests for PlayerCombat.BlockRefusalReason: expected non-block right clicks (menu open, weapon sheathed) stay
/// silent; a refusal while fighting names its first failing condition.
/// </summary>
public class BlockRefusalReasonTests
{
    private static string Reason(bool busy = false, bool inCombat = true, bool swimming = false, bool drinking = false,
        bool airborne = false, bool dodging = false, bool switchingWeapon = false) =>
        PlayerCombat.BlockRefusalReason(busy, inCombat, swimming, drinking, airborne, dodging, switchingWeapon);

    [Test]
    public void MenuClick_CursorUnlocked_IsSilent()
    {
        Assert.That(Reason(busy: true, airborne: true), Is.Null);
    }

    [Test]
    public void SheathedClick_IsSilent()
    {
        Assert.That(Reason(inCombat: false, dodging: true), Is.Null);
    }

    [Test]
    public void DrawnAndAirborne_NamesAirborne()
    {
        Assert.That(Reason(airborne: true), Is.EqualTo("airborne"));
    }

    [Test]
    public void DrawnAndDodging_NamesDodging()
    {
        Assert.That(Reason(dodging: true), Is.EqualTo("dodging"));
    }

    [Test]
    public void DrawnAndSwitching_NamesDrawingSheathing()
    {
        Assert.That(Reason(switchingWeapon: true), Is.EqualTo("drawing / sheathing"));
    }

    [Test]
    public void SwimmingWins_OverLaterReasons()
    {
        Assert.That(Reason(swimming: true, airborne: true, dodging: true), Is.EqualTo("swimming"));
    }

    [Test]
    public void DrinkingBeforeAirborne()
    {
        Assert.That(Reason(drinking: true, airborne: true), Is.EqualTo("drinking"));
    }

    [Test]
    public void NothingFails_ReturnsNull()
    {
        Assert.That(Reason(), Is.Null);
    }

    // Lockstep with the gate: whenever EvaluateCanBlock refuses a drawn, free player, a reason is named; when it allows,
    // none is. A new CanBlock condition without a reason fails here instead of going silent.
    [Test]
    public void Reason_MatchesEvaluateCanBlock_ForEveryCombination()
    {
        for (int mask = 0; mask < 32; mask++)
        {
            bool busy = (mask & 1) != 0, airborne = (mask & 2) != 0, dodging = (mask & 4) != 0,
                switching = (mask & 8) != 0, inCombat = (mask & 16) != 0;
            bool allowed = Game.Player.PlayerStateManager.EvaluateCanBlock(busy, airborne, dodging, switching, inCombat);
            string reason = Reason(busy: busy, inCombat: inCombat, airborne: airborne, dodging: dodging,
                switchingWeapon: switching);
            bool expectWarning = !allowed && !busy && inCombat;
            Assert.That(reason != null, Is.EqualTo(expectWarning), $"mask {mask}");
        }
    }
}
