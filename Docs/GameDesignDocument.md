# Bloom Beyond: Game Design Document

## 1. Game Overview
- **Title:** Bloom Beyond
- **Genre:** Cozy Space Exploration, Farming / Botany, Cross-Breeding, and Alien Trading.
- **Core Vibe:** Relaxing, wonder-filled, zero combat, non-punishing ("Stardew Valley meets Space").
- **Player Role:** An intergalactic botanist piloting a solar-powered greenhouse ship.
- **Visual Style:** Authentic, grounded 3D realism (PBR materials, realistic glass biodomes, brushed metal ship interiors, matte terracotta pots, warm interior lamp lighting contrasted with deep indigo/purple outer space, subtle bloom on glowing alien plants).
- **Engine & Setup:** Unity 6 (installed: 6.7), **HDRP** (High Definition Render Pipeline) for maximum visual fidelity on PC, C#, Shader Graph, ScriptableObjects for data.
- **Developer background:** Coming from Godot (Nodes/Scenes, GDScript, Resources/Area3D). Unity explanations can compare to Godot equivalents.

## 2. Core Gameplay Loop
1. **Explore & Harvest:** Fly to alien planets, meet locals, buy/trade/discover native seeds.
2. **Grow & Care:** Plant seeds in biodome pots, match simple Light and Water needs.
3. **Cross-Breed:** Once unlocked, splice two grown plants at the Cross-Breeder Table for rare hybrids and mutations.
4. **Sell & Trade:** Sell for credits, or trade exotic off-world plants to aliens for high multipliers, rare seeds, tools, or decor.
5. **Level Up & Upgrade:** Gardener XP + Credits → expand the greenhouse, automate watering/lighting, reach harsher planets, build friendship.

## 3. Planets & Alien Cultures
- **Glimmermarsh (Swamp):** Friendly amphibious frog-like merchants who love shiny things. Native seed: **Glow-Moss** (dim light, low gravity, fast starter cash). Craves: warm/spicy Ember plants.
- **Cinder-4 (Volcanic/Desert):** Rock-shelled, slow-talking nomads in giant canyons. Native seed: **Ember-Chili** (high heat, high value). Craves: juicy, water-heavy Mist/swamp plants.
- **Whisper-Ring (Floating Clouds):** Bird-like artists communicating in musical chimes. Native seed: **Drift-Petal** (floats while growing, needs misting). Craves: rare cross-bred flowers.
- **Later:** Frost/Ice Moons etc. via ship upgrades.

## 4. Farming System
- Two visual needs shown above the pot:
  - **Light:** Dim (Moon), Normal (Sun), Bright (Star).
  - **Water:** Dry (1 droplet), Normal (2), Soaked (3).
- **Non-Punishing Rule:** Plants NEVER die. They pause until needs are met.
- **Bonus Growth:** Exact ideal climate → sparkle, 2x growth, chance of bonus seeds.

## 5. Cross-Breeding ("Element + Shape" rule)
- **Element** (from biome): Glow, Ember, Mist, Frost.
- **Shape** (plant type): Moss/Vine, Berry/Fruit, Flower/Petal, Mushroom/Spore.
- Cross-Breeder Table (Plant A + Plant B → Output): A's Element + B's Shape, or vice versa.
  - Glow-Moss + Ember-Chili = Ember-Moss OR Glow-Chili.
  - Ember-Chili + Drift-Petal = Steam-Blossom OR Cloud-Berry.
- 4 Elements x 4 Shapes = 16 plants, expandable.
- **Seed-Dex:** Logs discoveries, fills silhouettes, discovery chime, notes which aliens pay double.
- **Rare Mutations:** Golden / Prismatic chance scales with Gardener Level (e.g. 5% → 15%). Breed-only.

## 6. Alien Trading, Pricing & Reputation
- **Multipliers on Base Value:** Native 0.5x · Normal off-world 1.0x · Craved element 2.0x · Daily/Weekly request 3.0x.
- **Bartering:** Seed swaps; exclusive decor & tools only via trading rare plants.
- **5-Leaf Friendship per planet:**
  1. Stranger: standard prices, basic native seeds.
  2. Regular: 10% seed discount.
  3. Trusted Botanist: secret cross-breeding hints.
  4. Honored Guest: exclusive decor + high-tier rare seeds.
  5. Best Friend: periodic care packages to the ship mailbox + alien plushie for the dashboard.
- **Festival Days:** e.g. Glimmermarsh Lantern Night; themed plants pay extra, double friendship.

## 7. Progression & Upgrades
- **Gardener Level (XP):** Auto-Waterers, Smart Lights, Cross-Breeder Table, higher mutation odds.
- **Ship Upgrades (Credits):** Extra Biodome Wings (more pots + climate zones), Thrusters & Hull (distant planets), Decor (lanterns, rugs, alien pets, hull paint).

## 8. Ending: "The Great Galactic Bloom"
- **The Hollow Core / Solis-Zero:** Lifeless gray moon at the galaxy's center, once a shared garden.
- **Win condition:** Leaf 4+ with every planet and breed **The Star-Seed** (all biome elements).
- **Finale:** Plant it at a stone pedestal; timelapse of roots, mist rivers, glowing moss, floating petals, ember-trees.
- **Cutscene:** Every befriended species arrives (frogs hang lanterns, nomads bring tea, birds play chimes) with friendship-based thank-yous.
- **Post-game:** Golden Trophy Pot; Hollow Core becomes a Community Hub; keep completing the Seed-Dex and Prismatics.

## 9. MVP Plan (status)
1. ✅ Greenhouse room with 3 planter pots + first-person controller.
2. ✅ PlantData ScriptableObject (Name, Element, Shape, Light/Water needs, Growth Time, Base Value, Seed Price, XP).
3. ✅ E-key interaction: plant, water, grow (scales up), harvest.
4. ✅ Trade terminal converts harvest to credits (+ Seed Shop to close the loop).

## Next up (suggested order)
- Cross-Breeder Table (Element + Shape hybrids, Seed-Dex UI).
- Proper UI (UI Toolkit) with Moon/Sun/Star + droplet icons above pots.
- Save/load (JSON) so plants keep growing state between sessions.
- Star map + first planet scene (Glimmermarsh) with an alien trader and pricing multipliers.
