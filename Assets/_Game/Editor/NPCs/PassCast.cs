using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Dialogue;
using Game.Inventory;
using Game.NPC;
using Game.World;
using UnityEditor;
using UnityEngine;
using static Game.Editor.NPCs.DialogueWriter;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// The convoy of the opening on the mountain pass (spec-area-1-design-mountain-pass): its people, their talks and lines, its facts, the
    /// dead worker's letter and the <see cref="PassOpeningSO"/>. Text is written again on every run: change it here. What a man wears or is
    /// worth in a fight is kept once made. The scene side is <c>PassOpeningPlacer</c>.
    /// MCP: <c>return Game.Editor.NPCs.PassCast.Create();</c>
    /// </summary>
    public static class PassCast
    {
        internal const string OPENING = "Assets/_Game/Data/World/PassOpening_Event000.asset";
        internal const string GROUP = "Convoy";
        private const string FACTS = "Assets/_Game/Data/Facts", DOCUMENTS = "Assets/_Game/Data/Items/Documents", QUEST_ITEMS = "Assets/_Game/Data/Items/Quest", BEER = "Assets/_Game/Data/Items/Item_Beer.asset";
        private const float CONVOY_WALK = 2.9f;     // the road down is 900 m: he sets the player's pace

        internal const string SERGEANT = "Hartmann", CARTER = "Lorenz", FIGHTER = "Viktor", WORKER = "Theo";
        internal const string GUARD_1 = "ConvoyGuard_1", GUARD_2 = "ConvoyGuard_2", MAN_1 = "ConvoyWorker_1", MAN_2 = "ConvoyWorker_2";
        internal const string LETTER = "Item_TheosLetter";

        internal static readonly CampCast.Member[] People =
        {
            Man(SERGEANT, "Sergeant Hartmann", CampCast.Trade.Guard, SERGEANT, "Corvin", "Weathered", "Male3_Philip", 24, ("Item_Health_Potion", 1, true)),
            Man(CARTER, "Lorenz", CampCast.Trade.Worker, CARTER, "Innkeeper", "Weathered", "Male2_Sawyer", 11, ("Item_Bread", 2, false), ("Item_WorkersSoup", 1, true)),
            Man(FIGHTER, "Viktor", CampCast.Trade.Worker, FIGHTER, "WorkerC", "Weathered", "Male1_Wyatt", 4, ("Item_Beer", 1, true)),
            Man(WORKER, "Theo", CampCast.Trade.Worker, WORKER, "WorkerE", "Fair", "Male2_Sawyer", 6, ("Item_Bread", 1, false), ("Item_WhittledFigure", 1, true), (LETTER, 1, true)),
            Man(GUARD_1, "Company Guard", CampCast.Trade.Guard, "ConvoyGuard", "GuardC", "Fair", "Male1_Wyatt", 12, ("Item_Bread", 1, false)),
            Man(GUARD_2, "Company Guard", CampCast.Trade.Guard, "ConvoyGuard", "GuardD", "Weathered", "Male3_Philip", 9, ("Item_Bread", 1, false)),
            Man(MAN_1, "Worker", CampCast.Trade.Worker, "ConvoyWorker", "WorkerF", "Fair", "Male3_Philip", 3, ("Item_Bread", 1, false)),
            Man(MAN_2, "Worker", CampCast.Trade.Worker, "ConvoyWorker", "WorkerG", "Weathered", "Male2_Sawyer", 5, ("Item_Bread", 1, false)),
        };

        private static CampCast.Member Man(string name, string display, CampCast.Trade trade, string folder, string head, string tone, string voice, int purse,
            params (string, int, bool)[] carries) => new CampCast.Member
        {
            Name = name, DisplayName = display, Trade = trade, Folder = folder, Group = GROUP, Head = head, Tone = tone, Voice = voice, Purse = purse,
            Carries = carries, Day = new CampCast.Block[0],
        };

        [MenuItem("Tools/NPCs/Create Pass Cast")]
        private static void Menu() => GameLog.Info("[PassCast]", Create());

        public static string Create()
        {
            var report = new List<string>();
            Letter(report);
            foreach (CampCast.Member man in People)
            {
                CampCastAssets.Entity(man, report);
                var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<NPCEntity>(man.AssetPath));
                so.FindProperty("_baseSpeed").floatValue = CONVOY_WALK;
                if (man.Name == FIGHTER)
                {
                    // He has to see who he fights, and a new player has 40 HP and no weapon.
                    so.FindProperty("_detectionRange").floatValue = 8f;
                    so.FindProperty("_disengageRange").floatValue = 14f;
                    so.FindProperty("_baseHealth").floatValue = 45f;
                    so.FindProperty("_attackDamage").floatValue = 5f;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var o = CampCastAssets.Asset<PassOpeningSO>(OPENING, _ => { }, report);
            o.doneFact = World("Pass_Done");
            o.sawFallFact = World("Pass_SawTheoFall");
            o.begunFact = World("Pass_Begun");
            o.sergeantMetFact = World("Pass_SergeantMet");
            o.offerReadyFact = World("Pass_OfferReady");
            o.fallenFact = World("Pass_TheoFallen");
            o.foughtFact = World("Pass_Fought");
            o.wonFact = World("Pass_Won");
            o.morningFact = World("Pass_Morning");
            o.rollCallHour = 7;
            o.gateHour = 8;
            o.rollCallDoneFact = World("Pass_RollCallDone");
            o.knownFact = World("Pass_KnownRoad");

            WorldFact asked = World("Pass_TheoAsked");   // set when he comes over: his talk may be cut short
            DialogueFact come = Talk(WORKER, "Come"), refused = Talk(WORKER, "Refused"), daughter = Talk(WORKER, "Daughter");
            DialogueFact told = Talk(SERGEANT, "ToldOfTheo"), skip = Talk(SERGEANT, "WakeAtTheCamp");
            DialogueFact ate = Talk(CARTER, "Stew"), beer = Talk(FIGHTER, "Beer"), beerGone = Talk(FIGHTER, "BeerGone"), rules = Talk(FIGHTER, "Rules");
            o.ateFact = ate;
            o.comeFact = come;
            o.skipFact = skip;
            o.eveningTalkFacts = new Fact[] { asked, refused, daughter, beer, beerGone, rules, Talk(SERGEANT, "SaidHeFell") };   // told stays: a later part may know it

            Sergeant(o, asked, daughter, told, skip);
            Carter(ate);
            Fighter(o, beer, beerGone, rules);
            Worker(o, asked, come, refused, daughter);
            Lines(o);
            EditorUtility.SetDirty(o);
            DialogueWriter.Save();
            return $"{People.Length} people of the convoy, their talks and the opening's data. {string.Join("; ", report)}";
        }

        // ------------------------------------------------------------------------------------------------------------------- talks

        private static void Sergeant(PassOpeningSO o, WorldFact asked, DialogueFact daughter, DialogueFact told, DialogueFact skip)
        {
            var w = new DialogueWriter(SERGEANT);
            NPCMemoryEntrySO known = w.Memory("KnowsTheRoad", null, new Fact[] { o.knownFact }, new Fact[0]);

            w.Topic("Welcome");
            TextDialogueNode good = w.Say("Good", "Good. Roll call is at first light, by the wagon. I count everybody, and then we leave.");
            ChoiceDialogueNode more = w.Ask("More", "Anything else?");
            TextDialogueNode tonight = w.Say("Tonight", "You can't. Last week's storm brought half a cliff down, right next to the road, and we haven't finished making it safe. In the dark you " +
                "don't see where the edge has broken off. The gate on the stone bridge stays shut until morning.", more);
            TextDialogueNode wake = w.Say("Wake", "You've walked this road before, then. Fine. Sleep now, and I'll have you at the camp gate in the morning.");
            ChoiceOption[] Questions()
            {
                ChoiceOption again = Closing("I know this road. Wake me when we're at the camp gate.", wake, skip);
                again.requiredMemory = known;
                return new[] { Answer("I'd rather go on tonight.", tonight), again, Answer("All right.", good) };
            }
            ChoiceDialogueNode first = w.Ask(null, "That's the last of you, and the gate behind you is shut for the night. I'm Sergeant Hartmann. We sleep here and go down to the camp in the " +
                "morning. Take a free bedroll, and get some stew from Lorenz while there's still some left.");
            Answers(first, Questions());
            Answers(more, Questions());
            o.welcome = w.Start("What now?", first);

            // He can be told, and it changes nothing for Theo.
            w.Topic("Theo");
            TextDialogueNode sleep = w.Say("Sleep", "Now I know. Go and sleep.");
            TextDialogueNode stop = w.Say("Stop", "I have two guards, one for each gate, and I'm not pulling either of them out to watch a grown man. If he breaks his leg, he loses his pay. That's his business.");
            ChoiceDialogueNode does = w.Ask(null, "Does he? I told all of you this morning to stay off the rock bridge. The storm has broken the ledge on the other side, and what's left of it is loose.");
            Answers(does, Answer("Then stop him.", stop), Answer("I thought you should know.", sleep));
            w.Memory("Theo", w.Start("Theo wants to cross the rock bridge tonight.", does, told), new Fact[] { asked }, new Fact[] { told, o.fallenFact });

            DialogueFact said = Talk(SERGEANT, "SaidHeFell");
            w.Topic("Fallen");
            TextDialogueNode nobody = w.Say("Nobody", "How? There's no path down to that stream from here. And I'm not losing a second man in the dark because the first one didn't listen.");
            ChoiceDialogueNode dead = w.Ask(null, "Then he's dead. It's sixty metres down to the water. I told him to stay off that ledge, and he went anyway.");
            Answers(dead, Answer("Somebody has to go down to him.", nobody), Answer("You don't care at all, do you?", w.Say("Care", "I care about bringing the others to the camp. Go and " +
                "sleep. We leave at first light, with or without him.")));
            w.Memory("Fallen", w.Start("Theo fell from the broken ledge.", dead, said), new Fact[] { o.sawFallFact }, new Fact[] { said, o.morningFact });

            // Roll call.
            w.Topic("RollCall");
            NPCMemoryEntrySO saw = w.Memory("RollCall_Saw", null, new Fact[] { o.sawFallFact }, new Fact[0]);
            NPCMemoryEntrySO knew = w.Memory("RollCall_Knew", null, new Fact[] { asked }, new Fact[] { o.sawFallFact });
            NPCMemoryEntrySO toldHim = w.Memory("RollCall_Told", null, new Fact[] { told }, new Fact[0]);
            NPCMemoryEntrySO girl = w.Memory("RollCall_Daughter", null, new Fact[] { daughter }, new Fact[0]);
            ChoiceDialogueNode after = w.Ask("After", "That's one name off my list. The Company pays for the men who arrive. Get in line, we're leaving.");
            TextDialogueNode fetch = w.Say("Fetch", "There's no way down to that stream from up here, and I have a wagon of salt to deliver. When the river is open again, somebody can go up along the water and bury him.");
            TextDialogueNode clerk = w.Say("Clerk", "Then the clerk at the camp will write to her. That's his work, it isn't mine. Now get in line.");
            ChoiceOption hisGirl = Answer("He had a daughter.", clerk);
            hisGirl.requiredMemory = girl;
            Answers(after, Answer("Aren't you going to fetch him?", fetch), hisGirl, Answer("Let's go.", null));
            TextDialogueNode sawIt = w.Say("Saw", "So the ledge really did give way under him. I told him not to go there, and I told him why.", after);
            TextDialogueNode wanted = w.Say("Wanted", "I know. My guard looked over the edge as soon as it was light. He's lying at the bottom, next to the stream.", after);
            TextDialogueNode warned = w.Say("Warned", "You did tell me, and I had already told him to stay off that ledge. I don't owe him more than that.", after);
            TextDialogueNode unknown = w.Say("Unknown", "My guard does. He looked over the edge at the rock bridge as soon as it was light, and Theo is lying at the bottom, next to the stream.", after);
            ChoiceDialogueNode count = w.Ask(null, "Four. There were five of you last night. Theo's bedroll is empty. Does anybody know where he is?");
            ChoiceOption a = Answer("He fell from the broken ledge. I was there.", sawIt), b = Answer("He wanted to cross the rock bridge.", wanted), c = Answer("I told you last night what he was going to do.", warned);
            a.requiredMemory = saw;
            b.requiredMemory = knew;
            c.requiredMemory = toldHim;
            Answers(count, a, b, c, Answer("No.", unknown));
            o.rollCall = w.Start("Roll call.", count);
        }

        private static void Carter(DialogueFact ate)
        {
            var w = new DialogueWriter(CARTER);
            w.Topic("Stew");
            w.Memory("Stew", w.Start("Is there any food left?", w.Say(null, "There is. Salt pork, turnips, and an onion I was saving for myself. Here, take a bowl. Eat it while it's hot, it helps against " +
                "the bruises as well. You've walked over every stone on that road today, so your feet will be glad of it too."), ate), new Fact[0], new Fact[] { ate });

            w.Topic("Load");
            ChoiceDialogueNode load = w.Ask(null, "Shovels, saw blades, nails and forty sacks of salt. No beer, before you ask. The only beer on this road is mine, and it stays in the box next to my wheel.");
            Answers(load,
                Answer("And our things?", w.Say("Things", "They're on the wagon too, at the back, under the cover. They stay there tonight. When we get to the camp I drive it straight down to the docks, " +
                    "and everything is unloaded there, your bags as well.", load)),
                Answer("Why don't you go by river?", w.Say("River", "I used to put everything on a barge down at the lake, and I sat on it and slept. Then the storm came. Now the river's blocked, the docks at the camp are empty, " +
                    "and I'm walking next to an ox.", load)),
                Answer("Good night.", null));
            w.Memory("Load", w.Start("What are you carrying?", load), new Fact[0], new Fact[0]);
        }

        private static void Fighter(PassOpeningSO o, DialogueFact beer, DialogueFact beerGone, DialogueFact rules)
        {
            var w = new DialogueWriter(FIGHTER);
            var signal = CampCastAssets.Asset<DialogueSignalSO>($"{CampCast.NPCS}/{FIGHTER}/Dialogues/Fight/Signal_Viktor_Fight.asset", _ => { }, new List<string>());

            w.Topic("Fight");
            ChoiceDialogueNode ask = w.Ask(null, "We've been walking all day, and my hands and feet are stiff. How about a little friendly sparring, to loosen them up? Only fists, no weapons. Whoever falls down first has lost.");
            const string HOW = "Keep your fists up when I swing, then it hardly hurts. Or step back and let me miss. When I've missed, I need a moment to stand straight again, and that's when you hit me.";
            void Offer(ChoiceDialogueNode node) =>
                Answers(node, Fight("All right. Come on.", signal), Answer("How do you fight without getting hurt?", w.Say("How", HOW, node), rules), Answer("Not now.", null));
            Offer(ask);
            w.Memory("Fight", w.Start("You look restless.", ask), new Fact[0], new Fact[] { o.foughtFact, o.morningFact });
            // A topic holds one start: the second round is a topic of its own.
            w.Topic("FightAgain");
            ChoiceDialogueNode again = w.Ask(null, "Again? My legs are awake now. Same rules: only fists, and whoever falls down first has lost.");
            Offer(again);
            w.Memory("FightAgain", w.Start("Another round?", again), new Fact[] { o.foughtFact }, new Fact[] { o.morningFact });

            // His beer may be in the player's pocket already, taken while he was on the ground.
            var robbed = CampCastAssets.Asset<NpcLacksItemFact>($"{FACTS}/NpcLacksItemFact_{FIGHTER}_Beer.asset",
                f => f.Init(AssetDatabase.LoadAssetAtPath<NPCEntity>($"{CampCast.NPCS}/{FIGHTER}/NPC_{FIGHTER}.asset"), AssetDatabase.LoadAssetAtPath<ItemSO>(BEER)), new List<string>());
            w.Topic("BeerGone");
            ChoiceDialogueNode gone = w.Ask(null, "My jaw hurts, but my legs are fine again. You hit hard! I wanted to give you my beer for that. But it was in my pocket before the fight, and now it isn't. Did you take it?");
            Answers(gone,
                Answer("I did. You were on the ground.", w.Say("Took", "Ha! Then drink it, it was going to be yours anyway. But next time, wait until I'm standing up again and ask me."), beerGone),
                Answer("No.", w.Say("Denied", "You were the only one near me, so I don't believe you. Keep it. I'd just rather you had told me."), beerGone));
            w.Memory("BeerGone", w.Start("Are you all right?", gone), new Fact[] { o.wonFact, robbed }, new Fact[] { beer, beerGone });

            w.Topic("Thanks");
            w.Memory("Thanks", w.Start("Are you all right?", w.Say(null, "My jaw hurts, but my legs are fine again. You hit hard! Here, I was keeping this beer for the camp. You've earned it."), beer),
                new Fact[] { o.wonFact }, new Fact[] { beer, beerGone, robbed });

            w.Topic("Camp");
            w.Memory("Camp", w.Start("Why did you sign up?", w.Say(null, "I've dug ditches for a farmer for six years, and the Company pays twice as much. They said the work is hard but there's plenty of it. " +
                "I'm staying one year, and then I'll buy a mule and work for myself.")), new Fact[0], new Fact[0]);
        }

        private static void Worker(PassOpeningSO o, WorldFact asked, DialogueFact come, DialogueFact refused, DialogueFact daughter)
        {
            var w = new DialogueWriter(WORKER);
            StartDialogueNode Offer(string topic, string label, string line)
            {
                w.Topic(topic);
                ChoiceDialogueNode ask = w.Ask(null, line);
                TextDialogueNode safe = w.Say("Safe", "The rock bridge has stood there for ever. It's the ledge behind it that's broken: the storm took a piece out of it, so we have to jump from rock to rock. I'll go first, then you'll see that it holds.", ask);
                TextDialogueNode lise = w.Say("Lise", "Lise is six. Before I left, she asked me what there is up here, and I told her about the old houses where nobody lives. She wants a piece of one, to put next to her bed. " +
                    "I can't send her any money before spring, but I can send her that.", ask);
                TextDialogueNode yes = w.Say("Yes", "Thank you! Come on, then. We'll go around behind the bedrolls, so the sergeant doesn't see us.");
                TextDialogueNode no = w.Say("No", "I know what he said. But we leave in the morning, and I won't come up here again. I'll go alone, when everybody is asleep. Please don't tell him.");
                Answers(ask, Answer("I'll come with you.", yes, come), Answer("Is the way over there safe?", safe), Answer("Why do you want to go there?", lise, daughter),
                    Answer("Don't go. The sergeant said the ledge is loose.", no, refused), Answer("Not now.", null));
                return w.Start(label, ask);
            }
            Offer("Offer", "What is it?", "Can I ask you something? I'm Theo. Do you see the ruins on the other side? They're from the old people, and nobody ever goes there. I want to have a look before we leave. " +
                "Will you come with me? I don't like going alone.");
            w.Memory("Bridge", Offer("Bridge", "About the ruins.", "I'm still going over to the ruins tonight. Will you come with me?"), new Fact[] { asked }, new Fact[] { come, o.fallenFact });
            w.Topic("Evening");
            w.Memory("Evening", w.Start("Is this your first time up here?", w.Say(null, "Yes. I had never seen a mountain before this week. I've been looking at those ruins since we stopped. " +
                "I'm Theo, by the way. I'll be at the quarry, I think, if they need me there.")), new Fact[0], new Fact[] { asked });
        }

        private static ChoiceOption Closing(string text, DialogueNode next, DialogueFact fact) => Answer(text, next, fact);

        private static ChoiceOption Fight(string text, DialogueSignalSO signal)
        {
            ChoiceOption option = Answer(text, null);
            option.closesDialogue = true;
            option.signal = signal;
            return option;
        }

        // ------------------------------------------------------------------------------------------------------------------- lines

        private static void Lines(PassOpeningSO o)
        {
            const BarkDelivery plain = BarkDelivery.Plain, shout = BarkDelivery.Shout;
            o.comeInBarks = Barks(SERGEANT, "ComeIn", shout, "You there! Come over to the fire, we're closing the gate!");
            o.rollCallBarks = Barks(SERGEANT, "RollCall", shout, "Roll call! Everybody to the wagon!", "Get up! I'm counting!");
            o.keepUpBarks = Barks(SERGEANT, "KeepUp", shout, "Keep up! We're waiting for you!", "Stay with us! The road is narrow!");
            o.farewellBarks = Barks(SERGEANT, "Farewell", plain, "The guards take over from here. I'm going back up to bring the wagon down to the docks. Your bags are unloaded there.");
            o.followMeBarks = Barks(WORKER, "FollowMe", plain, "This way, behind the rocks. There's a rock bridge down there.");
            o.beforeJumpBarks = Barks(WORKER, "BeforeJump", plain, "Do you see that rock? It's cracked, but it looks worse than it is. I'll jump first.");
            o.fallBarks = Barks(WORKER, "Fall", shout, "It's moving! No!");
            o.beats = new[]
            {
                Beat(4, 0, 0f, Barks(SERGEANT, "Wagon", plain, "The wagon comes behind us. The ox is slow, so we don't wait for it.")),
                Beat(17, 0, 9f, Barks(SERGEANT, "Corner", plain, "Stop here for a moment. That's the camp, down there. The stone walls above it are the Company's fort.")),
                Beat(17, 1, 0f, Barks(FIGHTER, "Corner", plain, "I didn't think it would be that big.")),
                Beat(24, 0, 8f, Barks(SERGEANT, "Slide", plain, "Look down at the river. That's the cliff that fell in the storm. No barge gets past it until it's cleared, so everything comes over this road.")),
                Beat(31, 0, 0f, Barks(SERGEANT, "Guards", plain, "When we get to the gate, do what the guards say, and you'll have a bed tonight.")),
            };
        }

        private static PassOpeningSO.Beat Beat(int point, int speaker, float hold, BarkSetSO barks) => new PassOpeningSO.Beat { point = point, speaker = speaker, hold = hold, barks = barks };

        // Same words keep their id, so a recording stays tied to its line.
        private static BarkSetSO Barks(string npc, string purpose, BarkDelivery delivery, params string[] lines)
        {
            foreach (string line in lines) Check(line, purpose);
            var set = CampCastAssets.Asset<BarkSetSO>($"{CampCast.NPCS}/{npc}/Barks/Barks_{npc}_{purpose}.asset", _ => { }, new List<string>());
            var so = new SerializedObject(set);
            SerializedProperty entries = so.FindProperty("_entries"), next = so.FindProperty("_nextId");
            if (entries.arraySize == lines.Length && Enumerable.Range(0, lines.Length).All(i => entries.GetArrayElementAtIndex(i).FindPropertyRelative("text").stringValue == lines[i])) return set;
            entries.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("id").intValue = next.intValue++;
                entry.FindPropertyRelative("text").stringValue = lines[i];
                entry.FindPropertyRelative("delivery").intValue = (int)delivery;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return set;
        }

        // ------------------------------------------------------------------------------------------------------------------- facts

        internal static WorldFact World(string key) => CampCastAssets.Asset<WorldFact>($"{FACTS}/WorldFact_{key}.asset", f => f.Init(key), new List<string>());

        internal static DialogueFact Talk(string npc, string key) =>
            CampCastAssets.Asset<DialogueFact>($"{CampCast.NPCS}/{npc}/Facts/DialogueFact_{npc}_{key}.asset", f => f.Init($"{npc}_{key}"), new List<string>());

        private static void Letter(List<string> report)
        {
            var page = CampCastAssets.Asset<DocumentSO>($"{DOCUMENTS}/Document_TheosLetter.asset", _ => { }, report);
            var so = new SerializedObject(page);
            so.FindProperty("_look").intValue = (int)DocumentLook.Sheet;
            so.FindProperty("_hand").intValue = (int)DocumentHand.Neat;
            SerializedProperty pages = so.FindProperty("_pages");
            pages.arraySize = 1;
            pages.GetArrayElementAtIndex(0).stringValue =
                "Papa,\n\nAunt Berthe is writing this for me because I can't write yet. I can write my name, and I will do that at the end.\n\n" +
                "The cat sleeps on your side of the bed now. You said there are old houses in the mountains where nobody lives. Please bring me a piece of one. " +
                "A small one, so that it fits in your bag. I made a place for it next to my bed.\n\nAunt Berthe says you are coming home in spring. By then I can read, and I will read to you.";
            so.FindProperty("_signature").stringValue = "LISE";
            so.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{QUEST_ITEMS}/{LETTER}.asset";
            if (AssetDatabase.LoadAssetAtPath<ItemSO>(path) != null) return;
            var item = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ItemSO>($"{QUEST_ITEMS}/Item_AldricsNote.asset"));
            var data = new SerializedObject(item);
            data.FindProperty("itemId").stringValue = System.Guid.NewGuid().ToString("N");
            data.FindProperty("itemName").stringValue = "Letter to Theo";
            data.FindProperty("description").stringValue = "A letter, folded small and read many times. The writing is a grown woman's, except for the name at the bottom.";
            data.FindProperty("isQuestItem").boolValue = false;
            data.FindProperty("document").objectReferenceValue = page;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item, path);
            report.Add($"made {LETTER}");
        }
    }
}
