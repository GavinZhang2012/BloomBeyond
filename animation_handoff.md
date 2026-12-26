# Animation fixes for the cutscene / animation chat

The user says cutscene and NPC animations "look really weird": **the wrong move plays**, and they look **stiff or robotic**.
These are the likely causes, found by reading the code (nothing was changed). File:line references are as of 2026-12-26.

## Cutscenes (Scripts/Cutscenes/CinematicFactory.cs)

1. **Poses are cut off partway through.** `Pose()` (around line 320) clamps each clip to the beat window (`Math.Min(end - start, clip.length)`), then eases out 0.25 s early, back to the gameplay pose.
   - The victory pose is `PowerUp.fbx`: frames 3–39, about 1.2 s. It plays in a 0.95 s window (line 144: 0.85→1.8), so the power-up never finishes.
   - The rival "cocky" pose is `Taunt.fbx`: frames 0–49, about 1.6 s. It plays in a 1.0 s window (line 163: 1.3→2.3), so it is cut mid-taunt.
   - Fix: lengthen the beats to the clip lengths, set the clip's `timeScale` so it fits the window, or hold the last frame (`postExtrapolationMode = Hold`) instead of easing out.
2. **The "square up" pose is just the looping fight idle** (`FightIdle.fbx`, a 224-frame loop). It plays for 0.9 s and 1.5 s (lines 136 and 154), which reads as standing there rather than a move.
   - Fix: use a real one-shot clip. `Taunt`, `PowerUp` or a short `JabCross` wind-up from `Art/Characters/Mixamo` would all work.
3. **Only the hero is animated in cutscenes.** The boss or rival in frame has no pose track, so it stands frozen while the camera cuts around it. That's the stiff look.
   - Fix: add a pose track for the target too, for example `ReceiveUppercut`, `Dying` or `Dizzy` on defeat, and `Taunt` on intros.

7. **DONE (2026-12-26): intro.mp4's energy rings "teleporting".** Fixed by the TRELLIS / Ending chat with the user's OK.
   - New `ring_orbits()` in `intro_build.py` keeps each ring 52°/64° off the camera line and precesses it (quaternions), so it never goes edge-on.
   - intro.blend was rebuilt and intro.mp4 re-rendered with headless Blender. The old copies are in that chat's scratchpad.
   - The original diagnosis follows:
   - `Blender/cutscenes/intro_build.py:217-222` spins each ring by keying `rotation_euler.z` (+160° and +200°). The Euler order is XYZ, so Z is applied last, around the world axis.
   - Because of that, the tilted rings swing around the core instead of turning in their own plane. Meanwhile the camera (lines 361-363) orbits from x=+1.5 to x=−7.5. Each ring keeps passing edge-on to the camera: it collapses to a bright line, then snaps open on the other side within 2–3 frames. That's the "teleport". The frames themselves are continuous; there are no dropped frames.
   - Fix: keep the rings facing the camera and let them precess gently. Parent each ring to an empty that turns slowly (around 40–60° total, not 160–200°), and keep the ring normal within ~50° of the camera direction for the whole shot so it never goes edge-on. Or key the spin on the ring's own local axis (a torus spinning in its own plane looks still, so add a small wobble instead). Then re-render to `Assets/StreamingAssets/Cutscenes/intro.mp4`.

## NPCs and villagers (Scripts/Combat/Rigs/FolkToon.cs, Editor/CharacterAnimators.cs)

4. **Cheer, Point and Bow all play the same clip.** In `StateFor()` (around line 340) all three go to `"Wave"`. In the fighter map (around line 326) all three go to `"Taunt"`.
   - So in the Ending, fighter-type friends "cheer" with a mocking taunt.
   - Fix: give each its own state, using `PowerUp` or `Wave` for Cheer and `Talk` for Point. Never use `Taunt` for celebrations.
5. **"Dance" is the Wave clip at 1.5× speed.** See `CharacterAnimators.cs:180`. The Ending's credits party (`EndingSequence.cs:109`) is everyone frantically waving.
   - Fix: use a real dance-like clip, such as `Spin360` or `Cartwheel` mixed with `Wave`, or a new Mixamo dance.
6. **Talk NPCs never play their talk animation.** `Scripts/Explore/TalkNpc.cs` starts the dialogue but never calls the rig's `Play(FolkAct.Talk)`. `QuestGiver.cs:78` does call it, so quest NPCs gesture and plain NPCs don't.
   - The turn to face you is also a hard `RotateTowards` at 360°/s (line ~51), which snaps.
   - Fix: call `GetComponentInChildren<FolkRig>()?.Play(FolkAct.Talk, …)` while the dialogue is open, and slerp the turn with easing, at about 0.3 s.

## Status (2026-12-26): items 4–6 done by the TRELLIS / Ending chat. Items 1–3 (cutscenes) are still open.
- **4 and 5:** `CharacterAnimators.cs` (BuildVersion 3, so the animators rebuild themselves on the next compile) adds two things to FolkAnimator and FighterAnimator:
  - a real `Cheer` state using PowerUp;
  - a looping `Dance` routine: a mirrored wave, then a PowerUp flex (`Dance Flex`), then a wave (`Dance Wave`), all at natural speed.
  - `FolkToon` mapping: Cheer goes to `Cheer`. For villagers, Point and Bow go to `Wave`. For fighters they go to `Talk`. `Taunt` is no longer used for celebrations.
  - Long holds (dances) now last their full time instead of being cut at 2.2 s.
  - If a controller is missing a state, it falls back to Wave rather than logging an error.
- **6:** Wandering villagers already gestured while talking (`NpcLife` holds Talk during dialogue). The real bug: `TalkNpc` forced their rotation back every frame, fighting `NpcLife`'s walking turns, so they walked sideways.
  - `TalkNpc` now leaves facing to `NpcLife` when one is present.
  - Otherwise it eases the turn (about 0.3 s) and holds the rig's Talk gesture while the dialogue is open.
- No Bow clip exists, so Bow shares Wave (villagers) or Talk (fighters). Add a Mixamo bow for a unique one.

## Check after fixing
- Watch the full Mixamo clip play out in each cutscene beat, with no pop back to idle mid-move.
- Cheer, Point, Bow, Talk and Dance should each look different, and the Ending party should look like a party.
- Plain villagers should gesture while talking and turn smoothly.
