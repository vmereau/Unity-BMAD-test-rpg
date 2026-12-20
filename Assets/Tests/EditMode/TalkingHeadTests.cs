using Game.AI;
using Game.Audio;
using Game.Core;
using Game.Editor.Characters;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>spec-npc-talking-head-prototype, spec-npc-talking-heads-batch-1, -2: blend shapes survive the bakes; every talking head
/// and the lines of every NPC that wears one are complete.</summary>
public class TalkingHeadTests
{
    private const string HEADS = "Assets/_Game/Data/Characters/Heads/";
    private static readonly string[] Shapes =
    {
        "Mouth_A", "Mouth_B", "Mouth_C", "Mouth_D", "Mouth_E", "Mouth_F", "Mouth_G", "Mouth_H", "Blink",
        "LookLeft", "LookRight", "LookUp", "LookDown", "Smile", "Sad",
    };

    // Two triangles low on the mesh (y 1..1.2) and one above them that the shape moves.
    private static Mesh ShapedMesh(out Vector3[] deltas)
    {
        var mesh = new Mesh
        {
            vertices = new[] { new Vector3(0, 1, 0), new Vector3(.1f, 1, 0), new Vector3(0, 1.2f, 0), new Vector3(0, 2, 0), new Vector3(.1f, 2, 0), new Vector3(0, 2.2f, 0) },
            triangles = new[] { 0, 1, 2, 3, 4, 5 },
            uv = new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.right, Vector2.up },
        };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        deltas = new Vector3[6];
        deltas[3] = deltas[4] = deltas[5] = new Vector3(0, 0, .02f);
        mesh.AddBlendShapeFrame("Open", 100f, deltas, null, null);
        return mesh;
    }

    private static Vector3[] Deltas(Mesh mesh, int shape)
    {
        var deltas = new Vector3[mesh.vertexCount];
        mesh.GetBlendShapeFrameVertices(shape, 0, deltas, null, null);
        return deltas;
    }

    [Test]
    public void Transfer_ScalesAndTurnsTheShapes()
    {
        var source = ShapedMesh(out _);
        var baked = Object.Instantiate(source);
        baked.ClearBlendShapes();
        var m = Matrix4x4.TRS(Vector3.one, Quaternion.Euler(0, 90, 0), Vector3.one * 2f);
        BlendShapeBaker.Transfer(source, baked, m);
        Assert.AreEqual(1, baked.blendShapeCount);
        Assert.AreEqual("Open", baked.GetBlendShapeName(0));
        Vector3 moved = Deltas(baked, 0)[3];
        Assert.Less(Vector3.Distance(moved, new Vector3(.04f, 0, 0)), 1e-5f, "a delta turns and scales but doesn't translate");
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(baked);
    }

    [Test]
    public void NeckUvRepair_KeepsTheShapes()
    {
        var mesh = ShapedMesh(out Vector3[] deltas);
        Assert.AreEqual(1, SkinnedNeckBaker.RepairNeckUV(mesh, .9f, 1.5f, 1f));
        Assert.AreEqual(9, mesh.vertexCount);
        Assert.AreEqual(1, mesh.blendShapeCount);
        Vector3[] kept = Deltas(mesh, 0);
        for (int i = 0; i < deltas.Length; i++) Assert.Less(Vector3.Distance(deltas[i], kept[i]), 1e-6f);
        for (int i = 6; i < 9; i++) Assert.AreEqual(Vector3.zero, kept[i], "copies of vertices the shape doesn't move");
        Object.DestroyImmediate(mesh);
    }

    [Test]
    public void SavingOverAnExistingMesh_KeepsTheShapesOnce()
    {
        const string path = "Assets/Tests/EditMode/TalkingHeadTests_Temp.asset";
        try
        {
            SkinnedMeshBaker.SaveMesh(ShapedMesh(out Vector3[] deltas), path);
            Mesh saved = SkinnedMeshBaker.SaveMesh(ShapedMesh(out _), path);
            Assert.AreEqual(1, saved.blendShapeCount);
            Assert.AreEqual(1, saved.GetBlendShapeFrameCount(0));
            Vector3[] kept = Deltas(saved, 0);
            for (int i = 0; i < deltas.Length; i++) Assert.Less(Vector3.Distance(deltas[i], kept[i]), 1e-6f);
        }
        finally { AssetDatabase.DeleteAsset(path); }
    }

    [Test]
    public void ShapesBelow_FindsAShapeThatMovesTheNeck()
    {
        var mesh = ShapedMesh(out _);
        CollectionAssert.IsEmpty(BlendShapeBaker.ShapesBelow(mesh, 1.5f));
        CollectionAssert.IsNotEmpty(BlendShapeBaker.ShapesBelow(mesh, 2.1f));
        Object.DestroyImmediate(mesh);
    }

    [Test]
    public void TalkingHeads_HaveEveryShape_AndLeaveTheNeckStill()
    {
        int found = 0;
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(SkinnedHeadVariantBaker.TALKING_NORMAL);
        Assert.IsTrue(normal != null, $"Missing {SkinnedHeadVariantBaker.TALKING_NORMAL}");
        foreach (string guid in AssetDatabase.FindAssets("t:HeadAppearanceSO", new[] { HEADS.TrimEnd('/') }))
        {
            var head = AssetDatabase.LoadAssetAtPath<HeadAppearanceSO>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.AreEqual(head.Face != null, head.Mesh.blendShapeCount > 0, $"{head.name}: a face config goes with blend shapes");
            if (head.Face == null) continue;
            found++;
            foreach (string shape in Shapes) Assert.GreaterOrEqual(head.Mesh.GetBlendShapeIndex(shape), 0, $"{head.name}: {shape}");
            CollectionAssert.IsEmpty(BlendShapeBaker.ShapesBelow(head.Mesh, 1.585f + 1e-4f), $"{head.name}: the neck ring must not move");
            Assert.AreSame(normal, head.Material.GetTexture("_BumpMap"), $"{head.name}: the shared normal map");
        }
        Assert.GreaterOrEqual(found, 22, "the 4 heads with a Meshy source, the 10 made from the shipped head and the 8 of spec-camp-worker-roster");
    }

    [Test]
    public void TalkingNpcs_HaveMouthDataForEveryClip()
    {
        int found = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:NPCEntity", new[] { "Assets/_Game/Data/NPCs" }))
        {
            var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>(AssetDatabase.GUIDToAssetPath(guid));
            if (npc.Head == null || npc.Head.Face == null || npc.Voice == null) continue;
            int takes = 0;
            foreach (VoiceClip take in npc.Voice.Clips)
            {
                if (take.clip == null) continue;
                takes++;
                Assert.IsFalse(take.mouth.IsEmpty, $"{take.clip.name}: run Tools/Audio/Make Lip Sync Data on {npc.Voice.name}");
            }
            if (takes > 0) found++;
        }
        Assert.GreaterOrEqual(found, 18, "the 14 men with a talking head of their own and the 4 site leads who borrow one");
    }

    [Test]
    public void SpeechPlayback_EndsWithItsSource()
    {
        var speaker = new GameObject("Speaker");
        var source = speaker.AddComponent<AudioSource>();
        source.clip = AudioClip.Create("line", 100, 1, 44100, false);
        var mouth = new MouthTrack();
        try
        {
            Assert.IsFalse(SpeechPlayback.TryGet(speaker.transform, out _));
            SpeechPlayback.Begin(speaker.transform, source, mouth);
            Assert.IsTrue(SpeechPlayback.TryGet(speaker.transform, out SpokenSound sound));
            Assert.AreSame(source.clip, sound.Clip);
            Assert.AreSame(mouth, sound.Mouth);
            Assert.IsFalse(SpeechPlayback.TryGet(null, out _));
            SpeechPlayback.End(source);
            Assert.IsFalse(SpeechPlayback.TryGet(speaker.transform, out _));
        }
        finally
        {
            SpeechPlayback.End(source);
            Object.DestroyImmediate(source.clip);
            Object.DestroyImmediate(speaker);
        }
    }
}
