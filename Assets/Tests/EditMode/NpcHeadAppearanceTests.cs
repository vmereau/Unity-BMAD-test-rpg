using Game.AI;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// spec-npc-head-variants: <see cref="NpcHeadAppearance"/> swaps the Head SMR to a compatible <see cref="HeadAppearanceSO"/>,
/// keeps the default head otherwise, and every shipped head fits the NPC model.
/// </summary>
public class NpcHeadAppearanceTests
{
    private const string VARIANT = "Assets/_Game/Prefabs/Entities/Humanoids/NPC_base Variant.prefab";
    private const string HEADS = "Assets/_Game/Data/Characters/Heads/";
    private const string NPCS = "Assets/_Game/Data/NPCs/";

    private static readonly (string npc, string head)[] Assigned =
    {
        ("Warden/NPC_Warden", "WardenTalking"), ("Cook/NPC_Cook", "CookTalking"),
        ("BlackSmith/NPC_Blacksmith", "BlacksmithTalking"), ("TentMate/NPC_TentMate", "TentMateTalking"),
        // spec-npc-faces-second-batch
        ("BeatenWorker/NPC_BeatenWorker", "TamTalking"), ("StashOwner/NPC_StashOwner", "BrannTalking"),
        ("Storekeeper/NPC_Storekeeper", "StorekeeperTalking"), ("RacketGuard/NPC_RacketGuard", "HarlTalking"),
        ("DockGuard/NPC_DockGuard", "DockGuardTalking"), ("CompanyGuard/NPC_CompanyGuard_ArrivalLeft", "GuardLeftTalking"),
        ("CompanyGuard/NPC_CompanyGuard_ArrivalRight", "GuardRightTalking"),
        ("WarehouseGuard/NPC_WarehouseGuard", "WarehouseGuardTalking"), ("Bandit/NPC_Bandit", "BanditTalking"),
        // spec-npc-talking-heads-batch-1: Warden, TentMate and Storekeeper moved to their talking heads (above).
        ("KitchenHand/NPC_KitchenHand", "TobTalking"),
        // spec-npc-talking-heads-batch-2: every other painted / portrait head moved to its talking one; the site leads and
        // sandbox NPCs wear the head of the man they shared a painted one with.
        ("FarmReeve/NPC_FarmReeve", "WarehouseGuardTalking"), ("LeadHunter/NPC_LeadHunter", "CorvinTalking"),
        ("QuarryOverseer/NPC_QuarryOverseer", "BanditTalking"), ("TimberBoss/NPC_TimberBoss", "GuardRightTalking"),
        ("SandboxMark/NPC_SandboxMark", "BlacksmithTalking"), ("SandboxMerchant/NPC_SandboxMerchant", "BlacksmithTalking"),
        ("SandboxTrainer/NPC_SandboxTrainer", "BlacksmithTalking"),
        // spec-arena-fights-4-one-fight: the arena's first fighter and organiser; own portrait heads since the camp roster.
        ("Ebb/NPC_Ebb", "EbbTalking"), ("Silas/NPC_Silas", "SilasTalking"),
        // spec-arena-fights-5-trainer: the Arena Fighter, rung 3 and trainer.
        ("Jean/NPC_Jean", "JeanTalking"),
        // spec-arena-fights-6-full-ladder: rung 2 and the champion.
        ("Gorm/NPC_Gorm", "GormTalking"), ("Cassius/NPC_Cassius", "CassiusTalking"),
        // spec-arena-fights-7-crowd: the nameless camp workers who watch the fights.
        ("CampWorker/NPC_CampWorker_Quarry", "CookTalking"), ("CampWorker/NPC_CampWorker_Timber", "TobTalking"),
        ("CampWorker/NPC_CampWorker_Field", "TamTalking"),
        // spec-camp-worker-roster: WorkerA..D (three workers each, never two in one work site, evening group or home) and
        // GuardA / GuardB (one day and one night guard each); the rest keep a borrowed head (table in the spec).
        ("CampWorker/NPC_CampWorker_Field1", "WorkerATalking"), ("CampWorker/NPC_CampWorker_Field2", "WorkerBTalking"),
        ("CampWorker/NPC_CampWorker_Field3", "WorkerCTalking"), ("CampWorker/NPC_CampWorker_Field4", "WorkerDTalking"),
        ("CampWorker/NPC_CampWorker_Field5", "StorekeeperTalking"),
        ("CampWorker/NPC_CampWorker_Quarry1", "WorkerBTalking"), ("CampWorker/NPC_CampWorker_Quarry2", "WorkerCTalking"),
        ("CampWorker/NPC_CampWorker_Quarry3", "WorkerATalking"), ("CampWorker/NPC_CampWorker_Quarry4", "WorkerDTalking"),
        ("CampWorker/NPC_CampWorker_Quarry5", "TobTalking"),
        ("CampWorker/NPC_CampWorker_Timber1", "WorkerCTalking"), ("CampWorker/NPC_CampWorker_Timber2", "WorkerDTalking"),
        ("CampWorker/NPC_CampWorker_Timber3", "WorkerBTalking"), ("Emmet/NPC_CampWorker_Timber4", "WorkerATalking"),
        ("Piers/NPC_CampWorker_Timber5", "BlacksmithTalking"),
        ("CampGuard/NPC_CompanyGuard_FarmWatch", "GuardATalking"),
        ("CampGuard/NPC_CompanyGuard_QuarryRoad", "GuardBTalking"),
        ("CampGuard/NPC_CompanyGuard_SideEntrance", "WarehouseGuardTalking"),
        ("CampGuard/NPC_CompanyGuard_NorthPost", "GuardATalking"),
        ("NightGuard/NPC_CompanyGuard_NightPatrol", "GuardBTalking"),
        ("UnderkeepDay/NPC_CompanyGuard_UnderkeepDay", "GuardRightTalking"),
        ("UnderkeepNight/NPC_CompanyGuard_UnderkeepNight", "WarehouseGuardTalking"),
        // The camp polish pass (Editor/NPCs/CampCast): new workers and guards, the innkeeper and the doctor.
        ("CampWorker/NPC_CampWorker_Quarry6", "WorkerETalking"), ("CampWorker/NPC_CampWorker_Quarry7", "WorkerFTalking"),
        ("CampWorker/NPC_CampWorker_Field6", "WorkerGTalking"), ("CampWorker/NPC_CampWorker_Timber6", "WorkerFTalking"),
        ("Carpenter/NPC_CampWorker_Timber7", "WorkerGTalking"), ("Wat/NPC_Wat", "WorkerDTalking"), ("Jory/NPC_Jory", "WorkerFTalking"), ("Ansel/NPC_Ansel", "WorkerCTalking"), ("Colm/NPC_CampWorker_Dock1", "WorkerETalking"),
        ("CampGuard/NPC_CompanyGuard_Sergeant", "GuardCTalking"), ("CampGuard/NPC_CompanyGuard_FortRoad", "DockGuardTalking"),
        ("CampGuard/NPC_CompanyGuard_Watchman", "GuardDTalking"), ("CampGuard/NPC_CompanyGuard_CompanyYard", "GuardLeftTalking"),
        ("Innkeeper/NPC_Innkeeper", "InnkeeperTalking"), ("Doctor/NPC_Doctor", "DoctorTalking"),
        ("HunterSkinner/NPC_HunterSkinner", "WorkerETalking"), ("HunterFletcher/NPC_HunterFletcher", "WorkerBTalking"),
    };

    private GameObject _root;
    private GameObject _go;
    private NpcHeadAppearance _appearance;
    private SkinnedMeshRenderer _renderer;
    private Mesh _defaultMesh;
    private Material _defaultMaterial;

    [SetUp]
    public void SetUp()
    {
        _root = PrefabUtility.LoadPrefabContents(VARIANT);
        var prefabAppearance = _root.GetComponent<NpcHeadAppearance>();
        Assert.IsTrue(prefabAppearance != null, "NPC_base Variant has no NpcHeadAppearance");
        var prefabHead = prefabAppearance.HeadRenderer;
        Assert.IsTrue(prefabHead != null, "NpcHeadAppearance has no Head renderer wired");
        _defaultMesh = prefabHead.sharedMesh;
        _defaultMaterial = prefabHead.sharedMaterial;

        _go = new GameObject("HeadTest");
        _renderer = _go.AddComponent<SkinnedMeshRenderer>();
        _renderer.sharedMesh = _defaultMesh;
        _renderer.bones = prefabHead.bones;
        _renderer.rootBone = prefabHead.rootBone;
        _renderer.sharedMaterial = _defaultMaterial;
        _appearance = _go.AddComponent<NpcHeadAppearance>();
        var so = new SerializedObject(_appearance);
        so.FindProperty("_headRenderer").objectReferenceValue = _renderer;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
        if (_root != null) PrefabUtility.UnloadPrefabContents(_root);
    }

    private static HeadAppearanceSO LoadHead(string name)
    {
        var head = AssetDatabase.LoadAssetAtPath<HeadAppearanceSO>($"{HEADS}HeadAppearance_{name}.asset");
        Assert.IsTrue(head != null, $"Missing {HEADS}HeadAppearance_{name}.asset");
        return head;
    }

    private HeadAppearanceSO Wrap(Mesh mesh)
    {
        var head = ScriptableObject.CreateInstance<HeadAppearanceSO>();
        head.name = "TestHead";
        head.EditorSet(mesh, LoadHead("Cook").Material);
        return head;
    }

    private void AssertDefaultKept()
    {
        Assert.AreSame(_defaultMesh, _renderer.sharedMesh);
        Assert.AreSame(_defaultMaterial, _renderer.sharedMaterial);
    }

    [Test]
    public void Variant_WiresTheModelHeadRenderer()
    {
        var appearance = _root.GetComponent<NpcHeadAppearance>();
        Assert.AreEqual(_root.transform.Find("Character/Head"), appearance.HeadRenderer.transform);
    }

    [Test]
    public void Apply_CompatibleHead_SwapsMeshAndMaterial()
    {
        var head = LoadHead("Warden");
        Assert.IsTrue(_appearance.Apply(head));
        Assert.AreSame(head.Mesh, _renderer.sharedMesh);
        Assert.AreSame(head.Material, _renderer.sharedMaterial);
    }

    [Test]
    public void Apply_NullHead_KeepsDefault()
    {
        Assert.IsFalse(_appearance.Apply(null));
        Assert.AreSame(_defaultMesh, _renderer.sharedMesh);
        Assert.AreSame(_defaultMaterial, _renderer.sharedMaterial);
    }

    [Test]
    public void Apply_HeadWithoutMaterial_KeepsRendererMaterial()
    {
        var head = ScriptableObject.CreateInstance<HeadAppearanceSO>();
        head.EditorSet(LoadHead("Cook").Mesh, null);
        try
        {
            Assert.IsTrue(_appearance.Apply(head));
            Assert.AreSame(head.Mesh, _renderer.sharedMesh);
            Assert.AreSame(_defaultMaterial, _renderer.sharedMaterial);
        }
        finally { Object.DestroyImmediate(head); }
    }

    [Test]
    public void Apply_BindPoseCountMismatch_KeepsDefault()
    {
        var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up, Vector3.right }, triangles = new[] { 0, 1, 2 } };
        mesh.bindposes = new[] { Matrix4x4.identity };
        var head = Wrap(mesh);
        try
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("HeadTest: head TestHead is incompatible.*1 bind poses"));
            Assert.IsFalse(_appearance.Apply(head));
            AssertDefaultKept();
        }
        finally { Object.DestroyImmediate(head); Object.DestroyImmediate(mesh); }
    }

    [Test]
    public void Apply_RendererBoneCountMismatch_KeepsDefault()
    {
        _renderer.bones = new Transform[0];
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("renderer has 0 bones"));
        Assert.IsFalse(_appearance.Apply(LoadHead("Warden")));
        AssertDefaultKept();
    }

    [Test]
    public void IsCompatible_BoneIndexOutOfRange_Rejected()
    {
        var mesh = Object.Instantiate(_defaultMesh);
        try
        {
            var weights = new BoneWeight[mesh.vertexCount];
            for (int i = 0; i < weights.Length; i++) weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
            weights[0] = new BoneWeight { boneIndex0 = mesh.bindposeCount, weight0 = 1 };
            mesh.boneWeights = weights;
            Assert.IsFalse(NpcHeadAppearance.IsCompatible(mesh, _defaultMesh, out string reason));
            StringAssert.Contains("out of range", reason);
        }
        finally { Object.DestroyImmediate(mesh); }
    }

    [Test]
    public void IsCompatible_NoBoneWeights_Rejected()
    {
        var mesh = Object.Instantiate(_defaultMesh);
        try
        {
            mesh.boneWeights = new BoneWeight[0];
            Assert.IsFalse(NpcHeadAppearance.IsCompatible(mesh, _defaultMesh, out string reason));
            StringAssert.Contains("no bone weights", reason);
        }
        finally { Object.DestroyImmediate(mesh); }
    }

    [Test]
    public void IsCompatible_DifferentBindPose_Rejected()
    {
        var mesh = Object.Instantiate(_defaultMesh);
        try
        {
            var poses = mesh.bindposes;
            poses[0] = Matrix4x4.Translate(Vector3.up) * poses[0];
            mesh.bindposes = poses;
            Assert.IsFalse(NpcHeadAppearance.IsCompatible(mesh, _defaultMesh, out string reason));
            StringAssert.Contains("bind pose", reason);
        }
        finally { Object.DestroyImmediate(mesh); }
    }

    [Test]
    public void Apply_NoRenderer_ReturnsFalse()
    {
        var so = new SerializedObject(_appearance);
        so.FindProperty("_headRenderer").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no Head renderer assigned"));
        Assert.IsFalse(_appearance.Apply(LoadHead("Warden")));
    }

    [Test]
    public void ShippedHeads_AreAssignedAndCompatibleWithTheModel()
    {
        foreach (var (npcPath, headName) in Assigned)
        {
            var npc = AssetDatabase.LoadAssetAtPath<NPCEntity>($"{NPCS}{npcPath}.asset");
            Assert.IsTrue(npc != null, $"Missing {NPCS}{npcPath}.asset");
            var head = LoadHead(headName);
            Assert.AreSame(head, npc.Head, $"{npc.name} should use HeadAppearance_{headName}");
            Assert.IsTrue(head.Mesh != null && head.Material != null, $"{headName} is missing its mesh or material");
            Assert.IsTrue(NpcHeadAppearance.IsCompatible(head.Mesh, _defaultMesh, out string reason), $"{headName}: {reason}");
        }
    }
}
