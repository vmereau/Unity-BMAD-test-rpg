# Bark text pass

Step 1 of `forged-idea.md` → Order. **Status: approved by Valentin on 2026-12-15. Parts 1 and 3 are in the assets; part 2 waits for the voice system.**

- Part 1: the 73 shared lines in `Data/NPCs/Barks/`. Applied. Same number and order of lines per set.
- Part 2: own lines for Voss and Ketch. They wait for the voice system.
- Part 3: a brush-off set for Brann. Applied.

**Delivery:** *shout* = carries across the camp. *threat* = low and close. *plain* = normal speaking voice. *whisper* = none of these lines needs one.

**"="** in the New column means the line stays as it is.

## What was wrong with the old lines

- **False claims.** Every witness of a theft chases and scolds, not only the owner, so "Hey, that's mine!" was often untrue. Edwy sleeps from 06:00 to 14:00, so "I've a shift in the morning" was untrue for him.
- **Wrong moment.** "Try that again and you'll lose the hand" is also said when the second catch starts the fight.
- **Same words, different tone.** "What are you doing?" existed in three sets with three tones. Now no two lines share the same words.
- **Odd English.** "You there?! Die!", "You better flee!", "I hope to never see you again here."

## Part 1: shared lines

### Barks_SneakWarning
A witness sees the player sneaking nearby.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | What are you doing here? | What are you creeping about for? | plain |
| 2 | Why are you sneaking around? | You can stand up, you know. I can see you. | plain |
| 3 | I've got my eye on you. | = | threat |

### Barks_TheftAlert
Any witness, as the chase starts.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Thief! | = | shout |
| 2 | Hey! Stop! | Hey! I saw that! | shout |
| 3 | Stop right there! | = | shout |

### Barks_TheftScold
Dialogue window. Any witness who catches the player after a theft from a container. "Hand it over. All of it, now..." may follow.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | What are you doing? | I saw you with your hands in there. Don't bother denying it. | threat |
| 2 | That's not yours! | That wasn't yours to go through, and you know it. | threat |
| 3 | Hands off my things! | Keep your hands out of what isn't yours. | threat |

### Barks_TheftScold_Item
Dialogue window. Same, after a picked-up item or someone else's pocket.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Give it back! | You took that right in front of me. That was stupid. | threat |
| 2 | Hey, that's mine! | Did you think nobody was looking? | plain |
| 3 | Put that back, thief! | Light fingers, have you? Not around here. | threat |

### Barks_PickpocketScold
The victim, on a catch. The second catch starts a fight with the same lines.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Get your hand out of my pocket! | = | shout |
| 2 | Thief! Keep your fingers to yourself. | Thief! Keep your fingers to yourself! | shout |
| 3 | Hey! What are you rummaging for? | Hey! Find anything you like in there? | shout |
| 4 | You think I wouldn't feel that? | Did you think I wouldn't feel that? | threat |
| 5 | Try that again and you'll lose the hand. | You'll lose that hand for this. | threat |

### Barks_TrespassAlert
An owner spots the player in a restricted area: a hut, a store room, the docks at night, the gang basement.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Get out of there! | You! Get out! | shout |
| 2 | What are you doing here?! | Who let you in here?! | shout |
| 3 | Hey! You can't be in here! | = | shout |

### Barks_TrespassScold
Dialogue window. The owner has caught the trespasser.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | You don't belong here. Out! | You've no business here, and you know that. Out. | threat |
| 2 | This area is off-limits. | This place is off-limits. I'm telling you once. | threat |
| 3 | I see you here again, you'll regret it. | Come back here and you'll be sorry for it. | threat |

### Barks_TrespassFled
The player leaves the area, running or walking, and the owner gives up.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | You better flee! | That's it, off you go! | shout |
| 2 | I hope to never see you again here. | Keep going, and don't come back! | shout |
| 3 | And stay out! | = | shout |
| 4 | Don't let me catch you here again. | Don't let me catch you in there again! | shout |

### Barks_TrespassPunish
The owner attacks a trespasser who was already warned.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | I warned you! | = | shout |
| 2 | You were told to stay out! | = | shout |
| 3 | Back again? Now you pay. | Back again? You'll pay for it this time! | shout |

### Barks_TrespassWatch
After the scold, the owner follows the player a few steps behind.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Keep walking. I'm right behind you. | = | threat |
| 2 | Go on, out. I'll see you to the edge. | Go on, out. I'll see you off myself. | plain |
| 3 | Move along. I'm watching you. | I'm not going anywhere until you do. | plain |
| 4 | That way out. Don't dawdle. | Out the way you came, and don't dawdle. | plain |
| 5 | Not a step further in. Out. | Not one step further in. Turn round. | threat |

### Barks_Woken
A sleeper the player woke up.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Do you have to stomp about like that? Some of us start work at dawn. | Do you have to stomp about like that? Some of us have work to get up for. | plain |
| 2 | I was asleep, you know. Was, mind you. | = | plain |
| 3 | Walk softer, will you? I've a shift in the morning and you've just cost me an hour of it. | Walk softer, will you? I've a shift ahead of me and you've just cost me an hour's sleep. | plain |
| 4 | What is it? Nothing? Then let a man sleep. | = | plain |
| 5 | Can't anyone get a whole night's rest in this camp? | Can't anyone get a decent sleep in this camp? | plain |

### Barks_KnockoutTaunt
The NPC walks up to the unconscious player to rob them.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Let's see what you have. | Let's see what you've got on you. | plain |
| 2 | I'm gonna help myself to your stuff. | You won't mind if I help myself. | plain |
| 3 | Stay down. Your purse is mine now. | = | threat |
| 4 | Don't mind me, just collecting my winnings. | = | plain |

### Barks_KnockoutThanks
After the robbery, when the player had 15 gold or more. The NPC may have started the fight.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Nice, that will come in handy. Thank you. | That'll come in handy. Very kind of you. | plain |
| 2 | Heavy purse. Pleasure doing business. | Not a bad purse at all. Pleasure doing business. | plain |
| 3 | That'll buy a few rounds. Cheers, friend. | = | plain |
| 4 | Much obliged. Come pick a fight again sometime. | Much obliged. We should do this more often. | plain |

### Barks_KnockoutPoor
Same, when the player had 0 to 14 gold.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | That's it? You're poorer than a quarry rat. | = | plain |
| 2 | Barely enough for a crust of bread. Pathetic. | All that trouble for this? Pathetic. | plain |
| 3 | Empty pockets, empty head. | Light pockets, empty head. | plain |
| 4 | Not even worth the bruises. Get a job. | Hardly worth the bruises, that. | plain |

### Barks_HostileSight
A hostile NPC spots the player. Today only the bandit, who is alone.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | You there?! Die! | You! You're dead! | shout |
| 2 | Look who wandered in. Cut them down! | Look what's come my way! This won't take long! | shout |
| 3 | Wrong place, friend. Your last mistake. | You've come to the wrong place, friend. | threat |

### Barks_FriendlyAssist
A friend joins the player's fight.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | A fight! I'm with you! | I'm with you! | shout |
| 2 | Hold on, I'm coming! | = | shout |
| 3 | Not alone, you're not! | You're not alone in this! | shout |

### Barks_FriendlyWarn
The player hits a friend, or is caught in a friend's pocket.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | What are you doing?! | Are you mad? It's me! | shout |
| 2 | Hey! It's me! | Hey! I'm on your side! | shout |
| 3 | Stop that! What's gotten into you? | Stop that! What's got into you? | shout |

### Barks_FriendlyDisappointed
A friend has just knocked the player out.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | ...I thought better of you. | I thought better of you than this. | plain |
| 2 | Why did you make me do that? | = | plain |
| 3 | Get up. And think about what you did. | Sleep it off, and think about what you did. | plain |

### Barks_MemberDefend
A faction member joins a colleague's fight, against the player or anyone else.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Hey! Leave them alone! | Hey! Get away from them! | shout |
| 2 | You want a fight? Take it up with me! | = | shout |
| 3 | Back off! You're dealing with all of us now! | Touch one of us and you answer to all of us! | shout |

### Barks_Company_BrushOff
Dialogue window. A Company NPC refuses to deal with the player.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Move along. The Company has no business with you. | = | plain |
| 2 | Not you. Go on, get out of my sight. | I can't be seen talking to you. Go on. | plain |
| 3 | I've been told not to deal with you. Leave. | I've orders not to deal with you, so don't ask. | plain |

### Barks_Gang_BrushOff
Dialogue window. Today Ketch and Brann; only Ketch, now that Brann has his own set.

| # | Old | New | Delivery |
|---|-----|-----|----------|
| 1 | Keep walking. There's nothing here for you. | = | plain |
| 2 | Brann says you're not to be dealt with. So you're not. | = | plain |
| 3 | Not you. Off the deck. | Not you. Come back when you're welcome. | plain |

## Part 2: own lines

### Voss

His sheet: calm and final, never needs to raise his voice, never says please or thanks, brings up the debt whenever money does.

| Set | Contradiction | Own lines | Delivery |
|-----|---------------|-----------|----------|
| TheftAlert | Shouted | You there. That goes on your debt. | threat |
| | | Stop. There is nowhere in this camp to run to. | threat |
| | | A thief, then. I will have that written down. | plain |
| PickpocketScold | Shouted | Your hand is in the Warden's pocket. That will cost you. | threat |
| | | That hand owes me work. Do not make me take it off. | threat |
| | | You owed the Company already. Now you owe me. | threat |
| KnockoutTaunt | Robs for fun, no debt | That purse was the Company's before it was yours. | plain |
| | | You will pay for my time, and you will pay now. | plain |
| KnockoutThanks | Thanks the player | That covers the trouble. It does not cover the debt. | plain |
| | | Your debt stands. This was for wasting my time. | plain |
| KnockoutPoor | Money without the debt | Not enough. The rest goes on your debt. | plain |
| | | Nothing worth counting, and a debt on top of it. | plain |
| FriendlyAssist | Shouted, warm | That one belongs to the Company. Step away. | threat |
| | | You are damaging something I paid for. | threat |
| FriendlyWarn | Shouted, pleads | You raised a hand to me. You will not do it twice. | threat |
| | | I wrote your name in my book, and I can strike it out. | threat |
| FriendlyDisappointed | Regrets the blow | Lie there until you remember who you serve. | plain |
| | | You will wake with the same debt and less pride. | plain |
| MemberDefend | Shouted | Enough. That man is worth more to me than you are. | threat |
| | | You have laid hands on a Company man. That has a price. | threat |
| Company_BrushOff | He gives the orders, he doesn't take them | Every Company door is shut to you, and I am the one who shut it. | plain |
| | | Unless you came to settle, you are wasting my time. | plain |

- **Shared lines that fit him:** SneakWarning, TheftScold, TheftScold_Item.
- **Can't happen today, so nothing written:** the five Trespass sets (he never stands near a restricted area his side owns), Woken (he has no sleep in his routine), HostileSight (nothing makes the Company hostile to the player).

### Ketch

His sheet: flat, few plain words, never raises his voice, never threatens directly ("told to"), no malice.

| Set | Contradiction | Own lines | Delivery |
|-----|---------------|-----------|----------|
| TheftAlert | Shouted | That's not yours. Stop. | plain |
| | | Saw that. Come here. | plain |
| | | You took something. I'm told not to allow that. | plain |
| PickpocketScold | Shouted, direct threat | That's my pocket. | plain |
| | | Hand. Out. | plain |
| | | I felt that. | plain |
| TrespassAlert | Shouted | You're not meant to be in here. | plain |
| | | Wrong way. Out. | plain |
| | | No. Not in here. | plain |
| TrespassScold | Direct threat | Nobody comes in here. That's the whole rule. | plain |
| | | You weren't sent. So you're leaving. | plain |
| | | Go, before I'm told to stop you. | plain |
| TrespassFled | Shouted | Good. Out is out. | plain |
| | | That's far enough. Stay there. | plain |
| TrespassPunish | Shouted, direct threat | Told you once. Now I've been told. | plain |
| | | You came back. I'm supposed to stop you. | plain |
| Woken | Talks too much | I was asleep. | plain |
| | | It's night. Night's for sleeping. | plain |
| | | Did Brann send you? No? Then no. | plain |
| KnockoutTaunt | Jokes, gloats | You're down. I'll take the purse. | plain |
| | | You fall, I collect. That's how it works. | plain |
| KnockoutThanks | Sarcastic | That'll do. Brann gets his cut. | plain |
| | | Coin's coin. No hard feelings. | plain |
| KnockoutPoor | Insults | Not much there. | plain |
| | | Not worth telling Brann about. | plain |
| FriendlyAssist | Shouted | Stop. That one's with us. | plain |
| | | That one's in the ledger. Leave it. | plain |
| FriendlyWarn | Shouted | Don't. We're on the same side. | plain |
| | | That hurt. Stop. | plain |
| FriendlyDisappointed | Reproachful | You shouldn't have done that. | plain |
| | | Brann won't like this. I don't either. | plain |

- **Shared lines that fit him:** SneakWarning, TheftScold, TheftScold_Item, TrespassWatch, Gang_BrushOff.
- **Can't happen today, so nothing written:** HostileSight (nothing makes the gang hostile to the player), MemberDefend (gang members don't join each other's fights: `_membersDefendEachOther` is off).

## Part 3: Brann's brush-off set

New set, `StashOwner/Barks_StashOwner_BrushOff`, assigned to `NPC_StashOwner._brushOffBarks`. It must also work just before "I've come about the blood money.", which stays available while the gang refuses the player.

| # | Line | Delivery |
|---|------|----------|
| 1 | My door's shut to you, newcomer, and it stays shut until I say otherwise. | threat |
| 2 | My goods, my house and my time, and you're not getting any of them. | plain |
| 3 | You know what stands between us. Until it's settled, keep off what's mine. | threat |

It didn't need the voice system: the `_brushOffBarks` field already existed and wins over the gang's lines.

## Noticed, not changed

- The shared `TheftReturn` lines ("Then I'll take it off you myself.") also contradict Ketch. They are dialogue nodes, not barks.
- Edwy (says "sorry" and "please") and Osgar (polite, quiet) also clash with some shouted lines. Candidates for their own lines later.
