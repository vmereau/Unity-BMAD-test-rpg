# Journal review: the quest journal (2026-12-25)

369 texts read in 32 quests (titles, descriptions, entries, notes, closed-chain entries), 45 to change. The journal is the player's own notebook: plain, first person, and it says what happened or what to do next.

## A Place in the Company (`Quest_CompanyAudience`)

### 1. CompanyAudience · description
- **Was:** Warden Voss asked Osgar and Reeve Pell about me, and now he has a use for a runner. Joining the Company closes other doors, and he made sure I knew which ones.
- **Now:** Warden Voss asked Osgar and Reeve Pell about me, and now he wants me as a runner. If I join the Company, I can't work for Brann or any other gang.
- **Why:** "Closes other doors" doesn't say which ones.
- **Status:** applied

### 2. CompanyAudience · startPart.entry
- **Was:** Voss offered me a place as a Company runner and told me what it would cost. The offer stands until he strikes it out.
- **Now:** Voss offered me a place as a Company runner. If I take it, I can't work for any gang in this camp. The offer stands until he changes his mind.
- **Why:** "Told me what it would cost" doesn't say what.
- **Status:** applied

### 3. CompanyAudience · failedParts[1].entry
- **Was:** Osgar's errand came to nothing. The man who would have spoken for me to Voss won't now.
- **Now:** I can't finish Osgar's errand any more, so he can't recommend me to Voss.
- **Why:** "Came to nothing", and "the man who would have spoken for me".
- **Status:** applied

### 4. CompanyAudience · failedParts[2].entry
- **Was:** The warehouse count came to nothing. Osgar won't put my name before Voss now.
- **Now:** I can't finish the count at the warehouse any more, so Osgar can't recommend me to Voss.
- **Why:** The same.
- **Status:** applied

### 5. CompanyAudience · failedParts[3].entry
- **Was:** The cellar came to nothing. Osgar has nothing good to tell Voss about me.
- **Now:** I can't finish the search of the cellar any more, so Osgar can't recommend me to Voss.
- **Why:** The same.
- **Status:** applied

### 6. CompanyAudience · failedParts[4].entry
- **Was:** Pell's shortfall came to nothing. The Reeve won't speak for me to Voss now.
- **Now:** I can't find Pell's thief for him any more, so he can't recommend me to Voss.
- **Why:** The same.
- **Status:** applied

## Ink, Not Chalk (`Quest_CrewLedger`)

### 7. CrewLedger · description
- **Was:** Brann keeps his men's names in his ledger in ink, and everyone else's in chalk. He offered to write mine in ink, and made sure I knew what it would close.
- **Now:** Brann writes his own men's names in his ledger in ink, and everyone else's in chalk. He offered to write mine in ink. If I accept, the Company will never take me.
- **Why:** "Made sure I knew what it would close".
- **Status:** applied

### 8. CrewLedger · startPart.entry
- **Was:** Brann offered to write my name in his ledger, in ink. Voss's door would shut for good. The offer stands while he remembers my name.
- **Now:** Brann offered to write my name in his ledger, in ink. That means joining the gang, and Voss would never take me into the Company. Brann won't wait for my answer for ever.
- **Why:** "Voss's door would shut", "while he remembers my name".
- **Status:** applied

### 9. CrewLedger · failedParts[3].entry
- **Was:** I told Brann I'm with the Warden. There's no ink for me.
- **Now:** I told Brann I'm with the Warden. He won't write my name in his ledger now.
- **Why:** "There's no ink for me."
- **Status:** applied

## Company Paper (`Quest_CompanyPaper`)

### 10. CompanyPaper · description
- **Was:** Brann doesn't hand out work that matters to strangers. First he wants a few blank bills of lading from Osgar Pruitt's desk in the warehouse tally room: the Company's mark at the top, nothing written under it, and nobody the wiser.
- **Now:** Before Brann gives me real work, he wants a few blank bills of lading from Osgar Pruitt's desk in the warehouse tally room: the Company's mark at the top, and nothing written under it. Nobody must know that I took them.
- **Why:** "Work that matters to strangers", "nobody the wiser".
- **Status:** applied

## Five a Boat (`Quest_GatePayment`)

### 11. GatePayment · description
- **Was:** Brann will trust anyone with paper. Coin is another matter. He's given me ten to carry to Edwy Marl, the night guard of the wilderness gate, who watches the road while the gang's boats go by on the lake. Hand it over after dark, then tell Brann it's done.
- **Now:** Brann wants to see if he can trust me with his money. He gave me ten coins for Edwy Marl, the night guard of the wilderness gate, who watches the road while the gang's boats go by on the lake. I hand it over after dark, then tell Brann it's done.
- **Why:** "Brann will trust anyone with paper. Coin is another matter."
- **Status:** applied

### 12. GatePayment · completedParts[0].entry
- **Was:** Edwy got his ten, and Brann heard it from him. Money that goes through my hands arrives.
- **Now:** Edwy got all ten, and he told Brann so. Now Brann knows I don't steal from him.
- **Why:** "Money that goes through my hands arrives": the line you had removed from Brann.
- **Status:** applied

## Before the Count (`Quest_GangNightRun`)

### 13. GangNightRun · description
- **Was:** Brann's goods leave the camp as Company cargo. Tonight a run of them goes from the gang house basement, through the tunnel, into the crate in the warehouse cellar's side room, between nine and the second hour, before the count. Brann has given me the keys.
- **Now:** Tonight I carry Brann's goods from the gang house basement, through the tunnel, to the crate in the side room of the warehouse cellar. I have to do it between nine and two, before the cargo is counted. The barge takes them away as Company cargo. Brann has given me the keys.
- **Why:** "A run of them goes", "the second hour".
- **Status:** applied

### 14. GangNightRun · steps[0].description
- **Was:** The run is in the crate by the basement stairs.
- **Now:** The goods are in the crate by the basement stairs.
- **Why:** "The run is in the crate."
- **Status:** applied

### 15. GangNightRun · steps[1].parts[0].entry
- **Was:** Through the tunnel, under the gate.
- **Now:** I went through the tunnel, under the gate.
- **Why:** No verb.
- **Status:** applied

## Bigger Than It Looks (`Quest_SmugglersTunnel`)

### 16. SmugglersTunnel · description
- **Was:** Warden Voss thinks Venn's grain was the small end of something. The Company's cargo leaves the camp clean and counted, and yet the gang never runs short of what it sells. Voss is short of men he can trust, so he wants the new face to find out how it's done. Ask around, earn a friend or two, and see where it leads.
- **Now:** The Company's cargo is counted twice before it leaves the camp, and still the gang never runs short of goods to sell. Warden Voss thinks somebody is helping them. He has no men to spare, so he wants me to find out how the goods get out. I can make friends with the gang if that helps.
- **Why:** "The small end of something". It also names Venn's grain, even when you blamed Pim and Voss has never heard of Venn.
- **Status:** applied

### 17. SmugglersTunnel · startPart.entry
- **Was:** Voss thinks Venn's grain was the small end of something bigger. He has no men to spare, so the new face gets to find out how it's done.
- **Now:** Voss thinks somebody is helping the gang get goods out of the camp. He has no men to spare, so he wants me to find out how they do it.
- **Why:** The same two reasons.
- **Status:** applied

### 18. SmugglersTunnel · completedParts[1].entry
- **Was:** I told Voss about the tunnel between his cellar and the gang house. Brann's goods are seized. The men who held the door are still nobody's business but mine.
- **Now:** I told Voss about the tunnel between his cellar and the gang house. Brann's goods are seized. I gave Voss no names, so he's looking for the men who helped.
- **Why:** "Nobody's business but mine."
- **Status:** applied

### 19. SmugglersTunnel · failedParts[0].entry
- **Was:** Voss is dead. Whatever the gang moves now, nobody's asking.
- **Now:** Voss is dead. Nobody else wants to know how the gang gets its goods.
- **Why:** "Whatever the gang moves now, nobody's asking."
- **Status:** applied

### 20. SmugglersTunnel · steps[0].description
- **Was:** Whatever the gang sells leaves the camp somehow, and the Company's cargo leaves from the warehouse.
- **Now:** Find out how the gang gets its goods out of the camp. The Company's cargo leaves from the warehouse, so start with its cellar.
- **Why:** It never says what to do.
- **Status:** applied

### 21. SmugglersTunnel · steps[2].description
- **Was:** A tunnel needs men who look the other way at both ends.
- **Now:** Find out which men help Brann with the tunnel, at both ends.
- **Why:** "A tunnel needs men who look the other way".
- **Status:** applied

### 22. SmugglersTunnel · steps[2].parts[0].entry
- **Was:** Garrick Dunn, the night dock guard, counts the barges out and chalks them short.
- **Now:** Garrick Dunn, the night dock guard, is paid to count twelve crates and write down ten.
- **Why:** "Counts the barges out and chalks them short."
- **Status:** applied

### 23. SmugglersTunnel · steps[2].parts[1].entry
- **Was:** Edwy Marl keeps the wilderness gate at night, and the gang's boats go by him.
- **Now:** Edwy Marl, the night guard of the wilderness gate, is paid to let the gang's boats go by.
- **Why:** "The boats go by him" doesn't say that he is in on it.
- **Status:** applied

### 24. SmugglersTunnel · steps[2].parts[2].entry
- **Was:** Ketch keeps the gang's door, the one behind the nets.
- **Now:** Ketch guards the gang's hidden door, the one behind the nets.
- **Why:** "Keeps the gang's door".
- **Status:** applied

### 25. SmugglersTunnel · steps[3].description
- **Was:** Brann has a smaller story he'd like the Warden to believe.
- **Now:** Brann wants me to lie to the Warden for him.
- **Why:** "A smaller story he'd like the Warden to believe."
- **Status:** applied

### 26. SmugglersTunnel · steps[5].description
- **Was:** Brann trusts nobody with his tunnel until they've carried something through it.
- **Now:** Brann won't trust me with his tunnel until I've carried something through it for him.
- **Why:** A general rule, not what you have to do.
- **Status:** applied

### 27. SmugglersTunnel · notes[2].entry
- **Was:** Edwy Marl no longer carries the gang key he kept on him. A man who only watches the road had no use for it.
- **Now:** Edwy Marl no longer has the gang key he carried.
- **Why:** "A man who only watches the road had no use for it."
- **Status:** applied

## Counted Twice (`Quest_TitheBarnShortfall`)

### 28. TitheBarnShortfall · description
- **Was:** Reeve Pell counts the tithe barn at dusk and again at dawn, and every week the dawn count comes up short. The lock is never forced. Pell wants the thief's name, and until he has it, everyone new is on his list.
- **Now:** Reeve Pell counts the tithe barn at dusk and again at dawn, and every week some grain is missing at dawn. The lock is never forced. Pell wants the thief's name, and until he has it, he suspects everyone new.
- **Why:** "The dawn count comes up short", "on his list".
- **Status:** applied

### 29. TitheBarnShortfall · failedParts[0].entry
- **Was:** Venn is dead. Whatever he knew about the barn went into the ground with him.
- **Now:** Venn is dead. He can't tell anyone what he knew about the barn.
- **Why:** "Went into the ground with him."
- **Status:** applied

### 30. TitheBarnShortfall · steps[0].parts[1].entry
- **Was:** Gerrit doesn't think it's a worker, since they'd be the first suspected. It's someone who knows the place well, though. Someone nobody counts.
- **Now:** Gerrit doesn't think it's a worker, since they'd be the first suspected. He thinks it's a man who has no trouble with the lock, and who is there so often that nobody wonders what he's doing.
- **Why:** "Someone nobody counts" is a riddle. This is what Gerrit now says.
- **Status:** applied

### 31. TitheBarnShortfall · steps[0].parts[2].entry
- **Was:** I asked Venn at the fields gate about Pell's grain. He wasn't much help, not by daylight anyway.
- **Now:** I asked Venn at the fields gate about Pell's grain. He says he's seen nothing, and that it must be one of the field workers.
- **Why:** "Not by daylight anyway" is a wink. This is what Venn says.
- **Status:** applied

### 32. TitheBarnShortfall · steps[1].parts[0].entry
- **Was:** Aldric says the barn grain reaches the gang's tent after midnight, carried by a man who didn't need to climb in.
- **Now:** Aldric says barn sacks turn up at the gang's tent after midnight. The man who brings them walks the fields road as if he were on duty.
- **Why:** "A man who didn't need to climb in". This is what Aldric says.
- **Status:** applied

## Down at the Docks (`Quest_WarehouseCellar`)

### 33. WarehouseCellar · completedParts[0].entry
- **Was:** In the cellar's side room there's a door with a gang lock on it. Whatever leaves the Company's cellar doesn't all belong to the Company.
- **Now:** In the cellar's side room there's a door with a gang lock on it. The gang is using the Company's cellar.
- **Why:** "Whatever leaves doesn't all belong to the Company."
- **Status:** applied

### 34. WarehouseCellar · steps[1].description
- **Was:** Look around the warehouse cellar. Osgar lends the key to people he trusts. Without it, there are other ways through a lock.
- **Now:** Look around the warehouse cellar. Osgar lends the key to people he trusts. Without it, I'd have to pick the lock or find another key.
- **Why:** "Other ways through a lock" doesn't say which.
- **Status:** applied

## What Was Sent Ahead (`Quest_StolenBelongings`)

*Since 2026-12-31 the quest is called "Unloaded at the Docks" and has new texts: 35 and 36 are history.*

### 35. StolenBelongings · description
- **Was:** The recruiter swore the player's belongings would travel ahead on the Company's baggage cart. No cart is waiting at the camp, but the belongings must be somewhere in it.
- **Now:** The recruiter promised that my belongings would travel ahead on the Company's baggage cart. There is no cart at the camp, but my things must be somewhere in it.
- **Why:** **Mistake:** "the player's belongings".
- **Status:** applied

### 36. StolenBelongings · notes[0].entry
- **Was:** I asked Warden Voss. There is no cart, he says, and if there was one it was lost on the road. He can't have both. Whatever comes into this camp goes through the warehouse.
- **Now:** I asked Warden Voss. He says there is no cart, and that if there was one, it was lost on the road. I don't believe him. Everything that comes into this camp goes through the warehouse.
- **Why:** "He can't have both."
- **Status:** applied

## Something for the Shakes (`Quest_ManagersBottle`)

### 37. ManagersBottle · description
- **Was:** Osgar Pruitt keeps the Company's counts in the warehouse tally room, when his hands let him. He wants a beer from the canteen to steady the pen, and he'd rather the Warden didn't hear about it.
- **Now:** Osgar Pruitt keeps the Company's counts in the warehouse tally room, but his hands shake too much to write. He wants a beer from the canteen to steady them, and he doesn't want the Warden to hear about it.
- **Why:** "When his hands let him", "to steady the pen".
- **Status:** applied

## A Bowl of Soup (`Quest_WorkersRation`)

### 38. WorkersRation · description
- **Was:** Tob, the kitchen hand at the canteen, hands every worker two bowls of soup a day. He says the first bowl of something new does the body the most good. Eat the Worker's Soup and tell him how it sat.
- **Now:** Tob, the kitchen hand at the canteen, gives every worker two bowls of soup a day. He says a dish does you the most good the first time you eat it. Eat the Worker's Soup, then talk to him.
- **Why:** "Tell him how it sat."
- **Status:** applied

### 39. WorkersRation · completedParts[0].entry
- **Was:** Tob explained it: the first time you eat something new, it does the body the most good.
- **Now:** Tob explained it: a dish does me the most good the first time I eat it.
- **Why:** "It does the body the most good."
- **Status:** applied

### 40. WorkersRation · failedParts[0].entry
- **Was:** Tob is dead. There's no one left to tell how the soup sat.
- **Now:** Tob is dead. There's no one left to tell about the soup.
- **Why:** "How the soup sat."
- **Status:** applied

## Ten in the Box (`Quest_ArenaEbb`)

### 41. ArenaEbb · failedParts[0].entry
- **Was:** Ebb is dead. Silas has struck him from the book.
- **Now:** Ebb is dead. The fight is off.
- **Why:** "Struck him from the book."
- **Status:** applied

## Softer Than Stone (`Quest_ArenaGorm`)

### 42. ArenaGorm · failedParts[0].entry
- **Was:** Gorm is dead. Silas has closed his page.
- **Now:** Gorm is dead. The fight is off.
- **Why:** "Closed his page."
- **Status:** applied

## Lighter Work (`Quest_BetterWorkBetterFood`)

### 43. BetterWorkBetterFood · steps[1].parts[1].entry
- **Was:** I made up my mind about the last name on the list.
- **Now:** The last man on the list hasn't been taken up yet. I decided what to do about his name.
- **Why:** "The last name on the list" doesn't say why it matters.
- **Status:** applied

## The other side is closed (`joinChainClosedEntry`)

### 44. CompanyAudience · joinChainClosedEntry
- **Was:** I gave my word to another crew. The Company's door is shut to me now.
- **Now:** I joined another crew, so the Company won't take me now.
- **Why:** "Is shut to me now" doesn't say why or from what.
- **Status:** applied

### 45. CrewLedger · joinChainClosedEntry
- **Was:** I gave my word to the Company. Brann's ledger is shut to me now.
- **Now:** I joined the Company, so Brann won't write my name in his ledger now.
- **Why:** "Is shut to me now" doesn't say why or from what.
- **Status:** applied

## Kept on purpose

- The quest titles: a title can be a little poetic ("Ink, Not Chalk", "Softer Than Stone").
- Short facts that hit hard because they are plain: "Twenty-three men went up to the fort. The column for coming back was empty."
- Every hint about hours, places and keys.
- "Pell is dead. There's nobody left to be grateful.": a joke on Pell's own words, clear at once.
