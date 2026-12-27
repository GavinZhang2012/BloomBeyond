# Bloom Beyond: Game Design Document (v3, 2D combat focus)

> v1 (cozy farming / cross-breeding) is archived in git under the tag `farming-prototype`.
> v2 (3D planet exploration plus 2D boss arenas) is what the current build plays. Section 9 lists what is
> built today. v3, this document, is the target design. **Nothing in v3 is implemented yet.** Section 10 is
> the phased plan to get there.

## 1. Overview
- **Genre:** snappy **2.5D** side-scrolling action platformer (Shovel Knight / Hollow Knight-like). The
  planets are 3D scenery: backgrounds, depth, lighting and a side-on camera. The player, NPCs and mobs only move
  left and right and jump, on one 2D gameplay plane. The **Galaxy Map**, where you fly the spaceship, stays fully 3D.
- **Placeholder stage:** every move is kept **really simple** for now. Each skill is one clear action with
  one hitbox. Combos, charge-ups and fancy effects can come later, once the game is fun.
- **Engine:** Unity 6.7, URP, C#.
- **Art:** placeholder primitives and shapes only. No UI polish yet. Blender models, music and real menus come later.
- **Platform:** PC.

## 2. Story

### Premise
The Bloom Sector's central Star-Heart, **the Hollow Core**, shattered into three **Star-Seeds**, and one
landed on each planet. A Star-Seed kept on its own burns too wild and drains the whole sector. Each planet's
boss hoards its seed, believing that stealing the other two will make its own world the strongest. Only
reuniting all three at the Hollow Core can save every planet.

### Characters
| Character | Role |
|---|---|
| **The player** | A little sprout-headed botanist who pilots a seed-pod rocket. |
| **PIP** | The ship's AI companion. It guides the player and comments on the story. |
| **Corvus** | A cloaked, feathery traveler: the mentor, and secretly the villain. He rescues the player after the opening defeat and trains them, but he is really using them to take out the rival bosses so he can claim all three Star-Seeds for Whisper-Ring. He is the **Storm-Crow**. |
| **Elder Ribbit** | Leader of the Glimmermarsh frog village. |
| **Rock Nomads** | The slow-talking people of Cinder-4. They teach the `L` Vanish Strike. |
| **Bird Musicians** | The artists of Whisper-Ring, who talk in musical chimes. |
| **Lumen** | The last Snow Moth, who waits at the Hollow Core. |
| **Hollow Warden** | The corrupted husk of the Star-Heart. In the ending it turns out to be a lonely seed waiting for enough light to sprout. |

### Story flow
1. **Title Screen → 4-slide intro:** (1) the Bloom Sector, (2) the Dimming and the Star-Seeds, (3) PIP wakes
   the botanist, (4) the Galaxy Map.
2. **Cold open (Glimmermarsh, scene `Story_1-1_ColdOpen`):** the player lands with **no combat moves** (only
   Move and Jump; pressing J or K says "You don't know how to fight yet!"). Brambles spring up and **Mudjaw**,
   the Marsh-Toad Bandit's enforcer (a hulking mud brute in the gang's red bandana), attacks. He can't be beaten.
   He gets angrier after 6 s and belly-flops onto the player from 12 s on, so the scripted loss always comes
   within about 12–20 seconds. (The Toad himself is saved for the real boss fight.)
3. **Rescue and training:** a cloaked stranger (Corvus, shown as "???") lands between the botanist and Mudjaw.
   Mudjaw charges at him, and Corvus answers with **one blow** that knocks Mudjaw spinning off-screen. Then he takes
   the botanist to the **Training Clearing**. First a **HUD tour**: a bouncing arrow points at the **hearts**, then at
   the **move boxes** (all crossed out). After that, for every move, **Corvus shows it first, then the player copies it**:
   - **`J` Rush Combo:** Corvus rushes the dummy; the player lands 6 hits.
   - **`J` Reflect:** hit a Spit-Frog's bubble back (smacking the frog also passes, with a different line).
   - **`Shift` Flash-Step:** Corvus dashes through the dummy and back (afterimages); the player flash-steps 3 times.
   - **Bloom Energy (hold `I`):** the arrow points at the energy bar. Corvus explains that hits fill it and big moves
     spend it, then gathers an aura; the player holds `I` until the bar passes the 25 line.
   - **`K` Seed Shot:** Corvus fires a shot, then a beam, at the dummy. The arrow points at the K box to show its
     cooldown. The player bursts 3 seed pods (only K or L can break them).
   Then come two real fights: a wave of swamp critters (2 Moss Slimes, 1 Spit-Frog), and a **rematch with
   Mudjaw** (14 HP, with a boss bar; he charges after a red glow, then pants: that's the opening). Corvus sends
   the botanist after the Toad's Power Core "for safekeeping", vanishes, and leaves a **dark feather** (the
   first hint). The path into the frog village (the Glimmermarsh planet stage) opens.
   - J, K, Shift and the I charge are saved only at the very end (`trainingDone`). If the player quits midway, the scene resumes at
     the clearing.
   - Losing after the rescue is never a game over: the player respawns before the current fight.
4. **Progression:** the player clears Glimmermarsh (Marsh-Toad Bandit, Star-Seed #1) and Cinder-4 (Magma
   Beetle, Star-Seed #2).
5. **The reveal (Whisper-Ring):** in the Storm-Crow's arena, Corvus throws off his cloak: he *is* the
   Storm-Crow Rival. He admits he couldn't beat the other two bosses alone, so he only ever taught the player
   the basics. What he never expected is that the player would earn the **`L` Vanish Strike** from the Rock Nomads
   and the **`I` Star-Bloom Burst** from the Star-Seeds, and those, with the Flash-Step he taught, are how the player beats him.
6. **Finale (the Hollow Core):** humbled, Corvus hands over the last Star-Seed. The player places all three
   on their pedestals, which wakes the **Hollow Warden**, and calms it using every skill (`J`, `K`, `L`, `Shift`, `I`).
   The Bloom Sector is restored. In the ending the Warden is revealed to be a lonely seed waiting for enough
   light to sprout.

## 3. Core loop
1. **Fly and choose a level** on the 3D Galaxy Map (the current 3D ship map is reused).
2. **Planet (2.5D: 3D scenery, left/right/jump movement), kept tight:**
   - **NPC hub / quest trigger:** talk to the locals and get the quest.
   - **2–3 short 2D combat rooms** with regular mobs, where the quest objectives are.
   - **2D boss arena:** the planet's boss.
3. **Clear:** earn the Star-Seed (and sometimes a new skill), then the next planet unlocks.

## 4. Controls

| Key | Action |
|---|---|
A fast, arcade / DBZ-style layout: **WASD + Space + J / K / L / Shift / I**.

| Key | Action |
|---|---|
| A / D (← / →) | Move left / right |
| Space (also W / ↑ for now) | Jump (hold = higher) |
| `J` (or left click) | **Rush combo**: tap for up to 4 quick hits; reflects glowing bubbles and golden notes |
| Down + `J` in the air | Pogo Bounce |
| `K` | **Seed Shot**: a quick energy shot. Hold `K` (or Down + `K`) for a **Bloom Beam** (costs 25 Bloom Energy) |
| `L` | **Vanish Strike**: heavy knockback / guard break |
| `Shift` | **Flash-Step**: instant dash with i-frames and afterimages. Right after an `L` hit: **chase** |
| `I` (or `U`) | Hold: **Charge Aura** (fills the Bloom Gauge). Tap when full: **Star-Bloom Burst** (unlocked later) |
| `;` | **Bloom Supernova**: the ultimate skill (long cooldown) |

**Basic moves vs skills.** `J`, `Shift` and `I` are basic moves. `K`, `L` and `;` are **skills**: each one
has a cooldown, and the HUD's skill bar shows it. A dark curtain on the key's box shrinks as it recharges, the
seconds left appear under the key, and the box flashes when it's ready.

| Skill | Cooldown |
|---|---|
| `K` Seed Shot (a Bloom Beam restarts it too) | 1.2 s |
| `L` Vanish Strike | 2.5 s |
| `;` Bloom Supernova (ultimate) | 40 s |
| E | Talk / interact / continue |
| R | Retry after a knock-out |
| Esc | Pause |

> Replaces the short-lived Z/X/C/V layout: Z → `J`, X → `L`, C → `Shift`, V → `I`, and `K` is new.
> **Flying / hovering with W/S** (from the brief) isn't built yet: so far you only hang in the air during air
> combos and after a chase. W still jumps until flight gets its own unlock.

## 5. Skill kit and unlock schedule
All skills go through one central **PlayerSkills / UnlockFlags** system that is saved automatically. Skills
that are locked do nothing, and their HUD icons show as locked.

**Placeholder rule: keep every move simple.** Each move is one clear action built from glowing primitive
shapes, with no animation trees yet.

| Skill | Key | Unlocked | What it does (placeholder version) |
|---|---|---|---|
| Move and Jump | A/D, Space | From the start | Coyote time, jump buffer and variable jump height. |
| **Rush Combo** | `J` | After the cold-open defeat: Corvus teaches it in the training clearing | Tap for up to **4 quick hits**: hit, hit, hit, then a finisher with bigger knockback. Each tap must come within about 0.35 s of the last. Every hit **reflects** enemy shots. Down + `J` in the air is the **Pogo Bounce**. Hits landed in the air make you **hang** briefly, which is how air combos work. |
| **Seed Shot / Bloom Beam** | `K` | With `J`, in Corvus's training | Tap: a quick green seed shot (1 damage). Keep holding `K` for about 0.35 s, or press Down + `K`: a **Bloom Beam** that costs **25 Bloom Energy**. It does 3 damage, goes through enemies and cancels their shots (a "beam clash"). |
| **Vanish Strike** | `L` | Start of Cinder-4: taught by the Rock Nomads | A short wind-up, then a heavy lunging blow: 2 damage and big knockback. It **breaks armor** (cracked boulders, Cinder Crab shells, crystal shields) and briefly stuns. Press `Shift` right after it lands to **chase**. |
| **Flash-Step** | `Shift` | In Corvus's training (he shows it first) | An almost instant dash (about 3 units in 0.09 s) with **i-frames** and **3 glowing afterimages**. It goes through sound waves and attacks, which is crucial against Corvus / Storm-Crow. |
| **Charge Aura** | `I` (or `U`) held | In Corvus's training | **Hold** to fill the Bloom Gauge (about 2.5 s from empty); you can't move. Landing hits fills it too. |
| **Star-Bloom Burst** | `I` tapped when full | Holding 2 Star-Seeds (on entering Whisper-Ring) | **Hold** to charge: a golden aura appears and the gauge fills (about 2.5 s from empty), but you can't move. **Tap when the gauge is full**: a ring of petals that damages and stuns everything nearby (3 damage) and restores 1 heart. |
| **Bloom Supernova** (ultimate) | `;` | All 3 Star-Seeds (beating Corvus / the Storm-Crow), in time for the Hollow Warden | A 0.5 s wind-up (rooted, but untouchable), then a huge flower blast with a radius of 13: **4 damage** and a 2 s stun to every enemy, **ignoring armor**, and every enemy shot pops. Then a **40 s** cooldown. |

**Combos (kept simple for the placeholder stage):**
- **Rush chain:** `J` `J` `J` `J`. Getting hit, or waiting too long, resets it.
- **Cancels:** during a rush you can cancel straight into `L`, `K` or `I`. `Shift` works at any time.
- **Chase-combo:** `L` knocks the enemy away, then `Shift` zips you next to it in mid-air, where you hang for a
  moment. Then `J` `J` `J` lands an air combo (up to 4 air hits per jump or chase).
- Later: launchers, juggles, a combo counter and flight.

**Unlock timeline:**
```
Cold open      Move, Jump only
Training       + J Rush Combo (Reflect, Pogo), + Shift Flash-Step, + hold I Charge Aura, + K Seed Shot
Cinder-4 start + L Vanish Strike
Beetle beaten  (Star-Seed #2)
Whisper-Ring   + tap I Star-Bloom Burst    (2 Star-Seeds held)
Storm-Crow     + ; Bloom Supernova         (all 3 Star-Seeds)
Finale         everything required
```

## 6. 2D combat game feel
Lightweight, reusable helpers inside the 2D combat framework:
- **Hitstop (impact freeze):** about 0.04–0.06 s on heavy `L` hits, `J` reflects, beam clashes and bursts.
  Light rush hits get a shorter 0.025 s.
- **Knockback and white hit-flash:** on taking damage, enemies briefly flash solid white and get pushed back.
- **Pogo Bounce:** Down + `J` in the air bounces the player upward off an enemy or hazard.
- **Afterimage dash:** `Shift` leaves 3 glowing copies of the player behind, which shrink away.
- **Chase-combo:** `Shift` right after an `L` hit zips to the knocked-back enemy, in mid-air.
- **Bloom Gauge ("Bloom Energy"):** an energy bar under the player's hearts, from 0 to 100.
  - Filled by landing `J` and `L` hits and reflects, and by holding `I`.
  - A `K` beam costs 25 (the tick on the bar).
  - A full gauge lets you tap `I` for Star-Bloom Burst.
- Also kept from v2: player i-frames after a hit, screen shake, telegraphed boss attacks, a phase 2 at 50%
  HP, and a stun window that rewards the planet's mechanic.

## 7. Planets, quests, mobs and bosses
Each planet follows the same shape: **NPC hub → 2–3 short combat rooms → boss arena.** All of it is 2.5D:
- The scenery is 3D, with the planet's terrain, plants and sky behind and in front of the action.
- The camera looks from the side.
- Everyone moves only left and right and jumps.
- Each planet hides **3 star-shards** in its hub and rooms (see section 8).

### World 1-1: Glimmermarsh (night swamp)
- **Opening:** cold-open defeat by the Toad, then Corvus's training clearing (unlocks `J` and `K`).
- **Quest:** help **Elder Ribbit** recover **3 stolen glowing lanterns** from the swamp mobs guarding the
  village path. With all three back, the brambles to the Toad's den come down.
- **Mobs:**
  1. **Spit-Frog:** hops in place and spits one slow glowing bubble. It teaches `J` Reflect.
  2. **Moss Slime:** slides along lily pads and hops toward the player when they're close.
- **Boss: Marsh-Toad Bandit.** Hops across lily pads and spits glowing bubbles that you reflect with `J`.
- **Reward:** **Star-Seed #1**, and Cinder-4 unlocks.

### World 1-2: Cinder-4 (volcanic canyon)
- **Quest:** meet the **Rock Nomads**, who teach the `L` Vanish Strike. Clear the blocked canyon by smashing **3
  cracked boulders**, while fighting the canyon mobs that guard the lava stepping stones.
- **Mobs:**
  1. **Cinder Crab:** walks with an armored front shell that `J` can't hurt from the front. Break the shell
     with `L`, or jump over and hit it from behind.
  2. **Ember Imp:** floats overhead and drops a small fireball. It teaches the player to time jumps over hazards.
- **Boss: Magma Beetle.** Rolls across the arena; jump over (or pogo off) its charge. When it crashes into a
  wall it's dizzy and its glowing tail is the target.
- **Reward:** **Star-Seed #2**. Whisper-Ring unlocks, and having 2 seeds grants the `I` Star-Bloom Burst on arrival.

### World 1-3: Whisper-Ring (floating cloud islands)
- **Quest:** help the **Bird Musicians** ring **3 giant wind chimes**, which patrolling cloud mobs guard.
  This raises the rainbow bridge to the Storm-Crow's nest.
- **Mobs:**
  1. **Chime Sprite:** floats in the air and fires a flat horizontal sound wave. It teaches dashing through
     projectiles with `Shift`.
  2. **Mini-Crow:** swoops diagonally down, then perches briefly, which opens a window to counterattack.
- **Boss: Storm-Crow / Corvus** (the betrayal reveal). He swoops, drops horizontal sound waves (dodge with
  `Shift`) and launches a golden note (reflect with `J`).
- **Reward:** **Star-Seed #3**. Corvus hands it over, and the finale unlocks.

### Finale: The Hollow Core (dark crystal chamber)
- **Quest:** place all **3 Star-Seeds** on their pedestals to open the crystal door. **Lumen** the Snow Moth
  warns the player about the Warden.
- **Boss: The Hollow Warden**, a multi-phase fight that needs every skill:
  - `J` to reflect its orbs.
  - `L` to break its crystal shield.
  - `Shift` to flash-step through its dark waves.
  - `K` beams to clash with its blasts.
  - `I` to charge and use Star-Bloom Burst.
- **Reward:** the ending. The Bloom Sector is restored, and the Warden is revealed to be a lonely seed.

### Mob and boss summary
| World | Mob 1 | Mob 2 | Boss | Skill it tests |
|---|---|---|---|---|
| 1-1 | Spit-Frog | Moss Slime | Marsh-Toad Bandit | `J` reflect, `K` shots |
| 1-2 | Cinder Crab | Ember Imp | Magma Beetle | `L` guard break, jump timing |
| 1-3 | Chime Sprite | Mini-Crow | Storm-Crow / Corvus | `Shift` flash-step, `J` reflect, `I` |
| F | none | none | Hollow Warden | everything |

### Story fights (Gauntlets) and the longer planets
Each planet now has 2D **story fights** behind glowing **fight doors**: an intro talk, waves of foes (most of them
**people with weapons**), a **champion** with a health bar, then a door back to the planet. Winning saves a story flag
and removes whatever the fight was guarding. Losing just respawns you before the fight you lost.
Code: `Gauntlet.cs` (director), `Duelist.cs` (the new enemy), `GauntletBuilder.cs` (all the content is in its Specs).

**Duelists** walk up, raise a glowing weapon (the warning), lunge and slash, then lower their guard (your opening).
- **Guards** carry shields. `J` and `K` clank off while the shield is up. It drops while they swing, and `L` smashes it.
- **Captains** swing 2 or 3 times in a row.
- **Dodgers** hop back after a couple of hits.
- **Slingers** are people with the Spit-Frog brain: they lob shots you can reflect with `J`.

| Planet | Story fight | Waves | Champion | What it guards |
|---|---|---|---|---|
| 1-1 | The Bandit Hideout | 3 (lookouts, the loot cave, **Mudjaw's revenge**) | **Snagtooth**, the Bandit's right hand (2-hit combos, dodges) | Lantern 3 (bandit cage) |
| 1-2 | The Ember Pass (past the **Scorch Pit**) | 2 (magma slimes) | **Clinker** the slag golem (shell: `L` only) | The slag wall in the middle of the canyon |
| 1-2 | The Scorch Camp | 3 (raiders, fire throwers, the hot springs) | **Captain Cinderclaw** (3-hit combos) | The palisade in front of the last boulder |
| 1-3 | The Belfry | 3 (cadets, horn section, dancers) | **Rattatat**, the Squall's drummer (charger) | The east chime (storm cage) |
| 1-3 | The Echo Gallery | 3 (echo guards, choir, the Duet) | **Diva Shrike** (combos, dodges) | The west chime |
| 1-3 | The Overture Stage | 4 (roadies, light crew, encore, tour managers) | **Basso Profundo** (armored: `L` first) | The north chime |
| F | The Hollow Barracks | 4 (sentries, armory, drill yard, brutes) | **Knight-Captain Quartz** | Pedestal 1 (crystal lock) |
| F | The Hall of Echoes | 4 (crystal copies of Mudjaw, Cinderclaw, Shrike... and Corvus) | **Echo of Clinker** (armored) | Pedestal 2 |
| F | The Warden's Vanguard | 4, with **Corvus** fighting beside you | **Sentinel Prime** | Pedestal 3 |

**The story thread these add:** every villain was being whispered to by "a voice in the dark" that promised them
something if they brought it a Power Core. Snagtooth, Cinderclaw and the Squall each give a clue. Knight-Captain Quartz
reveals the voice is the **Hollow Warden**: once the bravest guardian of the Star-Heart, it grew afraid of the dark
between the stars and started hoarding light. Corvus finally faces the Warden's army, which he once ran from.

**Cinder-4's Scorch Pit** (replaced the old Ember Maze): where the canyon bows out into a ring, the Scorch Raiders dug a sunken fighting pit with stone benches, braziers and banners. Step in and walls of fire close both canyon mouths. Three waves of ember imps (3, 4, then 5) and the walls drop, and the Raiders' prize chest (30 coins) unlocks. Basalt columns on the east side climb to a star-shard. Code: CritterArena (reusable for any planet), built by PlanetBuilders.BuildScorchPit.

### Boss upgrades
All three later bosses have more health, new attacks, and a **third phase** with a banner:
- **Magma Beetle** (36 HP, was 12). Phase 2 adds Lava Spit. Phase 3 (Eruption) adds triple rolls and Burrow: it bursts
  up under you after a glowing mark warns you.
- **Storm-Crow** (36 HP, was 14). Adds Feather Storm (fans of notes with moving gaps). Phase 3 (The Final Verse) adds
  double swoops and waves from both walls.
- **Hollow Warden** (48 HP, was 18). Phase 2 adds Crystal Rain. Phase 3 (The Core Awakens) chains its attacks with no rest.

## 7a. Chapter 2: The Verdant Reach
Unlocked by clearing the Hollow Core. The Warden's seed sprouts, and its first leaf points at the **warp gate** on the
galaxy map (east side). The Chapter 1 ending offers "Begin Chapter 2". The gate also leads back to the Bloom Sector.
The Reach has its own map (`GalaxyMap_Ch2`) with a warp gate back on its west side.

**Story.** The Reach's star-heart, the **Evergreen Heart**, grows inside a giant world-tree, the Withered Crown. The
**Wilt King**, a self-crowned "gardener" afraid the light will run out, is draining it. He has hired or built a boss for
each of three worlds. **Corvus**, redeemed, is an uneasy ally on the radio and joins you in person for the finale.
Each boss guards a **Verdant Seed**. Each seed is **+1 max heart**, and planting all three opens the Crown. Illustrated
chapters play: `chapter2`, `planet_2-x`, `seed_1..3`. They use their own art (`Resources/Story/ch2_*`) when it exists,
and fall back to chapter 1 pictures until then.

**The returning villain.** **King Grogg**, the Marsh-Toad Bandit from 1-1, is back as the Wilt King's **Royal
Collector**. He takes every light in the Reach as a "toll", and his gang (Mudjaw, Snagtooth) runs toll gates. You beat
his crew on Coralume, then fight him in a rematch duel on Frostveil. He starts to doubt the King and leaks hints on
Clockwood. On the Crown the King **captures Corvus**, and Grogg turns: he tells you where Corvus is held, and in the
Heartwood Gate both of them fight on your side. Cogsworth reveals that the Wilt King was once the Reach's Head
Gardener, driven to hoarding by the clockwork crown that told him the Heart was growing old.

Every objective on a planet is caged behind a story fight, the same as chapter 1, so each world has 2–3 fights.

| World | Planet (objective) | Story fights (each opens one caged objective) | Boss |
|---|---|---|---|
| 2-1 Coralume | glowing reef atoll: find 3 **Moon Pearls** | Collector's Toll (Snagtooth; Mudjaw and the toad gang return) · Bilge Grotto (First Mate Barnacle) | **Captain Clawdette** (44 HP): bubble volleys (reflect to stun), claw-snap columns, armored shell spin (jump it), riptide waves + low sweep |
| 2-2 Frostveil (Lumen's home) | floating snow islands: smash 3 **ice prisons** | **Duel: King Grogg, the Royal Collector** (60 HP) · Black Ice Mine (Overseer Glaze, plate armor) · Howling Den (Frost-Fang Alpha, ice armor) | **Rimefang** (50 HP): pounces, snowballs (reflect), icicle rain with a moving gap, alternating low/high frost breath, howl waves |
| 2-3 Clockwood | clockwork forest: ring 3 **clock bells** | Cuckoo Barracks (Drill-Sergeant Cuckoo) · Hour of Thorns (4 waves, Siege-Master Burr) · Gearworks (Foreman Sprocket) | **Tick-Tock Mantis** (56 HP, flies): gear toss (reflect), pendulum beams on the beat, scythe dive, marching clock-hand columns with one safe tick |
| 2F The Withered Crown | inside the world-tree: plant 3 **Verdant Seeds** | In order (locked doors, `FightDoor.requiresFlag`): Thorn Guard (Root-Warden Gnarl) → Briar Prison (4 waves, Lady Nightshade; frees Corvus) → Heartwood Gate (4 waves, Sir Bramblethorn; Corvus and Grogg with you) | **Wilt King** (96 HP, flies): spore pods (reflect) + thorn pods (dodge), thorn slam waves, marching roots, bramble rush, vine cage with one gap |

**The Royal Collector** (`RoyalCollector`, a `VerdantBoss` on the chapter 1 Toad King rig with a thorn crown, run by
`RivalDuel`): bubble volleys (punch back to stun), a long tongue lash along the floor (jump it), heavy gold tax sacks
(can't be reflected), an armored belly-slide that ends in a daze; phase 2 adds hop-slams with waves both ways; phase 3
"The King's Due" is a sky-high belly flop onto a warned column.

**Chapter 2 foes** (story fights, `GauntletBuilder.Verdant.cs`): **Bomber** (heavy lobs you must dodge), **Mender**
(heals nearby foes; hit it mid-spell to interrupt), **Burster** (a spore bomb that runs at you and bursts; pop it from
range), **Knight** (`Duelist.heavyArmor`: J and K always clank until an L breaks the armor), **Lancer** (3.6 reach,
fast lunge). Chapter 2 waves have more HP and mix 3–4 of these.

**Chapter 2 side quests** (replayable; the first win grants an upgrade): The Tide Trial (Coralume, Old Shellback →
**Heartwood Bark**, +1 max heart), The Aurora Trial (Frostveil, Skater Sleet → **Frostbite Seeds**, K shots and beams
+1 damage), The Mainspring Trial (Clockwood, Tinker Ratchet → **Mainspring Coil**, I charges ×1.3, stacking with
Twin-Petal).

All four share `VerdantBoss` (`Scripts/Combat/Bosses/Chapter2/`): telegraphed zones, waves, reflect-to-stun, armored
charges that end in a daze, and three phases. Builders: `Chapter2Planets`, `Chapter2Arenas`, `Chapter2Fights`,
`Chapter2Duels`, `Chapter2Models`, and `MenuScenes` (galaxy and ending by chapter). Menu: *Bloom Beyond → Rebuild Chapter 2*.

## 7b. Side quests and upgrades (optional, hard)
There is one per planet. They **never block the main story**: nothing on the main path checks them. Each one
gives a combat upgrade.

| Planet | Side quest | Giver | Boss | Reward (`PlayerUpgrades`) | Status |
|---|---|---|---|---|---|
| Glimmermarsh | **The Sunken Dojo** | Old Bullfrog Hermit | Mire Phantom | **Twin-Petal Charge**: holding `I` charges 40% faster | ✅ built |
| Cinder-4 | The Iron Duel | TBD | TBD | Ember Knuckles: stronger `L`, and a shockwave on guard-break | flag only |
| Whisper-Ring | The Sky Gauntlet | TBD | TBD | Golden Seed Core: a bigger Bloom Gauge (2 bursts / longer beam) | flag only |

**System.**
- `SideQuests`: status goes NotStarted → Active → Completed, saved in `questsStarted` / `questsCompleted`.
- `PlayerUpgrades`: saved in `upgrades`. The test room's "all moves" sandbox does not grant upgrades.
- The reusable level pieces are `QuestNpc2D`, `BossArenaGate` (an `AmbushGate` for a boss), `SideQuestRoom`,
  `UpgradeOrb`, `Door2D` and `SpawnPoint2D`.

**The Sunken Dojo, step by step:**
1. A mossy boulder (`K` or `L`) hides a shrine doorway. Once broken, it stays broken.
2. The Hermit's 3 lines start the quest.
3. Walking into the sunken arena raises brambles on both sides and starts the fight.
4. **Losing never ends the game:** fade out, the fight resets, and you stand just outside the gate with full
   hearts.
5. **Winning** completes the quest and grants the upgrade straight away, so nothing is lost if you leave. It
   also drops 8 one-time coins and the Twin-Petal orb, which drifts to you and shows "REWARD UNLOCKED".
6. The Hermit then thanks you once, and has a short line after that.
7. The arena stays open for rematches, with no second reward.

**The Mire Phantom** (40 HP).
- **Phase 1:**
  - It teleports between 3 lily-pad spots, glowing cyan first.
  - It spits a slow bubble, then a fast one, glowing cyan and swelling first.
  - Every other cycle it lunges along the floor, glowing red and crouching first. Jump over it or pogo off it.
- **Phase 2 (below 50%):**
  - It splits into itself plus 2 see-through clones.
  - The real one is brighter, has a pulsing core and casts a ground shadow.
  - All of them spit in turn (slow, fast, ...), then one of them lunges.
  - A clone pops in one hit, with a small hitstop.
  - The clones fade at the end of each cycle.
- **Reflected bubble** on the real one: a stagger with dizzy stars and 1.5× damage for about 2 s.
- **`L` or a burst:** only a short flinch.
- **Not hurtable before the fight starts.**

## 7c. Story flow and flags (continuity audit)
Story beats are saved in `StoryFlags` (`SaveData.storyFlags`). Every NPC and PIP line that depends on the
story checks a flag or the Star-Seed count, so nothing repeats or comes early.

| # | Beat | Sets / needs | Unlocks | In the build today? |
|---|---|---|---|---|
| 1 | Title → 4-slide intro | sets `introSlidesSeen` | | ❌ (today: Title → Galaxy Map with PIP's intro, `introSeen`) |
| 2 | Cold open: scripted loss to Mudjaw (the Toad's enforcer), all skills locked | sets `coldOpenDone` | | ✅ `Story_1-1_ColdOpen` (first landing on 1-1) |
| 3 | Rescue → Corvus's training clearing → critter wave → Mudjaw rematch | sets `corvusMet`, `trainingDone` | `J`, `K` | ✅ (a new game has no attacks until here) |
| 4 | Glimmermarsh: 3 lanterns → Marsh-Toad Bandit → Star-Seed #1 | foreshadowing: dark feather (`featherSeen`), dropped by Corvus at the end of the cold open | | ✅ (3D v2 planet; feather ✅) |
| 4b | *Sunken Dojo (optional)*, any time after `J` / `K` | quest status | Twin-Petal Charge | ✅ (entrance is in the test course for now) |
| 5 | Cinder-4: Rock Nomads → 3 boulders → Magma Beetle → Star-Seed #2 | silhouette only when Star-Seeds == 1 (`corvusSilhouetteSeen`) | `L` (Nomads), `Shift` (Beetle) | ✅ as the 3D v2 planet (`L` comes on clearing 1-1) |
| 6 | Whisper-Ring: 3 chimes → Storm-Crow → **Corvus reveal** → Star-Seed #3 | 2 seeds give `I`; sets `corvusRevealed` | `I` | ✅ planet and Crow; reveal ❌ |
| 7 | Hollow Core: 3 pedestals → Lumen's warning → Hollow Warden → ending | sets `lumenWarned` | | ✅ (v2); Lumen's warning ❌ |

**Audit results (on the current build).**
- **No dead ends.** Title → Galaxy → 1-1 → 1-2 → 1-3 → F → Ending runs start to finish, and the `-bbtest` bot
  plays all of it.
- **The Sunken Dojo can't be reached from the real Glimmermarsh yet.** That planet is still the 3D v2 level.
  The doorway goes into the 2.5D Glimmermarsh in Phase 2. Until then, no main-game NPC or PIP line mentions the
  dojo, so nothing points players at a place they can't get to.
- **No Corvus spoilers are possible today:** no script or line mentions him yet. When he's added:
  - Lines from before the reveal must check `StoryFlags.CorvusStillSecret`.
  - The Cinder-4 silhouette must check `StoryFlags.StarSeeds == 1`.
  - The Hermit's lines deliberately never mention Corvus, so the side quest can be done before or after the
    reveal.
- **Fixed:** PIP's 2-core line didn't mention the `I` charge/burst that unlocks at the same moment. It does now.
- **Still to do in Phase 2:** rename "Power Cores" to Star-Seeds; add the cold open, Corvus and the slides.
  Their flags are already defined.

## 7d. The bridge between chapters (Grogg's thread)
King Grogg's turn is seeded all through Chapter 1, so his return as the Royal Collector in Chapter 2 feels earned.
- **Chapter 1 ending (Pip):** Grogg's mud-throne is empty. A stranger in a cloak of thorns gave him a crown.
- **Post-credits stinger** (before *To be continued*): "Every light in the Reach, Collector..." / "Ribbit. As Your Majesty commands."
- **Galaxy map, after the finale:** the gate switches on, and Grogg's tracks lead to it.
- **Chapter 2 arrival:** Pip hears toad chatter about "the Collector" and links it to the empty throne.
- **Old friends react** (`TalkNpc.laterLevel` / `latestLevel`). After `F`, and again after `2F`:
  Croaka and Elder Ribbit (Grogg gone, then Grogg home and sorry-ish), Grumblestone (toad "tax" collectors
  passed through), and Maestro Trill (Corvus flew through the gate).
- **Chapter 2 ending:** Grogg retires from collecting and returns every lantern. Mudjaw carries them.

## 7e. Performance (integrated GPUs)
- **`GraphicsQuality`** (Settings → Graphics):
  - Presets: Auto, Performance, Balanced and Quality.
  - Auto picks Balanced on an integrated or low-VRAM GPU.
  - Each preset sets render scale with FSR upscaling, shadow-map size, shadow distance and the per-object light limit.
  - Builds get dynamic resolution that holds about 60 fps within the preset's range.
  - The URP asset is cloned at runtime, so the asset on disk never changes.
- **`StaticBatcher`** runs inside `ArenaKit.Save`, so it covers every generated scene:
  - It marks every renderer with no script, rigidbody, animator or particle system up its parent chain as batching-static.
  - Tiny props skip the shadow pass.

## 7f. Look and feel pass (overnight polish)
Each item notes where it lives in the code.
- **Rounded edges** (`BevelCubes`, also in `ArenaKit.Save`): every primitive box is replaced by a cached bevelled mesh,
  so ledges, steps and walls catch light on their edges instead of reading as raw cubes.
- **Ground variation** (`Kit.Mat`): natural surfaces get a tiling value-noise base map, which breaks up large flat floors.
  The surfaces are matched by name (grass, rock, sand, wood, ...).
- **Water** (`BloomBeyond/Water` shader, `Kit.Water`):
  - The colour shifts from deep to horizon with view angle, with a broad swell.
  - Thin moving ripple glints show in drifting patches.
  - It needs no depth texture, so it stays cheap on integrated GPUs.
- **Fight doors** are carved stone arches with a swirling portal (`BloomBeyond/Portal` shader).
- **Cages** have dark iron bars with a glowing rail instead of neon bars.
- **Chapter 2 biome kits** (Blender: `Blender/env/kit2_build.py`, exported by `kit2_export.py`):
  - **Reef** (Coralume): coral, anemones, giant clams, kelp.
  - **Frost** (Frostveil): frosted pines, ice spires, moth lanterns.
  - **Clock** (Clockwood): autumn oaks, brass gears, cuckoo houses, clock towers.
  - **Crown** (Withered Crown): roots, thorns, bracket fungus, dead leaves.
  - Every Chapter 2 planet and fight is dressed with its own kit; none reuse a Chapter 1 kit.
- **Local villagers** (`PlanetKit.Tint`): Coralume's frogs are blue reef frogs, and Clockwood's birds are russet cuckoo-folk.
  Without this they would look like Chapter 1's villagers.
- **Modeled houses** (kit role `House`, placed with `EnvironmentDresser.PlaceKitPiece`, doors turned to the square):
  - Coralume: spiral **conch cottages**.
  - Frostveil: silk **cocoon huts** with moth lanterns.
  - Cinder4 (Chapter 1): Rock Nomad **hide yurts** round the campfire.
  - Whisper Ring and the Storm-Crow arena (Chapter 1): gnarled **blossom trees** in three pinks with petal sprigs
    (Kit_Sky `Prop`), replacing the pink sphere on a stick.
  - Each keeps its old primitive version as a fallback if the kit is missing.
- **Boss arenas:**
  - TickTock's great clock has a real face: minute ticks, a chapter ring, a sunburst and spade hands. Its brass rim
    used to z-fight the face into a flat disc.
  - Rimefang's pines are the modeled frosted pines, with warm-left / aurora-right lighting so the pale boss reads.
- **The Wilt King** (finale boss) is a sculpted Blender model (Kit_Crown `Boss` piece) placed by `Chapter2Models.BuildWiltKing`:
  - a tattered robe with a ragged hem, a root ribcage caging the stolen heart-light, a bark mask with deep sockets and a root beard;
  - thorn pauldrons, long root arms ending in claw twigs, and an antler crown of dead branches on a tarnished gold band.
  - Only the glowing mood parts (heart, eyes) are primitives, so his angry tell still works.
- **Rimefang** is a sculpted shaggy frost wolf (Kit_Frost `Boss`) with a chest ruff, swept fur tufts, fangs, claws and a
  bushy tail. His glowing eyes and seven-crystal ice mane stay primitive mood parts, so they flare when he's angry.
- **Captain Clawdette** is a sculpted pirate hermit crab (Kit_Reef `Boss`): a banded spiral conch with a coral seam,
  googly eye stalks, six jointed legs, one huge serrated claw and a tricorn hat with gold trim. Her three mood pearls sit
  on the back of the shell (positions ray-cast in Blender).
- **Tick-Tock** is a sculpted brass clockwork mantis (Kit_Clock `Boss`): a ringed abdomen with a steel stinger, a clock
  face and wind-up key on its back, a triangular head with mandibles and antennae, serrated scythe blades and geared
  knees. The glowing eyes and glassy wings stay primitives.
- **2D fight scenes, second look pass** (every arena, duel, gauntlet, side-quest fight and the cold open, via `ArenaKit`):
  - *Painted sky* (`BloomBeyond/SkyGradient`): one unlit quad on the arena camera replaces the flat clear colour. It has
    a deeper zenith, a bright horizon band with faint haze streaks, and a sun glow (a faint moon on dark stages).
  - *Grounded stage* (`BloomBeyond/VerticalShade`): a soft shadow fades in under the floor line, so the stage front
    stops reading as a flat painted band.
  - *God rays* (`ArenaKit.LightShaft` / `Shafts`, additive feathered quads): sunbeams through Storm-Crow's clouds,
    Zephyra's sky and Kestrel's sunset; heat rising off the lava for the Magma Beetle, Ember Pass and Brakka; violet
    light in the Hollow Warden's chamber; underwater rays in the Sunken Dojo; moonbeams over Clawdette's lagoon;
    green-gold light through the Wilt King's hollow trunk; warm window shafts across Tick-Tock's clock. Gauntlets
    tile theirs along the whole scrolling level.
  - *Real backdrops where it was flat*: the Wilt King's trunk interior is the sculpted Crown bark-wall kit (it was 18
    plain boxes with straight seams). Tick-Tock's tower got a curved Clockwood kit wall with four lit arched windows
    (the void behind the clock used to show through). Rimefang's aurora is soft green/violet curtains hanging into
    view (it used to be hard glowing cubes above the camera).
  - *Colour grade* (all scenes, 3D too): subtle split toning, with cool shadows and warm highlights. It's baked into
    URP's LUT, so it's free on integrated GPUs.
- **Explore camera vs. wall skins** (`OrbitCamera`): the wall sphere-cast (radius 0.45) now stops 0.6 m short, keeping
  the lens about 1 m off any wall collider. Decorative cliff skins stand up to 0.7 m proud of their colliders, so before
  this the camera could sit *inside* one. On 1-2 that happened right at the spawn, and the skin's lava-glow inner faces
  showed as a huge flat yellow slab.
- **Boss strike flashes** (`BossZone`): the hit flash decays fast and stays close to the real hit area. Before, it was a
  solid HDR slab that bloomed to white for the whole active window and hid both the boss and the player.
- **Portal shader:** crisp spiral ribbons, inward-rushing rings and drifting sparkles instead of a soft smear.

### Island cleanup pass
- **Hero props kit** (Kit_Props.fbx, from Blender/env/props_build.py): a modeled treasure chest with a hinged lid, a lore tablet, a rune monolith, a cracked boulder, mossy, basalt and marble rocks, and mangrove, blossom and charred trees. Chests, lore stones, rune stones and boulders use them on every planet; the old primitive looks are only a fallback.
- **Less clutter:** the auto-dresser places a third of the cover, a quarter of the scatter, sparser wall-foot pieces and no floating orbs. Random reeds, glowshrooms, kelp, cogs, grey ball rocks and frozen mid-air leaves were replaced by a few hand-placed hero trees and rocks.
- **Spread-out islands:** 1-1, 2-1 and 2-2 no longer overlap into one blob. IslandLayout.Spread moves each island and everything on it, and plank-and-rope bridges (PlanetKit.Bridge) join them.
- **Whisper-Ring islets:** five small islands you can reach by cloud puffs. The Range (ki targets on posts), the Lookout (a chest and a telescope), the Hermit (Old Zephyr and a chest), the Bell (the First Bell and a lore tablet) and the Cargo islet (the barge's spilled crates and a chest). The sky ring of beads is pushed high and far, and ring-course hoops only show during a run.
- Ki targets with nothing under them stand on posts instead of hanging in the air.

## 7g. New concepts
- **Bloom Rank** (`Gauntlet.AwardRank`): every gauntlet fight is graded S / A / B / C on time, hits taken and knockouts.
  - Grade bonus: S +15, A +8, B +4, C +1 coins.
  - The best rank is saved per fight, and the fight door shows it ("best rank: A"). Replaying for an S is optional mastery.
- **Bloom Trail** (`BloomTrail`): once a planet is healed, flowers spring up where Pip walks and wilt after a few seconds.
  You can see the world healing under your own feet.
- **Chapter 2 extras** (`Chapter2Extras`): each Chapter 2 planet gets what Chapter 1's planets have in `PlanetExtras`.

  | Planet | New area | Critter | Hunt / gather | Puzzle and range |
  |---|---|---|---|---|
  | Coralume | Tidepool Shallows | Snapper (reef crab) | Shellmonger Brine / Lamplighter Mossa's lanterns | Tide-stone runes, gull's-nest ledge |
  | Frostveil | Frozen Pond | Frostbeetle | Sergeant Croakley / Wickkeeper Ember's wicks | Aurora Loop ring run, icicle targets |
  | Clockwood | Tinker's Yard | Cogbug (wind-up beetle) | Clocksmith Tally / Maestro Trill's whistles | Chime-stone runes, pendulum targets |
  | Withered Crown | (none) | Thornling | Mudjaw, a toad who quit Grogg | (none) |

  - **Chapter link:** the Chapter 1 friends (Mossa, Croakley, Trill) followed Pip through the gate.
  - **Story trail:** the Collector's dropped paperwork (Toll Notice, Ledger, Tax Receipt, Crown Receipt) leads from
    "K. G." to Grogg, then to the Thorned One (the Wilt King), then to the small print that gives away the frogs' home.

## 8. Progression and HUD
- **Star-Seeds** (renamed from v2's "Power Cores"): one per world. Each unlocks the next planet, two grant
  `I` (Charge Aura / Burst), and all three open the finale.
- **Coins:** kept from v2 and shown on the HUD. They're spent at the Bloom Station on the galaxy map.
- **The Bloom Station shop** (Mossy): a two-column screen with the item list on the left and the selected item's
  details on the right. You can select items you can't afford, to read about them. The catalogue is in `Shop.cs`;
  the effects are applied in fights by `ShopPerks.cs`.

  | Section | Item | Price | Effect |
  |---|---|---|---|
  | Upgrades | Heart Bloom (x3) | 25 | +1 heart in every fight |
  | Upgrades | Sunrise Sap | 40 | Start every fight with 50 Bloom Energy |
  | Upgrades | Thorn Seeds | 45 | K shots do 2 damage, Bloom Beams 4 |
  | Upgrades | Quick Sprout | 40 | K and L cool down 30% faster |
  | Upgrades | Iron Bark | 30 | 50% longer i-frames after a hit |
  | Supplies | Healing Nectar (carry 3) | 15 | `H` in a fight: +2 hearts |
  | Supplies | Revive Seed (carry 2) | 35 | A knockout blow revives you with 3 hearts instead (automatic) |
  | Blade colors | Classic / Sunset / Frost / Starlight | free / 20 / 20 / 30 | Recolors the leaf-blade (2D and 3D) |

  Supplies you're carrying show next to the coins in fights. Revive Seeds don't work in the cold open's scripted loss.
- **Star-shards:** kept from v2. There are **3 hidden per planet, 12 in total**, tucked into the 2.5D hubs
  and rooms: up high, behind breakable walls, or at the end of an optional ledge. They're tracked per planet
  on the galaxy map and in the credits, and cleared planets can be replayed to find the missing ones.
- **Save:** automatic. It stores cleared levels, skill unlocks, Star-Seeds, coins, collected items and story
  flags (intro seen, cold open done, training done, Corvus revealed, ending seen).
- **HUD:** simple placeholder text and shapes only:
  - Hearts (HP), with the **Bloom Gauge** under them.
  - **J / K / L / Shift / I skill icons**, shown as locked or unlocked. The I box pulses when the gauge is full.
  - The current **quest objective**.
  - The **coin** and **star-shard** counts.

## 9. What the current build (v2) already has
This is what's built today, and how each part fits v3.

| Today | v3 fit |
|---|---|
| `PlayerController2D`: run, jump, coyote time, jump buffer, variable jump, dash with i-frames, knockback | **Reused.** The dash became the `Shift` Flash-Step (afterimages, chase, air hang). |
| `PlayerCombat`: one swing, down-strike pogo, projectile reflect, hitstop, armor clank | **Reworked** into `J` rush / `K` shots / `L` heavy / `I` aura and burst. |
| `Health`, `Hitbox`, `Hurtbox` (armor), `Projectile` (reflect), `Shockwave`, `HitFlash`, `TimeControl.HitStop`, `ArenaCamera.Shake` | **Reuse** as the combat core. Check that `HitFlash` flashes solid white. Armored hurtboxes already suit the Cinder Crab. |
| `Boss` base class and 4 bosses (Toad, Beetle, Crow, Warden) | **Reuse.** Change the reward to Star-Seeds (the controls hints already list the new keys). The Warden gets an `L` crystal-shield phase and an `I` moment. The Crow gets the Corvus reveal intro. |
| `ArenaManager` (intro → fight → win / lose) | **Reuse.** Add a scripted-loss mode for the cold open. |
| `GameFlow`, `SaveData` (`unlockedMoves`, flags), `Levels` catalog, `SceneLoader`, `Sfx` | **Reuse and extend.** Add a `PlayerSkills` wrapper, Star-Seed naming, story flags and a migration for old saves. |
| `InputHelper` | **Extended:** `J` (and click), `K`, `L`, `Shift`, `I` / `U`. |
| `Hud` (IMGUI: hearts, boss bar, banners, toasts, objective, coins, dialogue, menus, fade) | **Extend:** Bloom Gauge, skill icons. |
| `Dialogue`, `TalkNpc`, `PauseMenu`, `TitleScreen`, `GalaxyMap`, `ShipController`, `UpgradeStation`, `EndingSequence` | **Reuse** (menus stay as they are; there's no final menu work yet). |
| 3D planet stages (`ExplorePlayer`, `OrbitCamera`, `PlanetStage`, `QuestPickup`, `Breakable`, `Chime`, `CorePedestal`, `BossGate`, ...) and the `PlanetKit` / `PlanetBuilders` editor code | **Partly reused for 2.5D.** The 3D scenery-building helpers (islands, mushrooms, lava, clouds, crystals, lights) become the backgrounds. The third-person movement (`ExplorePlayer`, `OrbitCamera`) is replaced by the 2D player and a side camera. The quest objects (lanterns, boulders, chimes, pedestals, coins, star-shards) get 2D-collider versions on the gameplay plane. Archive the third-person code instead of deleting it. |
| 3D Galaxy Map and ship | **Kept fully 3D**, unchanged. |
| Editor builders (`BuilderKit`, `ArenaKit`, `GameBuilder`), `DevAutoTest` (`-bbtest`) | **Reuse.** New 2D rooms are built from code the same way, and the auto-test is updated for the new flow. |

## 10. Phased implementation plan

**Phase 1: player kit and the first test room** ✅ built (see the README for where everything lives)
- `PlayerSkills` / UnlockFlags: one saved place to answer "is this move unlocked?", plus a dev key to unlock everything.
- `InputHelper`: WASD + Space + `J` (or click) / `K` / `L` / `Shift` / `I` (or `U`).
- 2D player (see sections 4–6): the `J` 4-hit rush with reflect and pogo, `K` shots and beam, the `L` heavy,
  the `Shift` flash-step with afterimages and chase, and the `I` aura charge and burst.
- Game feel:
  - Hitstop presets (`TimeControl.StopLight/Medium/Heavy`).
  - White hit-flash and knockback on every mob.
  - Air-combo hang.
  - The Bloom Gauge.
- Mobs: a small `Mob` base class (health, contact damage, simple state machine), plus **Spit-Frog** and **Moss Slime**.
- **Test room** scene, built from code: flat ground, a lily pad, a Spit-Frog, a Moss Slime and two dummies
  (one with a shell only `L` breaks).
- HUD: hearts, Bloom Gauge, J/K/L/Shift/I icons, objective text, coins.
- Done when, in the test room: every skill works and is gated by its flag, reflect and pogo work, the gauge
  fills and empties, and the save keeps the unlocks.

**Phase 1.5: level pieces between bosses** (reusable components in `Scripts/Level/`, placed by the builders)
- **Step 1 ✅ built** (in the test course):
  - `AmbushGate`: 2-mob lock-in, with brambles that shoot up on both sides and a camera lock.
  - `BouncyMushroom`: launches the player about 7 units up and refreshes the air dash and air combo. Geysers
    can reuse it.
  - `Smashable`: cracked walls and crystals that only `K` shots or `L` break (`J` clanks off). It can reveal
    a coin stash or a shortcut.
- **Step 2 ✅ built:**
  - `ExitChallenger`: an ambush that only arms after the goal is reached, so it springs on the way back.
  - `PipZone`: PIP's one-line comment at the bottom-left.
  - Plus `LevelGoal`, `LevelExit` and `Coin2D`.
  - The side-view camera can now scroll along long levels and lock for ambushes.
- **Step 3 (next, after a pacing playtest):**
  - Energy rings: a zone that gives a speed boost and +Bloom when you pass through or flash-step through it.
  - Break-the-targets: a 10-second timer with 3 floating crystals that open a door or drop coins.
  - Hidden alcoves with star-shards (`Coin2D` with an id, behind a `Smashable`).
  - Ambient particles per planet: spores, embers, clouds.
  - Reactive NPCs: a hop and a `!` when you dash or fire nearby.
  - Foreshadowing props: a dark feather, a Corvus silhouette.

**Phase 2: the planet structure and Glimmermarsh**
- Reusable 2.5D pieces:
  - A **side camera** that follows the player.
  - A 3D-scenery background kit, reusing the planet builders' shapes.
  - A **hub scene** template with NPCs and a quest trigger.
  - A **room** template with exits, a checkpoint and "clear the mobs to open the door".
  - 2D pickups: quest items, coins and star-shards.
- Glimmermarsh story:
  - Cold-open scripted loss to the Toad (a no-skills arena, then fade).
  - Corvus rescue and the training clearing (unlock `J` and `K`, with a short tutorial).
  - Elder Ribbit hub, 2–3 rooms holding the 3 lanterns, brambles lowering, then the Toad arena.
- Rename Power Core to **Star-Seed** in the catalog, the HUD, PIP's lines and the save (keeping old saves working).

**Phase 3: Cinder-4**
- Rock Nomads hub, where `L` is taught.
- Mobs: **Cinder Crab** (armored front) and **Ember Imp** (fireball drop).
- 2–3 rooms with 3 cracked boulders (`L` only) and lava stepping stones.
- Magma Beetle arena update. The Beetle grants `Shift` and Star-Seed #2.

**Phase 4: Whisper-Ring and the reveal**
- `I` granted on arrival (2 seeds held), with a short tutorial.
- Mobs: **Chime Sprite** (horizontal sound wave) and **Mini-Crow** (swoop and perch).
- Bird Musicians hub, rooms with 3 chimes, then the rainbow bridge.
- Corvus reveal cutscene (cloak off), then the Storm-Crow fight retuned around `Shift` and `I`. Corvus hands over Star-Seed #3.

**Phase 5: finale and story wrap-up**
- 2D pedestal room with Lumen, and the crystal door.
- Hollow Warden rework into a multi-phase fight needing `J`, `K`, `L` (crystal shield), `Shift` and `I`.
- Ending text updated for the Corvus arc.
- Title → **4-slide intro** (placeholder slides) → Galaxy Map.

**Phase 6: cleanup and test**
- Retire or archive the 3D planet code.
- Update the `-bbtest` auto-play bot for the new flow (cold open, rooms, all skills).
- README and controls refresh, then playtest and tune.

Not in scope yet: final menus, UI polish, Blender asset loaders, real art and music.

## 11. Decisions made
- **Keys (latest):** an arcade / DBZ-style **WASD + Space + J / K / L / Shift / I** layout. It replaced the
  short-lived Z/X/C/V layout and the separate left-click "M1" jab; left click still works as `J`.
- **Moves:** still placeholder-simple, but with combo feel: a 4-hit `J` rush, a held-`K` beam, the `L` →
  `Shift` chase, and the held-`I` aura charge.
- **View:** planets are **2.5D**: a 3D-looking world, with the player and NPCs only walking left/right and
  jumping. The **spaceship / Galaxy Map stays fully 3D**.
- **Star-shards:** keep all 12 (3 per planet), hidden in the 2.5D hubs and rooms.
- **Burst (`I`):** hold to charge, tap when full. It always fires at full power (this replaced the earlier
  "V can fire weaker" rule). Partial energy is spent on `K` beams instead (25 each).

- **Cold open:** no retry. When the player hits 0 hearts (or after about 15 seconds), the screen always fades
  to Corvus's rescue, and the player wakes in the training clearing with full hearts. It never shows a game
  over, and it plays only once per save (story flag).
- **`J` and `K`** are both learned in Corvus's training, so the cold open stays move-and-jump only.

## 12. Still open
- **Flight / hover (W/S):** the brief mentions flying "when unlocked". What unlocks it, and when? Until then,
  W jumps and you only hang in the air during air combos and chases.
