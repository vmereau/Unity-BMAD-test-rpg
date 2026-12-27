using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Factions;
using Game.NPC;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// Faction screen and stats line (spec-faction-6-faction-screen-and-stats-line): the card view-model built from
    /// PlayerFactionState + catalog, the Shunned cause / fix text, the never-show rules and the stats-screen lines.
    /// Layout, refresh and clicks are play-checked.
    /// </summary>
    public class FactionScreenTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new();
        private readonly HashSet<Fact> _trueFacts = new();

        private Fact _revealFact, _loreFact;
        private FactionSO _company, _gang, _sub, _rival;
        private FactionPairRelation _companyGang;
        private FactionCatalogSO _catalog;
        private PlayerFactionState _state;
        private NPCEntity _voss;

        private T Make<T>(string name = null) where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            so.name = name ?? typeof(T).Name;
            _created.Add(so);
            return so;
        }

        private static FactionRank Rank(string id, string previous = "") =>
            new FactionRank { rankId = id, title = "Title_" + id, previousRankId = previous };

        // r1 → r2 → r3 (r3 is a future rank while r2 is held).
        private static List<FactionRank> Ladder() => new() { Rank("r1"), Rank("r2", "r1"), Rank("r3", "r2") };

        private FactionSO Faction(string id, string displayName, List<FactionRank> ranks, FactionSO parent = null,
            bool known = true, Fact reveal = null, List<FactionLoreEntry> lore = null)
        {
            var f = Make<FactionSO>("Faction_" + id).InitPlayerFactionForTest(id, ranks, parent, knownFromStart: known,
                revealFact: reveal, lore: lore);
            f.factionName = displayName;
            return f;
        }

        [SetUp]
        public void SetUp()
        {
            _trueFacts.Clear();
            _revealFact = Make<WorldFact>().Init("RevealGang");
            _loreFact = Make<WorldFact>().Init("LoreCompany2");

            var lore = new List<FactionLoreEntry>
            {
                new FactionLoreEntry { title = "Charter", text = "Granted by the crown." },
                new FactionLoreEntry { title = "Ledger", text = "Every crate is counted.", unlockFact = _loreFact },
                new FactionLoreEntry { title = "Founding", text = "Three ships." },
            };
            _company = Faction("company", "Company", Ladder(), lore: lore);
            _sub = Faction("company_guard", "Guard", new List<FactionRank> { Rank("s1") }, parent: _company);
            _gang = Faction("gang", "Gang", Ladder(), known: false, reveal: _revealFact);
            _rival = Faction("rival", "Rival", Ladder());

            _companyGang = new FactionPairRelation { factionA = _company, factionB = _gang };
            _catalog = Make<FactionCatalogSO>().Init(new List<FactionSO> { _company, _sub, _gang, _rival },
                new List<FactionPairRelation> { _companyGang });
            _state = new PlayerFactionState(_catalog, f => _trueFacts.Contains(f));

            _voss = Make<NPCEntity>("NPC_Warden");
            _voss.entityName = "Brossard";
            _company.InitFineForTest(_voss, 50, 25);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private FactionCardModel Card(FactionSO f) => FactionScreenModel.BuildCard(_state, f);

        private static string PageText(FactionCardModel card)
        {
            var blocks = new List<FactionPageBlock>();
            FactionScreenModel.PageBlocks(card, blocks);
            return string.Join("\n", blocks.SelectMany(b => new[] { b.heading, b.text }).Where(s => !string.IsNullOrEmpty(s)));
        }

        private static string AllText(FactionCardModel card) =>
            string.Join("\n", new[] { card.name, card.standingLabel, PageText(card) }
                .Where(s => !string.IsNullOrEmpty(s)));

        private void Join(FactionSO f, string rankId = null) => Assert.IsTrue(_state.TryJoin(f, rankId, out var r), r);

        // ── Cards ───────────────────────────────────────────────────────────────

        [Test]
        public void Build_OneCardPerCatalogFaction_InCatalogOrder()
        {
            var cards = FactionScreenModel.Build(_state);
            CollectionAssert.AreEqual(new[] { _company, _sub, _gang, _rival }, cards.Select(c => c.faction).ToArray());
        }

        [Test]
        public void Undiscovered_QuestionMarksOnly()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _created.Add(sprite);
            typeof(FactionSO).GetField("_emblem", Private).SetValue(_gang, sprite);
            var card = Card(_gang);
            Assert.IsFalse(card.discovered);
            Assert.AreEqual("? ? ?", card.name);
            Assert.IsNull(card.emblem);
            Assert.IsNull(card.standingLabel);
            Assert.IsEmpty(card.rankLines);
            Assert.IsEmpty(card.shunnedBlocks);
            Assert.IsEmpty(card.lore);
            Assert.AreEqual(FactionScreenModel.UNDISCOVERED_DETAILS, PageText(card));
            StringAssert.DoesNotContain("Gang", AllText(card));
        }

        [Test]
        public void RevealFact_NamesTheCard()
        {
            _trueFacts.Add(_revealFact);
            var card = Card(_gang);
            Assert.IsTrue(card.discovered);
            Assert.AreEqual("Gang", card.name);
            Assert.AreEqual("Neutral", card.standingLabel);
        }

        [Test]
        public void ShunnedBeforeReveal_NamesTheCardWithCauseAndFix()
        {
            var brann = Make<NPCEntity>("NPC_StashOwner");
            brann.entityName = "Rocco";
            _gang.InitFineForTest(brann, 40, 20);
            _state.RecordWitnessedMurder(new List<FactionSO> { _gang }); // no reveal fact true
            var card = Card(_gang);
            Assert.IsTrue(card.discovered, "spec-faction-8: a faction that shuns the player is never '? ? ?'");
            Assert.AreEqual("Gang", card.name);
            Assert.AreEqual("Shunned", card.standingLabel);
            Assert.AreEqual("Pay the fine (40g) to Rocco.", card.shunnedBlocks.Single().fix);
        }

        [Test]
        public void Discovered_ShowsEmblem()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            typeof(FactionSO).GetField("_emblem", Private).SetValue(_company, sprite);
            _created.Add(sprite);
            Assert.AreSame(sprite, Card(_company).emblem);
        }

        [Test]
        public void Lore_OnlyUnlockedEntries_ThenTheFactUnlocksMore()
        {
            CollectionAssert.AreEqual(new[] { "Charter", "Founding" }, Card(_company).lore.Select(l => l.title).ToArray());
            _trueFacts.Add(_loreFact);
            CollectionAssert.AreEqual(new[] { "Charter", "Ledger", "Founding" }, Card(_company).lore.Select(l => l.title).ToArray());
            StringAssert.Contains("Ledger\nEvery crate is counted.", PageText(Card(_company)).Replace("\r", ""));
        }

        [Test]
        public void Member_CurrentTitleAndRanksHeld_NeverTheFutureRank()
        {
            Join(_company, "r2");
            var card = Card(_company);
            Assert.AreEqual("Member", card.standingLabel);
            CollectionAssert.AreEqual(new[] { "Rank: Title_r2", "Ranks held: Title_r1, Title_r2" }, card.rankLines);
            StringAssert.DoesNotContain("Title_r3", AllText(card));
        }

        [Test]
        public void FormerMember_NoRank()
        {
            Join(_company, "r2");
            _state.Leave(_company);
            var card = Card(_company);
            Assert.AreEqual("Former member", card.standingLabel);
            Assert.IsEmpty(card.rankLines);
            StringAssert.DoesNotContain("Title_", AllText(card));
        }

        [Test]
        public void StandingLabels_AllNamed()
        {
            Assert.AreEqual("Hostile", FactionScreenModel.StandingLabel(FactionStanding.Hostile));
            Assert.AreEqual("Shunned", FactionScreenModel.StandingLabel(FactionStanding.Shunned));
            Assert.AreEqual("Neutral", FactionScreenModel.StandingLabel(FactionStanding.Neutral));
            Assert.AreEqual("Friendly", FactionScreenModel.StandingLabel(FactionStanding.Friendly));
            Assert.AreEqual("Member", FactionScreenModel.StandingLabel(FactionStanding.Member));
            Assert.AreEqual("Former member", FactionScreenModel.StandingLabel(FactionStanding.FormerMember));
        }

        // ── Shunned cause and fix ───────────────────────────────────────────────

        [Test]
        public void MurderShunned_CauseAndGrowingFineToTheAuthority()
        {
            _state.RecordWitnessedMurder(new[] { _company });
            _state.RecordWitnessedMurder(new[] { _company });
            var card = Card(_company);
            Assert.AreEqual("Shunned", card.standingLabel);
            Assert.AreEqual(1, card.shunnedBlocks.Count);
            Assert.AreEqual("Murder witnessed.", card.shunnedBlocks[0].cause);
            Assert.AreEqual("Pay the fine (75g) to Brossard.", card.shunnedBlocks[0].fix);
        }

        [Test]
        public void MurderShunned_NamesTheDeadOfItsOwnRecords()
        {
            _state.RecordWitnessedMurder(new[] { _gang }, _company, "Ketch");
            _state.RecordWitnessedMurder(new FactionSO[0], _company, "Worker");
            _state.RecordWitnessedMurder(new FactionSO[0], _company, null); // unnamed: left out
            _state.RecordWitnessedMurder(new FactionSO[0], _company, "Worker");
            Assert.AreEqual("Murder witnessed: Ketch, Worker, Worker.", Card(_company).shunnedBlocks.Single().cause);
            Assert.AreEqual("Pay the fine (125g) to Brossard.", Card(_company).shunnedBlocks.Single().fix, "4 records: 50 + 3 × 25");
            _trueFacts.Add(_revealFact);
            Assert.AreEqual("Murder witnessed: Ketch.", Card(_gang).shunnedBlocks.Single().cause);
        }

        [Test]
        public void EarnedShunned_NoMurderCount_CastOut()
        {
            _state.SetEarnedShunned(_company, true);
            var block = Card(_company).shunnedBlocks.Single();
            Assert.AreEqual("You have been cast out.", block.cause);
            Assert.AreEqual("Pay the fine (50g) to Brossard.", block.fix);
        }

        [Test]
        public void MurderShunned_NoAuthority_NoOneTakesTheFine()
        {
            _state.RecordWitnessedMurder(new[] { _rival });
            var block = Card(_rival).shunnedBlocks.Single();
            Assert.AreEqual("Murder witnessed.", block.cause);
            Assert.AreEqual("No one will take your fine.", block.fix);
        }

        [Test]
        public void MurderShunned_DeadAuthority_NoOneTakesTheFine()
        {
            var killed = Make<KilledFact>().Init("voss-dead");
            typeof(NPCEntity).GetField("_killedFact", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).SetValue(_voss, killed);
            _state.RecordWitnessedMurder(new[] { _company });
            Assert.AreEqual("Pay the fine (50g) to Brossard.", Card(_company).shunnedBlocks.Single().fix, "alive");

            _trueFacts.Add(killed);
            Assert.IsTrue(_state.IsAuthorityDead(_company));
            Assert.AreEqual("No one will take your fine.", Card(_company).shunnedBlocks.Single().fix);
        }

        [Test]
        public void ExpelledMember_FormerRankGone_ShunnedWithFine()
        {
            Join(_company, "r2");
            _state.RecordWitnessedMurder(new[] { _company });
            var card = Card(_company);
            Assert.AreEqual("Shunned", card.standingLabel);
            Assert.IsEmpty(card.rankLines);
            Assert.AreEqual("Pay the fine (50g) to Brossard.", card.shunnedBlocks.Single().fix);
        }

        [Test]
        public void DerivedShunned_NamesTheMembershipAndLeavingLiftsIt()
        {
            _trueFacts.Add(_revealFact);
            _companyGang.bShunsAMembers = new FactSwitch(true); // the gang shuns Company members
            Join(_company);
            var card = Card(_gang);
            Assert.AreEqual("Shunned", card.standingLabel);
            var block = card.shunnedBlocks.Single();
            Assert.AreEqual("They shun members of Company.", block.cause);
            Assert.AreEqual("Leaving Company lifts it.", block.fix);

            _state.Leave(_company);
            Assert.AreEqual("Neutral", Card(_gang).standingLabel);
            Assert.IsEmpty(Card(_gang).shunnedBlocks);
        }

        [Test]
        public void EarnedAndDerived_EarnedBlockFirst()
        {
            _trueFacts.Add(_revealFact);
            _companyGang.bShunsAMembers = new FactSwitch(true);
            Join(_company);
            _state.RecordWitnessedMurder(new[] { _gang });
            var blocks = Card(_gang).shunnedBlocks;
            Assert.AreEqual(2, blocks.Count);
            Assert.AreEqual("Murder witnessed.", blocks[0].cause);
            Assert.AreEqual("No one will take your fine.", blocks[0].fix);
            Assert.AreEqual("They shun members of Company.", blocks[1].cause);
            Assert.AreEqual("Leaving Company lifts it.", blocks[1].fix);
        }

        [Test]
        public void Hostile_StandingOnly_NoCause()
        {
            _trueFacts.Add(_revealFact);
            _companyGang.bShunsAMembers = new FactSwitch(true);
            Join(_company);
            Assert.IsTrue(_state.TrySetBaseStanding(_gang, FactionStanding.Hostile, out var reason), reason);
            var card = Card(_gang);
            Assert.AreEqual("Hostile", card.standingLabel);
            Assert.IsEmpty(card.shunnedBlocks);
        }

        // ── Never show ──────────────────────────────────────────────────────────

        [Test]
        public void NeverShow_NoRelationNoNpcNoNumber_OnAnUnshunnedCard()
        {
            _trueFacts.Add(_revealFact);
            _companyGang.exclusive = new FactSwitch(true);
            _companyGang.aShunsBMembers = new FactSwitch(true); // Company shuns gang members: not held, so not shown
            Join(_company, "r2");
            foreach (var card in FactionScreenModel.Build(_state))
            {
                string text = AllText(card);
                StringAssert.DoesNotContain("Brossard", text, card.name);
                StringAssert.DoesNotContain("Warden", text, card.name);
                StringAssert.DoesNotContain("Title_r3", text, card.name);
                if (card.faction != _company) StringAssert.DoesNotContain("Company", text, card.name);
                if (card.faction != _gang) StringAssert.DoesNotContain("Gang", text, card.name);
                Assert.IsFalse(Regex.IsMatch(Regex.Replace(text, @"Title_r\d", ""), @"\d"), $"a number shows on {card.name}: {text}");
            }
        }

        [Test]
        public void NeverShow_TheOnlyNumberIsTheFine()
        {
            _state.RecordWitnessedMurder(new[] { _company });
            string text = AllText(Card(_company));
            CollectionAssert.AreEqual(new[] { "50" }, Regex.Matches(text, @"\d+").Select(m => m.Value).ToArray());
        }

        [Test]
        public void NeverShow_DerivedCard_OnlyItsOwnCause()
        {
            _trueFacts.Add(_revealFact);
            _companyGang.exclusive = new FactSwitch(true);
            _companyGang.bShunsAMembers = new FactSwitch(true); // the gang shuns Company members
            var rivalGang = new FactionPairRelation { factionA = _rival, factionB = _gang, aShunsBMembers = new FactSwitch(true) };
            _catalog.Init(new List<FactionSO> { _company, _sub, _gang, _rival }, new List<FactionPairRelation> { _companyGang, rivalGang });
            Join(_company, "r2");
            string text = AllText(Card(_gang));
            StringAssert.Contains("They shun members of Company.", text);
            StringAssert.DoesNotContain("Rival", text);     // the rival's relation with the gang is not the player's cause
            StringAssert.DoesNotContain("Title_", text);    // no Company rank on the gang's card
            StringAssert.DoesNotContain("xclusive", text);
            Assert.IsFalse(Regex.IsMatch(text, @"\d"), text);
        }

        // ── Data gaps ───────────────────────────────────────────────────────────

        [Test]
        public void Member_BrokenRankChainOrUntitledRank_NoRankLine()
        {
            Join(_company, "r2");
            _company.InitPlayerFactionForTest("company", new List<FactionRank> { Rank("other") }, knownFromStart: true);
            Assert.IsEmpty(Card(_company).rankLines);
            CollectionAssert.AreEqual(new[] { "Company" }, FactionScreenModel.StatsLines(_state).Select(l => l.text).ToArray());

            var untitled = new List<FactionRank> { Rank("r1"), new FactionRank { rankId = "r2", title = "", previousRankId = "r1" } };
            _company.InitPlayerFactionForTest("company", untitled, knownFromStart: true);
            Assert.IsEmpty(Card(_company).rankLines);

            var middleUntitled = new List<FactionRank> { new FactionRank { rankId = "r1", title = "" }, Rank("r2", "r1") };
            _company.InitPlayerFactionForTest("company", middleUntitled, knownFromStart: true);
            CollectionAssert.AreEqual(new[] { "Rank: Title_r2", "Ranks held: Title_r2" }, Card(_company).rankLines);
        }

        [Test]
        public void EmptyNames_NeverAnAssetName()
        {
            _company.factionName = "";
            _voss.entityName = "";
            _state.RecordWitnessedMurder(new[] { _company });
            var card = Card(_company);
            Assert.AreEqual(FactionScreenModel.UNNAMED_FACTION, card.name);
            Assert.AreEqual("Pay the fine (50g).", card.shunnedBlocks.Single().fix);
            StringAssert.DoesNotContain("Faction_company", AllText(card));
            StringAssert.DoesNotContain("NPC_Warden", AllText(card));
        }

        // ── Page blocks (spec-stats-skills-factions-slate-and-bone, UX pick 20B) ──

        [Test]
        public void PageBlocks_RankLinesOrShunnedCause_ThenLoreUnderItsTitle()
        {
            _companyGang.bShunsAMembers = new FactSwitch(true);
            _trueFacts.Add(_revealFact);
            Join(_company, "r2");
            var blocks = new List<FactionPageBlock>();
            FactionScreenModel.PageBlocks(Card(_company), blocks);
            Assert.IsNull(blocks[0].heading);
            Assert.AreEqual("Rank: Title_r2\nRanks held: Title_r1, Title_r2", blocks[0].text.Replace("\r", ""));
            Assert.AreEqual(new[] { "Charter", "Founding" }, blocks.Skip(1).Select(b => b.heading).ToArray());

            FactionScreenModel.PageBlocks(Card(_gang), blocks);
            Assert.IsNull(blocks[0].heading);
            Assert.AreEqual("They shun members of Company.\nLeaving Company lifts it.", blocks[0].text.Replace("\r", ""));
        }

        [Test]
        public void PageBlocks_Order_IsShunnedCauses_RankLines_ThenLore()
        {
            var card = new FactionCardModel { discovered = true };
            card.rankLines.Add("Rank: Runner");
            card.shunnedBlocks.Add(new ShunnedBlock("Cause.", "Fix."));
            card.lore.Add(new LoreLine("Title", "Text."));
            card.lore.Add(new LoreLine(null, "Untitled."));
            var blocks = new List<FactionPageBlock>();
            FactionScreenModel.PageBlocks(card, blocks);

            Assert.AreEqual(new string[] { null, null, "Title", null }, blocks.Select(b => b.heading).ToArray());
            Assert.AreEqual("Cause.\nFix.", blocks[0].text.Replace("\r", ""));
            Assert.AreEqual("Rank: Runner", blocks[1].text);
            Assert.AreEqual("Untitled.", blocks[3].text);
        }

        [Test]
        public void PageBlocks_NeverSayTheStanding_TheListRowDoes()
        {
            _companyGang.bShunsAMembers = new FactSwitch(true);
            _trueFacts.Add(_revealFact);
            Join(_company, "r2"); // a member there, shunned by the gang
            foreach (var (faction, word) in new[] { (_company, "Member"), (_gang, "Shunned") })
            {
                var card = Card(faction);
                Assert.IsTrue(card.discovered, card.name);
                Assert.AreEqual(word, card.standingLabel, card.name);
                var blocks = new List<FactionPageBlock>();
                FactionScreenModel.PageBlocks(card, blocks);
                Assert.IsNotEmpty(blocks, card.name);
                foreach (var block in blocks)
                    StringAssert.DoesNotMatch($@"(?i)\b{word}\b", $"{block.heading}\n{block.text}", card.name);
            }
        }

        [Test]
        public void IsDanger_OnlyHostileAndShunned()
        {
            Assert.IsTrue(FactionScreenModel.IsDanger(FactionStanding.Hostile));
            Assert.IsTrue(FactionScreenModel.IsDanger(FactionStanding.Shunned));
            Assert.IsFalse(FactionScreenModel.IsDanger(FactionStanding.Neutral));
            Assert.IsFalse(FactionScreenModel.IsDanger(FactionStanding.Member));
            Assert.IsFalse(FactionScreenModel.IsDanger(FactionStanding.FormerMember));
        }

        // ── Stats line ──────────────────────────────────────────────────────────

        [Test]
        public void StatsLines_OnePerMembershipWithTheCurrentTitle()
        {
            Join(_company, "r2");
            Join(_sub);
            var lines = FactionScreenModel.StatsLines(_state);
            CollectionAssert.AreEqual(new[] { _company, _sub }, lines.Select(l => l.faction).ToArray());
            CollectionAssert.AreEqual(new[] { "Company — Title_r2", "Guard — Title_s1" }, lines.Select(l => l.text).ToArray());
        }

        [Test]
        public void StatsLines_UnalignedOrFormer_None()
        {
            Assert.IsEmpty(FactionScreenModel.StatsLines(_state));
            Join(_company);
            _state.Leave(_company);
            Assert.IsEmpty(FactionScreenModel.StatsLines(_state));
        }

        // ── No state ────────────────────────────────────────────────────────────

        [Test]
        public void NoStateOrCatalog_Empty()
        {
            Assert.IsEmpty(FactionScreenModel.Build(null));
            Assert.IsEmpty(FactionScreenModel.StatsLines(null));
            var noCatalog = new PlayerFactionState(null, _ => false);
            Assert.IsEmpty(FactionScreenModel.Build(noCatalog));
            Assert.IsEmpty(FactionScreenModel.StatsLines(noCatalog));
        }

        [Test]
        public void ShunnersOf_HeldMembershipsShunnedNow()
        {
            _companyGang.bShunsAMembers = new FactSwitch(true);
            Assert.IsEmpty(_state.ShunnersOf(_gang));
            Join(_company);
            CollectionAssert.AreEqual(new[] { _company }, _state.ShunnersOf(_gang));
            Assert.IsEmpty(_state.ShunnersOf(_company));
            Assert.IsEmpty(_state.ShunnersOf(null));
        }
    }
}
