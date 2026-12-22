# Bloom Beyond: MVP Vertical Slice

A cozy space-botany game made in Unity 6 with **HDRP** (High Definition Render Pipeline). This folder is a complete Unity project
for the first prototype: a greenhouse room with 3 planter pots, a first-person player,
E-key interaction, a Seed Shop and a Trade Terminal.

## First-time setup

1. Install **Unity Hub** (https://unity.com/download) and sign in. A free Personal licence is fine.
2. In Hub, open **Installs → Install Editor** and pick the latest **Unity 6 LTS** (6000.x).
   Optional modules: *Windows Build Support (IL2CPP)*. Skip the rest for now.
3. In Hub, open **Projects → Add → Add project from disk** and choose this `BloomBeyond` folder.
4. If Hub says the editor version is missing, pick your installed Unity 6 version from the dropdown
   and click **Continue** if it warns about changing versions.
5. The first open takes a while (HDRP compiles a lot of shaders). Then an editor script **builds the
   whole greenhouse scene automatically**. Watch for
   `[Bloom Beyond] Greenhouse_MVP scene is ready (HDRP). Press Play!` in the Console.
   If the **HDRP Wizard** window pops up, click **Fix All**. It's safe and fixes any missing project settings.
6. Press **Play** (the ▶ button at the top).

You can rebuild the scene any time with the top menu **Bloom Beyond → Build MVP Greenhouse Scene**.
Your PlantData assets are kept; the scene, plant models and materials are regenerated.

## Controls

| Key | Action |
|---|---|
| WASD / arrows | Move |
| Mouse | Look |
| Shift | Sprint |
| **E** | Interact (plant / water / harvest / buy / sell) |
| Scroll, Q, or 1-9 | Choose which seed is selected |
| Esc | Free the mouse cursor (click to grab it again) |

## How to play the slice

1. You start with **3 Glow-Moss seeds** and 25 credits.
2. Walk to the **DIM LAMP** pot (left), press E to plant, then E twice more to water it (Glow-Moss likes 2 drops).
3. The label above the pot shows progress. **Ideal x2** means both needs match exactly: it grows 2x
   faster, sparkles, and may drop a bonus seed. **Paused** means a need is 2 steps off. The plant never dies.
4. Harvest with E, then sell at the **Trade Terminal** (right wall).
5. Buy **Drift-Petal** (NORMAL lamp, 3 drops) or **Ember-Chili** (BRIGHT lamp, 1 drop) at the **Seed Shop** (left wall).
6. Behind you is the locked **Cross-Breeder Table**, coming next.

## Project layout

```
Assets/_BloomBeyond/
  Scripts/                  (BloomBeyond.Runtime assembly)
    Core/InputHelper.cs            works with old OR new Unity input system
    Data/PlantEnums.cs             Element, Shape, LightLevel, WaterLevel
    Data/PlantData.cs              ScriptableObject "recipe card" per plant
    Farming/PlanterPot.cs          growth, water, light, harvest, E-key behavior
    Farming/FloatBob.cs            floating Drift-Petal bloom
    Interaction/IInteractable.cs   contract for anything you can press E on
    Interaction/PlayerInteractor.cs camera raycast + E key
    Interaction/InfoSign.cs        simple message interactable
    Player/FirstPersonController.cs
    Player/PlayerInventory.cs      seeds, harvest, Seed-Dex discoveries
    Player/PlayerProgress.cs       credits, Gardener XP & level
    Trading/SeedShop.cs
    Trading/TradeTerminal.cs       GetSellPrice() is where alien multipliers will go
    UI/Hud.cs                      prototype HUD (IMGUI)
    UI/WorldLabel.cs               floating sign text (drawn by the HUD)
  Editor/MvpSceneBuilder.cs        builds the scene, models, materials, HDRP asset, lights, sky & post FX
  Data/Plants/                     GlowMoss / DriftPetal / EmberChili .asset files (generated)
  Scenes/Greenhouse_MVP.unity      (generated)
Docs/GameDesignDocument.md
```

## Tweaking

Everything is meant to be edited in the **Inspector**:
- Click a plant in `Data/Plants` to change growth time, value, needs, or seed price.
- Click a pot in the scene (Hierarchy → Pots) to change its lamp level. The lamp recolors instantly.
  Right-click the PlanterPot component header for **Debug** buttons (plant, water, instantly grow, harvest).
- Click **Player** to change walk speed, starting credits, starting seeds, or the seed catalog.

## HDRP lighting cheat-sheet

HDRP uses real-world light units, so the numbers look huge compared with Godot or URP:

| Light | Unit | Values used here |
|---|---|---|
| Directional (starlight) | lux | 4 (bright moonlight) |
| Point (lanterns, screens) | lumens | 2500 / 350 (a home bulb is ~800) |
| Spot (grow lamps) | lumens | Dim 400, Normal 1800, Bright 6000 (set on each PlanterPot) |

Sky, auto-exposure, bloom and tonemapping live in the **Global Volume** object in the scene
(Godot's WorldEnvironment). Glowing materials use *Emission Exposure Weight = 0*, so they always glow
the same amount however the exposure adapts.

## Troubleshooting

- **Everything is pink, or the Console says HDRP is not active:** open *Window → Rendering → HDRP Wizard*,
  click **Fix All**, then run *Bloom Beyond → Build MVP Greenhouse Scene* again.
- **HDRP package error on first open:** go to *Window → Package Manager*, select *High Definition RP*, and click
  *Update* or *Install* to get the version that matches your editor.
- **Scene is too dark or too bright:** select *Global Volume* and adjust *Exposure → Compensation* (+1 is twice as bright).
- **WASD does nothing:** *Edit → Project Settings → Player → Active Input Handling* → set it to **Both**
  (Unity restarts), or install the *Input System* package. The code supports either.
- **Metal looks flat:** *Window → Rendering → Lighting → Generate Lighting* once, or add a Reflection Probe in the room.
