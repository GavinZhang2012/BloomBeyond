# Bloom Beyond (dev build: all features, placeholder UI)

A cozy space-botany game made in Unity 6.7 with **HDRP**. Every system from the GDD is in. The UI is a
temporary on-screen debug HUD (IMGUI) until the real UI is designed.

## Opening the project

1. In Unity Hub, add this `BloomBeyond` folder and open it with **Unity 6000.7.1f1**.
2. The first time, the editor builds `Scenes/BloomBeyond_Main.unity` automatically. Watch the Console for
   `[Bloom Beyond] BloomBeyond_Main scene is ready (HDRP). Press Play!`
3. Open that scene (**Bloom Beyond → Open Game Scene**) and press **Play**.

Top menu **Bloom Beyond**:
- **Build Game Scene**: regenerates the scene, models and materials, and keeps your data assets.
- **Reset Game Data and Rebuild**: also recreates every Plant, Planet and Upgrade asset from the builder code.
- **Delete Save File** / **Show Save Folder**.

You can also build from the command line:
`Unity.exe -batchmode -quit -projectPath <path> -executeMethod BloomBeyond.EditorTools.GameSceneBuilder.BuildBatch`

## Controls

| Key | Action |
|---|---|
| WASD / Mouse / Shift | Move / look / sprint |
| Space | Jump (planets have different gravity) |
| **E** | Interact |
| Scroll / Q / 1-9 | Choose a seed. *While looking at a terminal or stall, scroll / Q browses its options.* |
| R | Choose a harvest item (what you sell, deliver or put in the Cross-Breeder) |
| Tab | Journal: Seed-Dex, friendships, today's requests, ship and controls |
| F5 / F9 | Save / load (it also autosaves every 60 s, after each trip, and when you quit) |
| Esc | Free the mouse |

**Dev keys** (editor and development builds only): F2 +500 credits, F3 +1 level, F4 grow all pots,
F6 +1 Leaf with every planet, F7 skip to the next day, F8 +3 of every seed, F10 delete the save and restart.

## What's in the game

- **Ship greenhouse**: 3 pots (Dim, Normal and Bright lamps; press E on the lamp switch to change one),
  plus 2 Biodome Wings of 3 pots each that you can buy. Also on board: the Seed Dispenser, Ship Exchange
  (quick-sell at 60%), Upgrade Terminal, Star Map, Mailbox and Cross-Breeder.
- **Plants**: 4 base plants, 12 hybrids and the Star-Seed. Each plant has an element (Glow, Ember, Mist or
  Frost) and a shape (Moss, Fruit, Flower or Mushroom). Match its light and water needs for an Ideal x2 boost.
  The Golden and Prismatic mutations are worth 3x and 6x.
- **Cross-Breeder** (from Gardener Lv 3): the child takes the element of one parent and the shape of the other.
  Unknown results show as ???.
- **Planets** (one scene, far apart; travel fades out and in):

  | Planet | Species | Notes |
  |---|---|---|
  | Glimmermarsh | Glimmer Frogs | low gravity |
  | Cinder-4 | Cinder Nomads | needs Thrusters Mk1 |
  | Whisper-Ring | Chime Birds | cloud islands; needs Thrusters Mk2 |
  | Frostveil | Snow Moths | needs the Cryo-Hull |

  Each planet has a merchant (native plants sell for 0.5x, off-world 1x, its craving 2x), a seed stall,
  a daily request board (3x), a barter basket, an elder to talk to, and a festival every few days.
- **Friendship**: 5 Leaf levels per planet, with a discount, breeding hints, exclusive decor and rare seeds,
  then a plushie and care packages in the mail.
- **Ending**: reach Leaf 4 everywhere. That unlocks the celestial Cross-Breeder slots: put in one plant of
  each element to make the Star-Seed, then plant it on the pedestal in the **Hollow Core** to start the
  Great Galactic Bloom. Afterwards a Community Hub market opens there.
- **Upgrades and decor**: 13 upgrades, more than 20 decorations, and tools from barters (Golden Can,
  Soil Scanner, Pollen Brush).

Save file: `%USERPROFILE%\AppData\LocalLow\<company>\BloomBeyond\bloombeyond_save.json`
(use **Show Save Folder** to open it).

## Project layout

```
Assets/_BloomBeyond/
  Scripts/  (runtime)  Core, Data, Save, Player, Interaction, Farming, Breeding, Ship, Trading, World, UI
  Editor/GameSceneBuilder*.cs   builds data, models, ship, planets, player and systems
  Data/                          generated Plant / Planet / Upgrade assets + GameDatabase (edit in the Inspector)
  Scenes/BloomBeyond_Main.unity  generated
Docs/GameDesignDocument.md
```

## HDRP notes

Lights use real-world units: lux for the sun, which ranges from 4 on the ship to 8000 on Cinder-4, and lumens
for lamps. Each area has its own local Volume with its own sky, exposure and post effects. On weak GPUs, lower
the quality in *Edit → Project Settings → Quality*.
