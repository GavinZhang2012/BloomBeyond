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
2. **Cold open (Glimmermarsh):** the player arrives with **no combat moves** (only Move and Jump). They run
   straight into the Marsh-Toad Bandit, are beaten within 10–15 seconds, and the screen fades to black. This
   loss is scripted and can't be avoided.
3. **Rescue and training:** a cloaked figure (Corvus) scares the Toad off and carries the player to safety in
   the Glimmermarsh training clearing. He teaches the **`J` Rush Combo** (with Reflect) and the **`K` Seed Shot**, then sends the player to
   reclaim the Star-Seeds "for safekeeping".
4. **Progression:** the player clears Glimmermarsh (Marsh-Toad Bandit, Star-Seed #1) and Cinder-4 (Magma
   Beetle, Star-Seed #2).
5. **The reveal (Whisper-Ring):** in the Storm-Crow's arena, Corvus throws off his cloak: he *is* the
   Storm-Crow Rival. He admits he couldn't beat the other two bosses alone, so he only ever taught the player
   the basics. What he never expected is that the player would earn the **`Shift` Flash-Step** from the Magma Beetle
   and the **`I` Charge Aura / Star-Bloom Burst** from the Star-Seeds, and those two skills are how the player beats him.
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
| `I` (or `U`) | Hold: **Charge Aura** (fills the Bloom Gauge). Tap when full: **Star-Bloom Burst** |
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
| **Flash-Step** | `Shift` | Defeating the Magma Beetle (end of Cinder-4) | An almost instant dash (about 3 units in 0.09 s) with **i-frames** and **3 glowing afterimages**. It goes through sound waves and attacks, which is crucial against Corvus / Storm-Crow. |
| **Charge Aura / Star-Bloom Burst** | `I` (or `U`) | Holding 2 Star-Seeds (on entering Whisper-Ring) | **Hold** to charge: a golden aura appears and the gauge fills (about 2.5 s from empty), but you can't move. **Tap when the gauge is full**: a ring of petals that damages and stuns everything nearby (3 damage) and restores 1 heart. |

**Combos (kept simple for the placeholder stage):**
- **Rush chain:** `J` `J` `J` `J`. Getting hit, or waiting too long, resets it.
- **Cancels:** during a rush you can cancel straight into `L`, `K` or `I`. `Shift` works at any time.
- **Chase-combo:** `L` knocks the enemy away, then `Shift` zips you next to it in mid-air, where you hang for a
  moment. Then `J` `J` `J` lands an air combo (up to 4 air hits per jump or chase).
- Later: launchers, juggles, a combo counter and flight.

**Unlock timeline:**
```
Cold open      Move, Jump only
Training       + J Rush Combo (Reflect, Pogo), + K Seed Shot
Cinder-4 start + L Vanish Strike
Beetle beaten  + Shift Flash-Step          (Star-Seed #2)
Whisper-Ring   + I Charge Aura / Burst     (2 Star-Seeds held)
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
- **Reward:** the **`Shift` Flash-Step** and **Star-Seed #2**. Whisper-Ring unlocks, and having 2 seeds grants
  `I` (Charge Aura / Burst) on arrival.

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

## 8. Progression and HUD
- **Star-Seeds** (renamed from v2's "Power Cores"): one per world. Each unlocks the next planet, two grant
  `I` (Charge Aura / Burst), and all three open the finale.
- **Coins:** kept from v2 and shown on the HUD. They're spent at the Bloom Station on the galaxy map.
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
