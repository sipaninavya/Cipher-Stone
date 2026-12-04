<h1 align="center"><ins>CIPHER STONE &nbsp;GDD</ins></h1>

#### <ins>Intro</ins>

This is the gdd for a puzzle adventure game named as “CIPHER STONE” (to be filled, currently no thoughts).

#### <ins>Concept</ins>

“CIPHER STONE” is a puzzle adventure 2d game in which you play as a person who is into adventures and out there for adventure.

#### <ins>Story</ins>

Our hero is chasing Adventure. So when the call of adventure comes, he answers without hesitation.His journey takes him through strange and mysterious lands, each hiding its own secrets. In every zone he explores, he uncovers fragments of a larger mystery — cryptic clues etched into ancient walls, hidden behind locked doors and deadly traps. Piece by piece, the picture grows clearer, pulling him deeper into the unknown. By the time he reaches the end, he has his treasure. But looking back, he realizes the treasure was never really the point. It was the puzzles that sharpened his mind, the mysteries that kept him going, the dangers that tested him, and the joy of discovery that made every step worth it.

The treasure is his reward for finishing. But the journey — that was the real adventure.

**<ins>Genre:</ins>** Puzzle, adventure.

**<ins>Platform:</ins>** Mobile (IOs, android).

**<ins>Orientation:</ins>** (Landscape OR Portrait).

**<ins>Camera Angle:</ins>** top-down, overhead (bird eye perspective).

<img src="images/camera-angle-01.png" alt="Top-down camera angle example 1" width="402">

<img src="images/camera-angle-02.png" alt="Top-down camera angle example 2" width="381">

## <ins>Game Structure</ins>

The game will have different zones in every zone there will be different levels like 15 or 20 and every zone will have a hidden passage which will be accessed by a mysterious door which can be opened using a key and in that passage there will be a red stone or red wall which will have a message. All the messages from every zone will be available to players at the end of the game. They have to solve this letter puzzle and will have the treasure/reward.

<img src="images/zone-select-cards.png" alt="Zone select cards with level progress and scores" width="628">

Different zones with number of levels in them (like jack adventures)

## <ins>Hidden Passage</ins>

There will be one hidden passage in every zone. It will have a message (word) and some bonus coins or gems the hidden passage will be accessed by the mysterious door which will be in one random level from that zone.

## <ins>Mysterious Door</ins>

The mysterious door will be introduced in the level which will lead to the hidden passage. But the mysterious door will be locked and the key will be obtained in pieces after the mysterious door is introduced. After the player collects all the pieces of the key the key will be usable and the player has to go back to that specific level which had the mysterious door and then can unlock the door and enter the hidden passage.

## <ins>Key</ins>

Assume the mysterious door was introduced in lvl-6 then the key pieces will start to appear from lvl-7 to lvl-10 (4 pieces) then at lvl-10 there will be animation of all the pieces of key combining into one key then player is given hint about that door he saw earlier then the player have to go to lvl-6 and use the key to open the mysterious door and explore the hidden passage and will have a message in that passage and bonus coins and gems.

## <ins>Red Wall/Stone</ins>

The red wall/stone in the hidden passage of every zone will have a letter and after getting all the letters from all the zones which is at the end of the game. If the player misses a hidden passage he will not have that particular hidden letter then he will not be able to solve the last puzzle and there will be a message “Explore all the hidden passages and find the letter”. If the player has all the letters then he will be able to solve the last letter puzzle of the game. The player has to go to a last zone which will not have levels but only one letter-puzzle which the player has to decode and after completing that puzzle the player wins and has all the treasure and reward. The game ends here.

### <ins>Hidden Letter</ins>

The letter which is on the red wall in the hidden passages will not be clearly visible to the players. The letter will be in a optical filter effect (3d glasses effect in which if you see something with red film then you are able to see blue and if you see something using blue glasses then you are able to see the red) so there will some text on the wall but there will be a hidden text behind all the other text which can be seen if the player uses the blue glasses/red glasses. The player will be like “Oh it looks like there is a hidden letter among these sentences, I know exactly what to use” and he takes out blue glasses/red glasses from his bag and sees the hidden letter. And as the zone number increases there will be more challenges to see the hidden letter like the wall might be very dirty so first the player has to clean it then see the letter, or the hidden passage might have less lighting so the player has to light up the place to see the wall etc.

### <ins>Map</ins>

Below is the map of the levels player will play the 1st level then there will be animation of how many stars he got then there will be animation of moving from 1st to 2nd and so on then in the 6th level there is the door and then from 7th-10th level there will be pieces of key and after clearing 10 there will be animation of key then a animation of moving to lvl 6 and player will spawn right in front of door and do not have to solve the 6th level again then player completes the hidden passage and then there will be animation of moving from 6th to 11th level via 10th level. This pattern will be the same for all the zones. 6th level will have a different design because it has the mysterious door and hidden passage.

<img src="images/level-map-sketch.jpg" alt="Hand-drawn map of the levels in a zone" width="624">

### <ins>letter Puzzle</ins>

At the end of all the zones there will be this letter puzzle. It arranges the letters to create a word. Basically the player has to arrange the letters to unlock the treasure and when the player solves the riddle the treasure is given to the player.

The game will have 5 zones and each zone with 15-20 lvl so there will be 5 letters.

## <ins>Game Mechanics</ins>

**<ins>Player Movement:</ins>** player movement will be from the slide of a finger when the player slides finger in any direction (left, right, up, down) the character moves one space in that direction. Like the movement in the game ‘Once Upon a Tower’.

<img src="images/swipe-movement.png" alt="Swipe-to-move movement example" width="522">

**<ins>Interaction:</ins>** Collecting coins, gems, keys, special items, etc.

## <ins>Enemy</ins>

Simple enemies which walk in specific paths and if you collide you die. (Enemies like the game ‘Jack Adventures’).

<img src="images/enemies.png" alt="Enemy examples (annotated)" width="414">

## <ins>Traps</ins>

**<ins>Fire ball/Arrows:</ins>** these traps will be shooting continuously after some amount of time and if it hits the player, the player dies.

<img src="images/fireball-arrow-traps.png" alt="Fireball and arrow trap examples (annotated)" width="216">

**<ins>Spikes:</ins>** spikes which come up from ground and if hits the player then the player dies.

<img src="images/spike-traps.png" alt="Spike trap examples (annotated)" width="259">

## <ins>Doors/Barriers</ins>

There will be doors/barriers in the levels which can be opened through levers or buttons on the floor, the buttons can be more than one and some buttons can trigger traps.

( Like in the game ‘Dungeons of Dreadrock’)

<img src="images/doors-barriers.png" alt="Doors and barriers examples (annotated)" width="395">

## <ins>Game Progression/Loop</ins>

**Loop 1** — The Micro Loop (30 seconds to 3 minutes) This is a single level. The player opens the game, plays one level, feels satisfied, puts the phone down. This must feel complete on its own. This is your "relax and solve a puzzle" hook.

**Loop 2** — The Mid Loop (15–30 minutes) This is the key hunt + hidden passage arc within a zone. The player stays in the app longer because they're hunting something. This is your "just one more level" hook.

**Loop 3** — The Meta Loop (days to weeks) This is collecting all red wall messages and building toward the final letter puzzle. This is your "I need to come back tomorrow" hook.

#### <ins>Mid Loop — The Key Hunt Arc</ins>

Here's the beat-by-beat design for a zone:

**Levels 1–3**: Introduce the zone's theme and mechanics. No enemies. Simple. The player builds confidence. No mention of the mysterious door yet.

**Level 4**: The mysterious door appears for the first time. It's locked. A small cutscene — the player's character inspects it and shakes their head. A UI hint appears: "There's a strange door here. Maybe something in this zone will open it." Now the player has a question planted in their head.

**Levels 5–8**: Normal levels — but key pieces start appearing. Each piece has a distinct visual and a satisfying collection animation and sound. A key piece counter appears in the HUD (showing 0/4, then 1/4, etc.). The player now has a reason to pay attention beyond just reaching the exit.

**Level 9**: The 4th key piece is collected. An animation plays of the pieces assembling. A dialogue cue: "That door from earlier… I think I can open it now." The player is *reminded* of the door they saw in Level 4. This is a callback — it creates a sense of narrative continuity.

**Level 10** (or whenever): Player backtracks to Level 4. This is intentional — it breaks the linear flow and makes the world feel like a real place you can revisit. The hidden passage reveal is a reward for exploration, not just progress.

The Hidden Passage itself should feel like a secret room. Different tile palette, slower music, dim lighting. One message on the red wall, bonus coins/gems scattered around. Make the player feel clever for finding it.

**<ins>The Primary Objective</ins>** — reach the exit. This is the minimum. Failing to add anything beyond this is why players quit.

**<ins>The Secondary Objective</ins>** — collect all coins/gems in the level. This is optional but visible. Show a counter on the level complete screen: "You collected 8/12 gems." Players who care about completion will replay. Players who don't care will still see it and feel a small itch.

**<ins>The Tertiary Objective</ins>** — complete the level in under X moves (or X seconds). Show this as a "par score" before the level starts — "Expert: 18 moves." This is your replay hook. Players who love puzzles will replay a level 5 times trying to find the optimal path. This is where your replayability lives.

3-Star Rating System — combine all three into a star score:

- 1 star = you completed the level
- 2 stars = you collected all collectibles
- 3 stars = you hit par score

Show this clearly on the level complete screen and on the zone map (shaded stars on each level card). Players with incomplete stars see unfinished business every time they open the zone map. That's a pull to come back.

<img src="images/core-game-loop.png" alt="Core game loop flowchart" width="624">

#### <ins>The Difficulty Curve — The Most Important Design Decision</ins>

**Levels 1–3**: so easy the player feels smart. No enemies, no traps, wide open paths. The game teaches itself. A player should breeze through these with no hint system needed.

**Levels 4–8**: gentle introduction of new elements one at a time. Never combine two new things at the same level. The player learns enemy timing in a level with no traps. The player learns trap timing in a level with no enemies.

**Levels 9–13**: first combinations. Enemy + trap in the same level, but designed so there's always an obvious safe route. The player feels clever for finding it.

**Levels 14–15** (zone final): genuinely challenging. Requires mastery of everything introduced so far. But always fair — the solution exists, it's just not obvious.

Between zones: drop the difficulty to 40% of where the previous zone ended. The first few levels of a new zone with a new mechanic should feel easy. The player needs to learn the new mechanic from scratch. Sudden hard new-mechanic levels are a trigger to quit the game.

The "one more try" feeling vs the "I quit" feeling: The difference is usually one thing — does the player understand *why* they died? If they die because a fireball came from offscreen with no warning, they feel cheated. If they die because they miscounted the fireball's timing, they immediately want to try again. Always make the cause of death visible and learnable.

## <ins>Puzzles/Levels</ins>

The type of puzzles will be like the games ‘Dungeons of Dreadrock’ and ‘Jack Adventures’. The puzzles will be a mix of these two games. The games will start with very easy levels with no enemies traps etc. And will slowly progress with difficulty and new segments like traps, enemies, door/barriers will be introduced one by one so the player understands and learns how to solve them. Then as the player progresses the difficulty increases and the level will have a mix of all the traps, enemies, doors/barriers.

## <ins>Monetization/Ads and Rewards</ins>

- <ins>Interstitial Ads</ins>

  can be added after clearing every level or after clearing every 3-5 levels.

- <ins>Rewarded Video Ads</ins>

  can be added when the player dies and wants to revive, or by watching an ad player get 1 extra life or shield so the player won't die by traps or enemies for once, or by watching an ad player’s speed increases.

- <ins>Playable Ads</ins>

  can be also added in place of Interstitial Ads sometime so the player doesn't get bored or irritated while watching an ad.

- No <ins>Banner Ads</ins> needed, they are annoying.

# <ins>Art/Vfx</ins>

The art/Vfx of the game will be inspired by the games ‘Once Upon a tower’ and ‘Dungeons of Dreadrock’. Below are the visual examples of both the games.

“<ins>Once Upon a Tower</ins>”

<img src="images/once-upon-a-tower-01.png" alt="Once Upon a Tower title art" width="480">

<img src="images/once-upon-a-tower-02.png" alt="Once Upon a Tower gameplay 1" width="347">

<img src="images/once-upon-a-tower-03.png" alt="Once Upon a Tower gameplay 2" width="624">

<img src="images/once-upon-a-tower-04.png" alt="Once Upon a Tower gameplay 3" width="624">

<img src="images/once-upon-a-tower-05.png" alt="Once Upon a Tower gameplay 4" width="566">

“<ins>Dungeons of Dreadrock</ins>”

<img src="images/dungeons-of-dreadrock-01.png" alt="Dungeons of Dreadrock title screen" width="646">

<img src="images/dungeons-of-dreadrock-02.png" alt="Dungeons of Dreadrock gameplay 1" width="655">

<img src="images/dungeons-of-dreadrock-03.png" alt="Dungeons of Dreadrock logo art" width="407">

<img src="images/dungeons-of-dreadrock-04.png" alt="Dungeons of Dreadrock gameplay 2" width="526">

<img src="images/dungeons-of-dreadrock-05.png" alt="Dungeons of Dreadrock gameplay 3" width="543">

<img src="images/dungeons-of-dreadrock-06.png" alt="Dungeons of Dreadrock gameplay 4" width="624">

<img src="images/dungeons-of-dreadrock-07.png" alt="Dungeons of Dreadrock gameplay 5" width="624">

## Full Development Process — Step by Step (Suggested by AI)

### <ins>Phase 0 - Pre-Production (Before touching the engine)</ins> *<ins>2–3 weeks</ins>*

This is where most solo devs skip and regret it. Don't.

Do these things on paper/Figma first:

- Draw 5–10 level layouts on graph paper. Literally on paper. This forces you to think like a puzzle designer before writing a single line of code.
- Define your tile vocabulary: floor, wall, spikes, door-open, door-closed, lever, key-piece, mysterious-door, enemy-path, hidden-passage-entrance. Write them all down. This list becomes your tilemap palette.
- Nail down the win condition of a single level: what does "level complete" mean exactly? Reach an exit tile? Collect all gems then reach the exit? Decide now.
- Design Zone 1 fully on paper: 15–20 levels, which level has the mysterious door, which levels have key pieces. Map it out.

### <ins>Phase 1 — Core Prototype in Unity —</ins> *<ins>4–6 weeks</ins>*

Build the absolute minimum playable game. Nothing else.

Week 1–2: Grid Foundation

- Set up Unity project (2D, URP pipeline)
- Create a Tilemap with your basic tiles: floor, wall
- Implement swipe input → move player one tile in swipe direction
- Add collision: player cannot move into wall tiles

This alone — swipe to move on a grid with walls — is your foundation. Get this feeling GREAT. The swipe responsiveness on mobile is everything in this game. Test it on a real phone by week 2.

Week 2–3: Core Mechanics Layer

- Add enemies with simple patrol paths (ping-pong between two tile coordinates)
- Add collision death (player hits enemy → die → restart level)
- Add spike traps (toggle on/off on a timer)
- Add fireball/arrow traps (projectile moves along a tile row/column)
- Add levers → open/close door tiles

Week 4: Items & Inventory

- Coins and gems (collectibles, just a counter)
- Key pieces (collected items, trigger animation when all 4 collected)
- Mysterious door (locked state / unlocked state)
- Hidden passage (separate tilemap layer, reveal on door unlock)

Week 5–6: Level System

- SceneManager-based level loading OR single-scene level data approach (I'd recommend single-scene with level data loaded from ScriptableObjects — much faster iteration)
- Zone select screen (like Jack Adventures zone cards)
- Level complete condition + transition

By the end of Phase 1 you should be able to play a rough version of Zone 1 fully, including finding the mysterious door and reaching the hidden passage.

### <ins>Phase 2 — Content & Polish Loop —</ins> *<ins>8–12 weeks</ins>*

The Red Wall / Meta Puzzle System

- Each zone's hidden passage stores a letter in a global save (use PlayerPrefs or a simple JSON save file)
- Final zone loads all collected letters and presents the letter puzzle UI
- This is actually simple to implement — just a string array saved to disk

Level Design (your biggest time sink)

- Design all zones and levels. With 5 zones × 15–20 levels = 75–100 levels. This is months of work. Do it zone by zone, not all at once.
- Introduce mechanics one at a time as the GDD says — Zone 1 has no enemies, Zone 2 adds enemies, Zone 3 adds traps, etc.

UI/UX

- HUD: coin counter, gem counter, key piece indicator (how many pieces collected)
- Pause menu
- Death screen (with rewarded ad hook for revive)
- Zone map screen
- End-game letter puzzle screen

Audio

- Footstep sounds (tile-based, so one sound per move)
- Trap sounds, enemy sounds, collect sounds
- Background music per zone (different mood per zone theme)

### <ins>Phase 3 — Ads & Monetization —</ins> *<ins>1–2 weeks</ins>*

Integrate Unity Ads or AdMob:

- Interstitial: trigger every 3 level completions (not every level — too aggressive)
- Rewarded: on death screen ("Watch ad to revive"), speed boost, extra life
- No banner ads — you already correctly noted this in your GDD, good call

### <ins>Phase 4 — Testing & Launch —</ins> *<ins>3–4 weeks</ins>*

- Beta test on TestFlight (iOS) and Google Play internal testing
- Fix the bugs you'll definitely find on real devices (touch input edge cases, performance on low-end Android)
- Submit to App Store and Play Store
