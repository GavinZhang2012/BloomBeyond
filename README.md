# Bloom Beyond (dev build)

A level-based space adventure made in Unity 6.7 with **URP**. You fly your ship around a galaxy map, land on
planets, explore them in third person, and fight each planet's boss in a 2D side-view arena (Shovel Knight /
Hollow Knight style). The UI is a placeholder on-screen HUD (IMGUI) until the real UI is designed. The models
are placeholder primitives until the Blender art pass.

The old cozy farming prototype is archived in git: `git checkout farming-prototype`.

## Redesign in progress (v3): Phase 1 built, the rest planned

The design is moving to **snappy 2.5D side-scrolling combat** on every planet: 3D-looking worlds, but you and
the NPCs only walk left and right and jump. The **spaceship's Galaxy Map stays fully 3D**.
The full spec and the phased plan are in [`Docs/GameDesignDocument.md`](Docs/GameDesignDocument.md). In short:
- **Story:** the Hollow Core shattered into 3 **Star-Seeds** (these replace Power Cores). It opens with a cold
  open the player can't win against the Toad. **Corvus**, a cloaked mentor, trains the player, and he turns
  out to be the Storm-Crow.
- **Controls: an arcade / DBZ-style layout (WASD + Space + J / K / L / Shift / I).** Every move is
  unlockable and saved:
  - `J` (or left click) **Rush combo**: tap for 4 quick hits. It reflects shots, Down + J in the air is a pogo,
    and hits in the air make you hang (air combos).
  - `K` **Seed Shot**: hold K (or Down + K) for a **Bloom Beam** that costs 25 energy, goes through enemies and
    clashes with their shots.
  - `L` **Vanish Strike**: heavy knockback, breaks armor, stuns.
  - `Shift` **Flash-Step**: an instant dash with i-frames and 3 afterimages. Right after an L hit, it
    **chases** the enemy into the air.
  - `I` / `U` **Charge Aura** (hold) / **Star-Bloom Burst** (tap when the gauge is full: damage, stun, +1 heart).
- **Planets:** NPC hub → 2–3 short combat rooms with mobs → boss arena. The mobs are Spit-Frog, Moss Slime,
  Cinder Crab, Ember Imp, Chime Sprite and Mini-Crow. The **12 hidden star-shards stay** (3 per planet).
- **Game feel:** hitstop, white hit-flash with knockback, pogo bounce, afterimages, chase-combo, and a Bloom
  Gauge under the hearts.

### Phase 1: built (player kit, mobs, test room)
- **Moves:** J, K, L, Shift and I all work in every 2D scene (`Combat/PlayerCombat.cs`,
  `Combat/PlayerController2D.cs`).
- **Skill unlocks:** `Scripts/Core/PlayerSkills.cs`, saved in the save file. Until Phase 2 adds the story beats,
  J and K are free from the start, L comes after clearing 1-1, Shift after the Magma Beetle, and I with 2 Power Cores.
- **Game feel:** hitstop presets (`TimeControl.StopLight/Medium/Heavy`), white hit-flash and knockback on
  every mob, pogo, air-combo hang, afterimages (`Combat/Afterimage.cs`), chase, and the **Bloom Gauge**
  (`Combat/BloomGauge.cs`).
- **HUD:** hearts, then the gauge (the tick marks 25, one beam's cost), then the J/K/L/Shift/I icons
  (crossed out = locked; I pulses when the gauge is full), objective and coins.
- **Mobs** (`Combat/Mobs/`): a `Mob` base class, the **Spit-Frog**, the **Moss Slime** and a `TrainingDummy`.
  The dummy can have a shell that only L breaks, which is the rule the Cinder Crab will use.
- **Test course:** menu **Bloom Beyond ▸ Open Test Room (all moves)**, then press Play. Every move is unlocked
  there, only for that scene. Keys: R reset, F1 heal, F4 god mode, F7 fill the gauge.
  - **Left to right:** dummies, a slime and a frog, then a **bouncy mushroom** up to a ledge, where a
    **crystal** hides coins.
  - Then a **cracked wall** (K or L), an **ambush gate** (brambles drop, 2 mobs) and the **Star-Seed**.
  - On the way back to the ship, an **exit challenger** (a big Bramble Brute) springs. **PIP** comments along
    the way.
- **Side quest: The Sunken Dojo.**
  - **How to get there:**
    - In the test course, break the mossy boulder at x = 12 with K or L, then press E at the shrine
      doorway.
    - Or use the menu **Bloom Beyond ▸ Open Side Quest: Sunken Dojo**.
  - **What happens:** talk to the Old Bullfrog Hermit (E), then beat the **Mire Phantom** in the sunken
    arena. Losing just resets the fight.
  - **Reward:** **Twin-Petal Charge** (holding I charges 40% faster).
  - **Code:**
    - Saved quest and upgrade flags: `Core/SideQuests.cs`, `Core/PlayerUpgrades.cs`, `Core/StoryFlags.cs`.
    - The boss: `Combat/Bosses/MirePhantom.cs`, `PhantomBody.cs`, `PhantomClone.cs`.
    - The scene: `Editor/SunkenDojoBuilder.cs`.
- **Level pieces** (`Scripts/Level/`): `AmbushGate`, `ExitChallenger`, `BouncyMushroom`, `Smashable`,
  `PipZone`, `LevelGoal`, `LevelExit`, `Coin2D`. They're built from code by the helpers in
  `Editor/TestRoomBuilder.cs`, ready to reuse on the planets.

Everything below describes the **current v2 build**: the 3D planets, galaxy and story are unchanged until Phase 2.
The new keys apply in the boss arenas too.

## Status

The whole game can be played from start to finish: Title → Galaxy Map → 3 worlds + finale → Ending.

| Part | State |
|---|---|
| Title screen (Continue / New Game / Quit), pause menu, save/load | ✅ |
| Galaxy map: fly the ship, land on planets, unlocks, Bloom Station upgrades, PIP story dialogue | ✅ |
| **1-1 Glimmermarsh**: find 3 stolen lanterns → **Marsh-Toad Bandit** | ✅ |
| **1-2 Cinder-4**: smash 3 boulders → **Magma Beetle** (earns the **Dash**) | ✅ |
| **1-3 Whisper-Ring**: ring 3 wind chimes → **Storm-Crow Rival** | ✅ |
| **Finale: The Hollow Core**: place the 3 Power Cores → **Hollow Warden** | ✅ |
| Ending + credits | ✅ |
| Real art, music, UI | later |

Verified with an automated play-through of a development build (see "Testing without playing").

## Opening and playing

1. Open the project in **Unity 6000.7.1f1**. The first time, any missing scene is built from code automatically
   and the Title scene opens.
2. Press **Play** in the **Title** scene (`Scenes/Menus/Title.unity`). Builds start there too.

Menu **Bloom Beyond**:
- **Build Entire Game (missing scenes)**: builds only scenes that don't exist yet.
- **Rebuild Entire Game**: regenerates every scene from code. It asks first, because it overwrites hand edits.
- **Rebuild One Scene ▸ …**: regenerates a single scene.
- **Open Title Scene**, **Delete Save File**, **Show Save Folder**, **Make Windows Dev Build**.

## How the game flows

```
Title ─► Galaxy Map ─► land on a planet ─► do its objective ─► boss gate ─► 2D boss arena
              ▲                                                                   │ win
              └──────────── Power Core, next planet unlocked ◄────────────────────┘
After 1-1, 1-2 and 1-3: the Hollow Core unlocks ─► Hollow Warden ─► Ending ─► keep exploring or title
```

- Each planet has **25 coins** (10 in the finale) and **3 hidden star-shards** (12 in all). Collected ones stay collected.
- **Coins** buy extra hearts at the **Bloom Station** on the galaxy map (25 coins each, up to +3).
- Falling into water, lava or the sky sends you back to the last **checkpoint flower** you touched.
- Cleared planets can be replayed any time to hunt for missing star-shards.

## Controls (edit them in `Scripts/Core/InputHelper.cs`)

| Key | Planet (3D) | Boss arena (2D) | Galaxy map |
|---|---|---|---|
| WASD | Move | A / D move | Fly |
| Mouse | Look around | | |
| Space | Jump (hold = higher) | Jump (hold = higher); **W / Up arrow also jump** | |
| J / left click | Swing (smash boulders, ring chimes) | Rush combo (tap x4); reflects shots; Down + J in the air = pogo | |
| K | | Seed Shot; hold (or Down + K) = Bloom Beam (25 energy) | |
| L | Swing | Vanish Strike: heavy, breaks shells, stuns (after 1-1) | |
| Shift | Dash (after beating 1-2) | Flash-Step; right after an L hit = chase (after beating 1-2) | |
| I / U | | Hold = charge aura; tap when full = Star-Bloom Burst (after 2 cores) | |
| E | Talk / interact | Continue after winning | Land / dock |
| R | | Retry / fight again | |
| Esc | Pause menu | Pause menu | Pause menu |

Menus: W/S or the mouse to choose, E / Enter / Space to pick, Esc to go back.

**Bosses:**
- **Marsh-Toad Bandit (1-1):** hit his glowing bubbles back at him to stun him (double damage).
- **Magma Beetle (1-2):** his shell is armored. Jump over his roll; when he crashes into a wall he's dizzy, so hit him then. Watch for the glowing beams: rocks fall there.
- **Storm-Crow Rival (1-3):** dodge the dark notes and hit the **gold** note back to knock him down. His sung shockwaves are too tall to jump: **dash** through them.
- **Hollow Warden (finale):** uses all three: reflect its orbs, jump its armored slide, dash through its waves.

**Dev keys** (editor and development builds only):

| Key | Effect |
|---|---|
| F1 | Full health (arena) |
| F2 | Boss -3 HP (arena) |
| F3 | All moves on/off for this fight, not saved (arena) |
| F4 | God mode (arena) |
| F5 | Restart the scene (arena or planet) |
| F6 | Complete the planet's objective (planet) |
| F7 | Fill the Bloom Gauge (arena, test room) |
| F10 | Delete the save and restart (arena) |

## Architecture

```
Assets/_BloomBeyond/
  Scripts/  (BloomBeyond.Runtime)
    Core/         GameFlow (persistent: progress, save, input lock, pause), Levels (the level catalog),
                  SaveData, SceneLoader (fades), TimeControl, InputHelper, Sfx, DevAutoTest, DevScreenshots
    Combat/       Health, Hitbox, Hurtbox (armor), Projectile (reflect + homing), Shockwave,
                  PlayerController2D, PlayerCombat, HitFlash, ArenaCamera, ArenaManager, Boss (base class)
    Combat/Bosses MarshToadBandit, MagmaBeetle, StormCrow, HollowWarden
    Explore/      ExplorePlayer, OrbitCamera, PlanetStage (objective + gate), Collectible, TalkNpc,
                  QuestPickup, Breakable, Chime, CorePedestal, BossGate, ShipPad, Hazard, Checkpoint
    Galaxy/       GalaxyMap, ShipController, FollowCamera, PlanetNode, UpgradeStation, Orbiter,
                  TitleScreen, EndingSequence
    Interaction/  IInteractable, IHittable, PlayerInteractor (proximity + E), InfoSign
    World/        AlienIdle, FloatBob
    UI/           Hud (hearts, boss bar, banners, toasts, objective, counters, dialogue box, menus, fade),
                  Dialogue, PauseMenu, WorldLabel
  Editor/   GameBuilder (builds everything, build list, menus), BuilderKit, ArenaKit, PlanetKit,
            Models + ModelsMore, ArenaBuilder (1-1), BossArenas (1-2, 1-3, F), PlanetBuilders, MenuScenes, DevBuild
  Scenes/Menus/    Title, GalaxyMap, Ending
  Scenes/Planets/  Planet_1-1_Glimmermarsh, Planet_1-2_Cinder4, Planet_1-3_WhisperRing, Planet_F_HollowCore
  Scenes/Arenas/   Arena_1-1_MarshToad, Arena_1-2_MagmaBeetle, Arena_1-3_StormCrow, Arena_F_HollowWarden
```

**Adding a level:** add an entry to `Levels.All` (`Scripts/Core/Levels.cs`), write a planet builder and a boss
arena builder, add both to `GameBuilder.Scenes`, and add a `PlanetNode` for it in `MenuScenes.BuildGalaxy`.

How a hit works:
1. A `Hitbox`, which belongs to a team, overlaps a `Hurtbox` on the other team.
2. If the `Hurtbox` is armored, the hit is blocked (a clank) unless it's a reflected shot.
3. Otherwise it passes the hit to its `Health`, which takes the damage, starts its i-frames and fires `Damaged`.
4. The player, the boss and the HUD each react to that event.

Physics layers: Ground, Platform (one-way platforms), Player, Enemy.

## Testing without playing

Run a development build with `-bbtest <folder>`. A bot plays the whole game: title, new game, the galaxy map,
then for each level the planet (objective forced complete, walks to the boss gate) and the boss fight (god mode,
reflects shots, forces phase 2, wins), then the ending. It saves screenshots and a `summary.txt` with any errors
to the folder, then quits. Note: it starts a new game, so it overwrites your save file.

`-bbshots <folder>` runs the older, shorter Arena 1-1 test.
