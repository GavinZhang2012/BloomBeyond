# Bloom Beyond (dev build)

A level-based space adventure made in Unity 6.7 with **URP**. You fly your ship around a galaxy map, land on
planets, explore them in third person, and fight each planet's boss in a 2D side-view arena (Shovel Knight /
Hollow Knight style). The UI is a placeholder on-screen HUD (IMGUI) until the real UI is designed. The models
are placeholder primitives until the Blender art pass.

The old cozy farming prototype is archived in git: `git checkout farming-prototype`.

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
| J / left click | Swing (smash boulders, ring chimes) | Attack; S + attack in the air = down-strike pogo | |
| Shift | Dash (after beating 1-2) | Dash (after beating 1-2) | |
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
| F3 | Toggle dash (arena) |
| F4 | God mode (arena) |
| F5 | Restart the scene (arena or planet) |
| F6 | Complete the planet's objective (planet) |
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
