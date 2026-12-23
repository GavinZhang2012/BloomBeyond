# Bloom Beyond: Game Design Document (v2, platformer pivot)

> The cozy farming / cross-breeding design (v1) is archived in git under the tag `farming-prototype`.

## 1. Overview
- **Genre:** Level-based 3D space exploration (Super Mario Galaxy-like) with 2D side-view boss fights
  (Shovel Knight / Hollow Knight-like).
- **Engine:** Unity 6.7, URP. Stylized and clean, not realistic. Placeholder primitives for now; Blender models later.
- **Platform:** PC.

## 2. Core loop
1. **Fly and select a level:** pilot the ship around a compact galaxy map. Each planet is a level (World 1-1, 1-2, 1-3...).
2. **Explore and interact (planet stage, third-person):** walk and jump, talk to aliens, collect coins and
   star-shards, and complete a quick objective.
3. **2D battle arena:** meeting the planet's boss switches to a side-view arena.
4. **Clear and unlock:** beat the boss, earn the planet's Power Core, and unlock the next planet plus upgrades and moves.

## 3. Levels

| Level | World | Vibe | Aliens | 2D boss | Reward |
|---|---|---|---|---|---|
| 1-1 | Glimmermarsh (swamp) | Glowing swamp, lily pads, lanterns | Frog merchants whose glowing lanterns were stolen | **Marsh-Toad Bandit**: hops across lily pads, spits glowing bubbles you can hit back | Power Core #1, unlocks 1-2 |
| 1-2 | Cinder-4 (volcanic / desert) | Hot canyons, glowing lava rock | Slow-talking rock nomads who need a blocked canyon cleared | **Magma Beetle**: rolls across the arena; jump its charge, hit its glowing tail when it's dizzy | Power Core #2, unlocks 1-3 |
| 1-3 | Whisper-Ring (cloud world) | Floating islands high in the clouds | Bird-like artists who talk in musical chimes | **Storm-Crow Rival**: swoops down and drops musical shockwaves you must dash through | Power Core #3, unlocks the finale |
| F | The Hollow Core (finale) | A dark crystal chamber at the sector's heart | Lumen, the last Snow Moth | **Hollow Warden**: all three mechanics: reflectable orbs, an armored slide to jump, shockwaves to dash | The Ending |

**Planet objectives** (each opens the boss gate):
- 1-1: find the **3 stolen lanterns** (lily pads to the west isle, a giant-glowshroom climb, rock steps by the den).
- 1-2: smash the **3 cracked boulders** blocking the canyon (3 hits each), crossing lava on stepping stones.
- 1-3: ring the **3 great wind chimes** on the east, west and north cloud islands; a rainbow bridge then leads to the nest.
- F: place the **3 Power Cores** on their pedestals (one on the floor, two up crystal steps).

More levels come later (idea: a second sector starting with the Frostveil ice moon and the Snow Moths).

**Game structure:** Title → Galaxy Map (fly between planets; Bloom Station sells heart upgrades) → planet stage →
boss arena → back to the galaxy with a Power Core and the next planet unlocked. After three cores the Hollow Core
unlocks; beating the Hollow Warden plays the Ending, after which the player can keep exploring for star-shards.
PIP, the ship's AI, narrates the story on the galaxy map and on each landing.

## 4. 2D combat (prototype rules)
- **Controls (simple for now):**
  - A/D move.
  - Space jump: hold for higher, with coyote time and a jump buffer.
  - J / click attack. S + attack in the air is a down-strike that pogos off what you hit.
  - Shift dash, unlocked for Level 1-3.
- **Player:** 5 hearts. A hit causes knockback, 1 s of i-frames and a short hit-stop.
- **Reflecting:** some enemy shots can be hit back, and they then hurt their owner.
- **Bosses:** every attack is telegraphed. Each boss has a second phase at 50% HP (faster, more projectiles)
  and a stun window that rewards the player for using the level's mechanic.
- **Marsh-Toad Bandit (12 HP):**
  - Hop: he crouches first, then jumps in an arc to another lily pad.
  - Spit: his throat sac swells, then a bubble arcs toward the player.
  - A reflected bubble stuns him for 3 s (2.4 s in phase 2), and during the stun sword hits do double damage.
  - Touching him hurts.
- **Magma Beetle (12 HP):** armored shell (hits clank off). Revs up, then rolls wall to wall; jump over it.
  When it crashes into a wall it's dizzy and its tail glows: that's the window to hit it. It also makes rocks
  fall, with glowing beams marking where. Phase 2: two rolls in a row and more rocks.
- **Storm-Crow Rival (14 HP):** flies above the arena. Note volleys: dark notes to dodge, then a gold note to
  hit back, which knocks him to the ground (double damage). Swoops low across the arena. Perches and sings
  shockwaves too tall to jump: dash through them (the dash gives i-frames). Phase 2: faster, more notes.
- **Hollow Warden (18 HP):** hovers and fires reflectable orbs (a reflect stuns it); slides along the floor
  armored (jump it, it's dazed after hitting the wall); slams down, sending two shockwaves to dash through.
  Phase 2: random order and slide-into-slam combos.

## 5. Progression
- **Power Cores:** one per main level; each unlocks the next planet, and all three unlock the finale.
- **Moves:** the **dash**, earned by beating the Magma Beetle (1-2), in time for 1-3. More moves later.
- **Coins:** 25 per planet (10 in the finale). Spend 25 at the Bloom Station for +1 heart (up to 8 hearts).
- **Star-shards:** 3 hidden per planet, 12 in total, tracked per planet on the galaxy map and in the credits.
- **Save:** automatic, on every scene change (cleared levels, moves, coins, collected items, upgrades, story flags).

## 6. Build status
- ✅ The full game is playable from title to ending: galaxy map, 4 planet stages, 4 boss fights, ending.
- ✅ Verified with an automated play-through of a development build (`-bbtest`): every scene loads, every
  boss gate leads to the right arena, every boss can be beaten, and progress saves, with no errors logged.
- ⏭️ Next: playtesting and tuning by hand, then the Blender art pass, music and the real UI.
