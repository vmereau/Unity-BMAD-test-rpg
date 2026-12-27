using Game.Dialogue;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// The small talk of the innkeeper, the doctor, the storekeeper and the smith (camp polish pass, part 10), written once as
    /// assets by <see cref="CampCastAssets"/>. Provisional, like the men: generic lines, no plot and no service. After the first run
    /// the assets are the truth: a line edited there is never put back from here.
    /// </summary>
    internal static class CampCastDialogues
    {
        internal readonly struct Line
        {
            public readonly string Text;
            public readonly DialogueMood Mood;
            public Line(string text, DialogueMood mood) { Text = text; Mood = mood; }
        }

        /// <summary>An answer of the player and what the man says to it, one text node a line: <c>Text_&lt;Npc&gt;_&lt;Topic&gt;_&lt;Key&gt;</c>, then <c>_2</c>.</summary>
        internal sealed class Choice
        {
            public readonly string Key, Says;
            public readonly Line[] Reply;
            public Choice(string key, string says, params Line[] reply) { Key = key; Says = says; Reply = reply; }
        }

        internal sealed class Topic
        {
            public readonly string Folder, Npc, Name;
            /// <summary>Set: the topic plays once, its start node sets this fact and the fact closes its memory.</summary>
            public readonly string OnceFact;
            public readonly string Start;
            /// <summary>What he says first. The last line stands on the choice node, over the answers; the ones before it are text nodes.</summary>
            public readonly Line[] Opening;
            public readonly Choice[] Choices;

            public Topic(string folder, string npc, string name, string onceFact, string start, Line[] opening, params Choice[] choices)
            {
                Folder = folder;
                Npc = npc;
                Name = name;
                OnceFact = onceFact;
                Start = start;
                Opening = opening;
                Choices = choices;
            }

            public string Base => $"{Npc}_{Name}";
            public string Directory => $"{CampCast.NPCS}/{Folder}/Dialogues/{Name}";
            public string MemoryPath => $"{CampCast.NPCS}/{Folder}/Memories/Mem_{Base}.asset";
            public string FactPath => OnceFact == null ? null : $"{CampCast.NPCS}/{Folder}/Facts/{OnceFact}.asset";
        }

        internal static readonly Topic[] Topics =
        {
            new Topic("Innkeeper", "Innkeeper", "Welcome", "DialogueFact_Innkeeper_Welcomed", "Good day.",
                new[]
                {
                    new Line("Come in, come in, and mind the step. Wipe your boots if there's anything left of them to wipe. You're new, or you'd have a favourite bench by now.", DialogueMood.Warm),
                },
                new Choice("Who", "Who are you?",
                    new Line("Gaspard Bonnet. I keep The Short Measure, which means I pour, I sweep, and I'm the last one up the stairs at night.", DialogueMood.Warm),
                    new Line("If something's broken in here, it's mine. If you broke it, we'll have a talk about that too.", DialogueMood.Explain)),
                new Choice("Bye", "I'm only looking around.",
                    new Line("Look all you like, that costs nothing. The door's open to everyone, and I'd sooner have a man in here looking than out there freezing.", DialogueMood.Warm))),
            new Topic("Innkeeper", "Innkeeper", "House", null, "Tell me about this place.",
                new[]
                {
                    new Line("It was two houses once. There was the old alehouse, and then a taller hall was built against it and somebody had the sense to knock the wall through. That's why nothing in here is quite level.", DialogueMood.Explain),
                    new Line("The big room is for everyone, worker or guard. Take any bench you find empty.", DialogueMood.Warm),
                },
                new Choice("Corner", "And that corner over there?",
                    new Line("That one's for the Company's men. They have their own door to the yard and their own table, and they like it kept that way. Sit anywhere else and they won't bother you.", DialogueMood.Explain)),
                new Choice("Upstairs", "What's upstairs?",
                    new Line("The gallery, three guest rooms and a dormitory, all meant for travellers. With the pass closed there aren't many of those, so mostly I air the blankets. My own room's up there too, and that one I'd ask you to leave alone.", DialogueMood.Explain)),
                new Choice("Back", "What's in the back?",
                    new Line("The kitchen, the stores and my casks. That's the working side of the house, and I like to know who's in it. If you need something, ask me at the bar.", DialogueMood.Refuse)),
                new Choice("Bye", "That's all I wanted to know.",
                    new Line("Then sit down a while. A room like this looks sad with the benches empty.", DialogueMood.Warm))),
            new Topic("Innkeeper", "Innkeeper", "Rumours", null, "What are people talking about?",
                new[]
                {
                    new Line("The same things as yesterday, only louder. I can tell you what the whole room already knows. If a man tells me something in private, I keep it to myself.", DialogueMood.Neutral),
                },
                new Choice("Pit", "What do they do in the evenings?",
                    new Line("They go down to the pit at dusk and watch two men hit each other. The Company lets it be, as long as everyone can still work in the morning. Afterwards they come here, and I hear about every punch twice.", DialogueMood.Explain)),
                new Choice("Ale", "How's the ale?",
                    new Line("It's good. It's made from the barley on the Company's farm, the same barley that goes into the workers' gruel. If you've tasted the gruel, you'll know which one to choose.", DialogueMood.Warm)),
                new Choice("Light", "Anything strange out there?",
                    new Line("Some of them talk about a light across the river at night. A fire, by the look of it. I've got a bar to keep and no boat, so I've never gone to ask whose it is.", DialogueMood.Neutral)),
                new Choice("Guards", "What do the guards say?",
                    new Line("I hear some of it, and I don't repeat it. If I did, they'd stop coming here to drink, and then they'd come here to talk to me.", DialogueMood.Refuse)),
                new Choice("Bye", "Never mind.",
                    new Line("As you like. Come back tonight, there'll be somebody with a story by then.", DialogueMood.Warm))),
            new Topic("Doctor", "Doctor", "Welcome", "DialogueFact_Doctor_Welcomed", "Hello.",
                new[]
                {
                    new Line("You walked in on both legs and you're not holding anything shut. Good. That puts you ahead of most people who come through that door.", DialogueMood.Neutral),
                },
                new Choice("Who", "Who are you?",
                    new Line("Lambert Sorel. I'm the doctor, and I haven't been here long. The Company had an empty sick house and sent me north to fill it.", DialogueMood.Neutral),
                    new Line("I'm still learning everyone's name. So far I remember people by what was wrong with them.", DialogueMood.Explain)),
                new Choice("Fine", "I'm fine, I was only passing.",
                    new Line("Then keep passing, and keep being fine. It's the best news I'll have today.", DialogueMood.Warm))),
            new Topic("Doctor", "Doctor", "SickHouse", null, "Tell me about the sick house.",
                new[]
                {
                    new Line("Four cots, one hearth and a room to work in. It's small, it's dry, and the sawyers built it sounder than their own huts. I've no complaint about the house.", DialogueMood.Explain),
                },
                new Choice("Before", "Who looked after people before you?",
                    new Line("The carpenter. He had a saw, a bench and a steady hand, and nobody else would do it. His splints are straight, I'll say that for him. He still makes the crutches, and the coffins.", DialogueMood.Explain),
                    new Line("There was a surgeon before that. I never met him. They tell me he left, and when I ask why, people change the subject.", DialogueMood.Neutral)),
                new Choice("Room", "What's behind that door?",
                    new Line("The treatment room. My table, my cupboard and my bed are in there, and I'm the only one who goes in without being carried. I'd like it to stay that way.", DialogueMood.Refuse)),
                new Choice("Stakes", "What are those stakes out back?",
                    new Line("They mark the graves. Some are for men I couldn't save, and a few are from before I came. They only have numbers on them. I'd have liked to know the names.", DialogueMood.Sad)),
                new Choice("Bye", "That's all.",
                    new Line("Then wipe your feet on the way out. On the way in would have been better, but I'll take what I can get.", DialogueMood.Neutral))),
            new Topic("Doctor", "Doctor", "Work", null, "Is there much work for you here?",
                new[]
                {
                    new Line("There's always work for me here. I'd be glad to be bored for a week.", DialogueMood.Neutral),
                },
                new Choice("Sites", "What do you see the most?",
                    new Line("Crushed fingers from the quarry, and trees that came down on the wrong side of a man from the wood camp. After that it's backs. Everybody here carries something too heavy for too long.", DialogueMood.Explain)),
                new Choice("Pit", "And the fight pit?",
                    new Line("Grown men who work all day, and then line up at dusk to be hit in the head. The Company only cares if they can't work the next morning. I'd rather they didn't do it at all.", DialogueMood.Angry)),
                new Choice("Who", "Who's been in lately?",
                    new Line("That I don't discuss. A man has to be able to come here without the whole camp hearing how he got hurt.", DialogueMood.Refuse)),
                new Choice("Advice", "Any advice for a newcomer?",
                    new Line("Drink clean water, eat something hot once a day, and wash every cut, even a small one.", DialogueMood.Explain),
                    new Line("And if it swells, come and see me the same day. People here wait a week, and by then they want a miracle.", DialogueMood.Warm)),
                new Choice("Bye", "I'll let you work.",
                    new Line("Thank you. Most people stay and tell me about their backs.", DialogueMood.Warm))),
            new Topic("Storekeeper", "Storekeeper", "Name", "DialogueFact_Storekeeper_Named", "Do you have a name?",
                new[]
                {
                    new Line("Donato Conti. Most people here say storekeeper, and I answer to that as well. It makes no difference to the price.", DialogueMood.Neutral),
                },
                new Choice("Long", "Have you been here long?",
                    new Line("Long enough. When my posting ends I shall hand over the ledger and travel south. I know exactly how many days that leaves.", DialogueMood.Neutral)),
                new Choice("Bye", "Good to know.",
                    new Line("Is it? Then tell me whether you intend to buy anything. I have other customers to serve.", DialogueMood.Neutral))),
            new Topic("Storekeeper", "Storekeeper", "Store", null, "How does the store work?",
                new[]
                {
                    new Line("You tell me what you need, I tell you the price, and I record the sale in the ledger. It is not complicated.", DialogueMood.Explain),
                },
                new Choice("Debt", "What if I can't pay?",
                    new Line("Then you leave without it. I don't give credit. Those who owe the Company money are visited by other men, and they are less polite than I am.", DialogueMood.Explain)),
                new Choice("Price", "Could you lower a price?",
                    new Line("No. The prices are the Company's, they're posted, and I don't move them for friends either. I've arranged not to have any.", DialogueMood.Refuse)),
                new Choice("Stock", "Where does all the stock go?",
                    new Line("It is sold, and every sale is in the ledger. If you have questions about the Company's stock, put them to the Company, not to me.", DialogueMood.Refuse)),
                new Choice("Hours", "When are you open?",
                    new Line("While I'm standing behind this counter, which is from morning until evening. After that I'm asleep in the back, and the back isn't part of the shop.", DialogueMood.Neutral)),
                new Choice("Bye", "That's all.",
                    new Line("Good. Close the door, the damp gets into the paper.", DialogueMood.Neutral))),
            new Topic("BlackSmith", "Blacksmith", "Forge", null, "That's a big forge.",
                new[]
                {
                    new Line("It is, aye. I worked a village forge half this size most of my life. Here I can turn a long bar without knocking over the water, and you've no idea what a pleasure that is.", DialogueMood.Warm),
                    new Line("Now I'd like the orders to go with it. So far it's nails, hinges and saw teeth. This forge was built for bigger work than that.", DialogueMood.Neutral),
                },
                new Choice("Father", "Where did you learn the trade?",
                    new Line("From my father. He was the smith in our village, and when his arms gave out I picked up the hammer. Nobody asked me if I wanted to, and I never thought to ask either.", DialogueMood.Warm)),
                new Choice("Iron", "Is the iron any good?",
                    new Line("Company iron? It sulks. You heat it right, you hit it right, and it still finds a way to crack on you. I can make a good blade out of it, but I have to argue with it the whole day.", DialogueMood.Angry)),
                new Choice("Pay", "Does the Company pay you well?",
                    new Line("That's between me and the Company, and it stays there. Ask me about the work instead, I'll talk about that until your ears ring.", DialogueMood.Refuse)),
                new Choice("Bye", "I'll let you get back to it.",
                    new Line("Aye, do. This bar's going cold while I talk.", DialogueMood.Neutral))),
            new Topic("BlackSmith", "Blacksmith", "Rumours", null, "What do you hear at the anvil?",
                new[]
                {
                    new Line("Mostly the anvil. But people talk while they wait for a tool, and they talk loudly, because they think I'm deaf.", DialogueMood.Neutral),
                },
                new Choice("Quarry", "What do the quarrymen say?",
                    new Line("That they won't work the south face. They bring me the same worn picks as ever, but none of them has been used on that side. When I ask why, they start talking about the weather.", DialogueMood.Explain)),
                new Choice("Wood", "And the woodcutters?",
                    new Line("That the trees don't fall where they should. I looked at their axes and there's nothing wrong with them. I'd know, I put the edge on. So it isn't the steel, whatever it is.", DialogueMood.Explain)),
                new Choice("Bye", "I'll leave you to it.",
                    new Line("Mind the sparks on your way out.", DialogueMood.Neutral))),
            new Topic("HunterSkinner", "HunterSkinner", "Work", null, "What are you working on?",
                new[]
                {
                    new Line("Hides, mostly. Whatever the others shoot ends up on this table, and I take the skin off it before it stiffens. Deer today. Deer most days.", DialogueMood.Neutral),
                },
                new Choice("Hides", "Where do the hides go?",
                    new Line("Down to the camp, once they've been scraped and dried. The good ones are supposed to end up as boots. I've been here two years and I've never been given a pair.", DialogueMood.Explain)),
                new Choice("Corvin", "What's Esteban like to work for?",
                    new Line("He's fair. He tells you once how he wants a thing done, and then he leaves you to do it. I worked in the quarry before this. Nobody left you alone there for a minute.", DialogueMood.Warm)),
                new Choice("Bye", "I'll let you work.",
                    new Line("Mind your sleeve on the table, it's wet.", DialogueMood.Neutral))),
            new Topic("HunterFletcher", "HunterFletcher", "Arrows", null, "Do you make the arrows here?",
                new[]
                {
                    new Line("I mend them. The storekeeper counts every arrow that goes out and every one that comes back, so when one breaks I put a new shaft on it and we call it the same arrow.", DialogueMood.Neutral),
                },
                new Choice("Count", "Why does he count them?",
                    new Line("The Company pays for the heads, and somebody down there decided that hunters steal them. So we get forty arrows a month and we account for all forty.", DialogueMood.Explain)),
                new Choice("Hunting", "Do you hunt as well?",
                    new Line("Deer, when Esteban takes me along. I'm a fair shot if the thing stands still. Wolves and bears I leave to him, he doesn't shake.", DialogueMood.Neutral)),
                new Choice("Bye", "Good luck with it.",
                    new Line("Thanks. Thirty-one left to do this month.", DialogueMood.Neutral))),
        };
    }
}
