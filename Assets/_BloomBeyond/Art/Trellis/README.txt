TRELLIS models (AI image-to-3D) for Bloom Beyond
================================================

CHARACTERS (start with the hero)
 1. Make the character on the TRELLIS demo (front-view T-pose image, high mesh simplification, 1024 texture).
 2. Save the .glb here as  Characters/Hero.glb   (other characters: Characters/<Name>.glb)
 3. Unity menu: Bloom Beyond > TRELLIS > Export Characters for Mixamo
    -> makes  TrellisExport/Hero_for_Mixamo.zip  next to the Assets folder.
 4. mixamo.com > Upload Character > that zip > place the markers > Download:
    Format "FBX for Unity (.fbx)", Skin "With Skin", Pose "T-pose".
 5. Save the download here as  Characters/Rigged/Hero.fbx
    -> Unity makes Resources/Characters/Trellis/Hero.prefab and the game uses it for the hero.
    (Delete that prefab to go back to the old X Bot hero.)

 NAMES THE GAME KNOWS (name the .glb and the Mixamo .fbx exactly this):
   Hero, Corvus, Brakka, Lumen, Obsidian
   Any other villager or NPC: its in-game name without spaces (e.g. "Old Moss" -> OldMoss).
   A TRELLIS body keeps its own head, armor, wings and cape; weapons (Brakka's hammer,
   Corvus' staff) are still added by the game.

PICKUPS
 Save each .glb in Pickups/ named after what it replaces:
   coin, star_shard, lantern, power_core, firefly_jar, lost_music_note, piece_of_star_coal
 -> Unity makes Resources/Trellis/<name>.prefab and every pickup of that kind uses it.
 (Delete the prefab to go back to the built-in look.)

Budgets for integrated graphics: hero under 30,000 triangles, pickups under 4,000.
The import log warns if a model is over.
