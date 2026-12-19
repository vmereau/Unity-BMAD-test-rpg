using System.Collections.Generic;
using System.Text;
using Game.Factions;
using UnityEngine;

namespace Game.UI
{
    /// <summary>One Shunned cause and its fix, as two lines (spec-faction-6-faction-screen-and-stats-line).</summary>
    public readonly struct ShunnedBlock
    {
        public readonly string cause;
        public readonly string fix;

        public ShunnedBlock(string cause, string fix)
        {
            this.cause = cause;
            this.fix = fix;
        }
    }

    /// <summary>One lore entry the player has unlocked.</summary>
    public readonly struct LoreLine
    {
        public readonly string title;
        public readonly string text;

        public LoreLine(string title, string text)
        {
            this.title = title;
            this.text = text;
        }
    }

    /// <summary>One headed paragraph of the Faction page; <see cref="heading"/> null = no heading.</summary>
    public readonly struct FactionPageBlock
    {
        public readonly string heading;
        public readonly string text;
        /// <summary>A Shunned block: its heading is shown in danger.</summary>
        public readonly bool danger;

        public FactionPageBlock(string heading, string text, bool danger)
        {
            this.heading = heading;
            this.text = text;
            this.danger = danger;
        }
    }

    /// <summary>
    /// What one Faction screen card shows. An undiscovered card carries only <see cref="faction"/> (for selection) and
    /// <see cref="discovered"/> = false: no name, emblem, standing or details.
    /// </summary>
    public class FactionCardModel
    {
        public FactionSO faction;
        public bool discovered;
        public string name;
        public Sprite emblem;
        public FactionStanding standing;
        public string standingLabel;
        /// <summary>"Member — {title}" and "Ranks held: …" (member only; empty otherwise).</summary>
        public readonly List<string> rankLines = new();
        /// <summary>Earned block first, then one derived block per shunned membership.</summary>
        public readonly List<ShunnedBlock> shunnedBlocks = new();
        public readonly List<LoreLine> lore = new();
    }

    /// <summary>
    /// Pure view-model of the Faction screen and the stats-screen rank lines (spec-faction-6-faction-screen-and-stats-line,
    /// faction-rules.md → Faction screen). Reads only <see cref="PlayerFactionState"/> and the catalog, live. Never shows an
    /// NPC's membership, a pair relation other than a derived cause, an unheld rank title, a promotion condition or any
    /// number but the fine.
    /// </summary>
    public static class FactionScreenModel
    {
        public const string UNDISCOVERED_NAME = "? ? ?";
        public const string UNDISCOVERED_DETAILS = "You know nothing of this faction yet.";
        public const string CAUSE_MURDER = "Murder witnessed.";
        /// <summary>Murder cause naming the dead: "Murder witnessed: Tob, Worker." (spec-fine-records).</summary>
        public const string CAUSE_MURDER_NAMED_PREFIX = "Murder witnessed: ";
        public const string CAUSE_CAST_OUT = "You have been cast out.";
        public const string FIX_NO_AUTHORITY = "No one will take your fine.";
        /// <summary>Shown for a faction with no <c>factionName</c>: never an asset name in player text.</summary>
        public const string UNNAMED_FACTION = "an unnamed faction";
        public const string SHUNNED_HEADING = "Shunned";

        /// <summary>The player-facing name of a standing.</summary>
        public static string StandingLabel(FactionStanding standing) => standing switch
        {
            FactionStanding.Hostile => "Hostile",
            FactionStanding.Shunned => "Shunned",
            FactionStanding.Neutral => "Neutral",
            FactionStanding.Friendly => "Friendly",
            FactionStanding.Member => "Member",
            FactionStanding.FormerMember => "Former member",
            _ => "Neutral",
        };

        /// <summary>One card per catalog faction, in catalog order. Empty when the state or its catalog is missing.</summary>
        public static List<FactionCardModel> Build(PlayerFactionState state)
        {
            var cards = new List<FactionCardModel>();
            if (state?.Catalog == null) return cards;
            foreach (var faction in state.Catalog.Factions)
                if (faction != null) cards.Add(BuildCard(state, faction));
            return cards;
        }

        public static FactionCardModel BuildCard(PlayerFactionState state, FactionSO faction)
        {
            var card = new FactionCardModel { faction = faction };
            if (state == null || faction == null || !state.IsDiscovered(faction))
            {
                card.name = UNDISCOVERED_NAME;
                return card;
            }

            card.discovered = true;
            card.name = NameOf(faction);
            card.emblem = faction.Emblem;
            card.standing = state.GetEffective(faction);
            card.standingLabel = StandingLabel(card.standing);

            // Rank lines follow the membership, even while Shunned on top of it (Shunned is the shown standing then).
            // No valid rank or an untitled current rank → "Member" only; untitled ranks are skipped in "Ranks held".
            if (state.IsMember(faction))
            {
                string title = CurrentTitle(state, faction);
                if (title != null)
                {
                    card.rankLines.Add($"Member — {title}");
                    card.rankLines.Add("Ranks held: " + JoinTitles(faction.RanksHeld(state.GetRankId(faction))));
                }
                else card.rankLines.Add("Member");
            }

            if (card.standing == FactionStanding.Shunned)
            {
                if (state.IsEarnedShunned(faction))
                    card.shunnedBlocks.Add(EarnedBlock(state, faction));
                foreach (var held in state.ShunnersOf(faction))
                {
                    string other = NameOf(held);
                    card.shunnedBlocks.Add(new ShunnedBlock($"They shun members of {other}.", $"Leaving {other} lifts it."));
                }
            }

            foreach (var entry in faction.Lore)
                if (entry != null && state.IsLoreUnlocked(faction, entry))
                    card.lore.Add(new LoreLine(entry.title, entry.text));

            return card;
        }

        /// <summary>
        /// The earned Shunned cause and fix: the faction's fine records decide the cause (naming their dead), the (living)
        /// authority NPC the fix.
        /// </summary>
        public static ShunnedBlock EarnedBlock(PlayerFactionState state, FactionSO faction)
        {
            var owned = state.FineRecordsOf(faction);
            string cause = owned.Count > 0 ? MurderCause(owned) : CAUSE_CAST_OUT;
            var authority = faction.AuthorityNpc;
            // A dead authority takes no fine (spec-faction-7): the same line as no authority at all.
            string fix = authority == null || state.IsAuthorityDead(faction) ? FIX_NO_AUTHORITY
                : !string.IsNullOrEmpty(authority.entityName)
                    ? $"Pay the fine ({state.GetFine(faction)}g) to {authority.entityName}."
                    : $"Pay the fine ({state.GetFine(faction)}g)."; // never the NPC's asset name
            return new ShunnedBlock(cause, fix);
        }

        /// <summary>
        /// "Murder witnessed: Tob, Worker." — the named dead of <paramref name="records"/> in recording order, repeats kept
        /// (no count: the fine is the only number shown); unnamed records are left out, and none named → <see cref="CAUSE_MURDER"/>.
        /// </summary>
        public static string MurderCause(IReadOnlyList<FineRecord> records)
        {
            var sb = new StringBuilder();
            for (int i = 0; records != null && i < records.Count; i++)
            {
                string name = records[i]?.VictimName;
                if (string.IsNullOrEmpty(name)) continue;
                sb.Append(sb.Length == 0 ? CAUSE_MURDER_NAMED_PREFIX : ", ").Append(name);
            }
            return sb.Length == 0 ? CAUSE_MURDER : sb.Append('.').ToString();
        }

        /// <summary>
        /// Stats-screen lines: "{faction} — {current rank title}" per membership, in catalog order. Empty when unaligned.
        /// A membership with no valid or untitled current rank shows the faction name only.
        /// </summary>
        public static List<(FactionSO faction, string text)> StatsLines(PlayerFactionState state)
        {
            var lines = new List<(FactionSO, string)>();
            if (state?.Catalog == null) return lines;
            foreach (var faction in state.Catalog.Factions)
            {
                if (faction == null || !state.IsMember(faction)) continue;
                string title = CurrentTitle(state, faction);
                string name = NameOf(faction);
                lines.Add((faction, title != null ? $"{name} — {title}" : name));
            }
            return lines;
        }

        /// <summary>
        /// The page body of a card as headed paragraphs (UX pick 20B): the rank lines (no heading), one SHUNNED block per
        /// cause (cause line, fix line; danger), then each unlocked lore entry under its title. Undiscovered: one paragraph,
        /// <see cref="UNDISCOVERED_DETAILS"/>. Clears <paramref name="into"/> first.
        /// </summary>
        public static void PageBlocks(FactionCardModel card, List<FactionPageBlock> into)
        {
            if (into == null) return;
            into.Clear();
            if (card == null) return;
            if (!card.discovered)
            {
                into.Add(new FactionPageBlock(null, UNDISCOVERED_DETAILS, false));
                return;
            }
            if (card.rankLines.Count > 0) into.Add(new FactionPageBlock(null, string.Join("\n", card.rankLines), false));
            foreach (var block in card.shunnedBlocks)
                into.Add(new FactionPageBlock(SHUNNED_HEADING, $"{block.cause}\n{block.fix}", true));
            foreach (var entry in card.lore)
            {
                if (string.IsNullOrEmpty(entry.title) && string.IsNullOrEmpty(entry.text)) continue;
                into.Add(new FactionPageBlock(string.IsNullOrEmpty(entry.title) ? null : entry.title, entry.text ?? string.Empty, false));
            }
        }

        /// <summary>Hostile and Shunned are bad news: their word is shown in danger (always with the word).</summary>
        public static bool IsDanger(FactionStanding standing) =>
            standing == FactionStanding.Hostile || standing == FactionStanding.Shunned;

        /// <summary>The faction's display name; never its asset name (an unnamed faction is a data error).</summary>
        public static string NameOf(FactionSO faction) =>
            faction == null ? string.Empty : !string.IsNullOrEmpty(faction.factionName) ? faction.factionName : UNNAMED_FACTION;

        // Title of the held rank; null when not a member, the chain is broken or the title is empty.
        private static string CurrentTitle(PlayerFactionState state, FactionSO faction)
        {
            var held = faction.RanksHeld(state.GetRankId(faction));
            if (held.Count == 0) return null;
            string title = held[held.Count - 1].title;
            return string.IsNullOrEmpty(title) ? null : title;
        }

        private static string JoinTitles(List<FactionRank> ranks)
        {
            var sb = new StringBuilder();
            foreach (var rank in ranks)
            {
                if (string.IsNullOrEmpty(rank.title)) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(rank.title);
            }
            return sb.ToString();
        }
    }
}
