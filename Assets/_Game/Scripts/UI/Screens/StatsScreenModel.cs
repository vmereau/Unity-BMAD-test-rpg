using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Combat;
using Game.Factions;
using Game.Inventory;
using Game.Player;
using Game.Progression;

namespace Game.UI
{
    /// <summary>
    /// What the Stats tab shows, read once from the player's systems (spec-stats-skills-factions-slate-and-bone, UX pick
    /// 18B). Plain data so the tab and the editor layout preview paint the same way.
    /// </summary>
    public class StatsSnapshot
    {
        public int level = 1;
        public int xp;
        /// <summary>XP needed for the next level; null at the max level ("MAX").</summary>
        public int? xpNext;
        public int learningPoints;
        public float health, maxHealth, stamina, maxStamina;
        /// <summary>Trained (base) value per attribute; Defense has none.</summary>
        public readonly Dictionary<StatType, int> trained = new();
        /// <summary>Equipment part per attribute (total − base); Defense is read from <see cref="defense"/>.</summary>
        public readonly Dictionary<StatType, int> fromEquipment = new();
        public DamageDefense defense;
        public float staminaPerEndurance;
        /// <summary>"{faction} — {rank}" per membership (<see cref="FactionScreenModel.StatsLines"/>).</summary>
        public readonly List<(FactionSO faction, string text)> factionLines = new();
        /// <summary>The skill catalog (for "Asked for by").</summary>
        public IReadOnlyList<SkillSO> skills = Array.Empty<SkillSO>();
        public Func<string, bool> hasSkill;
        /// <summary>Items the player carries, equipped ones included (for "Asked for by").</summary>
        public readonly List<ItemSO> items = new();

        public int Trained(StatType stat) => trained.TryGetValue(stat, out int v) ? v : 0;
        public int FromEquipment(StatType stat) => fromEquipment.TryGetValue(stat, out int v) ? v : 0;
    }

    /// <summary>The attribute card: title, what it does, value lines and "Asked for by" lines.</summary>
    public class AttributeCardModel
    {
        public string title;
        public string does;
        public readonly List<ItemStatLine> values = new();
        public readonly List<ItemStatLine> askedFor = new();
    }

    /// <summary>
    /// Pure display rules of the Stats tab (UX pick 18B): row values, the attribute card's texts and lines. EditMode-tested
    /// in <c>StatsScreenModelTests</c>.
    /// </summary>
    public static class StatsScreenModel
    {
        public const string HEADING_PROGRESSION = "Progression";
        public const string HEADING_VITALS = "Vitals";
        public const string HEADING_ATTRIBUTES = "Attributes";
        public const string HEADING_FACTIONS = "Factions";
        public const string ROW_LEVEL = "Level";
        public const string ROW_EXPERIENCE = "Experience";
        public const string ROW_LEARNING_POINTS = "Learning points";
        public const string ROW_HEALTH = "Health";
        public const string ROW_STAMINA = "Stamina";
        public const string MAX = "MAX";
        public const string LINE_TRAINED = "Trained";
        public const string LINE_FROM_EQUIPMENT = "From equipment";
        public const string LINE_TOTAL = "Total";
        public const string LINE_SLASH = "Slash";
        public const string LINE_BLUNT = "Blunt";
        public const string LINE_PIERCE = "Pierce";
        public const string HEADING_ASKED_FOR = "Asked for by";
        public const string NOTHING_ASKS = "Nothing asks for it.";
        public const string WEAPON_GROWS = "damage grows with it";

        public const string DOES_STRENGTH =
            "Adds to the damage of weapons that scale with Strength and of bare fists, and to how hard a blow breaks a guard.";
        public const string DOES_DEXTERITY = "Adds to the damage of bows and makes picking pockets easier.";
        public const string DOES_INTELLIGENCE = "Nothing uses it yet.";
        public const string DOES_DEFENSE =
            "Softens the blows you take. All of it comes from what you wear; slash, blunt and pierce blows each meet their own value.";

        /// <summary>The attribute rows, in order.</summary>
        public static readonly StatType[] Attributes =
            { StatType.Strength, StatType.Dexterity, StatType.Endurance, StatType.Intelligence, StatType.Defense };

        /// <summary>A whole number with a thousands separator ("1,240"), whatever the machine's culture.</summary>
        public static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>"1,240 / 1,500", or "1,240 / MAX" at the max level.</summary>
        public static string Experience(int xp, int? xpNext) => $"{Number(xp)} / {(xpNext.HasValue ? Number(xpNext.Value) : MAX)}";

        /// <summary>"96 / 120" (rounded).</summary>
        public static string Pair(float current, float max) => $"{Number((int)Math.Round(current))} / {Number((int)Math.Round(max))}";

        /// <summary>Trained + equipment. Defense has no single value: see <see cref="DefenseLines"/>.</summary>
        public static int Total(StatsSnapshot s, StatType stat) => s == null ? 0 : s.Trained(stat) + s.FromEquipment(stat);

        /// <summary>
        /// The value on an attribute row: the total, or null for Defense, whose three values stand in the sub-rows under it
        /// (spec-playtest-leftovers: one number there told nobody which of the three it was).
        /// </summary>
        public static string RowValue(StatsSnapshot s, StatType stat) => stat == StatType.Defense ? null : Number(Total(s, stat));

        /// <summary>Clears <paramref name="into"/> and fills it with Slash / Blunt / Pierce: Defense's sub-rows and card lines.</summary>
        public static void DefenseLines(StatsSnapshot s, List<ItemStatLine> into)
        {
            if (into == null) return;
            into.Clear();
            DamageDefense defense = s?.defense ?? default;
            into.Add(new ItemStatLine(LINE_SLASH, Number(defense.slash)));
            into.Add(new ItemStatLine(LINE_BLUNT, Number(defense.blunt)));
            into.Add(new ItemStatLine(LINE_PIERCE, Number(defense.pierce)));
        }

        public static string Does(StatType stat, float staminaPerEndurance) => stat switch
        {
            StatType.Strength => DOES_STRENGTH,
            StatType.Dexterity => DOES_DEXTERITY,
            StatType.Endurance =>
                $"Raises maximum stamina: +{staminaPerEndurance.ToString("0.##", CultureInfo.InvariantCulture)} for each point.",
            StatType.Intelligence => DOES_INTELLIGENCE,
            StatType.Defense => DOES_DEFENSE,
            _ => string.Empty,
        };

        /// <summary>The card of <paramref name="stat"/> from <paramref name="s"/>.</summary>
        public static AttributeCardModel Card(StatsSnapshot s, StatType stat)
        {
            var card = new AttributeCardModel
            {
                title = SkillDetailFormatter.GetStatLabel(stat),
                does = Does(stat, s?.staminaPerEndurance ?? 0f),
            };
            if (s == null) return card;

            if (stat == StatType.Defense)
            {
                DefenseLines(s, card.values);
                card.values.Insert(0, new ItemStatLine(LINE_TRAINED, "0"));
            }
            else
            {
                card.values.Add(new ItemStatLine(LINE_TRAINED, Number(s.Trained(stat))));
                card.values.Add(new ItemStatLine(LINE_FROM_EQUIPMENT, Number(s.FromEquipment(stat))));
                card.values.Add(new ItemStatLine(LINE_TOTAL, Number(Total(s, stat))));
            }
            AskedFor(stat, s.skills, s.hasSkill, s.items, card.askedFor);
            return card;
        }

        /// <summary>
        /// Clears <paramref name="into"/> and fills it with what asks for <paramref name="stat"/>: catalog skills not yet
        /// learned that need it ("needs 30", catalog order), then carried weapons that scale with it (first-seen order, once
        /// each). Empty means "Nothing asks for it."
        /// </summary>
        public static void AskedFor(StatType stat, IEnumerable<SkillSO> skills, Func<string, bool> hasSkill,
            IEnumerable<ItemSO> items, List<ItemStatLine> into)
        {
            if (into == null) return;
            into.Clear();
            if (skills != null)
            {
                var seenIds = new HashSet<string>();
                foreach (var skill in skills)
                {
                    // Blank or repeated ids are left out, as the Skills tab leaves them out.
                    if (skill == null || string.IsNullOrWhiteSpace(skill.skillId) || !seenIds.Add(skill.skillId)) continue;
                    if (hasSkill != null && hasSkill(skill.skillId)) continue;
                    foreach (var req in skill.statsRequirements)
                        if (req.statType == stat)
                        {
                            into.Add(new ItemStatLine(skill.displayName, $"needs {req.value}"));
                            break;
                        }
                }
            }
            if (items == null) return;
            var seen = new HashSet<ItemSO>();
            foreach (var item in items)
                if (item is WeaponSO weapon && weapon.scalingStat == stat && seen.Add(item))
                    into.Add(new ItemStatLine(item.itemName, WEAPON_GROWS));
        }
    }
}
