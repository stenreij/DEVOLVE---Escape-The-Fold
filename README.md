# DEVOLVE: Escape the Fold

![DEVOLVE cover](Docs/cover.webp)

**[Play for free on itch.io](https://stenkap0113.itch.io/devolve-escape-the-fold)**

In this 2D origami puzzle game, you fold from dragon to bird, butterfly and finally a small paper fold. Each transformation leaves a fragment behind. Place those fragments on pressure plates to open doors, then slip through passages that only a smaller form can enter. Every fold is irreversible: *less is more*.

Made in Unity 6 (6000.0.49f1) for a one-day game jam with the theme **Less is More**. The game has a tutorial and three puzzle levels. Game and level names are in English; instructions are in Dutch. Keyboard controls are listed below.

Generative AI helped create and refine code, graphics, text and background music. The puzzle design, integration, editing and release were completed for the jam.

A small, top-down origami maze for the **Less is More** game jam. Folding sheds one dark paper fragment and transforms the player through four increasingly simple forms. Each level gives you three irreversible folds.

## Play

Open `Assets/Scenes/Intro.unity` in Unity 6 and press Play. A short story card introduces the creature, followed by one compact tutorial for movement, pressure plates, folding, narrow passages and teleporters. Press Enter or click the story card button to start. Restarting the tutorial skips the story card. The tutorial leads to `Level01`, `Level02` and `Level03`. The final exit shows **Ontsnapt!**, with replay and quit buttons that keep black text in every interaction state.

| Control | Action |
| --- | --- |
| WASD / arrow keys | Move in four directions |
| Space | Fold and leave a fragment at your current position |
| R | Restart the current level |
| M | Mute or unmute music and sound effects |

Stand in the center of a gray switch and fold to keep its door open with the fragment. The green switch confirms activation. The physical narrow opening requires form 3 in Level01 and form 4 in Level02; the purple paired folds teleport you into the exit chamber. The creature turns to face its movement, keeping its last direction when it stops. Plates and doors have no printed numbers.

## Levels

| Scene | Puzzle |
| --- | --- |
| Intro: The First Fold | Short introduction and the only guided tutorial: plate, door, narrow opening, portal and exit. |
| Level01: Pieces of Yourself | A larger maze with detours, a plate off the main route, and a narrow opening. |
| Level02: The Art of Letting Go | A different maze with two plate detours, two doors, the smallest opening and a portal into an isolated exit chamber. |
| Level03: The Final Fold | An expanded 12 by 7 maze with longer detours, three doors, three progressively smaller openings and a portal. Every discarded fold must hold a plate. |

Puzzle levels have no tutorial footer or explanatory labels at narrow openings. The compact header shows the current level out of three, the form name and stage out of four, and remaining folds. There is no printed start label. Intro and ending cards have centered origami rows and clipped folded upper corners. Cards and buttons have no left accent border; buttons use a subtle paper tint on hover while keeping black text.

## Audio

Only shedding a fragment plays the fold rustle. Closing a door uses a short muted tap. Pressure plate occupancy is applied after physics callbacks to avoid a false close/open when a fragment replaces the player. Level exits isolate their cue and suppress door sounds during scene teardown. The ending card has no decorative ticks, separator line or seams between paper panels.

`PaperAudio` plays the supplied `Assets/Art/Incoming/Paper Fold Pulse.mp3` as a streaming loop and persists across scene changes. It creates original short effects for folding paper, doors opening or closing, teleporting, exits, finishing and button clicks. Opening uses a dry plate press and accordion paper flutter; exits use a warmer, slower resonance. Music volume defaults to 0.10, effects to 0.42. Level exit cues use a 1.90 volume multiplier; the final ending remains at 1.65. Music and effects have separate Inspector fields on the scene's Paper audio object. Press M to toggle both. The persistent audio object prevents overlapping background tracks and preserves sounds during level transitions.

Exit and narrow passage labels are omitted from all scenes, including the tutorial; the tutorial footer explains their purpose.

The mazes use a fixed grid of connected paper walls, corners and junctions. Their routes are authored; additional dead ends use fixed seeds so the layouts stay the same between rebuilds. The editor builder searches all puzzle states to verify that each exit is reachable with at most three folds, accounting for plates, doors, size requirements and teleporters. This graph check does not replace checking collision and game feel in Play mode.

## Editing

- `Assets/Prefabs/Player.prefab` has movement speed, turn speed, four replaceable sprites, sizes and collider radii in the Inspector. The child visual rotates and scales independently of the physics body.
- `Assets/Prefabs/PaperFragment.prefab` holds the dark discarded paper. It has a kinematic body and can activate pressure plates.
- `Assets/Art/Final/` contains separate PNG sprites cut from the seven supplied source images in `Assets/Art/Incoming/`.
- `Tools/PrepareSprites.ps1` repeats the deterministic slicing if you need to prepare the original atlases again on Windows.
- `Assets/Scenes/Intro.unity`, `Level01.unity`, `Level02.unity` and `Level03.unity` are the game layouts. Use **DEVOLVE > Build Escape the Fold Levels** only to regenerate them: that command replaces their scene layouts and the Player and PaperFragment prefabs.
- **DEVOLVE > Preview Ending (Play Mode)** shows the final paper card without completing all the levels, for checking its layout and buttons.
- **DEVOLVE > Check Saved Puzzle Routes** reads all four saved scenes in temporary preview scenes and searches routes using their actual wall and door colliders, form radii, linked pressure plates and portal destinations. It does not rebuild or save layouts. This checks cardinal routes between maze cells; checking corner movement and game feel in Play mode is still useful.

Folding has a 0.24-second visual close-and-unfold animation with a small spring at the end. The fragment is placed and the collision radius shrinks immediately; the movement body does not squash or pause. Repeated fold input during the animation is ignored. **Fold Duration** is adjustable on `PlayerForm` in the Player prefab.

Completed levels fold the actual board image closed in six shaded paper panels (0.38 seconds). The next level is captured while covered, presented fully closed for a frame, then unfolded over 0.55 seconds. Animation steps are capped at 0.05 seconds so scene-loading and capture stalls cannot skip the opening. The final sheet folds away to reveal the ending card. Restarts and replay retain the short warm-paper fade. One persistent PaperTransition overlay blocks movement, folding, teleporting and repeated transitions while busy; music continues. Use DEVOLVE > Preview Level Fold (Play Mode) to preview the effect.

Puzzle levels show a small rectangular paper note beside the player for up to four seconds, with a properly turned lower-right corner, a cut-away outer silhouette, a small fold shadow and three faint crease marks. There is no folded upper corner. Moving 0.08 world units after the note appears shortens its remaining time to 0.45 seconds. It appears once after 12 seconds without remaining folds, regardless of movement, and appears again immediately when trying to fold with none left. It never restarts automatically or claims that the puzzle is unsolvable. The tutorial keeps its contextual hints. Adjust Restart Hint Delay on the scene's LevelControls object. Game and level names remain in English; instructions remain in Dutch.

The orthographic camera fits the complete paper sheet and its edge shadow into the area below the scaled 64-unit HUD header, with an 18-unit gap on every side. The tutorial also reserves its 46-unit footer. Camera size and center adapt to the actual sheet bounds, viewport size and aspect ratio so larger levels cannot overlap the header. HUD dimensions and scale are shared with LevelControls. The paper background extends to the entire visible area; the maze sits on a raised sheet with a subtle edge shadow. At runtime each door splits its authored sprite into two accordion halves anchored at the wall ends. Opening compresses both halves outward, clearing the center; closing extends those same halves back to meet. The old gathered-door objects are kept disabled so there is no sprite swap or central obstruction. Rotation with the wall works for horizontal and vertical doors. Scene elements use small components for switches, doors, teleporters and exits; narrow openings use actual wall colliders and player radii.

Portals animate the purple interior with a slow turn and gentle breathing while the outer paper folds stay still. Successful teleporting sends a short pulse through both portals. Select a portal and adjust **Swirl Speed**, **Breathing Amount** and **Arrival Pulse Duration** on `PaperTeleporter` in the Inspector. The shader reference is saved in each existing portal scene and assigned by the level builder, so it is included in builds. Doors fold open and pressure plates depress slightly on activation.

`PaperWorldStyle` on **Paper surrounds** applies a shared warm matte paper treatment when the level starts. Wall folds have stronger shading and 18% additional source contrast, with doors and pressure plates retaining enough depth to read against the light sheet. Every sprite texture is explicitly bound before its first draw; switches refresh that binding when changing sprites. The door applies its closed appearance immediately on initialization, with animation scales preserved across script reloads. The portal uses the same `PaperMaterial.hlsl` color and grain treatment while retaining its animated interior. Purple, green and gold remain distinct. The floor has fine fibers, gentle tonal variation and a few marginal creases, without additional lines crossing the routes.

Portal, pressure plate and exit silhouettes are now cut down to their functional interiors by their shaders: a hexagonal purple well, square socket and chamfered golden opening. Their old broad ornamental frames are hidden during gameplay. Matching procedural floor sprites form shallow inner shadows and angular paper lips around all three mechanisms. They use the sheet's world-space paper shading, fade back into the floor and render through SpriteRenderer so the 2D renderer draws them consistently. These mechanisms have no external silhouette drop shadow. Pressure plate floor flaps stay fixed while its center depresses. The golden exit gently breathes in its center and sends a slow light wave through its gold folds, with a stationary outer opening and collider. Adjust **Contact Shadow Strength** on `PaperWorldStyle` to tune the remaining wall and door shadows. Existing scenes and the level builder both contain the shader reference. Reopen the scene and start Play Mode to see the full treatment; source PNGs remain available for reuse.

## Jam scope

Paper finishing: the sheet has three restrained but visible, fading fold traces and one small irregular nick on its left margin. The nick is applied to the sheet and its edge-shadow layer, never to the surrounding background or any colliders. Door source exposure is lifted to match the wall paper while keeping its accordion creases readable. Portals default to 28 degrees per second with 0.045 breathing and a broader animated core; the golden exit has a clearly visible 7.5% center breath and moving gold highlights.

Implemented: four-direction movement, four forms, irreversible folding, persistent fragments, pressure plates, folding doors, size gates, linked teleporters, level exits, restart and a tutorial. Moving fragments, mass recovery and fragment teleporting are optional extensions.

