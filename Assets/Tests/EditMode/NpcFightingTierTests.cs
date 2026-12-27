using System.Collections.Generic;
using Game.NPC;
using NUnit.Framework;
using UnityEditor;

/// <summary>
/// spec-npc-fighting-tiers: every world NPC fights with one of the three tier styles (Untrained / Trained / Expert) and a
/// combo length within its tier. The table is the approved assignment; the sweep catches a new NPC created without a tier.
/// </summary>
public class NpcFightingTierTests
{
    private const string NPCS = "Assets/_Game/Data/NPCs/";
    private const string STYLE_PREFIX = "CombatStyle_";

    // Tier → longest combo for that tier (Untrained 2, Trained 3, Expert 4 — the fourth hit is fists only, clamped in code).
    private static readonly Dictionary<string, int> TierMaxCombo = new Dictionary<string, int>
    {
        { "Untrained", 2 }, { "Trained", 3 }, { "Expert", 4 },
    };

    private static readonly (string npc, string tier, int comboMax)[] Assigned =
    {
        ("BarnWorker/NPC_BarnWorker", "Untrained", 2), ("BeatenWorker/NPC_BeatenWorker", "Untrained", 2),
        ("FieldHand/NPC_FieldHand", "Untrained", 2), ("KitchenHand/NPC_KitchenHand", "Untrained", 2),
        ("QuarryWorker/NPC_QuarryWorker", "Untrained", 2), ("TentMate/NPC_TentMate", "Untrained", 2),
        ("TimberBoss/NPC_TimberBoss", "Untrained", 2), ("BlackSmith/NPC_Blacksmith", "Untrained", 2),
        ("Cook/NPC_Cook", "Untrained", 2), ("Storekeeper/NPC_Storekeeper", "Untrained", 2),
        ("FarmReeve/NPC_FarmReeve", "Untrained", 2), ("QuarryOverseer/NPC_QuarryOverseer", "Untrained", 2),
        ("WarehouseManager/NPC_WarehouseManager", "Untrained", 1),
        ("BarnGuard/NPC_BarnGuard", "Trained", 3), ("DockGuard/NPC_DockGuard", "Trained", 3),
        ("GateGuard/NPC_GateGuard", "Trained", 3), ("RacketGuard/NPC_RacketGuard", "Trained", 3),
        ("WarehouseGuard/NPC_WarehouseGuard", "Trained", 3),
        ("CompanyGuard/NPC_CompanyGuard_ArrivalLeft", "Trained", 3),
        ("CompanyGuard/NPC_CompanyGuard_ArrivalRight", "Trained", 3),
        ("GangDoorman/NPC_GangDoorman", "Trained", 3), ("StashOwner/NPC_StashOwner", "Trained", 3),
        ("LeadHunter/NPC_LeadHunter", "Trained", 3), ("Bandit/NPC_Bandit", "Trained", 3),
        // spec-arena-fights-4-one-fight: rung 1 of the arena and the gang's organiser.
        ("Ebb/NPC_Ebb", "Untrained", 2), ("Silas/NPC_Silas", "Trained", 3),
        // spec-arena-fights-5-trainer: the Arena Fighter (rung 3, Trained per fighters.md).
        ("Jean/NPC_Jean", "Trained", 3),
        ("Warden/NPC_Warden", "Expert", 4),
        // spec-camp-worker-roster: the nameless workers and guards of the camp.
        ("CampWorker/NPC_CampWorker_Field1", "Untrained", 2), ("CampWorker/NPC_CampWorker_Field2", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Field3", "Untrained", 2), ("CampWorker/NPC_CampWorker_Field4", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Field5", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Quarry1", "Untrained", 2), ("CampWorker/NPC_CampWorker_Quarry2", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Quarry3", "Untrained", 2), ("CampWorker/NPC_CampWorker_Quarry4", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Quarry5", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Timber1", "Untrained", 2), ("CampWorker/NPC_CampWorker_Timber2", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Timber3", "Untrained", 2), ("Emmet/NPC_CampWorker_Timber4", "Untrained", 2),
        ("Piers/NPC_CampWorker_Timber5", "Untrained", 2),
        ("CampGuard/NPC_CompanyGuard_FarmWatch", "Trained", 3), ("CampGuard/NPC_CompanyGuard_QuarryRoad", "Trained", 3),
        ("CampGuard/NPC_CompanyGuard_SideEntrance", "Trained", 3), ("CampGuard/NPC_CompanyGuard_NorthPost", "Trained", 3),
        ("NightGuard/NPC_CompanyGuard_NightPatrol", "Trained", 3),
        ("UnderkeepDay/NPC_CompanyGuard_UnderkeepDay", "Trained", 3), ("UnderkeepNight/NPC_CompanyGuard_UnderkeepNight", "Trained", 3),
        // The camp polish pass (Editor/NPCs/CampCast): new workers and guards, the innkeeper and the doctor.
        ("CampWorker/NPC_CampWorker_Quarry6", "Untrained", 2), ("CampWorker/NPC_CampWorker_Quarry7", "Untrained", 2),
        ("CampWorker/NPC_CampWorker_Field6", "Untrained", 2), ("CampWorker/NPC_CampWorker_Timber6", "Untrained", 2),
        ("Carpenter/NPC_CampWorker_Timber7", "Untrained", 2), ("Wat/NPC_Wat", "Untrained", 2), ("Jory/NPC_Jory", "Untrained", 2), ("Ansel/NPC_Ansel", "Untrained", 2), ("Colm/NPC_CampWorker_Dock1", "Untrained", 2),
        ("CampGuard/NPC_CompanyGuard_Sergeant", "Trained", 3), ("CampGuard/NPC_CompanyGuard_FortRoad", "Trained", 3),
        ("CampGuard/NPC_CompanyGuard_Watchman", "Trained", 3), ("CampGuard/NPC_CompanyGuard_CompanyYard", "Trained", 3),
        ("Innkeeper/NPC_Innkeeper", "Untrained", 2), ("Doctor/NPC_Doctor", "Untrained", 2),
        ("HunterSkinner/NPC_HunterSkinner", "Untrained", 2), ("HunterFletcher/NPC_HunterFletcher", "Untrained", 2),
    };

    [Test]
    public void AssignedNpcs_HaveTheirTierStyleAndComboLength()
    {
        foreach (var (npc, tier, comboMax) in Assigned)
        {
            var entity = AssetDatabase.LoadAssetAtPath<NPCEntity>($"{NPCS}{npc}.asset");
            Assert.IsNotNull(entity, $"{npc} missing");
            Assert.IsNotNull(entity.CombatStyle, $"{npc} has no combat style");
            Assert.AreEqual(STYLE_PREFIX + tier, entity.CombatStyle.name, $"{npc} tier");
            Assert.AreEqual(comboMax, entity.ComboHitsMax, $"{npc} combo max");
            Assert.AreEqual(1, entity.ComboHitsMin, $"{npc} combo min stays 1");
        }
    }

    // "CombatStyle_Trained" → "Trained"; a man between tiers, "CombatStyle_Trained_Harl" → "Trained" (his own style asset).
    private static string TierOf(string styleName)
    {
        if (!styleName.StartsWith(STYLE_PREFIX)) return styleName;
        string rest = styleName.Substring(STYLE_PREFIX.Length);
        int cut = rest.IndexOf('_');
        return cut < 0 ? rest : rest.Substring(0, cut);
    }

    [Test]
    public void EveryWorldNpc_HasATierStyle_WithinItsComboLength()
    {
        int checkedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:NPCEntity", new[] { NPCS.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var entity = AssetDatabase.LoadAssetAtPath<NPCEntity>(path);
            if (entity == null || path.StartsWith(NPCS + "Sandbox")) continue; // dev NPCs (Sandbox* folders): no tier rule
            checkedCount++;
            Assert.IsNotNull(entity.CombatStyle, $"{path} has no combat style — give it a tier (Data/NPCs/CLAUDE.md → Fighting tier)");
            string tier = TierOf(entity.CombatStyle.name);
            Assert.IsTrue(TierMaxCombo.TryGetValue(tier, out int max),
                $"{path} uses {entity.CombatStyle.name}, not a tier style (CombatStyle_<Untrained|Trained|Expert>[_<Who>])");
            Assert.LessOrEqual(entity.ComboHitsMax, max, $"{path} combo {entity.ComboHitsMax} above the {tier} length {max}");
            Assert.LessOrEqual(entity.ComboHitsMin, entity.ComboHitsMax, $"{path} combo min above max");
        }
        Assert.GreaterOrEqual(checkedCount, Assigned.Length, "sweep found fewer NPCs than the assigned table");
    }
}
