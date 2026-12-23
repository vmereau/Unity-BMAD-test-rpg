using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    // Plain save model serialized by Newtonsoft Json only (no [Serializable]: Unity never serializes
    // these, and the attribute triggers Unity serialization-analyzer warnings). No UnityEngine types —
    // Newtonsoft loops on Vector3.normalized, so positions / rotations use SVector3 / SQuaternion.

    public struct SVector3
    {
        public float x, y, z;

        public static SVector3 From(Vector3 v) => new SVector3 { x = v.x, y = v.y, z = v.z };
        public Vector3 To() => new Vector3(x, y, z);
    }

    public struct SQuaternion
    {
        public float x, y, z, w;

        public static SQuaternion From(Quaternion q) => new SQuaternion { x = q.x, y = q.y, z = q.z, w = q.w };
        public Quaternion To() => new Quaternion(x, y, z, w);
    }

    public class ItemStackSaveData
    {
        public string itemId;
        public int count;
    }

    public class ActionBarSlotSaveData
    {
        public int slotIndex;
        public int inventoryIndex;
        public string itemId;
    }

    /// <summary>One active status effect instance — absolute <c>GameClock</c> times, so it resumes from the restored clock.</summary>
    public class StatusEffectSaveData
    {
        public string effectId;
        public double appliedAt;
        public double expiresAt;
        public float totalAmount;
        public float paidAmount;
    }

    /// <summary>Header shown in the slot list without interpreting the rest of the file.</summary>
    public class SaveMeta
    {
        public string slotId;
        /// <summary>UTC, ISO 8601 round-trip format ("o").</summary>
        public string savedAtUtc;
        /// <summary>Region scene name (never shown: the list shows <see cref="regionName"/>).</summary>
        public string region;
        /// <summary>The region's display name at save time (<c>RegionCatalogSO</c>). Null in older saves → looked up by <see cref="region"/>.</summary>
        public string regionName;
        public int playerLevel;
        public float playtimeSeconds;
        /// <summary>Base64 JPEG of the moment of saving (<see cref="SaveThumbnail"/>). Null in older saves or when the capture failed → empty well.</summary>
        public string thumbnail;
    }

    public class PlayerSaveData
    {
        public SVector3 position;
        public SQuaternion rotation;
        public float health;
        /// <summary>Permanent max-health bonus (first-meal bonuses). Missing in older saves → 0.</summary>
        public int bonusMaxHealth;
        public int baseStrength, baseDexterity, baseEndurance, baseIntelligence;
        public int xp;
        public int totalKills;
        public int level;
        public int learningPoints;
        public List<string> skills = new List<string>();
        public List<ItemStackSaveData> inventory = new List<ItemStackSaveData>();
        /// <summary>itemIds of the inventory items not yet looked at ("new" badge). Missing in older saves → none new.</summary>
        public List<string> newItems;
        /// <summary>EquipmentSlot name → itemId.</summary>
        public Dictionary<string, string> equipped = new Dictionary<string, string>();
        public List<ActionBarSlotSaveData> actionBar = new List<ActionBarSlotSaveData>();
        public int gold;
        /// <summary>Active status effects (food heal over time). Missing in older saves → none.</summary>
        public List<StatusEffectSaveData> statusEffects = new List<StatusEffectSaveData>();
    }

    /// <summary>
    /// State of one saveable world object. Null fields mean "the object has no such component".
    /// Dead / alive is not stored here — it comes from the entity's KilledFact in worldFacts.
    /// </summary>
    public class ObjectSaveData
    {
        public bool hasTransform;
        public SVector3 position;
        public SQuaternion rotation;
        /// <summary>Null = the object has no InventorySystem.</summary>
        public List<ItemStackSaveData> inventory;
        public int? gold;
        public bool? isLocked;
        public bool? isOpen;
        /// <summary>A door standing open against its authored angle. False in saves made before doors swung both ways.</summary>
        public bool isOpenReversed;
        /// <summary>
        /// NPC equipped slots (slot name → itemId). Null = no NpcArmament, or a save made before NPC equipment was
        /// saved (the loadout is then granted fresh).
        /// </summary>
        public Dictionary<string, string> equipped;
        /// <summary>itemId of the weapon an NPC dropped into its inventory when it went down (null = none).</summary>
        public string droppedWeaponId;
    }

    public class DroppedItemSaveData
    {
        public string region;
        public string itemId;
        public SVector3 position;
        public SQuaternion rotation;
    }

    /// <summary>The player's record with one faction. Only factions touched by an authored act are written.</summary>
    public class FactionRecordSaveData
    {
        public string factionId;
        /// <summary><c>FactionStanding</c> name (Hostile / Neutral / Friendly / FormerMember).</summary>
        public string baseStanding;
        /// <summary>Cast out (quest outcome; a murder before spec-fine-records) — cleared by the faction's fine.</summary>
        public bool earnedShunned;
        /// <summary>Held rank id; null = not a member.</summary>
        public string rankId;
        /// <summary>An exclusive join closed this faction's join-chain quests (spec-faction-3). Older saves: false.</summary>
        public bool joinChainClosed;
        /// <summary>
        /// Legacy (spec-faction-5): witnessed murders not yet paid for. Always written as 0 now; read only from a save
        /// without <see cref="FactionStateSaveData.fineRecords"/>, where it becomes unnamed fine records.
        /// </summary>
        public int unpaidMurders;
        /// <summary>An earned Shunned or act-set Hostile revealed the faction (spec-faction-8). Older saves: false.</summary>
        public bool discoveredByStanding;
    }

    /// <summary>Player faction state. Derived shunning and fact-based discovery are computed, never saved; discovery by
    /// standing is saved per record (<c>discoveredByStanding</c>).</summary>
    public class FactionStateSaveData
    {
        public List<FactionRecordSaveData> records = new List<FactionRecordSaveData>();
        /// <summary>
        /// Unpaid fine records (spec-fine-records). Null = an older save: its per-faction <c>unpaidMurders</c> are migrated.
        /// Left null by default on purpose, so a missing list reads as null.
        /// </summary>
        public List<FineRecordSaveData> fineRecords;
    }

    /// <summary>One death of a final murder not fully paid: who died and the factions still owed a fine for it.</summary>
    public class FineRecordSaveData
    {
        /// <summary>The victim's shown name; null = unnamed.</summary>
        public string victimName;
        /// <summary>Owner factions (<c>FactionSO.factionId</c>), recording order.</summary>
        public List<string> ownerIds = new List<string>();
    }

    /// <summary>
    /// The fights going on when the game was saved (spec-save-in-combat): a small record, never a combat snapshot. Written
    /// only by a save and read only by a load (<see cref="FightRecord"/>), so a region transition never restarts a fight.
    /// Extension point: a new fight feature adds its own field here and its own <see cref="IFightRecordParticipant"/>
    /// (the witnessed-murder story adds its pending murder that way); a null field = nothing of that kind.
    /// </summary>
    public class FightSaveData
    {
        /// <summary>NPCs engaging or attacking the player.</summary>
        public List<FighterSaveData> fighters = new List<FighterSaveData>();
        /// <summary>The arena match, null when no fight is signed up.</summary>
        public ArenaMatchSaveData arena;
        /// <summary>The pending murder (spec-murder-fight), null when none.</summary>
        public MurderSaveData murder;
    }

    /// <summary>
    /// A murder not settled yet (spec-murder-fight): its victims and the witnesses who fight or flee. Fighters' spots and
    /// health are their own <see cref="FighterSaveData"/>; a fleeing witness keeps its spot here.
    /// </summary>
    public class MurderSaveData
    {
        public List<MurderVictimSaveData> victims = new List<MurderVictimSaveData>();
        public List<MurderWitnessSaveData> witnesses = new List<MurderWitnessSaveData>();
    }

    /// <summary>One death of the pending murder: its save key and the catalog factions that own it.</summary>
    public class MurderVictimSaveData
    {
        /// <summary>The victim's KilledFact GUID.</summary>
        public string key;
        /// <summary>The victim's catalog factions (<c>FactionSO.factionId</c>), resolved again on load.</summary>
        public List<string> factionIds = new List<string>();
        /// <summary>The victim's shown name for its fine record (spec-fine-records); null = unnamed (older saves).</summary>
        public string displayName;
        /// <summary>The area law that owns the death too (spec-fine-records); null = none (older saves, no law, enemy).</summary>
        public string lawFactionId;
    }

    /// <summary>One witness who fights or flees the murderer.</summary>
    public class MurderWitnessSaveData
    {
        /// <summary>The witness's KilledFact GUID.</summary>
        public string key;
        /// <summary>"Fight" or "Flee".</summary>
        public string role;
        /// <summary>
        /// Hunting the player when saved (fighting, searching for him, running from him): a fighter not in a fighter entry
        /// brawls him again; a fleer is put back at <see cref="position"/> and runs again.
        /// </summary>
        public bool hunting;
        public SVector3 position;
        public SQuaternion rotation;
        public float health;
    }

    /// <summary>One NPC fighting the player: where it stood, its health and how it fought. No brain state.</summary>
    public class FighterSaveData
    {
        /// <summary>The entity's save key (its KilledFact GUID, as <c>SaveableObject</c>).</summary>
        public string key;
        public SVector3 position;
        public SQuaternion rotation;
        public float health;
        /// <summary>Fought with its fists although armed (a fistfight).</summary>
        public bool fists;
        /// <summary>A solo brawl (the arena, a scripted beat): no one joins on either side.</summary>
        public bool solo;
    }

    /// <summary>The arena match past its sign-up.</summary>
    public class ArenaMatchSaveData
    {
        /// <summary>The <c>ArenaFightSO</c> asset name (one rung of the ladder).</summary>
        public string fight;
        /// <summary>SignedUp / Challenged / Fighting.</summary>
        public string phase;
    }

    public class SaveData
    {
        public int version;
        public SaveMeta meta;
        public string region;
        // worldFacts / player are left null by default so a file missing them is detected as corrupted.
        public Dictionary<string, bool> worldFacts;
        /// <summary>RecipeFact key → times cooked. Optional: null in saves made before it existed (= nothing cooked).</summary>
        public Dictionary<string, int> recipeCrafts;
        /// <summary>Daily ration key → ration day + count taken. Optional: null in saves made before it existed (= every ration full).</summary>
        public Dictionary<string, DailyRationState> dailyRations;
        /// <summary>
        /// Quest id → journal paragraphs the player has seen (NEW ENTRY marks). Optional: null in saves made before it
        /// existed (= the next journal open takes the current counts as seen).
        /// </summary>
        public Dictionary<string, int> journalSeen;
        /// <summary>
        /// Fact key → game time it turned true (for <c>ElapsedFact</c>). Optional: null in saves made before it existed
        /// (= every true fact counts as set long ago).
        /// </summary>
        public Dictionary<string, double> factSetTimes;
        /// <summary>GameClock world time (game seconds). Optional: null in saves made before the clock existed (= new-game start).</summary>
        public double? worldTimeSeconds;
        /// <summary>Player faction standings and memberships. Optional: null in saves made before it existed (= fresh state).</summary>
        public FactionStateSaveData factions;
        /// <summary>Fights under way at save time. Optional: null in saves made before it existed (= no fight).</summary>
        public FightSaveData fight;
        public PlayerSaveData player;
        public Dictionary<string, ObjectSaveData> objects = new Dictionary<string, ObjectSaveData>();
        /// <summary>Save keys of scene-authored objects removed from the world (e.g. picked-up items).</summary>
        public List<string> consumedObjects = new List<string>();
        public List<DroppedItemSaveData> droppedItems = new List<DroppedItemSaveData>();
    }
}
