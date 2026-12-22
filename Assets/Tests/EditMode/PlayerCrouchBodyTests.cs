using Game.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Edit Mode tests for the crouched body (spec-wolf-den-interior): CrouchRules, and the project's own numbers.</summary>
public class PlayerCrouchBodyTests
{
    private const string PLAYER = "Assets/_Game/Prefabs/Player/Player.prefab";
    private const string CONFIG = "Assets/_Game/Data/Config/PlayerConfig.asset";

    [Test]
    public void Next_Sneaking_ShrinksOnce()
    {
        Assert.AreEqual(CrouchRules.Step.Shrink, CrouchRules.Next(false, true, true, true));
        Assert.AreEqual(CrouchRules.Step.Keep, CrouchRules.Next(true, true, true, true));
        Assert.AreEqual(CrouchRules.Step.Keep, CrouchRules.Next(true, true, false, true));
    }

    [Test]
    public void Next_SneakOver_GrowsOnlyWithRoom()
    {
        Assert.AreEqual(CrouchRules.Step.Grow, CrouchRules.Next(true, false, true, true));
        Assert.AreEqual(CrouchRules.Step.Grow, CrouchRules.Next(true, false, true, false), "a stagger in the open");
        Assert.AreEqual(CrouchRules.Step.Keep, CrouchRules.Next(false, false, true, true));
    }

    [Test]
    public void Next_NoRoom_StaysShort_AndSneaksAgainOnceFree()
    {
        Assert.AreEqual(CrouchRules.Step.Keep, CrouchRules.Next(true, false, false, false), "still staggered");
        Assert.AreEqual(CrouchRules.Step.CrouchAgain, CrouchRules.Next(true, false, false, true));
    }

    [Test]
    public void CentreY_KeepsTheFeet()
    {
        float centre = CrouchRules.CentreY(0.9f, 1.7f, 1.15f);
        Assert.AreEqual(0.9f - 0.85f, centre - 0.575f, 1e-4f);
        Assert.AreEqual(0.9f, CrouchRules.CentreY(0.9f, 1.7f, 1.7f), 1e-4f);
    }

    [Test]
    public void ClampHeight_IsNeverLessThanTheCapsulesEnds_NorTallerThanStanding()
    {
        Assert.AreEqual(0.6f, CrouchRules.ClampHeight(0.1f, 0.3f, 1.7f), 1e-4f);
        Assert.AreEqual(1.7f, CrouchRules.ClampHeight(3f, 0.3f, 1.7f), 1e-4f);
        Assert.AreEqual(1.15f, CrouchRules.ClampHeight(1.15f, 0.3f, 1.7f), 1e-4f);
    }

    [Test]
    public void PivotHeight_FollowsTheRoof_BetweenItsLimits()
    {
        Assert.AreEqual(1.6f, CameraRigMath.PivotHeight(float.PositiveInfinity, 0.8f, 1.6f), "no roof");
        Assert.AreEqual(1.6f, CameraRigMath.PivotHeight(2f, 0.8f, 1.6f));
        Assert.AreEqual(1.2f, CameraRigMath.PivotHeight(1.2f, 0.8f, 1.6f), 1e-4f);
        Assert.AreEqual(0.8f, CameraRigMath.PivotHeight(0.3f, 0.8f, 1.6f), 1e-4f);
    }

    [Test]
    public void UnderALowRoof_NoJump_AndTheDodgeKeyDoesNothing()
    {
        CursorLockMode cursor = Cursor.lockState;
        Cursor.lockState = CursorLockMode.Locked;   // a free cursor closes the same gates
        var go = new GameObject("Player_Test");
        try
        {
            var state = go.AddComponent<PlayerStateManager>();
            Assert.IsTrue(state.CanJump(), "in the open");
            Assert.IsTrue(state.CanDodge(), "in the open");
            state.SetUnderLowRoof(true);
            Assert.IsFalse(state.CanJump());
            Assert.IsFalse(state.CanDodge());

            // DodgeController has its own list of gates: past the low roof one it would need its stamina and config.
            var dodge = go.AddComponent<Game.Combat.DodgeController>();
            const System.Reflection.BindingFlags PRIVATE = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Game.Combat.DodgeController).GetField("_stateManager", PRIVATE).SetValue(dodge, state);
            typeof(Game.Combat.DodgeController).GetMethod("OnDodgeStarted", PRIVATE)
                .Invoke(dodge, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
            Assert.IsFalse(state.IsDodging);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Cursor.lockState = cursor;
        }
    }

    // A passage 1.6 m wide and 1.4 m high in one mesh collider, like the den's shell: a probe that starts against its wall
    // must still find its roof.
    [TestCase(0f)]
    [TestCase(0.5f)]
    [TestCase(-0.62f)]
    public void RoofHeight_FindsTheRoof_AgainstAWallOfTheSameMesh(float side)
    {
        var passage = new GameObject("Passage_Test");
        var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER).GetComponent<PlayerCrouchBody>().gameObject);
        var mesh = new Mesh
        {
            vertices = new[] { new Vector3(-0.8f, 0, -5), new Vector3(-0.8f, 1.4f, -5), new Vector3(0.8f, 1.4f, -5), new Vector3(0.8f, 0, -5),
                               new Vector3(-0.8f, 0, 5), new Vector3(-0.8f, 1.4f, 5), new Vector3(0.8f, 1.4f, 5), new Vector3(0.8f, 0, 5) },
            triangles = new[] { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6 },
        };
        try
        {
            var at = new Vector3(3000f, 500f, 3000f);
            passage.transform.position = at;
            passage.AddComponent<MeshCollider>().sharedMesh = mesh;
            player.transform.position = at + Vector3.right * side;
            var body = player.GetComponent<PlayerCrouchBody>();
            const System.Reflection.BindingFlags PRIVATE = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(PlayerCrouchBody).GetMethod("Awake", PRIVATE).Invoke(body, null);
            Physics.SyncTransforms();
            Assert.AreEqual(1.4f, body.RoofHeight(0.35f, 2f), 0.02f);
            Assert.AreEqual(1.4f, body.RoofHeight(0.28f, 2f), 0.02f);
            player.transform.position = at + Vector3.right * 20f;
            Physics.SyncTransforms();
            Assert.IsTrue(float.IsPositiveInfinity(body.RoofHeight(0.35f, 2f)), "in the open");
        }
        finally
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(passage);
            Object.DestroyImmediate(mesh);
        }
    }

    [Test]
    public void Project_APlayerFitsTheDensPassage_OnlyCrouched()
    {
        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PLAYER);
        var config = AssetDatabase.LoadAssetAtPath<PlayerConfigSO>(CONFIG);
        Assert.IsNotNull(player.GetComponent<PlayerCrouchBody>(), "on the player prefab");
        var body = player.GetComponent<CharacterController>();
        float feet = body.center.y - body.height * 0.5f;
        const float ROOF = 1.4f;
        Assert.Greater(feet + body.height, ROOF, "standing");
        Assert.Less(feet + config.crouchedHeight + body.skinWidth, ROOF - 0.05f, "crouched");
    }
}
