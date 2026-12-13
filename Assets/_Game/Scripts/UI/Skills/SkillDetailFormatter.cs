using System;
using System.Collections.Generic;
using Game.Core;
using Game.Player;
using Game.Progression;

namespace Game.UI
{
    /// <summary>Where a skill stands for the player: shown as the row word of the Skills tab.</summary>
    public enum SkillRowState { Learned, Learnable, OutOfReach }

    /// <summary>One skill line (Thievery, Crafting…) and its skills, in catalog order.</summary>
    public class SkillGroup
    {
        public string line;
        public readonly List<SkillSO> skills = new();
    }

    /// <summary>
    /// Pure display rules of the Skills tab (spec-stats-skills-factions-slate-and-bone, UX pick 19A): groups by line, row
    /// word, the card's category line and NEEDS lines. Player state comes in as delegates so it is covered by EditMode
    /// tests without MonoBehaviours.
    /// </summary>
    public static class SkillDetailFormatter
    {
        private const string TAG = "[SkillDetailFormatter]";

        public const string WORD_LEARNED = "Learned";
        public const string WORD_OUT_OF_REACH = "Out of reach";
        public const string DEFAULT_LINE = "Other";
        public const string HEADING_NEEDS = "Needs";
        public const string MET = "met";
        public const string NOT_LEARNED = "not learned";
        public const string LP_FOOTER = "Learning points";

        public const string LABEL_STRENGTH = "Strength";
        public const string LABEL_DEXTERITY = "Dexterity";
        public const string LABEL_ENDURANCE = "Endurance";
        public const string LABEL_INTELLIGENCE = "Intelligence";
        public const string LABEL_DEFENSE = "Defense";

        /// <summary>The skill's trimmed description, or null when the skill is null or the text is blank.</summary>
        public static string GetDescription(SkillSO skill) => skill == null ? null : TrimOrNull(skill.description);

        /// <summary>The skill's trimmed effect text, or null when the skill is null or the text is blank.</summary>
        public static string GetEffect(SkillSO skill) => skill == null ? null : TrimOrNull(skill.effectDescription);

        public static string GetStatLabel(StatType stat) => stat switch
        {
            StatType.Strength => LABEL_STRENGTH,
            StatType.Dexterity => LABEL_DEXTERITY,
            StatType.Endurance => LABEL_ENDURANCE,
            StatType.Intelligence => LABEL_INTELLIGENCE,
            StatType.Defense => LABEL_DEFENSE,
            _ => stat.ToString()
        };

        /// <summary>The skill's line, or <see cref="DEFAULT_LINE"/> when blank.</summary>
        public static string LineOf(SkillSO skill) => TrimOrNull(skill != null ? skill.line : null) ?? DEFAULT_LINE;

        /// <summary>"Thievery · 15 LP".</summary>
        public static string CategoryLine(SkillSO skill) => skill == null ? string.Empty : $"{LineOf(skill)} · {skill.lpCost} LP";

        /// <summary>
        /// Learned; else OutOfReach when a stat or skill requirement is unmet; else Learnable (whatever the LP held). A null
        /// delegate never blocks.
        /// </summary>
        public static SkillRowState State(SkillSO skill, Func<StatType, int> getStat, Func<string, bool> hasSkill)
        {
            if (skill == null) return SkillRowState.OutOfReach;
            if (hasSkill != null && hasSkill(skill.skillId)) return SkillRowState.Learned;
            if (getStat != null)
                foreach (StatRequirement req in skill.statsRequirements)
                    if (getStat(req.statType) < req.value) return SkillRowState.OutOfReach;
            if (hasSkill != null)
                foreach (SkillSO prereq in skill.skillRequirements)
                    if (prereq != null && !hasSkill(prereq.skillId)) return SkillRowState.OutOfReach;
            return SkillRowState.Learnable;
        }

        /// <summary>LEARNED / "10 LP" / OUT OF REACH (the row shows it in capitals).</summary>
        public static string RowWord(SkillSO skill, SkillRowState state) => state switch
        {
            SkillRowState.Learned => WORD_LEARNED,
            SkillRowState.OutOfReach => WORD_OUT_OF_REACH,
            _ => skill != null ? $"{skill.lpCost} LP" : string.Empty,
        };

        /// <summary>
        /// Clears <paramref name="into"/> and fills it with one group per line, in first-seen order; each holds its skills in
        /// catalog order. Null skills are skipped.
        /// </summary>
        public static void Groups(IEnumerable<SkillSO> skills, List<SkillGroup> into)
        {
            if (into == null) return;
            into.Clear();
            if (skills == null) return;
            foreach (var skill in skills)
            {
                if (skill == null) continue;
                string line = LineOf(skill);
                var group = into.Find(g => g.line == line);
                if (group == null)
                {
                    group = new SkillGroup { line = line };
                    into.Add(group);
                }
                group.skills.Add(skill);
            }
        }

        /// <summary>
        /// Clears <paramref name="into"/> and fills it with the NEEDS lines: "Dexterity 30" · "met" / "you have 18", then
        /// prerequisite skills · "met" / "not learned". Unmet = Negative, met = Positive; once the skill is learned every
        /// line reads "met", Muted (requirements are history). A null delegate gives an empty value.
        /// </summary>
        public static void BuildNeedLines(SkillSO skill, bool learned, Func<StatType, int> getStat,
                                          Func<string, bool> hasSkill, List<ItemStatLine> into)
        {
            if (into == null) { GameLog.Warn(TAG, "BuildNeedLines: target list is null"); return; }
            into.Clear();
            if (skill == null) return;

            foreach (StatRequirement req in skill.statsRequirements)
            {
                string label = $"{GetStatLabel(req.statType)} {req.value}";
                if (learned) { into.Add(new ItemStatLine(label, MET, StatPolarity.Muted)); continue; }
                if (getStat == null) { into.Add(new ItemStatLine(label, string.Empty)); continue; }
                int have = getStat(req.statType);
                into.Add(have >= req.value
                    ? new ItemStatLine(label, MET, StatPolarity.Positive)
                    : new ItemStatLine(label, $"you have {have}", StatPolarity.Negative));
            }

            foreach (SkillSO prereq in skill.skillRequirements)
            {
                if (prereq == null) continue;
                if (learned) { into.Add(new ItemStatLine(prereq.displayName, MET, StatPolarity.Muted)); continue; }
                if (hasSkill == null) { into.Add(new ItemStatLine(prereq.displayName, string.Empty)); continue; }
                into.Add(hasSkill(prereq.skillId)
                    ? new ItemStatLine(prereq.displayName, MET, StatPolarity.Positive)
                    : new ItemStatLine(prereq.displayName, NOT_LEARNED, StatPolarity.Negative));
            }
        }

        private static string TrimOrNull(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
