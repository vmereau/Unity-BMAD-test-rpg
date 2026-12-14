using Game.Combat;
using NUnit.Framework;

/// <summary>
/// Edit Mode tests for PlayerCombat.AttackRefusalReason (spec-quiet-refused-attack-warning): expected non-attack clicks
/// (menu open, weapon sheathed) stay silent; a refusal while fighting names its first failing condition.
/// </summary>
public class AttackRefusalReasonTests
{
    private static string Reason(bool busy = false, bool inCombat = true, bool swimming = false, bool drinking = false,
        bool airborne = false, bool blocking = false, bool dodging = false, bool switchingWeapon = false) =>
        PlayerCombat.AttackRefusalReason(busy, inCombat, swimming, drinking, airborne, blocking, dodging, switchingWeapon);

    [Test]
    public void MenuClick_CursorUnlocked_IsSilent()
    {
        Assert.That(Reason(busy: true), Is.Null);
    }

    [Test]
    public void MenuClick_WhileAirborneAndBlocking_IsStillSilent()
    {
        Assert.That(Reason(busy: true, airborne: true, blocking: true), Is.Null);
    }

    [Test]
    public void SheathedClick_IsSilent()
    {
        Assert.That(Reason(inCombat: false), Is.Null);
    }

    [Test]
    public void SheathedClick_WhileAirborne_IsSilent()
    {
        Assert.That(Reason(inCombat: false, airborne: true), Is.Null);
    }

    [Test]
    public void DrawnAndAirborne_NamesAirborne()
    {
        Assert.That(Reason(airborne: true), Is.EqualTo("airborne"));
    }

    [Test]
    public void DrawnAndBlocking_NamesBlocking()
    {
        Assert.That(Reason(blocking: true), Is.EqualTo("blocking"));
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
    public void DrawnAndSwimming_NamesSwimming()
    {
        Assert.That(Reason(swimming: true), Is.EqualTo("swimming"));
    }

    [Test]
    public void DrawnAndDrinking_NamesDrinking()
    {
        Assert.That(Reason(drinking: true), Is.EqualTo("drinking"));
    }

    [Test]
    public void SeveralFailing_NamesTheFirstInGateOrder()
    {
        Assert.That(Reason(airborne: true, blocking: true, switchingWeapon: true), Is.EqualTo("airborne"));
        Assert.That(Reason(blocking: true, dodging: true), Is.EqualTo("blocking"));
    }

    [Test]
    public void Normal_DrawnGroundedFree_HasNoReason()
    {
        Assert.That(Reason(), Is.Null);
    }
}
