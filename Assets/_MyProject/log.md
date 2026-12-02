# Development Log

## [2026-07-08] Setup Prototype Scene and Sprites
- Created `Assets/_MyProject/Scripts/Editor/SceneSetup.cs` which:
  - Programmatically generates `CatCircle.png` and `WallSquare.png` sprite textures.
  - Generates the `PrototypeScene.unity` scene with URP 2D camera settings.
  - Dynamically configures the Game View resolution to 1080x1920 (9:16 portrait) via reflection.
  - Adds the walls, floor, and cat circle aligned to the 9:16 orthographic screen bounds.
  - Exposes `Tools -> MyProject -> Create Prototype Scene` menu option in the editor.
- Registered the scene in the project's build settings.

## [2026-07-08] Scale Cat and Apply Gravity
- Updated `PrototypeScene.unity` and `SceneSetup.cs` to set the Cat (Circle) scale to `0.5` (half size).
- Configured Rigidbody2D on the Cat to explicitly be Dynamic with gravity scale `1.0`.

## [2026-07-08] Add Jump Player Script
- Created `PlayerController.cs` runtime component to handle mouse clicks and tap inputs for upward jumps.
- Updated `SceneSetup.cs` to automatically attach the `PlayerController` component to the Cat GameObject during scene building.

## [2026-07-08] Fix Input Handling Package Error
- Patched `PlayerController.cs` to use the modern Unity Input System (`Pointer.current`) instead of the legacy `UnityEngine.Input` class, resolving the `InvalidOperationException` thrown due to project active input handling configuration.

## [2026-07-08] Add Grounded Jump Requirement
- Modified `PlayerController.cs` to set `allowInfiniteJumps` to `false` by default.
- Implemented a robust automated ground check using `Collider2D.Cast` directly from the Cat's `CircleCollider2D` downward by `0.05` units, filtering out the Cat's own collider.
- Modified `PrototypeScene.unity` directly to set the serialized `allowInfiniteJumps` value to `0` (false) on the Cat's `PlayerController` component, ensuring the grounded requirement works immediately in the editor.

- Added debug scene gizmos to visualize ground detection status (Green when grounded, Red when in air).

## [2026-07-10] Implement Horizontal Movement
- Added horizontal movement logic to `PlayerController.cs`.
- Listens to left/right arrow keys using the modern Unity Input System (`Keyboard.current.leftArrowKey` / `rightArrowKey`).
- Exposed a configurable `moveSpeed` field (default `5.0f`) in the Inspector to control speed.

## [2026-07-10] Add Wall Climbing and Remove Friction
- Programmatically created and assigned a frictionless `PhysicsMaterial2D` (friction = 0) to the Cat's `CircleCollider2D` to prevent sticky friction when sliding or moving against walls.
- Implemented left/right wall detection using `Collider2D.Cast`.
- Implemented steady vertical wall climbing at `climbSpeed` (default `3.0f`) when the screen pointer/mouse is held down (`Pointer.current.press.isPressed`) while touching a wall.

## [2026-07-10] Set up Cinemachine and Camera Target Follower
- Created `CameraFollowTarget.cs` component to track the Cat's highest Y position. X and Z are locked to 0, and the Y coordinate only increases (never goes back down).
- Updated `SceneSetup.cs` to integrate Cinemachine 3.1.7 using compilation-safe reflection.
- Automatically adds `CinemachineBrain` to the Main Camera.
- Spawns a `CinemachineCamera` set up to follow the `CameraTarget` GameObject with orthographic size 5, using a `CinemachinePositionComposer` component for smooth tracking.

## [2026-07-10] Fix Cinemachine Lens Reflection Zoom-out
- Corrected reflection lookup in `SceneSetup.cs` to check for public `Lens` fields first (which are used in Cinemachine v3) to properly assign the orthographic size of `5.0f`. This resolves the zoomed-out layout caused by defaulting to `10.0f` size.

## [2026-07-10] Implement Platform Manager and Object Pooling
- Created `PlatformManager.cs` utilizing an object pooling pattern to manage and recycle 20 platforms.
- Configured platforms programmatically as **One-Way Platforms** using `PlatformEffector2D` and `BoxCollider2D.usedByEffector` so the player can jump through them upwards and land on top.
- Implemented camera-height tracking to recycle platforms when they fall below the camera's bottom viewport limit, randomly repositioning them above the highest active platform and within the horizontal wall boundaries (X in range `[-2.0, 2.0]`).
- Updated `SceneSetup.cs` to automatically instantiate the `PlatformManager` in the prototype scene.

## [2026-07-10] Adjust Cat Starting Position
- Changed initial Y position of the Cat to `-4.55` in both `PrototypeScene.unity` and `SceneSetup.cs`, placing the cat exactly on the surface of the Floor at startup.

## [2026-07-10] Fix Camera Target Initial Position
- Updated `CameraFollowTarget.cs` to lock the initial camera target Y-coordinate to `0.0f` at startup, ensuring the Floor remains locked at the bottom edge of the screen. Camera scrolling now begins only when the cat climbs above `Y = 0.0f`.

## [2026-07-10] Implement Infinite Wall Scrolling
- Created `WallManager.cs` to manage infinite vertical walls via a segment-pooling loop.
- Automatically creates 3 segments (each `10` units tall, total `30` units) for both the Left and Right walls using clones of the editor-generated wall GameObjects.
- Implemented camera-height tracking to recycle lower wall segments when they fall below `Camera.main.y - 15.0f` (off-screen), repositioning them directly above the highest active segment.
- Updated `SceneSetup.cs` to automatically instantiate the `WallManager` in the scene.

## [2026-07-10] Change Platforms to Standard Solid Colliders
- Removed `PlatformEffector2D` and disabled `usedByEffector` on `BoxCollider2D` in `PlatformManager.cs` to turn platforms into solid physical blocks that prevent the cat from passing through from all directions.

## [2026-07-10] Implement Enemy Triangle Spawning
- Added programmatic generation of a white 2D triangle sprite asset (`EnemyTriangle.png`) in `SceneSetup.cs`.
- Pre-spawned exactly 1 inactive child `Enemy` GameObject (represented by a red triangle tinted `#FF5252` and sized to match the Cat at `(0.5f, 0.5f)`) on each of the 20 platforms.
- Corrected child enemy local scale relative to parent platform scale to prevent physical/visual stretching.
- Attached a `PolygonCollider2D` (configured with `isTrigger = true` for damage overlap checks) to the Enemy GameObject.
- Implemented a 10% (1/10) probability check on startup and platform recycle using `Random.value <= 0.1f` to dynamically enable or disable the pooled Enemy GameObject.

## [2026-07-10] Fix Enemy Placement & Randomize X
- Changed the local Y coordinate of the Enemy child on the platforms to `1.75f` (world Y = `0.35`), ensuring its bottom edge sits exactly on top of the platform's surface instead of clipping through.
- Randomized the Enemy's local X coordinate dynamically between `[-0.29f, 0.29f]` (world X range `[-0.35f, 0.35f]`) on initialization and recycle. This ensures the enemy spawns at different spots along the platform instead of sharing the exact same displacement as the platform center.

## [2026-07-10] Implement Melee Attack Mechanic
- Created [Enemy.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Enemy.cs) containing a public `TakeDamage()` method that logs a defeat message and disables the enemy (recycling it).
- Attached `Enemy` script component to the pooled platform enemies, and assigned their layer to `"Enemy"`.
- Programmatically added `"Enemy"` layer index creation in `SceneSetup.cs` so it is automatically configured in Unity project settings.
- Added horizontal facing direction tracking (`facingDirectionX`) in `PlayerController.cs`.
- Integrated `MeleeAttack()` in `PlayerController.cs` triggered when clicking/tapping in mid-air (`!isGrounded` and `!allowInfiniteJumps`).
- Used `Physics2D.OverlapCircleAll` within a `0.6` unit radius offset by `0.5` units in front of the cat, filtering with `LayerMask.GetMask("Enemy")`. When hit, it calls `enemy.TakeDamage()`.
- Added yellow wire sphere visualization in `OnDrawGizmos()` showing the active melee attack range in front of the cat.

## [2026-07-10] Implement Wall Spikes Spawning & Pooling
- Updated `WallManager.cs` to pool and manage Wall Spikes.
- Pre-spawned exactly 2 spikes per wall segment (children of `WallManager` to bypass non-uniform wall scaling distortion).
- Rotated spikes outward: Left wall spikes point right (`-90` deg), Right wall spikes point left (`90` deg).
- Spikes are represented by the `EnemyTriangle` sprite tinted hazard dark red (`#BF4040`), attached with a trigger `PolygonCollider2D` and the `Enemy` script component on the `"Enemy"` physics layer.
- Randomized Y-coordinates in separate halves of each recycled segment (`Random.Range(-4.0f, -1.0f)` and `Random.Range(1.0f, 4.0f)` relative to the segment center) and applied a 50% activation probability roll to generate organic random hazard intervals.
- Updated `SceneSetup.cs` to assign the triangle sprite reference to `WallManager.spikeSprite`.

## [2026-07-10] Decrease Platform Vertical Spacing
- Reduced default platform spacing settings in `PlatformManager.cs`: `minVerticalSpacing` to `1.2f` and `maxVerticalSpacing` to `1.9f`. This spans platforms closer together, smoothing out vertical jumping progression.

## [2026-07-10] Make Spikes Solid and Indestructible
- Modified `WallManager.cs` to remove the `Enemy` script component from the wall spikes, making them indestructible by the player's swipe attacks.
- Set `isTrigger` to `false` on the spikes' `PolygonCollider2D`, making them solid physics barriers that physically block the cat's movement.

## [2026-07-10] Implement Platform Size & Shape Randomization
- Added dynamic platform size/shape randomization in `PlatformManager.cs`. Each platform selects from: Square `(0.8f, 0.8f, 1f)`, Vertically Long Rectangle `(0.5f, 1.5f, 1f)`, or Horizontally Long Rectangle `(1.5f, 0.3f, 1f)`.
- Implemented dynamic boundary calculations based on platform scale width to prevent any platform from clipping or spawning inside the left/right walls.
- Formulated adaptive local scaling (`0.5f / parentScale`) and positioning (`0.5f + (0.25f / parentScale.y)` local Y, and dynamic local X bounds) for the child Enemy GameObject, ensuring it sits flush on top of any platform shape without physical stretching or mid-air floating.

## [2026-07-11] Implement Game Over on Off-Screen Cat, Hazard Damage, & Score UI
- Created [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) script to track game state, check when the cat is below the visible screen viewport, freeze the player controller, and handle keyboard/pointer tap scene restarts.
- Implemented vertical progress height tracking to calculate a real-time player score (10 points per unit of height reached) that only increases.
- Added a translucent dark capsule Score UI bubble at the top-left of the screen (`OnGUI`) showing the score in theme-matching teal with an increased font size (`24`) and expanded dimensions.
- Implemented `OnCollisionEnter2D` and `OnTriggerEnter2D` on the player cat in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to detect contact with hazards (wall spikes and platform enemies) on the `"Enemy"` layer, immediately triggering game over.
- Implemented a clean, premium, responsive screen overlay via `OnGUI` that displays the final score alongside restart options.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to automatically instantiate the GameManager GameObject in the prototype scene on regeneration.

## [2026-07-15] Generate and Integrate Pixel Cat Sprite
- Generated a cute 16-bit style pixel art cat character sprite using the AI image generation tool.
- Wrote a custom Python script `make_transparent.py` utilizing Pillow's flood fill algorithm to remove the solid white background and export it as a clean transparent PNG (`pixel_cat.png`).
- Resized the sprite to 128x128 pixels using nearest-neighbor interpolation to match existing sprite sizes and preserve sharp pixel boundaries.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to auto-detect, import, and configure `pixel_cat.png` as a Point-filtered (crisp) Sprite asset.
- Integrated the new pixel cat sprite as the player character, adjusting its SpriteRenderer color to white to display its full color.
- Generated a second front-facing sitting cat sprite (`pixel_cat_idle.png`) for the staying-still idle state, processed it to have a transparent background, and resized it to 128x128 pixels.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to expose `walkingSprite` and `idleSprite` fields, caching the `SpriteRenderer` component on startup.
- Implemented `LateUpdate()` visual logic in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) that:
  - Swaps to `idleSprite` when the cat is grounded and staying still (no horizontal input).
  - Swaps back to `walkingSprite` when moving or in mid-air.
  - Automatically flips the sprite (`flipX = true`) when walking or facing right, and clears the flip (`flipX = false`) when going left.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import and configure the idle sprite, and assign both sprite references to the `PlayerController` component during scene generation.
- Restructured the `Cat` GameObject in [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to separate physics/logic (parent GameObject with scale `1.0` and `0.25` radius collider) from rendering (child `Visual` GameObject with base scale `0.5`). This prevents cosmetic visual scaling from distorting physics colliders.
- Implemented a clean, frame-by-frame visual state transition in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) using coroutines when transitioning between states (`Idle` <-> `GoingLeft` / `GoingRight`):
  - Removed all squash and stretch scale manipulation ("popping effects") to keep the sprite size perfectly constant at local scale `0.5`.
  - Immediately switches to the diagonal `transitionSprite` (with correct horizontal flip) for a brief, cached delay of `0.08` seconds (`transitionDelay`) before swapping to the final target sprite (`walkingSprite` or `idleSprite`), creating a smooth and consistent 2D retro transition.
- Refactored [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to parameterize scene generation via a unified `CreateScene(string sceneName, bool usePixelCat)` method.
- Added two separate editor menu items:
  - **Create Prototype Scene**: Generates `PrototypeScene.unity` with the original pink circle cat and no visual sprite transitions (the circle is mapped to all state sprites for compatibility).
  - **Create Gameplay Scene**: Generates `GameplayScene.unity` with the current exact settings, using the new pixel cat sprites (walking, idle, transition) and visual state transitions.
- Dynamically registers both scenes in the project's Build Settings.
- Generated three new pixel art cat sprites to complete the movement states:
  - **pixel_cat_jump.png**: Leaping/jumping cat, side view (facing left). Automatically flipped horizontally for jumping right.
  - **pixel_cat_jump_up.png**: Cat jumping straight up (vertical jump, facing front/up).
  - **pixel_cat_climb.png**: Cat climbing/clinging to a vertical wall on the left (facing left). Processed using a custom Python filter to erase the guide wall line from the generated asset and keep the paws intact. Automatically flipped horizontally for climbing the right wall.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) fields and `LateUpdate()` visual state machine to support the new visual states: `VerticalJump`, `JumpingLeft`, `JumpingRight`, `ClimbingLeft`, and `ClimbingRight`.
- Added left/right wall checking variables (`isTouchingLeftWall`, `isTouchingRightWall`) to `FixedUpdate()` in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to correctly determine wall clinging directions.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import, configure, and assign the new jump, vertical jump, and climbing sprites to the `PlayerController` component during `GameplayScene` generation.
- Generated second and third frames for walking and climbing to enable smooth looping movement cycles:
  - **pixel_cat_walk_2.png**: Second walk pose, side view (facing left).
  - **pixel_cat_walk_3.png**: Intermediate walk pose showing the front-left leg moving forward and the back-right leg moving backward (diagonal pairing).
  - **pixel_cat_climb_2.png**: Alternate vertical climbing pose (facing left). Guide wall line erased via Python script.
- Exposed `walkingSprite2`, `walkingSprite3`, `climbSprite2`, and `frameDuration` settings in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs).
- Implemented a 4-step walk cycle mapping (Frame 1 Stride A -> Frame 3 Intermediate -> Frame 2 Stride B -> Frame 3 Intermediate -> Repeat) and a 2-frame climbing cycle toggler in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs)'s `LateUpdate()` based on `frameDuration` (default `0.15s` per frame), ensuring both pairs of legs alternate correctly and look natural in each direction.

## [2026-07-18] Revise Cat Walk Cycle Animation
- Extracted four distinct walk cycle frames from the user-provided reference sheet.
- Programmatically processed each cropped frame: removed the white background using an edge-based flood-fill algorithm (preserving internal white body markings), resized to 84x84, and pasted onto a transparent 128x128 canvas with a vertical offset aligning the paws at baseline y = 103 to prevent animation jittering.
- Saved processed sprites as `pixel_cat.png`, `pixel_cat_walk_2.png`, `pixel_cat_walk_3.png`, and `pixel_cat_walk_4.png` in `Assets/_MyProject/Sprites/`.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to expose `walkingSprite4` and revised the walk cycle animation loop in `GetWalkingSpriteForFrame` to map the 4 sequential frames directly: CONTACT -> PASSING -> CONTACT (opposite) -> PASSING (opposite).
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import, filter, and assign the new walk cycle sprite `pixel_cat_walk_4.png` dynamically during gameplay scene generation.
- Recompiled scripts and successfully regenerated `GameplayScene.unity` using the custom Editor script.
- Processed a new, clean version of the walk cycle reference image (without text labels at the bottom) to overwrite the walk sprites and ensure any non-cat artifacts are completely trimmed.
- Fixed a sprite cropping issue in `pixel_cat_walk_2.png` where a slight horizontal crop overlap captured the tail of the first frame's cat. Resolved by cropping exact, mathematically disjoint horizontal boundaries for all 4 frames and centering them on intermediate canvases before scaling, ensuring zero bleed between frames.
- Fixed a Unity texture importer issue where existing `.meta` files for character sprites had `spriteMode: 2` (Multiple) with custom old slice rectangles, causing new sprites to be cut and trimmed incorrectly in the editor. Enforced `spriteMode: 1` (Single) in the C# texture settings inside [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) and programmatically cleaned up all `.meta` files on disk to reset them to Single sprites, successfully restoring the full, uncut paws and bodies of all character walk frames.
- Fixed a temporary Unity import warning where the `.meta` files were marked as having invalid GUIDs due to Unity's file watcher trying to read them while they were half-written. Touched all `.meta` files to trigger a clean file watcher re-import and deleted the unused `new_raw_walk.png.meta` file.
- Corrected the horizontal crop range for Cat 2 from `[256, 498]` to `[303, 498]` to eliminate the tail of the first cat that bled into the front nose area of the second frame. Now all frames use exact, mathematically disjoint boundaries for zero bleed.

## [2026-07-19] Implement 4-Frame Cat Climbing Animation
- Extracted 4 climbing animation frames from the user-provided sprite sheet (`media__1784457115665.png`).
- Programmatically processed each frame using Pillow: performed background removal (edge-based flood fill with threshold 30), resized using Nearest-Neighbor to match the walking cat scale factor (~0.316), and placed them onto transparent `128x128` canvases.
- Aligned all 4 frames to prevent visual jitter: set the front claws/paws (clinging side) exactly at `x = 22` and aligned the bottom edge of the cat's bounding box exactly at `y = 117` (exclusive).
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Declared `climbSprite3` and `climbSprite4` fields.
  - Expanded the climbing animation index loop from 2 frames to 4 frames.
  - Integrated `GetClimbingSpriteForFrame` helper to cycle through the 4 frames.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to configure `pixel_cat_climb_3.png` and `pixel_cat_climb_4.png` as point-filtered Single sprites, and automatically bind them to the player controller during scene generation.

## [2026-07-20] Bypass State Transitions for Air/Jump/Climb States
- Added `ShouldAnimateTransition` helper in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to restrict state transitions that use `transitionSprite` (which had a `0.08` seconds delay) only to grounded walking and idle states (`Idle`, `GoingLeft`, `GoingRight`).
- Modified `TriggerStateTransition` to immediately swap sprite states (`ApplySpriteState`) without delay and stop any running transition coroutines when entering jump or climb states. This ensures the cat immediately changes to the jump sprite when clicking to jump from the idle state.

## [2026-07-20] Implement Cat Jump and Landing Transitions
- Sliced and processed 6 animation frames from the user's `jumping_sheet.png` (using edge-based flood-fill to preserve internal white details, nearest-neighbor resizing, and placement on 128x128 canvases aligned at baseline y = 115).
- Created `pixel_cat_crouch.png`, `pixel_cat_crouch_deep.png`, `pixel_cat_launch.png`, `pixel_cat_rise_1.png`, and `pixel_cat_rise_2.png`.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import, configure, and assign the new transition sprites to the player controller.
- Refactored [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Declared fields for the new transition sprites.
  - Implemented `JumpingTransition` state machine: plays grounded jump anticipation (`Crouch 1` -> `Crouch 2` -> physical force -> `Launch` -> `Rise 1` -> `Rise 2`) with a fast, responsive delay (0.05s per frame).
  - Implemented `LandingTransition` state machine: detects when the cat lands from mid-air and plays cushion animations (`Crouch 2` -> `Crouch 1`) before returning to idle/walk.
  - Ensured immediate cancellation of transitions in favor of immediate input actions (e.g. wall climbing, consecutive jumps).

## [2026-07-20] Implement Walk-to-Jump Transition Animation
- Extracted crouch (pre-jump squat), takeoff (launch), and mid-air jump (flying pose) frames from the user-provided sprite sheet (`media__1784477214107.png`).
- Programmatically processed each frame using Pillow (background removal, scaled by 0.582 to match baseline walking cat sizes, and centered on transparent 128x128 canvases with paw baseline aligned at y=104).
- Overwrote the horizontal `pixel_cat_jump.png` sprite and created `pixel_cat_crouch.png` and `pixel_cat_takeoff.png` in `Assets/_MyProject/Sprites/`.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Declared `crouchSprite` and `takeoffSprite` fields.
  - Declared `walkToJumpDelay = new WaitForSeconds(0.07f)` variable.
  - Updated `ShouldAnimateTransition` to trigger state transitions when transitioning from `GoingLeft` -> `JumpingLeft` or `GoingRight` -> `JumpingRight`.
  - Updated `AnimateTransition` coroutine to sequence crouch (0.07s) and takeoff (0.07s) sprites before applying the final sustained jump state.
  - Added horizontal-flip helper methods `ApplyCrouchSpriteState` and `ApplyTakeoffSpriteState`.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to automatically configure import settings and assign the new transition sprites to the `PlayerController` component during scene generation.

## [2026-07-20] Fix Vertical Jump/Landing Direction & Sprite Glitch
- Declared `launchSprite` field in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) for vertical takeoff/launch, resolving the mismatch between horizontal takeoff and vertical launch.
- Updated `AnimateJumpTransition` to determine if a jump is vertical (`Mathf.Approximately(horizontalInput, 0f)`) and capture the jump direction on trigger. If vertical, it forces front-facing sprites (`crouchDeepSprite`, `launchSprite`, `rise1Sprite`, `rise2Sprite`) and disables sprite flipping (`flipX = false`); if horizontal, it correctly flips and plays side-facing sprites (`crouchSprite`, `takeoffSprite`, `jumpSprite`).
- Updated `AnimateLandingTransition` to accept a `bool isVertical` parameter to play front-facing cushioning (`crouchDeepSprite` -> `idleSprite`) for vertical jumps and side-facing recovery for horizontal jumps.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import and map `pixel_cat_takeoff.png` to `takeoffSprite` and `pixel_cat_launch.png` to `launchSprite`.

## [2026-07-20] Implement 4-Frame Cat Attacking Animation
- Extracted four attack animation frames from the user-provided reference sheet.
- Programmatically processed each frame using Pillow: removed white background (edge-based flood fill with threshold 40), flipped horizontally (to face left by default to match movement flip settings), scaled by 0.45 to match walking cat sizes, and positioned them on transparent 128x128 canvases.
- Saved processed sprites as `pixel_cat_attack_1.png` to `pixel_cat_attack_4.png` in `Assets/_MyProject/Sprites/`.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Declared `attackSprite1` through `attackSprite4` fields.
  - Added `Attacking` state to the `CatState` enum.
  - Implemented `AnimateAttack` coroutine that cycles through the 4 frames (0.05s per frame) and applies correct horizontal flip state.
  - Updated `MeleeAttack` to trigger `AnimateAttack` coroutine in mid-air.
  - Updated `LateUpdate` to return early if `attackCoroutine` is active, and immediately stop `attackCoroutine` when wall climbing, jumping, or landing.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import, configure, and assign the attack sprites to `PlayerController` during scene generation.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to automatically check and regenerate `GameplayScene.unity` on compile/load when missing, and deleted the old scene file to force automatic regeneration of sprite references.
- Fixed a critical Unity TextureImporter issue where the newly created attack sprites were imported as Multiple sprites and automatically sliced into sub-sprites (e.g. `pixel_cat_attack_1_0`), causing only leg/claw segments to load. Solved by writing clean, single-sprite `.meta` templates for all 4 attack sprites while preserving their unique GUIDs to keep inspector links intact.
- Corrected cropping boundaries for the attack sprites to prevent visual artifacts: restricted Frame 1 and 2 right boundaries to `255` and `511` to cut off bleed-in from the subsequent frames, and extended the Frame 3 left boundary to `494` to preserve the cat's full tail. Overwrote the sprites and automatically re-imported them.
- Refined crop regions using a connected component seed-fill algorithm to extract the exact shape of each cat, eliminating horizontal overlap and segment bleed-in. Adjusted scale factor to `0.41` to prevent any side-clipping of the wide slash-swipe effect on the `128x128` canvas, aligning all bottoms to `y=104`.
## [2026-07-20] Implement Custom Wall Spike Sprite
- Generated a high-quality, pixel-art style, sharp metal wall spike sprite pointing straight up with a warning red tip accent.
- Programmatically processed the generated spike image to remove the checkered background (making it fully transparent) and cropped it tightly to its bounding box (286x837 pixels), saving it as `WallSpike.png`.
- Created a standard Unity single-sprite `.meta` file (`WallSpike.png.meta`) with a fixed GUID (`33b62c665e3d14abab4baf2ba9c794ce`).
- Updated `GameplayScene.unity` and `PrototypeScene.unity` scenes to assign the new `WallSpike` sprite to the `WallManager`'s `spikeSprite` property.
- Updated `SceneSetup.cs` to import the new `WallSpike.png` sprite and assign it to the `WallManager` during programmatic scene generation.

## [2026-07-20] Generate and Integrate Ground Sprite
- Generated a beautiful 16-bit pixel art ground tile sprite (`GroundSprite.png`) featuring green grass on top and brown dirt below using the AI image generator.
- Processed the sprite with Python (Pillow) to crop it exactly to its black borders (`902x262`) and remove the white background to make it transparent.
- Updated `SceneSetup.cs` to import the new `GroundSprite.png` asset, configure it as a point-filtered, horizontally tileable sprite, and assign it to the Floor GameObject's SpriteRenderer.
- Set the Floor's SpriteRenderer color to `Color.white` to draw the sprite with its full generated colors instead of dark grey-blue tinting.
- Updated `PlatformManager.cs` to load the new `GroundSprite.png` sprite dynamically for footholds (platforms) and set their SpriteRenderer color to `Color.white`.
- Deleted old scene files to trigger automatic regeneration of the prototype and gameplay scenes.


## [2026-07-20] Fix SceneSetup Compilation Errors
- Fixed compilation error CS0128 in [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) by removing duplicate local variable declarations (`string`) for `pixelWallPath` and `groundSpritePath`. Both variables are now correctly reused from their definitions in the outer scope of the method.

## [2026-07-20] Fix Ground Sprite Scale and Cat Burial
- Updated `process_ground.py` to resize the cropped ground sprite from `902x262` to a 1:1 `128x128` canvas using nearest-neighbor scaling. This ensures its aspect ratio and size match `WallSquare.png` exactly, correcting all platform scaling and foothold collider calculations.
- Modified floor creation in `SceneSetup.cs` to align with the new `128x128` sprite scale: adjusted floor position to `Y = -5.44f` and increased tiled size height to `1.28f` when the ground sprite is loaded, keeping the grass surface flush at the cat's spawn point (`Y = -4.8f`) while maintaining fallback logic for the prototype scene.

## [2026-07-20] Fix Player/Cat Visibility and Floor Collider Size Mismatch
- Fixed player visibility and falling-off-screen bug by configuring explicit Sprite sorting layers across the codebase: Cat/Player is set to `sortingOrder = 10` (always on top), Spikes and Enemies are set to `sortingOrder = 5`, Platforms are set to `sortingOrder = 2`, and Walls and Floor are set to `sortingOrder = 1`.
- Resolved collider size mismatches in [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) by explicitly setting the `size` properties of the `BoxCollider2D` components for LeftWall, RightWall, and Floor to match their respective `SpriteRenderer` tiled size properties. This prevents the Player from immediately falling through or walking off the narrow default collider bounds and triggering off-screen Game Over.
- Deleted the old scene files to trigger automatic, clean scene regeneration upon compile.

## [2026-07-20] Fix GameView NullReferenceException on Play Mode Entry
- Guarded `SetResolution` in [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) from running when Unity is compiling, updating the asset database, or preparing to enter Play Mode (`EditorApplication.isPlayingOrWillChangePlaymode`). This prevents GUI lifecycle conflicts and crashes (NullReferenceExceptions in `GameView.OnGUI` and `HostView`) that happen when code tries to open/manipulate EditorWindow layout states during Play Mode transitions.

## [2026-07-20] Adjust Wall Spike Dimensions
- Resized the custom wall spike sprite (`WallSpike.png`) to a 1:1 `128x128` ratio using nearest-neighbor scaling. This matches the standard 1:1 ratio used in the scene generation, making the spike shorter and protrude by exactly `0.5` units (one cat diameter) into the climbing lane instead of blocking 30% of the screen.
- Updated `WallSpike.png.meta` to reflect the new `128x128` texture dimensions.
- Deleted old scene files to trigger clean scene regeneration.

## [2026-07-20] Defer Scene Generation and Restore Active Scene
- Deferred automatic scene regeneration in `SceneSetup.cs` to the next editor frame using `EditorApplication.delayCall` instead of running directly during the domain reload event (`InitializeOnLoadMethod`). This ensures that scene creation runs only when the editor domain is fully stable, avoiding memory leaks and scene object warnings.
- Added logic in `SceneSetup.cs` to capture the path of the active scene before triggering auto-generation and re-open it afterwards. This keeps the user in their active scene and prevents newly generated scenes from leaking objects into global editor memory.

## [2026-07-20] Fix Sprite Tiling and GameView Reflection Warnings
- Updated `SetAsSprite` in [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to automatically configure `spriteMeshType` to `SpriteMeshType.FullRect` on all imported sprites using `TextureImporter.SetTextureSettings`. This resolves the Unity editor warning about tiled SpriteRenderers potentially not displaying correctly when using tight meshes.
- Silenced non-critical reflection warnings in `SetResolution` by changing `Debug.LogWarning` logs to `Debug.Log`. This prevents harmless GameViewSizes reflection failures from cluttering the Unity console in Unity 6+.

## [2026-07-20] Replace Enemy Sprite with Custom Mouse Sprite
- Generated a high-quality, pixel-art style mouse sprite (`EnemyMouse.png`) using the AI image generator.
- Processed the sprite with Python (Pillow) to remove the solid white background and make it transparent, and cropped it tightly to its bounding box.
- Renamed the existing `EnemyTriangle.png` and its `.meta` file to `EnemyMouse.png` and `EnemyMouse.png.meta` to match the new character design while maintaining its GUID.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to reference `EnemyMouse.png` (using `enemyPath` variable) instead of `EnemyTriangle.png`.
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to set the enemy visual renderer's color to `Color.white` so it renders the mouse sprite's actual texture colors instead of tinting it red-coral.
- Deleted the old scene files to trigger automatic, clean scene regeneration upon the next compile or loading of the project.

## [2026-07-20] Resize Enemy Mouse Sprite and Adjust Scale
- Resized the raw cropped mouse sprite (`EnemyMouse.png`) to fit exactly on a `128x128` transparent canvas (matching the cat's sprite canvas size and resolution) using Nearest-Neighbor scaling.
- Set the default `enemyScale` configuration in [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to `0.5f` (matching the cat's visual scale). This ensures they render at the exact same screen size and pixel grid density.
- Modified [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to import `EnemyMouse.png` with `FilterMode.Point` so that the pixel art remains crisp in Unity.
- Deleted the old scene files to trigger automatic, clean scene regeneration upon the next compile or loading of the project.

## [2026-07-20] Implement Aligned Hand-Drawn Platform Sprites
- Wrote a Python script `process_uploaded_transparent.py` to extract high-quality platform sprites from the user's new transparent PNG sheet:
  - `GroundVertical.png` (Vertical column): Cropped from the left column `(94, 42, 418, 769)`, transparentized from checkered grids, and resized to `128x128`.
  - `GroundSquare.png` (Square platform): Cropped from the right block `(549, 213, 936, 605)`, transparentized from checkered grids, and resized to `128x128`.
- Re-imported assets as point-filtered sprites and regenerated both the Prototype and Gameplay scenes with the updated hand-drawn textures.

## [2026-07-20] Implement Gyro/Tilt Controls for Mobile Platforms
- Added serialized fields (`useTiltControl`, `tiltSensitivity`, `tiltDeadZone`, `invertTilt`) to [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) under a new "Tilt / Gyro Settings" header.
- Implemented `OnEnable` and `OnDisable` to dynamically enable and disable the New Input System `GravitySensor` and `Accelerometer` devices.
- Added `GetTiltHorizontalInput` helper to read from the modern `GravitySensor` (best for smooth gravity-based tilt) and automatically fall back to `Accelerometer` if `GravitySensor` is not available.
- Updated `Update()` to read tilt movement if no keyboard input is currently active, allowing seamless editor testing with keyboards and natural tilt controls on mobile devices.

## [2026-07-20] Fix PlatformManager UnityEditor Build Compilation Error
- Exposed platform sprite fields as `public` on [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to allow assignment from Inspector/Editor scripts.
- Wrapped `UnityEditor.AssetDatabase` asset loading calls in `PlatformManager.cs` inside `#if UNITY_EDITOR` preprocessor blocks, preventing Android/mobile build compilation errors.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to pre-load and assign all ground and wall sprites directly to the `PlatformManager` during programmatic scene generation.
- Fixed duplicate local variable declarations (`groundSquarePath`, `groundVerticalPath`, `groundDirtOnlyPath`, and `squarePath`) in `SceneSetup.cs` to resolve compiler warning CS0128.

## [2026-07-23] Implement Main Screen, UI Architecture, and Game State System
- Refactored [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) to introduce an explicit `GameState` machine (`MainMenu`, `Playing`, `Paused`, `GameOver`), persistent High Score saving (`PlayerPrefs`), state change events (`OnGameStateChanged`, `OnScoreChanged`), and completely removed legacy `OnGUI()` per-frame GC allocations.
- Created modular UI components in `Assets/_MyProject/Scripts/UI/`:
  - [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs): Listens to `GameManager` state transitions and controls UI panel visibility.
  - [MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs): Displays game title, high score record, and pulsing play button ("TAP TO START").
  - [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs): Displays real-time current score and high score HUD.
  - [GameOverUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs): Displays final score overlay and restart controls.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) with `IsPointerOverUI()` check to prevent character jumps or attacks when tapping UI buttons.
- Extended [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) with `SetupUICanvas()` helper to automatically construct the 9:16 mobile portrait Canvas and UI hierarchy in `PrototypeScene.unity` and `GameplayScene.unity`.

## [2026-07-24] Fix Input System StandaloneInputModule InvalidOperationException
- Resolved `InvalidOperationException` caused by `StandaloneInputModule` and legacy `UnityEngine.Input` calls when using Unity's modern Input System package:
  - Updated [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs) to dynamically replace `StandaloneInputModule` with `UnityEngine.InputSystem.UI.InputSystemUIInputModule` on `EventSystem` during `Awake()`.
  - Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to attach `InputSystemUIInputModule` when building new UI scene hierarchies.
  - Refactored `IsPointerOverUI()` in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) to use `Touchscreen.current.touches` instead of legacy `UnityEngine.Input.GetTouch()` / `Input.touchCount`.

## [2026-07-24] Fix Touch/Mouse Cat Jump Input & UI Raycast Target Blocking
- Fixed issue where the cat did not jump on touch/mouse clicks during gameplay:
  - **Selective UI Raycast Filter**: Refactored `IsPointerOverUI()` in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) using `EventSystem.RaycastAll` to check if pointer hits an interactive `Selectable`/`Button` component, preventing full-screen transparent UI panels (e.g. `GameplayHUDPanel`) from blocking gameplay jumps.
  - **Input System Device Support**: Expanded `PlayerController` jump input detection to support `Pointer.current`, `Mouse.current`, `Touchscreen.current`, and keyboard controls (`Space`, `UpArrow`, `W`).
  - **Wall Jump Condition**: Updated `Jump()` condition in `PlayerController.cs` to trigger when `isGrounded`, `isTouchingWall`, `isClimbing`, or `allowInfiniteJumps` is active.
  - **UI RaycastTarget Cleanup**: Disabled `raycastTarget` on full-screen transparent panels and static text elements in [GameplayScene.unity](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/GameplayScene.unity), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs), and [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs).

## [2026-07-24] Implement Skins & Shop UI Screen
- Created [ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs) component to manage cat skin unlocks, selection, equipping, and persistent saving via `PlayerPrefs` (`CatClimb_SelectedSkin`).
- Added "SKINS & SHOP" button below the Play button on [MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs).
- Connected [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs) to handle smooth transitions between Main Menu and Shop Screen (`ShowShop` / `HideShop`).
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) with `ApplySelectedSkin()` helper to dynamically apply chosen skin colors (Classic Orange, Sakura Pink, Shadow Ninja, Champion Gold, Cyber Neon) to the cat's `SpriteRenderer`.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to programmatically construct the `ShopPanel` UI hierarchy with preview icons, descriptions, equip buttons, and "BACK TO MENU" navigation.

## [2026-07-27] Implement Main Menu Mission & Ranking Buttons and Connected Screens
- Created [MissionUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs) component to handle daily missions & challenges ("First Climb", "High Climber", "Sky Master", "Persistent Cat", "Mouse Hunter") with progress tracking, state updates, claim buttons, and persistent reward saving (`PlayerPrefs`).
- Created [RankingUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs) component to present a dynamic Leaderboard with rank badges (#1 🥇, #2 🥈, #3 🥉), real-time user rank calculation, and a highlighted player rank entry card ("YOU (Your Cat)").
- Updated [MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs) with "DAILY MISSIONS" and "LEADERBOARD" buttons on the main menu layout.
- Updated [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs) to orchestrate smooth screen visibility transitions between Main Menu, Gameplay HUD, Game Over, Shop, Mission, and Ranking panels.
- Updated [Enemy.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Enemy.cs) and [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) to persist metric counters (`CatClimb_DefeatedEnemies` and `CatClimb_TotalRuns`) for mission progression checks.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to programmatically generate the `MissionPanel` and `RankingPanel` UI card hierarchies, button click listeners, and link all references to `UIManager`.

## [2026-07-27] Implement Fixed Width Camera Aspect Ratio Resolution Setter
- Created [CameraResolutionSetter.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/CameraResolutionSetter.cs) component to dynamically adapt the camera's orthographic size based on screen aspect ratio (`targetWidth = 1080`, `targetHeight = 1920`, base `orthographicSize = 5.0`).
- Ensures fixed horizontal world width across taller/narrower mobile aspect ratios (e.g. 9:19.5, 9:20), preventing left and right wall boundaries from being cropped on modern smartphones.
- Supports both standard `Camera.main` and Cinemachine Virtual Camera (`CinemachineCamera` / `CinemachineVirtualCamera`) via reflection.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to automatically attach `CameraResolutionSetter` to the Main Camera during scene setup.

## [2026-07-27] Overlap Prevention for Platforms and Enemies
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to eliminate platform-platform overlaps and enemy-platform overlaps:
  - **Enemy Surface Positioning**: Corrected local Y coordinate calculation for Enemy child objects so their bottom edge rests flush on top of the parent platform surface (`0.64f + (enemyScale / 2f) / py`), eliminating penetration into parent platforms.
  - **Edge Containment**: Constrained local X coordinates so enemies stay fully within their parent platform's top bounds without floating over edges.
  - **AABB Overlap Check**: Implemented `IsValidPlacement` using Axis-Aligned Bounding Box overlap detection with a safety margin (`0.05f`). Checks candidate platforms and active enemies against all existing active platforms and enemies in the pool.
  - **Dynamic Step Search**: Added multi-step X/Y candidate position search during pool initialization and platform recycling to guarantee non-overlapping placement.

## [2026-07-31] Fix Platform Spawning Distribution & Gap Clearance Validation
- Fixed issue where platforms were only spawning against side walls and restored balanced platform distribution in the air/middle:
  - **Air/Middle Candidate Range Sampling**: Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to sample candidate positions across `[-airMaxX, airMaxX]` for floating air platforms (70% of spawns) while reserving 15% for Left Wall flush and 15% for Right Wall flush.
  - **Corrected Clearance Parameters**: Set `minClearance = 0.55f` (Cat diameter `0.50f` + `0.05f` buffer). Any floating platform spawned within `airMaxX` is guaranteed to maintain `>= 0.55f` units of open clearance to both side walls, allowing the cat to jump or fall through either side without touching walls or being trapped.
  - **Solid Block Collision**: Maintained standard solid `BoxCollider2D` physics so platforms act as solid obstacles that cannot be passed through from below.

## [2026-08-05] Implement Gameplay Pause Button and Pop-up Menu
- Created [PauseUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs) component to manage the pause popup modal interface with `Continue` and `Home` buttons.
- Updated [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) to support `GameState.Paused`, manage `Time.timeScale` freeze (`0f` when paused, `1f` when active/main menu/game over), and provide `PauseGame()`, `ResumeGame()`, `ReturnToMainMenu()`, alongside `Escape`/`P` key toggle bindings.
- Updated [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs) with a pure icon image Pause Button (text label removed).
- Generated 2D pause icon asset (`PauseIcon`) and updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to programmatically generate the icon texture and render the pure icon sprite on the HUD canvas (fixed `spritesDir` scope in `SetupUICanvas`).

## [2026-08-06] Prevent Impassable Dual Wall Spikes Without Middle Platforms
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Added static `Instance` singleton property to allow global queries from wall hazard systems.
  - Added `HasMiddlePlatformNearY(float minY, float maxY)` helper method to query active floating middle platforms within a given vertical range (`|px| < 1.8f`).
- Updated [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs):
  - Added `sameYSpikeThreshold` (default `2.2f`) to define vertical proximity between opposing wall spikes.
  - Updated `PositionSingleSpike` to sample candidate Y positions and check if opposite wall spikes exist within `sameYSpikeThreshold`. If an opposite spike exists and no middle platform is present to provide a safe landing/jumping path, the system resamples or deactivates the candidate spike.
  - Added `ValidateSpikePositions()` called during initialization and every frame in `Update()`. If active left and right wall spikes exist at the same Y level without a middle platform (e.g. after platform recycling), one spike is automatically deactivated to guarantee that climbing is always possible.

## [2026-08-06] Moving Platforms at Score 3000 with Overlap Prevention
- Created [MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs):
  - Handles vertical smooth movement for Square (`shapeChoice == 0`) and Horizontally Long (`shapeChoice == 2`) platforms when the player reaches score 3000.
  - Excludes Vertical Rectangle platforms (`shapeChoice == 1`) from vertical movement.
  - Implemented `WillOverlapOtherPlatform` using directional `Physics2D.OverlapBoxAll` checks to ensure moving platforms reverse direction before colliding with adjacent platforms above or below, preventing platforms from passing through each other.
  - Added player transportation logic to carry the player smoothly when standing on top of a moving platform.
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Automatically attaches and configures `MovingPlatform` components on all pooled platform instances during shape configuration and recycling.

## [2026-08-06] Update Moving Platform Score Threshold to 100 for Testing
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Added configurable `movingPlatformScoreThreshold = 100` property for easy testing (can be set back to 3000 for production).
- Updated [MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs):
  - Evaluates score threshold against `PlatformManager.Instance.movingPlatformScoreThreshold` (100 for testing, equivalent to Y >= 10f).


## [2026-10-12] Implement Phase 1: Core Loop & Locomotion Overhaul (One-Way Platforms, Touch/Drag, Wall Climb & Wall-Kicks)
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Converted platform pooling setup and runtime recycling to configure `PlatformEffector2D` (`useOneWay = true`, `surfaceArc = 160f`, `rotationalOffset = 0f`) on all platforms.
  - Enabled `collider.usedByEffector = true` on `BoxCollider2D`, allowing the cat to jump upward cleanly through platforms from below and land securely on top (Doodle Jump mechanic).
  - Eliminated runtime `Destroy(effector)` calls during object recycling, adhering to zero-allocation gameplay performance guidelines.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - **Modern Hybrid-Casual Touch/Drag Steering**: Implemented direct horizontal tracking where the cat smoothly steers toward the user's touch/finger world position (`deltaX * dragResponsiveness`) with fallback to keyboard and tilt sensors.
  - **Wall Climb & Wall Sliding Synergy**: When contacting a wall, holding touch or pressing Up/W activates smooth upward climbing at `climbSpeed` with animated climbing frames. Releasing touch while falling against a wall engages controlled `wallSlideSpeed` friction.
  - **Swipe Wall-Kicks & Tap Kicks**: Implemented gesture detection (`ProcessSwipe` and tap release). Swiping away from a wall or upward launches an acrobatic diagonal impulse (`Vector2(-wallNormalX * wallKickForceX, wallKickForceY)`) for rapid zigzag climbing.
  - **One-Way Ground Safety**: Added vertical velocity threshold check (`rb.linearVelocity.y > 0.15f`) to prevent premature grounding or crouch interruptions while leaping upward through one-way platforms.
  - Updated visual state transitions and animation timers in `LateUpdate` to support wall sliding alongside wall climbing.

## [2026-10-12] Revert to Solid Physical Platforms (No Pass-Through From Below)
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Disabled `PlatformEffector2D` and set `collider.usedByEffector = false` across all pooled platforms and default templates.
  - Platforms function strictly as solid physical obstacles that block the cat from passing through from below, requiring tactical wall-jumping and navigating around them.
  - Preserves zero-allocation pooling performance by disabling effector components without calling `Destroy()`.

## [2026-10-12] Implement Phase 2: In-Run Economy & Revives (Fish Treats, Revive Modal, Mission Rewards & Shop Purchases)
- Created [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs) collectible item component with gentle hover bobbing animation, trigger collection by the player cat, and zero-allocation pool deactivation.
- Generated and imported 128x128 golden fish snack/treat sprite asset (`FishTreat.png` and `FishTreat.png.meta`) in `Assets/_MyProject/Sprites/`.
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Added collectible pooling: attached a pooled `FishTreat` child GameObject to each platform during `InitializePool()`.
  - Recycles and repositions `FishTreat` during `RecyclePlatform()` with a 35% spawn chance when no enemy hazard is present.
  - Zero runtime allocations (`Instantiate` / `Destroy`) during active gameplay.
- Updated [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs):
  - Added `GameState.Revive` state machine transition.
  - Added lifetime and in-run economy persistence: `TotalCoins`, `SessionCoins`, `AddCoins(int)`, and `TrySpendCoins(int)`.
  - Added `HandlePlayerDefeat()`, `RevivePlayer()` (1 revive max per run, timeScale restoration, center safe respawn), and `ConfirmGameOver()`.
- Created [ReviveUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs) modal dialog featuring a 5-second countdown timer, 20 Fish Coins revive button, simulated Rewarded Ad revive hook, and skip button.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Added `RespawnAt(Vector3)` and invulnerability blinking shield routine (`TriggerInvulnerability(2.5f)`) to grant safe recovery upon reviving.
- Updated [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs) and [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs):
  - Added `coinText` counter display on the gameplay HUD, reflecting real-time collected fish treats during each run.
  - Orchestrated smooth modal transitions for `GameState.Revive`.
- Updated [ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs) to display current Fish Coins balance and allow purchasing skins with coins.
- Updated [MissionUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs) to deposit coin rewards (`rewardCoins`) into `GameManager` upon claiming completed daily missions.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs):
  - Added HUD Fish Coin counter card container and wired `hudUI.coinText`.
  - Constructed the full `RevivePanel` modal hierarchy with countdown and action buttons, linking references to `ReviveUI`.
  - Hooked `reviveUI` into `UIManager.SetReferences()`.
- Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-12] Fix Damage Freeze: Dynamic Runtime ReviveUI Generation & GameOver Fallback
- Resolved issue where taking damage caused the game to halt with `Time.timeScale = 0f` due to uninstantiated `ReviveUI` in existing scenes:
  - Added `EnsureReviveUI()` in [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs) to dynamically construct the `RevivePanel` (popup card, 5s countdown text, 20-coin revive button, rewarded ad revive button, skip button) on the canvas at runtime if missing from the scene.
  - Added on-demand safety check in `HandleGameStateChanged(GameState.Revive)`: if `reviveUI` is missing, it dynamically creates it on the fly, and if still null, immediately falls back to `GameManager.Instance.ConfirmGameOver()`, guaranteeing the game never stays frozen.
  - Added `Init(...)` and `BindButtonListeners()` to [ReviveUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs) to wire interactive button clicks and countdown logic when initialized dynamically.
  - Added `EnsureCoinCard()` in [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs) to dynamically instantiate the HUD coin counter if missing from the active scene.
  - Added player and camera null-safety fallbacks in `RevivePlayer()` in [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs).
  - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-13] Implement Phase 3: Power-ups & Dynamic Platform Mechanics (Spring Pads, Coin Magnet & Fragile Platforms)
- Created [SpringPad.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SpringPad.cs) bouncy launch pad item:
  - Detects landing cat collisions when falling (`linearVelocity.y <= 1.0f`).
  - Calls `player.SuperBounce(bounceForce = 18f)` for an acrobatic super-jump launch.
  - Plays a 3-stage squash & stretch compression rebound animation routine.
- Created [MagnetItem.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs) coin magnet power-up:
  - Features gentle floating hover bobbing animation.
  - On pickup, activates the magnet on the cat via `player.ActivateMagnet(duration = 8f)`.
  - Recycles cleanly back into the object pool with zero GC allocations.
- Created [FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs) crumbling platform mechanic:
  - Distinct amber visual tint alerting players to fragile status.
  - Detects when the cat lands on the top surface, initiates a warning wobble shake and flash for 0.55s before crumbling away (disabling collider and renderer).
  - Resets state cleanly when recycled back into the pool.
- Generated and imported 128x128 pixel art sprites in `Assets/_MyProject/Sprites/`:
  - `SpringPad.png`: Metallic coiled spring with red top cushion.
  - `MagnetItem.png`: Classic red horseshoe magnet with silver tips and golden sparkles.
- Updated [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs):
  - Added `SuperBounce(float bounceForce)` to launch the cat upward while setting aerial poses.
  - Added `ActivateMagnet(float duration)`, `IsMagnetActive`, and `MagnetRemainingTime`.
  - Implemented `AttractNearbyFish()` in `Update()`: smoothly pulls nearby pooled `FishTreat` items within a 5-unit radius directly to the cat.
- Updated [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs):
  - Attached pooled `SpringPad` and `MagnetItem` child GameObjects, plus `FragilePlatform` components, to all pooled platforms during `InitializePool()`.
  - Implemented mutually exclusive spawning during platform recycling (10% Enemy, 15% Spring Pad, 8% Magnet Power-up, 35% Fish Treat).
  - Configures fragile platforms (20% chance on non-vertical platforms without enemy or spring pad).
  - Strictly follows zero runtime `Instantiate` or `Destroy` gameplay constraints.
- Updated [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs):
  - Added dynamic `MagnetBadge` indicator showing real-time magnet countdown timer (e.g., `MAGNET: 7.8s`) with `EnsureMagnetBadge()` runtime self-healing.
- Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs):
  - Configured Point filtering on `SpringPad.png` and `MagnetItem.png`.
  - Assigned sprite references to `PlatformManager`.
  - Integrated `MagnetBadge` into the HUD UI hierarchy.
  - Successfully regenerated `GameplayScene.unity` and `PrototypeScene.unity` in batchmode.
- Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-13] Fix Platform Pooling Runaway Bug (Platforms Disappearing After Climb)
- Resolved critical bug where platforms stopped appearing after the player climbed past the initial platform set:
  - **Root Cause**: In [FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), `ResetFragile()` contained `transform.localPosition = initialLocalPos;`, which was captured in `OnEnable()` at scene start (Y = -3f). Whenever a platform below the camera was recycled and positioned at the top of the tower, `ResetFragile()` instantly teleported the platform back to Y = -3f. This triggered repeated immediate recycling every frame, causing `highestPlatformY` to skyrocket into thousands of meters above the camera and leaving no platforms visible on screen.
  - **FragilePlatform Position Decoupling**: Removed all position overrides from [FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs). Platform positioning is now strictly managed by `PlatformManager`. `FragilePlatform` only manages horizontal wobble relative to its active position during crumble and resets its collider/renderer state.
  - **Dynamic Top-Platform Query**: Added `GetHighestPlatformY(GameObject excludePlatform)` in [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to dynamically compute the actual highest platform in the scene, preventing drift. Added camera viewport anchor safeguard (`baseTopY < cameraY + 5.5f`) so recycled platforms are always placed within reachable distance above the player.
  - **Collider State Restoration**: Explicitly guaranteed `collider.enabled = true` in `ConfigurePlatformShape()` in [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) so crumbled platforms reliably regain physical collision when recycled.
- Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-13] Decommission Bouncy Spring Pad Mechanic & Codebase Cleanup
- Completely removed the bouncy spring pad mechanic following design evaluation (platforms in Cat Climb are solid obstacles rather than one-way pass-throughs, which made high vertical spring trajectories launch into the underside of platforms):
  - **PlatformManager.cs**: Removed `springPadSprite`, `springPadSpawnChance`, and `springPadScale` serialized fields; removed spring pad instantiation and attachment from `InitializePool()`; removed spring pad rolls and position adjustments from `RecyclePlatform()`; eliminated runtime legacy `Destroy()` checks to preserve zero-allocation gameplay performance.
  - **SceneSetup.cs**: Removed `SpringPad` sprite import reference, assignment to `PlatformManager`, and texture Point filter mode inclusion.
  - **Assembly-CSharp.csproj**: Removed `SpringPad.cs` from project compilation list.
  - **Asset & Script Cleanup**: Deleted `Assets/_MyProject/Scripts/SpringPad.cs`, `SpringPad.cs.meta`, `Assets/_MyProject/Sprites/SpringPad.png`, and `SpringPad.png.meta`.
  - **Build Verification**: Verified 0 errors and 0 warnings on both runtime and editor assemblies with `dotnet build`.

## [2026-10-14] Fix Magnet Power-Up: Dynamic Attraction & Position Override Decoupling
- Resolved issue where picking up the coin magnet power-up failed to pull Fish Treats to the player:
  - **Root Cause**: In [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), `Update()` was unconditionally executing `transform.localPosition = new Vector3(initialLocalPos.x, newY, initialLocalPos.z)` every frame to perform the idle hover bob. This immediately canceled out and snapped back any world-position displacement applied by the magnet in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), causing treats to remain frozen in place on their platforms.
  - **Dynamic Attraction Architecture**:
    - Added `isAttracted` state and `StartAttraction()` in [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs). When magnetized, the idle local position override is bypassed, and the treat smoothly flies in world coordinates directly towards the cat with dynamic velocity (`Mathf.Max(magnetPullSpeed, dist * 4.0f)`).
    - Added self-detection in `FishTreat.Update()` for active magnets within range, providing dual-layer reliability alongside `PlayerController.AttractNearbyFish()`.
    - Added visual magnetic sparkle tint (`new Color(1f, 0.95f, 0.65f, 1f)`) while flying.
    - Guaranteed collection upon reaching proximity (`dist <= 0.65f`) as well as on physics trigger collision.
  - **PlayerController Enhancements**:
    - Exposed static `Instance` singleton for zero-cost runtime access by items.
    - Expanded `magnetRadius` from 5.0 to 7.5 units to comfortably pull coins across adjacent platform tiers.
    - Increased `magnetPullSpeed` from 12 to 18 units/s to ensure fast, satisfying suction even during high-velocity vertical cat climbs and jumps.
    - Tagged player GameObject with `"Player"` in `Awake()`.
  - **MagnetItem Fallback**: Added `PlayerController.Instance` fallback in [MagnetItem.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs) `OnTriggerEnter2D` to ensure 100% reliable pickup trigger detection.
  - **Build Verification**: Verified 0 errors and 0 warnings on both runtime and editor assemblies with `dotnet build`.

## [2026-10-14] Implement Phase 4: Game Feel & Sensory Juice
- Fully implemented **Phase 4: Game Feel & Sensory Juice** to deliver satisfying hybrid-casual mobile game tactile feedback:
  - **Camera Trauma Screen Shake ([CameraFollowTarget.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/CameraFollowTarget.cs))**:
    - Implemented decaying Perlin noise trauma shake engine with quadratic response curve (`trauma * trauma`) for punchy visceral impacts.
    - Integrated with `AddTrauma(0.6f)` on hazard damage, `AddTrauma(0.22f)` on fragile platform collapse, and `AddTrauma(0.18f)` on altitude milestone achievements.
  - **Procedural Squash & Stretch ([PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
    - Dynamic landing squash proportional to downward impact velocity (`1.15x - 1.35x` horizontal squash, `0.65x - 0.85x` vertical compression).
    - Vertical jump launch stretch (`0.8x` horizontal, `1.25x` vertical).
    - Lateral wall-kick stretch (`1.22x` horizontal, `0.8x` vertical) into the kick trajectory.
    - Smooth zero-allocation spring recovery via Framerate-independent `Lerp` in `Update()` (`squashRecoverySpeed = 14f`).
  - **Zero-Allocation Particle Systems ([FXManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FXManager.cs))**:
    - Created `FXManager` singleton with pre-allocated pooled particle systems:
      - `JumpDust`: Emits directional soft dust puffs at the cat's feet on jump takeoff, platform landing, and wall kicks.
      - `CoinSparkle`: Emits radiant golden starburst particles when collecting [FishTreat](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs).
      - `PlatformDebris`: Emits crumbling amber rock/debris fragments when a [FragilePlatform](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs) collapses.
  - **Dynamic Streak & Altitude Toast System ([GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs), [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs))**:
    - Created `EnsureToastBanner()` self-healing floating card with pop-in scale bounce (`1.35x -> 1.0x`), 1.0s hold, and smooth fade-out.
    - Integrated combo streak milestones on consecutive platform landings ("3x COMBO!", "5x STREAK!", "ON FIRE!", "UNSTOPPABLE!").
    - Integrated altitude milestone celebrations every 25 meters in [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) ("25m REACHED!", "50m SKY HIGH!", "100m STRATOSPHERE!", "200m SPACE CAT!").
  - **SceneSetup & Build Verification**:
    - Registered `FXManager` in `SceneSetup.cs` and project assembly definitions.
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.
## [2026-10-14] Fix Fish Treat & Wall Spike Overlap with Multi-Layer Spatial Clearance
- Resolved issue where collectible fish treats and lethal wall spikes spawned at identical or intersecting coordinates on the side walls:
  - **Root Cause**: Platforms generated flush against the left (`X = -maxX`) or right (`X = maxX`) walls spawned child [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs) collectibles at the platform center directly inside the lethal polygon bounds of wall spikes (`WallSpike`). Furthermore, [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs) randomized spike heights without checking if an active platform or fish treat occupied that vertical height on the wall.
  - **Zero-Allocation Active Item Tracking**:
    - Added static tracking lists `ActiveFishTreats` in [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs) and `ActiveMagnetItems` in [MagnetItem.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs).
    - Automatically registered on `OnEnable()` and unregistered on `OnDisable()` / `OnDestroy()` without runtime garbage collection.
  - **Platform & Item Spatial Clearance Exclusion ([PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
    - Updated `IsValidPlacement`: checks `WallManager.Instance.IsSpikeNear(...)` so candidate platforms near the wall never physically clip through active wall spikes.
    - Updated `InitializePool()` and `RecyclePlatform()`: pre-checks candidate item world coordinates against `WallManager.Instance.IsSpikeNear(...)` with a 1.35-unit clearance threshold, suppressing item spawning whenever a wall spike is present on that side.
  - **Spike Spatial Exclusion & Real-Time Validation ([WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs))**:
    - Added public singleton accessor `WallManager.Instance` and deterministic `EnsureInitialized()` helper.
    - Added `IsSpikeNear(worldX, worldY, verticalClearance)` query API.
    - Added `IsConflictWithItemOrPlatform(candidateY, isLeft)`: checks candidate spike heights against active fish treats, magnet items, and platforms flush to that wall before activating a spike.
    - Added real-time per-frame safety cleanup in `ValidateSpikePositions()` via `ValidateSpikesAgainstItems(...)`: immediately deactivates any active spike that overlaps an active collectible item, preventing unfair player deaths.
  - **Editor Clearance Validator ([FishSpikeClearanceValidator.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
    - Added validation menu utility under `Tools -> MyProject -> Validate Fish-Spike Spatial Clearance`.
  - **Build Verification**:
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.
## [2026-10-14] Implement Phase 5: Retro Audio System, Biome Atmospheres & Movement Polish
- Completed **Phase 5: Biomes, Audio & Polish** delivering full sensory immersion and progression:
  - **Zero-Allocation Retro Audio Engine ([AudioManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs))**:
    - Created `AudioManager` singleton managing an 8-channel pre-allocated `AudioSource` pool with round-robin channel allocation.
    - Synthesized 8 crisp, custom 16-bit 44.1kHz retro sound effects in `Assets/_MyProject/Audio/` using mathematical waveform synthesis:
      - `sfx_jump.wav`: cute bouncy upward chirp.
      - `sfx_wallkick.wav`: punchy acrobatic wall kick whoosh.
      - `sfx_coin.wav`: two-tone sparkling chime for golden fish treats.
      - `sfx_magnet.wav`: uplifting 4-note ascending powerup arpeggio with shimmer.
      - `sfx_crumble.wav`: crunchy stone rumble on fragile platform collapse.
      - `sfx_hit.wav`: blunt hazard impact on damage.
      - `sfx_streak.wav`: celebratory fanfare for combos, milestones, and achievements.
      - `sfx_click.wav`: snappy UI button press.
    - Integrated organic micro-pitch variation (±4-8%) on repetitive actions to eliminate ear fatigue.
    - Integrated persistent audio settings (`CatClimb_AudioEnabled`, `CatClimb_SFXVolume`) with `PlayerPrefs`.
    - Wired audio triggers across gameplay: [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [MagnetItem.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs), [FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs), and all UI buttons.
  - **Audio Settings Toggle ([MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs))**:
    - Added self-healing sound toggle button (`🔊` / `🔇`) on Main Menu with immediate visual state synchronization and persistent storage.
  - **Dynamic Height Biomes & Altitude Atmospheres ([BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs))**:
    - Created `BiomeManager` to dynamically transition the world atmosphere across 4 distinct altitude tiers:
      - **Alley Dawn** (0m - 50m): Deep Slate Twilight (`#1A202C`).
      - **Rooftops Sunset** (50m - 150m): Amber Plum Sunset (`#3D2138`).
      - **Stratosphere** (150m - 300m): Cosmic Deep Indigo (`#121631`).
      - **Deep Space** (300m+): Starlight Velvet Orbit (`#0A0A14`).
    - Smoothly interpolates the camera background color and triggers celebratory toast announcements ("BIOME: ROOFTOPS SUNSET!", etc.) with fanfare upon discovering new biomes.
  - **MovingPlatform Hazard Safety ([MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs))**:
    - Added dynamic safety check against `WallManager.Instance.IsSpikeNear(...)` in `WillOverlapOtherPlatform`, preventing moving platforms from oscillating into active wall spikes.
  - **Build Verification**:
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-15] Implement Phase 6 & Phase 7: Mobile Basics, Game Feel Polish, Meters Score, FTUE Tutorial & GameOver Rework
- Successfully implemented and verified **Phase 6** (Mobile Basics & Tactile Polish) and **Phase 7** (Progression, Clarity & Retention) according to the user-approved enhancement roadmap:
  - **Mobile Foundation & Lifecycle ([AppBootstrap.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AppBootstrap.cs))**:
    - Created `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]` bootstrap that locks `Application.targetFrameRate = 60`, `QualitySettings.vSyncCount = 0`, enforces Portrait orientation, disables landscape autorotation, and sets `SleepTimeout.NeverSleep`.
    - Auto-pause active runs on Android/iOS app pause (`OnApplicationPause`, `OnApplicationFocus`) and safely flushes pending save data to disk in [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs).
    - Batched disk writes via `FlushSave()`, eliminating runtime frame spikes previously caused by `PlayerPrefs.Save()` calls on every coin pickup.
  - **Haptic Tactile Engine ([Haptics.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Haptics.cs))**:
    - Created Android JNI `Vibrator` / `VibrationEffect` engine supporting `Light` (12ms), `Medium` (28ms), `Heavy` (45ms), and `DoublePulse` (celebration fanfare), with safe fallbacks and persistent settings toggle (`CatClimb_Haptics`).
    - Hooked tactile pulses into jump launches, wall kicks, combat impacts, combo streaks, personal best breakthroughs, and game over fanfare.
  - **Player Physics & Input Polish ([PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
    - **Fixed Procedural Scale Stagnation**: Removed permanent `LateUpdate` scale reset override `(0.5, 0.5, 1)` that previously suffocated procedural squash & stretch animations; dynamic squash and stretch now organically springs back via framerate-independent `Lerp` in `Update`.
    - **Instant Jump Response**: Eliminated pre-jump crouch animation delay by applying physics velocity immediately on the input frame while transitioning directly into takeoff/rise frames.
    - **Input Forgiveness**: Implemented ledge coyote time (`0.1s`), pre-landing jump buffering (`0.12s`), wall-kick grace window (`0.1s`), and wall-kick lateral momentum lock (`0.22s`) so steering inputs no longer abruptly kill wall-kick arc trajectory.
    - **Combo Rework**: Shifted combo counter from raw jump spam to consecutive landings on new, higher platforms (`comboMinHeightGain = 0.6f`). Rewards fish treats (+1/+2/+3/+5) on milestones (3x, 5x, 8x, 12x).
    - **Zero-GC Touch Checks**: Cached `PointerEventData` & `RaycastResult` lists, replacing per-frame allocations during drag steering.
    - **Tilt Steering Toggled Off by Default**: Prevents unexpected horizontal drifting on devices without active gyro calibration.
  - **Unified Score Metric (Option A: Height in Meters)**:
    - Unified score across the entire game into physical climbing height in meters (`1 unit = 1m`).
    - Handled legacy migration in [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) `Awake()` (`CatClimb_BestMeters`), maintaining legacy points key for backwards compatibility.
    - Synchronized HUD ([GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs)), Main Menu ([MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs)), Shop ([ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs)), Missions ([MissionUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs)), and Game Over screen ([GameOverUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs)) to display clean, unified meters (`124m`, `BEST: 210m`).
  - **Notch & Safe Area Support ([SafeAreaFitter.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SafeAreaFitter.cs))**:
    - Created dynamic safe area fitter that conforms UI Canvas bounds to `Screen.safeArea`, guaranteeing HUD buttons and badges are never obscured by camera cutouts or Android gesture bars.
  - **Dynamic In-World Best Record Marker ([BestHeightMarker.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BestHeightMarker.cs))**:
    - Generates a golden dashed record line and world label (`BEST: 120m`) at the player's personal best altitude.
    - When surpassed, triggers screen trauma shake, double haptic pulse, golden starburst sparkle, celebratory toast, and a smooth fade-out.
  - **Contextual First-Time User Experience Tutorial ([TutorialUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/TutorialUI.cs), [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs))**:
    - Implemented a 3-step contextual FTUE overlay: Drag to Steer -> Touch Wall to Climb -> Tap to Wall-Kick -> Success!
    - Suppressed lethal wall spikes during the first 15 meters of the tutorial run to ensure a forgiving, rewarding learning curve for first-time players.
  - **Revamped Game Over & Quick Retry Flow ([GameOverUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs))**:
    - Animated slot-machine style meters count-up (`0m -> 124m`).
    - Celebratory record banner ("★ NEW BEST RECORD! ★" or "Only Xm from your best!").
    - Run summary statistics card (Fish Earned, Max Combo, Wall Kicks, Mice Defeated).
    - 1-tap "TRY AGAIN" quick restart button (`AutoStartNextRun`) and "MENU" button.
  - **Safe Revive Platform Detection ([PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
    - Added `TryGetSafeRespawnPoint` to position revived players strictly on stable, non-fragile, spike-clear, enemy-free platforms.
  - **Batchmode Scene Setup & Build Verification**:
    - Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to generate and wire all new systems.
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.
    - Executed Unity batchmode scene regeneration (`CreateGameplaySceneForce`) with exit code 0.

## [2026-10-16] Fix Game Over Action Button Layout & Menu Button Styling
- Resolved issue where the Main Menu button popped up in an awkward, crooked position overlapping the retry button with poor visual styling:
  - **Root Cause**: [GameOverUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs) had a runtime fallback that positioned the Home button at an arbitrary horizontal offset (`restartX - restartWidth * 0.28f`) and vertical offset (`restartY - 70f`), causing it to overlap the bottom-left corner of the `RestartButton` with an unstyled gray box (`#3D4761`) and cramped text.
  - **Symmetric Mobile Portrait Layout & Hierarchy**:
    - **Primary Action (TRY AGAIN)**: Centered at `anchor (0.5, 0.21)` with dimensions `460 x 96px`, styled in vibrant Coral Rose (`#FF616B`) with 34pt bold white text. Added a juicy subtle pulse animation (`pulseRestartButton`) for clear visual feedback.
    - **Secondary Action (MAIN MENU)**: Centered directly below at `anchor (0.5, 0.11)` with dimensions `360 x 76px`, styled in sleek Midnight Indigo (`#333D5C`) with 24pt bold soft-white text (`#EBF2FF`). Leaves a generous 106px spacing between buttons to prevent accidental taps.
    - **Rebalanced Element Anchors**: Unified vertical rhythm across the Game Over screen (`CelebrationBanner` at 0.77, `GameOverTitle` at 0.69, `FinalScoreText` at 0.57, `FishEarnedText` at 0.47, `HighScoreText` at 0.41, and `RunStatsText` at 0.33).
  - **SceneSetup Integration**:
    - Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to explicitly construct and serialize both `RestartButton` and `HomeButton` in the scene hierarchy with full references wired.
  - **Build Verification**:
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-10-16] Fix Undefined Tag 'Platform' Runtime UnityException
- Resolved `UnityException: Tag: Platform is not defined` triggered in `PlatformManager.IsPlatform`:
  - **Root Cause**: [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) called `go.CompareTag("Platform")`. In Unity, `CompareTag` throws a fatal runtime exception if the tag has not been manually defined in `TagManager.asset`.
  - **Zero-Allocation Robust Platform Detection**:
    - Replaced the tag check with pool equality checking, child hierarchy check (`IsChildOf`), component inspection (`MovingPlatform`, `FragilePlatform` directly and in parent), and fallback name matching (`go.name.Contains("Platform")`).
  - **Build Verification**:
    - Verified compilation with 0 errors and 0 warnings on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.



## [2026-10-17] Midway Codebase Audit & Optimization Pass (Post-Phase 7)
- **Completed Work**:
  - **1. Resume / Revive Altitude Preservation (`Assets/_MyProject/Scripts/GameManager.cs`)**:
    - Fixed a bug where `SetState(GameState.Playing)` overwrote `initialPlayerY = player.transform.position.y` whenever resuming from `Paused` or `Revive`, which reset `heightDiff` mid-run. `initialPlayerY` is now captured only on initial scene start and inside `StartGame()`.
  - **2. Unified Meters (`m`) & `BestMeters` Across Remaining UI Panels (`Assets/_MyProject/Scripts/UI/ShopUI.cs`, `RankingUI.cs`, `Editor/SceneSetup.cs`)**:
    - Replaced leftover `FT` labels and `HIGH_SCORE_KEY` fallbacks in `ShopUI` (`BEST: {currentHighScore}m`, `${skin.coinPrice} FISH / {skin.unlockScore}m`) and `RankingUI` (`YOUR RANK: #{userRank} (BEST: {userHighScore}m)`, `${entry.score}m`) with `BestMeters` / `BEST_METERS_KEY`.
  - **3. Zero-Allocation Moving Platform Physics & Balanced Spawn Threshold (`Assets/_MyProject/Scripts/MovingPlatform.cs`, `PlatformManager.cs`)**:
    - Replaced per-frame `Physics2D.OverlapBoxAll` calls in `MovingPlatform.WillOverlapOtherPlatform` and `MovePlatform` with a pre-allocated static `Collider2D[12]` buffer (`Physics2D.OverlapBox`), eliminating per-frame GC allocations across moving platforms.
    - Updated `movingPlatformScoreThreshold` from `100` (legacy points) to `20` (meters) with a `35%` `movingPlatformChance` on eligible platforms above 20m, and removed the global override in `MovingPlatform.Update()` that forced 100% of square/horizontal platforms to start moving simultaneously.
  - **4. Event Lifecycle, Haptics & Orientation Polish (`Assets/_MyProject/Scripts/BiomeManager.cs`, `FishTreat.cs`, `Haptics.cs`, `AppBootstrap.cs`, `UI/TutorialUI.cs`)**:
    - Unsubscribed `GameManager.Instance.OnGameStateChanged` in `BiomeManager.OnDestroy()` and switched biome toast notifications to `UIManager.Instance?.ShowToast(...)`.
    - Added `Haptics.Light()` on coin pickup in `FishTreat.Collect()` and cached `DoublePulsePattern` in `Haptics.cs` for zero-GC haptic waveforms.
    - Disabled `autorotateToPortraitUpsideDown` in `AppBootstrap.cs` and `SceneSetup.cs` to prevent upside-down screen flips on mobile.
    - Cached `Rigidbody2D` reference in `TutorialUI.cs` instead of calling `GetComponent<Rigidbody2D>()` every frame during the tutorial.
  - **5. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-17] Implement Phase 8: Difficulty Curve & Retention Meta
- **Completed Work**:
  - **1. Dynamic Altitude Difficulty Pacing ([DifficultyDirector.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/DifficultyDirector.cs))**:
    - Created `DifficultyDirector` singleton evaluating smooth `AnimationCurve` profiles across `0m -> 300m+` altitude:
      - Platform vertical spacing scales smoothly from `1.2m–2.1m` (`0m`) up to `1.85m–3.1m` (`300m+`).
      - Enemy mouse spawn probability scales from `5%` (`0m`) up to `24%` (`300m+`).
      - Fragile platform probability scales from `8%` (`0m`) up to `38%` (`300m+`).
      - Moving platform spawn chance (`0%` below `20m`, `25%` at `20m`, scaling to `55%` at `300m+`) and movement speed multiplier (`1.0x -> 1.85x`).
      - Wall spike density per 10m wall segment scales progressively (`1` spike `<35m`, `2` spikes `35–120m`, `3` spikes `120–240m`, `4` spikes `240m+`) alongside per-slot activation probability (`45% -> 88%`).
    - Integrated `DifficultyDirector` into [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs), [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs) (upgraded pool to 4 spikes per wall segment), [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs), and [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs).
  - **2. Consolidated Save Architecture & Daily Reset ([SaveData.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs))**:
    - Created JSON-backed `SaveData` manager (`CatClimb_Save_v1` in `PlayerPrefs`) with automatic backwards-compatible migration from legacy `PlayerPrefs` keys (`CatClimb_BestMeters`, `CatClimb_Coins`, unlocked skins, lifetime runs, enemies defeated).
    - Tracks daily mission counters (`dailyBestMeters`, `dailyRunsPlayed`, `dailyEnemiesDefeated`, `dailyFishCollected`, `dailyMaxFishSingleRun`, `dailyWallKicks`, `dailyMaxCombo`) with automatic local-midnight reset (`yyyyMMdd`) and batched dirty-flag `Flush()`.
    - Wired into [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) (`Awake`, `TriggerGameOver`, `FlushSave`).
  - **3. Rotating Daily Missions & Claimable Notification Badges ([MissionUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs), [MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [GameOverUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs))**:
    - Expanded `MissionUI` to a 12-template rotating pool across 7 `MissionType`s (`ReachHeight`, `PlayRuns`, `DefeatEnemies`, `CollectFishSingleRun`, `CollectFishDaily`, `WallKicksDaily`, `ReachCombo`), deterministically selecting 5 diverse daily missions per calendar day (`yyyyMMdd`).
    - Added live daily reset countdown timer (`COMPLETED: X/5 | RESETS IN HHh MMm`) and dynamic mission card binding.
    - Added claimable mission badge alerts on the Main Menu button (`DAILY MISSIONS (N!)`) and Game Over summary (`+X FISH • N MISSION READY!`).
  - **4. 7-Day Login Streak Modal ([DailyRewardUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/DailyRewardUI.cs), [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs))**:
    - Created self-healing `DailyRewardUI` popup with 7 escalating daily login rewards (`+25`, `+40`, `+60`, `+80`, `+100`, `+150`, `+250` Fish Treats on Day 7).
    - Automatically displays once per local calendar day upon entering the Main Menu.
  - **5. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile cleanly with **0 warnings and 0 errors**.

## [2026-10-17] Implement Phase 9: Biome Chiptune BGM, Settings Modal & Cosmetics Polish (Hats, Trails, Button Feedback)
- **Completed Work**:
  - **1. Synthesized Biome Chiptune BGM & Crossfade Audio Engine ([AudioManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs), [BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs))**:
    - Synthesized 4 looping 16-bit chiptune BGM tracks in `Assets/_MyProject/Audio/`:
      - `bgm_alley.wav`: Alley Dawn (`0m`, 132 BPM upbeat major-key bounce).
      - `bgm_rooftops.wav`: Rooftops Sunset (`50m`, 140 BPM sunset synth groove).
      - `bgm_stratosphere.wav`: Stratosphere (`150m`, 150 BPM soaring arpeggio).
      - `bgm_space.wav`: Deep Space (`300m+`, 156 BPM cosmic starlight melody).
    - Upgraded `AudioManager` with dual looping music channels (`musicSourceA`, `musicSourceB`) for smooth `1.1s` crossfades on biome transitions (`PlayBiomeMusic`), plus runtime procedural loop fallbacks (`EnsureRuntimeBGMFallbacks`).
    - Added automatic music ducking and pitch modulation during `Paused`, `Revive`, and `GameOver` states, and separated `IsMusicEnabled` / `MusicVolume` from `IsAudioEnabled` (SFX) / `SFXVolume`.
  - **2. Full Settings Modal ([SettingsUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SettingsUI.cs), [MainMenuUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [PauseUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs))**:
    - Created self-healing `SettingsUI` modal accessible from both the Main Menu (`SETTINGS` top-right button) and the mid-run Pause Menu (`PauseSettingsButton`).
    - Includes live toggles and step controls for **BGM Music** (`ON/OFF` + `25%/50%/75%/100%` volume), **Sound FX** (`ON/OFF` + `25%/50%/75%/100%` volume), **Vibration / Haptics** (`Haptics.IsEnabled`), **Tilt Steering / Gyro** (`PlayerController.SetTiltControlEnabled`), **Replay Tutorial** (`TutorialUI.TUTORIAL_PREF_KEY`), and studio credits.
  - **3. Expanded Cosmetics: Hats, Trails & Tabbed Shop ([ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
    - Generated 4 128x128 pixel-art hat sprites in `Assets/_MyProject/Sprites/`: `HatCrown.png` (Royal Gold Crown), `HatNinjaBand.png` (Shinobi Headband), `HatParty.png` (Party Cone Hat), and `HatAstro.png` (Space Cat Visor).
    - Added child `CatHatVisual` (`SpriteRenderer` synced with `flipX`) and `CatTrailVisual` (`TrailRenderer` supporting Sakura Petal, Golden Starlight, and Cyber Neon trails) in `PlayerController.ApplySelectedSkin()`.
    - Upgraded `ShopUI` with 3 interactive category tabs (`FUR SKINS`, `HATS`, `TRAILS`), pixel-art hat icon previews, and a live `EQUIPPED` loadout summary header.
  - **4. Universal Tactile Button Feedback & Panel Transitions ([ButtonPressFeedback.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs), [UIManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Created `ButtonPressFeedback` (`0.92x` unscaled press-down scale + light haptic pulse) and auto-attached it to all Canvas buttons via `UIManager.EnsureButtonPressFeedback()`.
    - Added smooth `0.15s` unscaled cubic-ease-out panel scale-in transitions (`AnimatePanelOpen`) when opening Shop, Missions, Leaderboard, and Pause screens.
  - **5. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile cleanly with **0 warnings and 0 errors**.

## [2026-10-17] Regenerate & Harmonize 16-Bit Pixel-Art Sprites Across All Animations, Items, Hazards, and Hats
- **Completed Work**:
  - **1. Root-Cause Audit of Existing Sprites (`Assets/_MyProject/Sprites/`)**:
    - Identified and resolved visual inconsistencies across the existing 21 cat animation frames where half used a side-profile model and half used a front-facing white-chested model, causing jarring head/body morphing during jumps, turns, and landings.
    - Identified duplicate/static frames (`pixel_cat_walk_2.png` and `pixel_cat_walk_4.png` were identical; `pixel_cat_climb.png`..`4.png` had minimal limb displacement; `pixel_cat_crouch_deep.png` had a stray floating pixel artifact).
    - Identified low-detail environment/cosmetic placeholders (`WallSpike.png` had a solid white block base, `GroundDirtOnly.png` had a green grass seam across its center, and `HatCrown.png`, `HatNinjaBand.png`, `HatParty.png`, and `HatAstro.png` were 16x16 procedural blocks).
  - **2. Cohesive 16-Bit Pixel-Art Sprite Sheet Generation & Precision Slicing**:
    - Generated cohesive 16-bit SNES/GBA pixel-art master sheets sharing a unified character design bible (warm orange `#F58B32` fur, `#C85216` tabby stripes, `#FCE5B8` cream muzzle/chest/paws, crisp dark 1px outlines) and extracted them onto `128x128` transparent RGBA canvases while preserving all existing `.png.meta` GUIDs:
      - **4-Frame Walk Cycle (`pixel_cat.png`, `pixel_cat_walk_2.png`, `pixel_cat_walk_3.png`, `pixel_cat_walk_4.png`)**: 4 distinct left-facing stride & passing poses aligned to paw baseline `y = 104` (`y = 103` on passing frames for natural gait bounce).
      - **4-Frame Wall Climb Cycle (`pixel_cat_climb.png`, `pixel_cat_climb_2.png`, `pixel_cat_climb_3.png`, `pixel_cat_climb_4.png`)**: 4 distinct vertical climbing frames with clear front/hind limb alternation, oriented facing left with front clinging paws aligned to `x = 22` and `bottom_y = 116`.
      - **Unified Jump, Crouch, Land, Idle & Turn States (`pixel_cat_idle.png`, `pixel_cat_turn.png`, `pixel_cat_crouch.png`, `pixel_cat_crouch_deep.png`, `pixel_cat_takeoff.png`, `pixel_cat_launch.png`, `pixel_cat_rise_1.png`, `pixel_cat_rise_2.png`, `pixel_cat_jump.png`, `pixel_cat_jump_up.png`, `pixel_cat_land.png`)**: Extracted from matching side-profile and 3/4-angle jump sheets, oriented left-facing by default, with grounded frames aligned to baseline `y = 104` and aerial frames centered at `(64, 64)`.
      - **4-Frame Mid-Air Melee Attack Cycle (`pixel_cat_attack_1.png` .. `pixel_cat_attack_4.png`)**: Wind-up, fierce lunge, full golden crescent claw slash arc, and mid-air recovery, oriented left-facing and scaled cleanly within `128x128` without clipping.
      - **Enhanced Collectibles, Hazards & Enemies (`EnemyMouse.png`, `WallSpike.png`, `FishTreat.png`, `MagnetItem.png`)**: Detailed 16-bit scurrying mouse (`bottom_y = 115`), riveted steel hazard spike with crimson warning tip flush at `y = 128`, golden taiyaki fish treat, and sparkling red horseshoe magnet.
      - **Enhanced Cosmetic Hats (`HatCrown.png`, `HatNinjaBand.png`, `HatParty.png`, `HatAstro.png`)**: High-detail 16-bit jeweled gold crown, flowing crimson shinobi headband, polka-dot party cone hat, and glass-domed astronaut visor.
      - **Regenerated 16-Bit Walls, Platforms & Floor (`pixel_wall_tile.png`, `GroundSprite.png`, `GroundSquare.png`, `GroundVertical.png`, `GroundDirtOnly.png`)**:
        - `pixel_wall_tile.png` (`1024x1024`): Seamless dark slate-blue & indigo castle masonry wall texture with beveled stone highlights, deep mortar crevices, and subtle moss tufts.
        - `GroundSprite.png` (`128x128` + updated `GroundSprite.png.meta` rect from legacy `900x260` to `128x128`): Horizontally tileable floor tile with vibrant emerald/lime grass blades overhanging layered terracotta soil and cobblestones.
        - `GroundSquare.png` (`128x128`): Floating platform block with a lush mossy turf cap and carved terracotta-and-stone masonry framed by a crisp dark 16-bit outline.
        - `GroundVertical.png` (`128x128`): Vertical stone pillar platform block with a mossy green top cap and stacked carved stone masonry filling the full `128x128` collider bounds.
        - `GroundDirtOnly.png` (`128x128`): Subterranean layered earth, pebble, and cobblestone fill block.
  - **3. Directional Consistency in Jump/Land Animation Transitions ([PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
    - Updated `AnimateJumpTransition()`, `AnimateLandingTransition()`, and `ApplySpriteState()` so `Idle`, `VerticalJump`, `JumpingTransition`, and `LandingTransition` consistently preserve `spriteRenderer.flipX = facingDirectionX > 0f` and sequence `crouchDeepSprite -> crouchSprite -> idleSprite` on landing without directional snapping.
  - **4. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-18] Generate & Integrate Dedicated Horizontally Long Platform Sprite (`GroundHorizontal.png`)
- **Completed Work**:
  - **1. Dedicated 5:1 Horizontal Platform Art ([GroundHorizontal.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/GroundHorizontal.png))**:
    - Generated a dedicated 16-bit SNES/GBA pixel-art wide horizontal platform ledge designed at a `5:1` aspect ratio with a lush emerald/lime mossy turf cap and 3 courses of warm terracotta-and-stone masonry bricks with hanging ivy accents.
    - Processed and pre-fitted the `5:1` wide ledge onto a `128x128` Single-sprite canvas (`GroundHorizontal.png` + `GroundHorizontal.png.meta`) so that when `PlatformManager` applies the `(1.5f, 0.3f, 1f)` horizontal platform scale, the pixels decompress back to their exact native `1:1` square pixel proportions without any horizontal stretching or vertical squashing, while maintaining a 1:1 `BoxCollider2D` match (`1.28 x 1.28`).
  - **2. Runtime & Scene Builder Integration ([PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Added `public Sprite groundHorizontalSprite` to `PlatformManager` with automatic runtime/editor fallback loading from `Assets/_MyProject/Sprites/GroundHorizontal.png`.
    - Updated `ConfigurePlatformShape()` so `shapeChoice == 2` (Horizontally Long Rectangle) assigns `groundHorizontalSprite`.
    - Updated `SceneSetup.cs` to import `GroundHorizontal.png` with `FilterMode.Point` and wire it to `PlatformManager.groundHorizontalSprite`.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-19] Align Cat Grounded & Climbing Sprites with `CircleCollider2D` Bounds
- **Completed Work**:
  - **1. Root-Cause Diagnosis**:
    - The Cat's `CircleCollider2D` has `radius = 0.25f` on the parent (`scale = 1.0`), while the `Visual` child has `localScale = (0.5f, 0.5f, 1f)` on a `128x128` (`1.28x1.28` world units) sprite canvas.
    - In pixel space on the `128x128` canvas (centered at `(64, 64)`), `0.25` world units equals `50` sprite pixels (`0.25 / 0.5 * 100 = 50px`), meaning the physical collider's bottom tangent is at `y = 114` (`64 + 50`) and its left/right wall tangents are at `x = 14` (`64 - 50`) and `x = 114` (`64 + 50`).
    - Previously, grounded cat frames were placed with their paws at `bottom_y = 104` (`10px` above the collider bottom) and climbing frames were placed at `left_x = 22` (`8px` away from the wall tangent), making the cat appear to float above the floor/platforms and hover off the wall while climbing.
  - **2. Sprite Canvas Re-Alignment (`Assets/_MyProject/Sprites/`)**:
    - Shifted all grounded cat sprites ([pixel_cat.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat.png), [pixel_cat_walk_2.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_walk_2.png), [pixel_cat_walk_3.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_walk_3.png), [pixel_cat_walk_4.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_walk_4.png), [pixel_cat_idle.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_idle.png), [pixel_cat_turn.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_turn.png), [pixel_cat_crouch.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_crouch.png), [pixel_cat_crouch_deep.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_crouch_deep.png), [pixel_cat_land.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_land.png), [pixel_cat_takeoff.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_takeoff.png)) to `bottom_y = 121` (`120` on passing walk frames) so all 4 paws sit firmly on the grass turf of the floor and platforms.
    - Shifted all 4 climbing cat sprites ([pixel_cat_climb.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_climb.png) through [pixel_cat_climb_4.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_climb_4.png)) from `left_x = 22` to `left_x = 12` so both front and hind clinging paws make direct contact with the left/right wall surfaces.
    - Updated `CatHatVisual` local Y offset in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) from `0.40f` to `0.25f` to stay locked to the cat's head at the new grounded baseline.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile cleanly with **0 warnings and 0 errors**.

## [2026-10-19] Fix Cosmetic Hat Sizing & Dynamic Head Tracking Across Cat States
- **Completed Work**:
  - **1. Root-Cause Diagnosis**:
    - Each cosmetic hat (`HatCrown.png`, `HatNinjaBand.png`, `HatParty.png`, `HatAstro.png`) occupies ~90-108px on a `128x128` canvas so it renders crisply in the Shop UI icon preview, while the Cat's head in the `128x128` cat sprite is ~28px wide and located at `x ≈ 30..42` (facing left) or `x ≈ 86..98` (when `flipX == true`).
    - Previously, `CatHatVisual` in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) used `localScale = (0.85f, 0.85f, 1f)` and a fixed `localPosition = (0f, 0.25f, 0f)` at the horizontal center of the cat's body, making the hat as large as the cat's entire body and centered over the torso instead of the head.
  - **2. Centered Hat Sprites & Dynamic Head-Tracking (`UpdateHatTransform()`)**:
    - Centered all 4 hat sprites at `(64, 64)` on their `128x128` canvases so `hatRenderer.flipX` flips symmetrically around the hat center while keeping Shop UI previews large and sharp.
    - Added `UpdateHatTransform()` in [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) (called in `ApplySelectedHat()` and every frame in `LateUpdate()`):
      - Scales `CatHatVisual` to `0.30f–0.38f` (~28-34px effective width) to fit the cat's head between the ears.
      - Tracks the exact `(headX, headY)` anchor for each animation pose (`idle`, `walk`, `crouch`, `crouch_deep`, `climb`, `takeoff`/`launch`/`rise`, `jump`, `attack`) and automatically mirrors `finalX = -finalX` whenever `spriteRenderer.flipX` is true.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-21] Mid-Term Project Audit, Scene Serialization Sync, Zero-GC & Gameplay Polish
- **Completed Work**:
  - **1. Sprite Metadata Consistency & Orphaned Asset Cleanup (`Assets/_MyProject/Sprites/`)**:
    - Fixed [pixel_cat_land.png.meta](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/pixel_cat_land.png.meta) (`spriteMode: 1`, `filterMode: 0`) so the landing squash frame imports as a single crisp point-filtered sprite.
    - Fixed [WallSpike.png.meta](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/WallSpike.png.meta) (`filterMode: 0`, unique `internalID: 6430586502735498455`) and [GroundHorizontal.png.meta](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/GroundHorizontal.png.meta) (unique `internalID: 7447137555358091272`) to eliminate sub-asset ID collisions with `Floor.png.meta` and `Ground.png.meta`.
    - Removed dangling `.meta` files (`pixel_cat_walk_2.jpg.meta`, `pixel_cat_walk_4.jpg.meta`) and unused scratch sprite sheets (`attack_frame_1..4.png`, `jumping_sheet.png`, `raw_attack.png`, `walk_to_jump_sheet.png` + `.meta`s).
    - Updated [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs) to include `pixel_cat_land.png` in `SetAsSprite()` and added `"WallSpike"` and `"Hat"` to the `FilterMode.Point` check.
  - **2. Scene YAML Serialization (`GameplayScene.unity` & `PrototypeScene.unity`)**:
    - Directly serialized `bgmAlley`, `bgmRooftops`, `bgmStratosphere`, `bgmSpace`, `groundHorizontalSprite`, `movingPlatformScoreThreshold: 20`, `movingPlatformChance: 0.35`, `hatCrownSprite`, `hatNinjaBandSprite`, `hatPartySprite`, and `hatAstroSprite` into [GameplayScene.unity](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/GameplayScene.unity) and [PrototypeScene.unity](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/PrototypeScene.unity), and wrote `Assets/_MyProject/rebuild_scene.flag`.
  - **3. Gameplay, Physics & Visual Polish**:
    - [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs): Changed `WallSpike` renderer color to `Color.white` when `spikeSprite != null` so `WallSpike.png` renders its true pixel-art metallic/crimson colors instead of a dark red tint override.
    - [FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs): Hid any uncollected `FishTreat` or `MagnetItem` child when a fragile platform finishes crumbling so items never float in mid-air.
    - [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs): Removed the redundant premature `movingComp.ConfigureMovement(...)` call inside `ConfigurePlatformShape()`.
    - [PauseUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs) & [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs): Rebalanced vertical anchors on `PauseCard` so `ContinueButton` never crowds `PauseSub`.
  - **4. Zero-GC Frame Optimizations & Unified SaveData Persistence**:
    - [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs): Cached `activeHatId`, `activeHatScale`, `activeHatOffsetX`, and `activeHatOffsetY` in `ApplySelectedHat()` and pre-warmed `runtimeHatSprites` to eliminate per-frame `PlayerPrefs.GetString` lookups in `LateUpdate()`.
    - [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs) & [RankingUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs): Throttled magnet countdown string formatting to tenths of a second (`lastDisplayedMagnetTenths`) and replaced LINQ `.OrderByDescending().ToList()` with in-place `List<LeaderboardEntry>.Sort(...)`.
    - [SaveData.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs), [ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs), & [Enemy.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Enemy.cs): Added `selectedHat`, `unlockedHats`, `selectedTrail`, and `unlockedTrails` to `SaveData.SaveModel` with automatic migration from `PlayerPrefs`, and synced `totalRuns` and `lifetimeDefeatedEnemies` in `SaveData.Current`.
  - **5. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-24] Prevent Dual-Wall Blockades & Enforce Passable Gaps in All Directions
- **Completed Work**:
  - **1. Shared Wall-Lane & Passable-Gap Rules ([`WallLanes`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs#L9-L83))**:
    - Defined shared `WallLanes` rules (`LaneWidth = 1.0f`, `MinLaneStagger = 1.6f`, `MinPassableGap = 1.0f`, `MinOpeningWidth = 1.8f`, `StepMinBelow = 0.6f`, `StepMaxBelow = 2.2f`), synchronized with Inspector-tunable fields on `WallManager`.
    - Implemented `WallLanes.IsWallGapValid(float gap)`: requires any gap between a platform and a wall to be either completely flush (`gap <= 0.02f`) or at least `MinPassableGap` (`1.0f` = 2× cat width) wide.
    - Implemented `WallLanes.ArePlatformRectsSeparatedEnough(Rect r1, Rect r2)`: enforces a minimum clearance of `MinPassableGap` (`1.0f`) in **all** directions between platforms (left-to-right, top-to-bottom stacked gaps, and diagonal corner-to-corner distance), expanded by any `MovingPlatform` travel range.
  - **2. Unified Dual-Wall Blockade Prevention with Stepping-Stone Exception ([PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs), [MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs))**:
    - Added `PlatformManager.IsLaneBlockedByPlatform(...)` and `WallManager.IsLaneBlockedBySpike(...)` so both spikes and wall-flush platforms are treated uniformly as wall-lane blockers across all 4 combinations (`spike vs spike`, `spike vs platform`, `platform vs spike`, `platform vs platform`).
    - Added `PlatformManager.HasSteppingStone(...)` (Option B): opposite-wall blockers within `MinLaneStagger` (`1.6f`) vertically are permitted **only** when the central horizontal opening is `>= 1.8f` wide (automatically rejecting dual flush horizontal platforms whose opening is `1.385f`) AND a solid, non-fragile, non-moving, enemy-free middle platform (outside both wall lanes) sits `0.6f..2.2f` below the blockade under the opening.
    - Replaced the unvalidated random-X placement fallback in `InitializePool()` and `RecyclePlatform()` with a validated center-shaft fallback (`x = 0f`), which leaves `>= 1.65f` clearance to both walls.
    - Validated `MovingPlatform` full vertical travel range (`±moveRange`) before enabling movement, and updated `MovingPlatform.WillOverlapOtherPlatform()` to maintain `MinPassableGap` vertical separation.
    - Added Scene View debug gizmos (`OnDrawGizmos`) to `WallManager` and `PlatformManager` and self-tests (`RunLaneSelfTest`) to [FishSpikeClearanceValidator.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs).
  - **3. Prevent Spikes from Disappearing on Magnet Pickup ([FishTreat.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs), [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
    - Exposed `FishTreat.IsAttracted` and ignored attracted/flying `FishTreat`s in `WallManager.IsConflictWithItemOrPlatform()` and `WallManager.ValidateSpikesAgainstItems()`, fixing the bug where magnetized fish treats flying past wall spikes caused `WallManager` to deactivate the spikes mid-screen.
    - Restricted runtime `ValidateSpikePositions()` calls in `WallManager.Update()` to only run when wall segments recycle and only on off-screen spikes above the camera (`y >= cameraY + 5.5f`), ensuring visible on-screen spikes never pop out.
    - Included `MovingPlatform.MoveRange` when checking item-to-spike vertical clearance at spawn time so moving platforms never carry collectibles into spikes.
  - **4. Real Cat Breed Skins & Multi-Frame Pixel-Art Coat Generation ([ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Replaced flat color-tint skins (`Sakura Pink`, `Shadow Ninja`, `Champion Gold`, `Cyber Neon`) with 5 authentic real-world cat breeds: **Orange Tabby** (`orange`), **Calico Cat** (`calico`), **Siamese Cat** (`siamese`), **Russian Blue** (`russian_blue`), and **Tuxedo Cat** (`tuxedo`), with automatic backwards-compatible migration from legacy skin IDs.
    - Generated and imported 4 dedicated 16-bit `128x128` RGBA pixel-art cat breed sprites in `Assets/_MyProject/Sprites/`: [Skin_Calico.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/Skin_Calico.png), [Skin_Siamese.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/Skin_Siamese.png), [Skin_RussianBlue.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/Skin_RussianBlue.png), and [Skin_Tuxedo.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/Skin_Tuxedo.png).
    - Updated `ShopUI` (`CAT BREEDS` tab) to display each breed's pixel-art portrait sprite on its Shop card (`PlayerController.GetOrCreateRuntimeBreedPreviewSprite`).
    - Implemented `CreateBreedRemappedSprite()` in `PlayerController.cs` to transform and cache all 22 cat animation frames (`walk 1..4`, `idle`, `turn`, `crouch`, `crouch_deep`, `takeoff`, `launch`, `rise 1..2`, `jump`, `jump_up`, `climb 1..4`, `attack 1..4`) with each breed's multi-zone coat pattern (Calico tri-color patches, Siamese chocolate seal points & sapphire-blue eyes, Russian Blue silver-slate coat & emerald eyes, Tuxedo black coat with snow-white bib/socks & amber eyes) rendered at `Color.white` without flat color tinting.
  - **5. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-25] Complete Phases A–D: Biome Visuals & Ambient FX, Crumbling Platform Item Persistence, Catnip Shield Power-Up, 60 FPS Mobile Boot & Official App Icon
- **Completed Work**:
  - **1. Phase A — Biome Environmental Tints & Ambient Atmosphere ([BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs), [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs), [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
    - Extended `BiomeManager.BiomeTier` with `wallTint`, `platformTint`, and `ambientParticleColor` across all 4 altitude tiers (**Alley Dawn 0m**, **Rooftops Sunset 50m**, **Stratosphere 150m**, **Deep Space 300m+**) and exposed smoothly interpolated `CurrentWallTint` and `CurrentPlatformTint`.
    - Added a world-space ambient particle emitter (`BiomeAmbientFX`) in `BiomeManager` that follows the camera vertically and smoothly shifts particle colors from warm alley fireflies to sunset embers, stratosphere mist motes, and deep-space starlight.
    - Updated `WallManager` and `PlatformManager` to tint wall segments and non-fragile platforms with the active biome's palette while preserving the distinct cracked-amber warning tint on `FragilePlatform`s.
  - **2. Phase B — Keep Items Active When Crumbling Platforms Collapse & Add "Catnip Shield" Power-Up ([FragilePlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), [MagnetItem.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs), [PlayerController.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [GameplayHUDUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
    - Removed the child-item deactivation block in `FragilePlatform.CrumbleRoutine()` so uncollected `MagnetItem`, `ShieldItem`, and `FishTreat` pickups remain active and hovering in place after a crumbling platform collapses beneath them.
    - Generated and imported `Assets/_MyProject/Sprites/ShieldItem.png` (`128x128` RGBA pixel-art cyan/emerald energy bubble with a golden cat-paw core).
    - Implemented `ShieldItem` (`MagnetItem.cs`) and pooled it on safe platforms above `15m` in `PlatformManager` (`shieldSpawnChance = 0.045f`, mutually exclusive with `MagnetItem` and `Enemy`).
    - Added `ActivateShield(float duration)` and `TryConsumeShieldOnHit(GameObject hazardGo)` in `PlayerController.cs`: renders a pulsing translucent cyan bubble around the cat (`ShieldBubbleVisual`), absorbs a wall-spike or mouse-enemy hit without dying (defeating the mouse if hit), triggers a shield-shatter sparkle/dust burst + camera shake + `1.1s` post-break invulnerability, and bounces the cat safely upward/inward.
    - Added `ShieldBadge` (`SHIELD: Xs`) to `GameplayHUDUI.cs` with tenths-of-a-second throttled text updates.
  - **3. Phase C & D — Standalone Mobile Boot, Runtime Audio Fallbacks & Store App Icon ([GameManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs), [AudioManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Configured `Application.targetFrameRate = 60` and `Screen.sleepTimeout = SleepTimeout.NeverSleep` in `GameManager.Awake()`.
    - Added `SynthesizeRuntimeSFX` in `AudioManager.EnsureRuntimeBGMFallbacks()` so standalone Android builds always have zero-allocation synthesized SFX fallbacks even if an AudioClip reference is missing.
    - Generated `Assets/_MyProject/Sprites/AppIcon_CatClimb.png` (`512x512` RGBA pixel-art store icon) and wired `SceneSetup.cs` to import `ShieldItem.png` and `AppIcon_CatClimb.png` and trigger automatic scene regeneration via `rebuild_scene.flag`.
  - **4. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-25] Implement Option A: 4 Vertically Scrolling Pixel-Art Biome Parallax Backdrops
- **Completed Work**:
  - **1. Generated 4 Seamless 9:16 Vertical Pixel-Art Biome Backdrops (`Assets/_MyProject/Sprites/BG_*.png`)**:
    - [BG_Alley.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Alley.png) (`576x1024`, `0m – 50m`): Moody dark-indigo urban back-alley with brick apartment silhouettes, glowing amber windows, fire escapes, and overhead string lights.
    - [BG_Rooftops.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Rooftops.png) (`576x1024`, `50m – 150m`): Twilight metropolitan skyline in deep violet, magenta, and burnt gold with rooftop water towers and antennas.
    - [BG_Stratosphere.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Stratosphere.png) (`576x1024`, `150m – 300m`): High-altitude upper atmosphere with glowing cumulus cloud banks and shimmering aurora borealis ribbons.
    - [BG_Space.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Space.png) (`576x1024`, `300m+`): Deep cosmic space with swirling pixel-art nebula clouds, star clusters, and a glowing ringed planet.
    - Processed all 4 textures with top/bottom edge blending so vertical tiling wraps seamlessly without visible seams.
  - **2. Runtime Vertical Parallax & Smooth Crossfading ([BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Added `bgAlleySprite`, `bgRooftopsSprite`, `bgStratosphereSprite`, and `bgSpaceSprite` to `BiomeManager` with dual tiled background layers (`BiomeBackground_Primary` at `sortingOrder = -20` and `BiomeBackground_Secondary` at `sortingOrder = -19`).
    - Implemented `UpdateParallaxBackground(float camY)` in `BiomeManager.LateUpdate()` to scroll the active backdrop at `parallaxFactor = 0.25f` (with `Mathf.Repeat` seamless vertical wrapping) and smoothly crossfade between biome backdrops as the player climbs across `0m -> 50m -> 150m -> 300m+`.
    - Updated `SceneSetup.cs` to import all `BG_*.png` sprites with `FilterMode.Point`, `TextureWrapMode.Repeat`, and `SpriteMeshType.FullRect`, and serialize them onto `BiomeManager`.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-26] Implement Infinite Stairs–Style 6-Band Connected Vertical Panorama & Midground Parallax System
- **Completed Work**:
  - **1. Generated & Horizon-Stitched 6 Connected Vertical Panorama Bands (`Assets/_MyProject/Sprites/BG_Band0..5_*.png`)**:
    - [BG_Band0_AlleyGround.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band0_AlleyGround.png) (`576x1024`): Anchored at street level (`0m`) with cobblestone alley floor, warm storefronts, brick apartment facades, and overhead string lights.
    - [BG_Band1_CityTower.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band1_CityTower.png) (`576x1024`): Mid-rise brick apartment facades, iron fire escapes, glowing windows, and neon signs rising into indigo skyscrapers (with zero street ground repeat).
    - [BG_Band2_RooftopSunset.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band2_RooftopSunset.png) (`576x1024`): High-rise rooftop water towers and silhouetted skyline opening into a golden-magenta sunset horizon.
    - [BG_Band3_SunsetClouds.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band3_SunsetClouds.png) (`576x1024`): Golden-orange and violet-pink cumulus cloud sea rising into deep twilight royal blue with early stars.
    - [BG_Band4_Stratosphere.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band4_Stratosphere.png) (`576x1024`): Upper sapphire atmosphere with glowing emerald-cyan aurora borealis ribbons transitioning into cosmic indigo.
    - [BG_Band5_DeepSpace.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band5_DeepSpace.png) (`576x1024`): Deep space cosmos with nebulae, star clusters, and a ringed planet, self-blended top-to-bottom for infinite high-altitude looping.
    - Verified `0.0` max pixel delta across every consecutive band boundary (`Band 0 <-> 1 <-> 2 <-> 3 <-> 4 <-> 5` and `Band 5 <-> Band 5`).
  - **2. Connected Vertical Panorama Stack & Midground Parallax Props ([BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Replaced in-place tiled crossfading with 4 pooled edge-to-edge vertical panorama band slots (`PanoramaBand_Slot_0..3` at `sortingOrder = -20`, `parallaxFactor = 0.22f`) that physically stack `Band 0 -> Band 1 -> Band 2 -> Band 3 -> Band 4 -> Band 5+` as the player climbs.
    - Added `LoadBandSpriteRuntime()` with direct disk (`File.ReadAllBytes` + `ImageConversion.LoadImage`) fallback so newly generated PNGs appear immediately in Play Mode even before Unity reimports assets.
    - Added 6 pooled midground parallax props (`MidgroundProp_0..5` at `sortingOrder = -14`, `midgroundParallaxFactor = 0.42f`) with horizontal drift for sunset cumulus clouds, stratosphere cloud wisps, crescent moon, and ringed planets.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-26] Add Unlockable Day Mode & Night Mode 6-Band Vertical Panorama in Skins & Shop (Option 2)
- **Completed Work**:
  - **1. Generated & Horizon-Stitched 6 Day Mode Vertical Panorama Bands (`Assets/_MyProject/Sprites/BG_Day_Band0..5_*.png`)**:
    - [BG_Day_Band0_AlleyGround.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band0_AlleyGround.png) (`576x1024`): Sunny morning alley street floor at `0m` with warm sunlit terracotta brick storefronts, striped awning, potted plants, clotheslines, and bright morning sky.
    - [BG_Day_Band1_CityTower.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band1_CityTower.png) (`576x1024`): Sunlit mid-rise brick apartment facades, fire escapes, and blooming window boxes opening into glass skyscrapers and cerulean sky.
    - [BG_Day_Band2_RooftopSunset.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band2_RooftopSunset.png) (`576x1024`): Daytime city rooftops, wooden water towers, and antennas beneath a bright blue sky with fluffy white cumulus clouds.
    - [BG_Day_Band3_SunsetClouds.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band3_SunsetClouds.png) (`576x1024`): Sunny azure sky above a sea of billowing snow-white cumulus clouds, deepening into cobalt blue above.
    - [BG_Day_Band4_Stratosphere.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band4_Stratosphere.png) (`576x1024`): High-altitude cobalt/cyan atmosphere and wispy white cirrus clouds thinning into starry exosphere.
    - [BG_Day_Band5_DeepSpace.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band5_DeepSpace.png) (`576x1024`): Seamless orbital deep space loop.
    - Verified `0.0` max pixel delta across every consecutive Day Mode band boundary (`Band 0 <-> 1 <-> 2 <-> 3 <-> 4 <-> 5` and `Band 5 <-> Band 5`).
  - **2. Unlockable `SKY (2)` Tab in Shop & Live Day/Night Theme Switching ([ShopUI.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs), [SaveData.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs), [SceneSetup.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Added `CosmeticCategory.Sky` (`SKY (2)` 4th tab in `ShopUI`) with **Night Mode** (`night`, default unlocked) and **Day Mode** (`day`, unlockable at `40m` or `50 Fish Coins`), persisted in `SaveData.Current.selectedSky` / `unlockedSkies` and `PlayerPrefs`.
    - Added `BiomeManager.GetOrCreateSkyPreviewSprite()` to generate 64x64 pixel-art Moon/Stars (`Night Mode`) and Sun/Cloud (`Day Mode`) preview icons for the Shop cards.
    - Added `BiomeManager.ApplySelectedSkyTheme()` to immediately switch the 6-band connected vertical panorama, midground drifting clouds (`spriteDayCloudLarge` / `spriteDayCloudSmall`), camera sky colors, and wall/platform tints when toggled in the Shop.
  - **3. Build Verification**:
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-27] Re-Architect 6-Band Vertical Panoramas into Single-Horizon Continuous Master Tapestries (Night & Day)
- **Completed Work**:
  - **1. Eliminated Multi-Horizon Building Restarts & Mirrored Seam Ghosting (`Assets/_MyProject/Sprites/BG_Band0..5_*.png`, `BG_Day_Band0..5_*.png`)**:
    - Generated complete Ground-to-Rooftop-to-Open-Sky city panels (`bg_night_city_full`, `bg_day_city_full`) where the cobblestone street sits at the bottom (`0m`), 4-story brick apartment facades & rooftop water towers rise through the middle, and **all buildings terminate cleanly below the top 30%**, leaving pure unobstructed sky across the full width before `Band 1` begins.
    - Composed each 6-band theme as a single `576x6144` continuous master tapestry first using **forward (non-mirrored) vertical overlap cross-fading (`340px` overlap)** + 4x4 Bayer pixel-art dithering, and then sliced the master tapestry into `Band 0..5` (`576x1024` each) so no buildings ever appear on top of open sky and no upside-down reflection ghosts occur at band boundaries.
  - **2. Landmark-Free Seamless Deep Space Loop (`BG_Band5_DeepSpace.png`, `BG_Day_Band5_DeepSpace.png`)**:
    - Replaced the planet-heavy space tile with a homogeneous deep-space starfield & subtle cosmic nebula (`bg_space_seamless`), wrapped using a forward periodic translation blend (`S[y + H]` -> `S[y]` over `320px`) so `Band >= 5` loops infinitely without repeating a giant background planet (keeping the Moon and Ringed Planet on the drifting Midground Parallax Layer).
  - **3. Immediate Disk Texture Reload in `BiomeManager.LoadBandSpriteRuntime()` ([BiomeManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs))**:
    - Prioritized reading updated `BG_*.png` bytes from disk in `LoadBandSpriteRuntime()` so re-stitched background bands appear immediately in Play Mode without waiting for Unity `AssetDatabase` reimport.
  - **4. Verification**:
    - Verified `0.0` max pixel delta across all 5 inter-band seams (`Band 0 <-> 1 <-> 2 <-> 3 <-> 4 <-> 5`) and the `Band 5` self-loop for both Night Mode and Day Mode.
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-30] Extend Multi-Tier Orthographic Cityscape Across Bands 0–2 & Fix Cloud Proportions (Night & Day)
- **Completed Work**:
  - **1. Multi-Tier Orthographic Cityscape Spanning `Band 0 -> Band 1 -> Band 2` (~2.4x Longer Cityscape)**:
    - Generated pure 2D front-facing orthographic pixel-art city panels (`bg_day_ortho_city`, `bg_night_skyscrapers_tall`, `bg_day_skyscrapers_tall`) with zero 3D perspective convergence.
    - Measured exact vertical story periods via autocorrelation (`dy = 80px` for Night brick apartments, `dy = 100px` for Day brick apartments, `dy = 44px` for Night high-rise skyscrapers, `dy = 58px` for Day high-rise skyscrapers) and seamlessly extended the building facades using cosine-blended periodic floor insertion (`repeat_vertical_floors`).
    - **Band 0 (`BG_Band0_AlleyGround.png`, `BG_Day_Band0_AlleyGround.png`)**: Ground-floor cobblestone street, bakery/cafe/tavern storefronts, and 10–11 stories of continuous red-brick apartments with iron fire escapes spanning the entire `1,024px` height of `Band 0`.
    - **Band 1 (`BG_Band1_CityTower.png`, `BG_Day_Band1_CityTower.png`)**: Foreground brick apartment parapets, wooden water towers, and clotheslines cap the bottom of `Band 1` while dense metropolitan high-rise skyscrapers rise directly behind them across the full `1,024px` height of `Band 1`.
    - **Band 2 (`BG_Band2_RooftopSunset.png`, `BG_Day_Band2_RooftopSunset.png`)**: Skyscraper shafts continue seamlessly from `Band 1` into the lower half of `Band 2`, terminating in stepped art-deco spires and rooftop antennas against the glowing sunset / crisp blue sky horizon, crowned by delicate, small-scale wispy horizon clouds in the upper half of `Band 2`.
  - **2. Natural Cloud Proportions Across `Band 2`, `Band 3` & `Band 4`**:
    - Eliminated the `3.8x` vertical cloud stretching that previously caused oversized clouds in `Band 1` and `Band 2`.
    - Composed `Band 3` (`BG_Band3_SunsetClouds.png`, `BG_Day_Band3_SunsetClouds.png`) and `Band 4` (`BG_Band4_Stratosphere.png`, `BG_Day_Band4_Stratosphere.png`) from unstretched, naturally proportioned scattered clouds transitioning smoothly into the stratosphere and deep space (`Band 5`).
  - **3. Build Verification**:
    - Touched `Assets/_MyProject/rebuild_scene.flag` and verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-31] Implement Option 1: Non-Repeating Vertical Landmarks & Soft Atmospheric Haze (Eliminating Scroll Dizziness)
- **Completed Work**:
  - **1. Eliminated Cloned Floor Strips & High-Frequency Window Grids (`Assets/_MyProject/Sprites/BG_Band0..2_*.png`, `BG_Day_Band0..2_*.png`)**:
    - Removed `repeat_vertical_floors()` completely so zero floors are ever cloned or repeated vertically in `Band 0` or `Band 1`.
    - Generated dedicated pure 2D front-elevation orthographic mid-city landmark panels (`bg_night_calm_landmarks`, `bg_day_calm_landmarks`) featuring broad, low-frequency architectural silhouettes veiled in soft twilight/daylight atmospheric haze (aerial perspective):
      - **`Band 0` ([BG_Band0_AlleyGround.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band0_AlleyGround.png), [BG_Day_Band0_AlleyGround.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band0_AlleyGround.png))**: Natural 4-story red-brick apartments at 1:1 un-cloned proportions, capped by wooden water towers & clotheslines and framed above by an elevated arched steel sky-bridge spanning across the misty canyon.
      - **`Band 1` ([BG_Band1_CityTower.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band1_CityTower.png), [BG_Day_Band1_CityTower.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band1_CityTower.png))**: A classic stone clocktower with a 1:1 circular clock face on the left and two wide, sleek towers with smooth vertical glass panels and diagonal light reflections on the right, softened by atmospheric mist with **zero tiny repeating window grids** so fast vertical camera scrolling never causes optical strobe or eye fatigue.
      - **`Band 2` ([BG_Band2_RooftopSunset.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Band2_RooftopSunset.png), [BG_Day_Band2_RooftopSunset.png](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/BG_Day_Band2_RooftopSunset.png))**: Tower spire crowns finishing against the sunset / daytime sky with small wispy clouds, transitioning into `Band 3` (`SunsetClouds`), `Band 4` (`Stratosphere`), and `Band 5` (`DeepSpace`).
  - **2. Build & Seam Verification**:
    - Verified `< 0.5` mean pixel delta across all inter-band boundaries (`Band 0 <-> 1 <-> 2 <-> 3 <-> 4 <-> 5`) and touched `Assets/_MyProject/rebuild_scene.flag`.
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.

## [2026-10-31] Implement Option A: Horizontal Moving Platforms (Randomized Axis Movement & Full Clearance Safety)
- **Completed Work**:
  - **1. Dual-Axis Movement in [MovingPlatform.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs)**:
    - Added `public enum MoveAxis { None, Vertical, Horizontal }` and properties `Axis`, `VerticalTravel`, `HorizontalMinX`, `HorizontalMaxX`.
    - Added overloaded `ConfigureMovement(int shape, MoveAxis requestedAxis, float speedMultiplier, float travelMinX, float travelMaxX)` while maintaining backwards compatibility for existing calls.
    - Implemented `StepHorizontal()` to oscillate platforms left-and-right between `minX` and `maxX` using configurable `horizontalSpeedRange = (1.0f, 1.5f)` units/sec.
    - Implemented `WillOverlapOtherPlatformHorizontally()` as a runtime collision backstop.
    - Updated `MovePlatform(Vector2 delta)` to carry the cat along both X and Y seamlessly without interfering with `PlayerController` jump momentum.
  - **2. Safe Air-Zone Horizontal Sweep & Unified Configuration in [PlatformManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs)**:
    - Added `TryGetHorizontalSweep(float spawnX, float halfW, out float minX, out float maxX)` to constrain horizontal movers strictly to the central "Air Zone" (`x ∈ [-airLimit, +airLimit]`), guaranteeing `>= 1.0u` (`WallLanes.LaneWidth` and `MinPassableGap`) clearance to both walls at every millisecond of movement.
    - Wall-flush platforms (`|x| == maxX`) are rejected for horizontal movement, preserving zero-gap wall climbs.
    - Updated `GetEffectivePlatformWorldRect()` to cover the full horizontal sweep `[minX - halfW, maxX + halfW]` when `mp.Axis == MoveAxis.Horizontal`.
    - Updated `IsValidPlacement(...)` with `sweepMinX` / `sweepMaxX` parameters to validate the entire horizontal sweep path against all existing platforms, wall lanes, wall spikes, and active enemies.
    - Consolidated duplicated mover logic in `InitializePool()` and `RecyclePlatform()` into unified helper `ConfigureMover(...)`.
    - Updated `TryGetSafeRespawnPoint()` to reject any moving platform (`mp.IsMoving`), ensuring revived cats land on stable platforms.
    - Updated item-near-spike checks to use `mp.VerticalTravel` instead of `mp.MoveRange`.
  - **3. Spike Clearance Updates in [WallManager.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs)**:
    - Replaced `mp.MoveRange` with `mp.VerticalTravel` when validating fish treat and magnet conflicts with wall spikes, preventing horizontal movers from creating false positive spike rejections.
  - **4. Progression Control in [DifficultyDirector.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/DifficultyDirector.cs)**:
    - Added `horizontalMoveShareCurve` (default 50% flat) and `GetHorizontalMoveShare(float worldY)` to randomly distribute movement 50% horizontal / 50% vertical above the 20m score threshold.
  - **5. Comprehensive Unit Test Assertions in [FishSpikeClearanceValidator.cs](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs)**:
    - Added unit test cases to `RunLaneSelfTest()` verifying:
      - Square platform horizontal sweep bounds at `x = 0` (`[-0.9, +0.9]`) maintain `>= 1.0u` gap to walls across entire path.
      - Horizontally long platform sweep bounds clamp to Air Zone (`[-0.6525, +0.6525]`) with span `>= 0.6u`.
      - Wall-flush platforms reject horizontal movement.
      - `GetEffectivePlatformWorldRect` horizontal expansion covers full swept bounding box.
      - Stepping-stone logic correctly rejects horizontally moving platforms.
      - `TryGetSafeRespawnPoint` correctly excludes moving platforms.
  - **6. Build Verification**:
    - Touched `Assets/_MyProject/rebuild_scene.flag`.
    - Verified both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj` compile with **0 warnings and 0 errors**.


## [2026-11-02] Pixel-Art UI & UX Overhaul (9-Sliced Beveled Frames, PixelifySans Typography, Bottom Dock & Interactive Cat Wardrobe)
- Executed the approved **UI & UX Enhancement Plan** across all menus, HUD elements, and modal screens:
  - **Bundled Pixel Font (`Assets/_MyProject/Resources/PixelifySans.ttf`)**:
    - Added open-license `PixelifySans` TrueType font and applied crisp dark pixel `Outline` (`(2, -2)`) + `Shadow` (`(0, -3)`) across all UI headers, badges, and buttons.
  - **Central 16-Bit Pixel UI Style Kit ([`ButtonPressFeedback.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs))**:
    - Implemented `UIStyleKit` providing cached 9-sliced `FilterMode.Point` sprites (`GetButtonSprite()`, `GetPanelSprite()`, `GetHighlightCardSprite()`, `GetInsetSlotSprite()`, `GetTabSprite(bool)`, `GetBarFillSprite()`) with dark pixel outlines, bright top inner highlights, and 3D bottom bevels + drop shadows.
    - Generated procedural `32×32` pixel-art icons (`GetPauseIcon()`, `GetPlayIcon()`, `GetBackArrowIcon()`, `GetGearIcon()`, `GetTrophyIcon()`, `GetScrollIcon()`, `GetWardrobeIcon()`, `GetHatIcon()`, `GetSparkleIcon()`, `GetLockIcon()`, `GetCheckIcon()`, `GetFishIcon()`, `GetTrailPreviewIcon(string)`).
    - Upgraded `ButtonPressFeedback` to depress child labels/icons by `-3.5px` along Y when pressed (`pressedScale = 0.95f`), simulating a physical 3D arcade button press.
  - **Main Menu Thumb-Zone & Center Stage Overhaul ([`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs))**:
    - Added top status bar with `MenuCoinPill` (top-left), `MenuBestPill` (top-center), and `84×84` Gear icon Settings button (top-right).
    - Lightened backdrop (`alpha = 0.26f`) and cleared the middle viewport (`Y = 0.36..0.72`) to showcase the player's customized cat on the starting street floor.
    - Placed a chunky `520×124` `[► TAP TO PLAY]` emerald button at `Y = 0.265` and a 3-button horizontal bottom navigation dock (`WARDROBE`, `MISSIONS` with red notification badge, `RANKING`) at `Y = 0.115`.
  - **Gameplay HUD & Pause Button Fix ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
    - Replaced the broken `PauseIcon.jpg` (which had a baked-in checkerboard background) with a 9-sliced 3D beveled button (`UIStyleKit.BtnSlate`) and crisp white `||` pixel glyph (`UIStyleKit.GetPauseIcon()`).
    - Combined `ScoreText` (`36pt` cyan) and `HighScoreText` (`20pt` gold) inside a unified top-left framed `ScoreCard`, with `CoinCard` (`FishIcon` + `FISH: N`) and power-up/combo badges stacked cleanly below.
  - **Interactive Cat Wardrobe ([`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs))**:
    - Redesigned the Shop into an interactive **Cat Wardrobe** featuring a top header bar (top-left `<` Back button, `"CAT WARDROBE"` title, top-right Fish Coin pill), a **Live Cat Preview Stage** (showing the selected Sky backdrop, Trail aura, Cat Breed sprite, and Hat overlay bobbing live, plus item title/description/loadout summary), a 4-category icon tab bar (`BREEDS`, `HATS`, `TRAILS`, `SKY`), a **3-column × 2-row item grid** with recessed icon slots and status corner badges (`✓` / Lock), tap-to-try-on support for locked items, and a context-sensitive bottom Primary Action Button.
  - **Missions, Ranking & Modal Screens ([`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs), [`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs), [`PauseUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs), [`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs), [`ReviveUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs), [`SettingsUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SettingsUI.cs), [`DailyRewardUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/DailyRewardUI.cs), [`TutorialUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/TutorialUI.cs), [`UIManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs), [`SceneSetup.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
    - Added visual fill progress bars (`ProgressBarTrack` + `ProgressBarFill`) to Daily Mission cards, Gold/Silver/Bronze rank badge slots to Leaderboard rows, and a framed `SummaryCard` to Game Over.
    - Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-02] Fix Wardrobe Hat Alignment, Power-Up Cooldown Pacing, Main Menu Subtitle Removal & 'C' Glyph/Title Fix
- **1. Wardrobe Preview Hat Alignment ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs))**:
  - Added `PlayerController.GetHatConfig(...)` and `PlayerController.GetIdleHatPreviewPlacement(...)` to convert the exact in-game idle cat head coordinates (`headX = -0.235f`, `headY = +0.185f` between the ears on the `128×128 @ 100 PPU` canvas) and per-hat scale/offset (`crown`, `ninja_band`, `party`, `astro`) into normalized `RectTransform` anchors and relative pixel sizes.
  - Parented `stageCatHatImg` directly to `stageCatBreedImg` (`144×144`) in `ShopUI.cs` and dynamically applied `GetIdleHatPreviewPlacement(...)` whenever previewing or equipping a hat, eliminating the floating hat bug.
- **2. Magnet & Shield Spawn Frequency & Vertical Cooldown Spacing ([`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), `GameplayScene.unity`, `PrototypeScene.unity`)**:
  - Reduced `magnetSpawnChance` from `0.08` (`8%`) to `0.025` (`2.5%`, only above `15m`) and `shieldSpawnChance` from `0.045` (`4.5%`) to `0.020` (`2.0%`, only above `30m`), clamping serialized values in `Awake()` and updating both scene files.
  - Added `CanSpawnPowerupAt(...)` enforcing a strict minimum vertical cooldown gap (`minPowerupVerticalGap = 28f` world units, ~16–18 platforms apart) between any two power-up spawns across both `lastPowerupSpawnY` and active pooled platforms, and skipping Magnet/Shield rolls while that power-up is already active on the player—making consecutive or clustered power-ups impossible.
- **3. Remove Design-Stage Main Menu Subtitle ([`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [`SceneSetup.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs))**:
  - Removed `SubtitleRibbon` creation and deactivated `SubtitleText` (`"WALL CLIMB & DOODLE JUMP"`) in `MainMenuUI.cs` and `SceneSetup.cs`.
- **4. Main Menu Title Banner & Font `C` Glyph Fix ([`PixelifySans.ttf`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Resources/PixelifySans.ttf), [`ButtonPressFeedback.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs), [`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs))**:
  - Patched the `C` (`gid=14`), `c` (`gid=142`), and `G` (`gid=35`) glyph contours in `Assets/_MyProject/Resources/PixelifySans.ttf` to shorten the inward-hanging vertical serif hooks by `155` font units (expanding the right-side aperture of `C` from `34` units to `344` units) and recomputed TrueType table checksums, so `C` is wide open across the entire game UI and never looks like `O`.
  - Tightened `UIStyleKit.StyleText` outline distance (`1.5px–2.0px`) and added `UIStyleKit.GetMainMenuTitleLogoSprite()` to render a custom 16-bit pixel-art `"CAT CLIMB"` arcade logo banner on the Main Menu with wide-open `C` block letters, cute pixel cat ears, golden-amber-to-coral shading, and 3D dark-navy extrusion.
- Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-03] Implement Empty-Wall Drought Cap (Anti-Free-Climb System)
- **1. Altitude-Scaled Max Empty Wall Span ([`DifficultyDirector.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/DifficultyDirector.cs))**:
  - Added `maxEmptyWallSpanCurve` (`0m → 8.0m`, `50m → 7.2m`, `150m → 6.5m`, `300m → 6.0m`) with `EnsureDefaultCurves()` fallback and `GetMaxEmptyWallSpan(float worldY)` so neither wall can remain empty for a full `10m` screen height.
- **2. Spike Drought Safeguard & Slide-to-Salvage ([`WallManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs))**:
  - Added `GetHighestActiveSpikeTopY(bool leftWall, float maxY)` to report the highest active wall spike on each wall.
  - Updated `PositionSpikesForSegment(...)` so if all slots in a `10m` wall segment roll inactive and leaving the segment bare would exceed `maxEmptyWallSpan`, at least one slot is forced to attempt spike placement.
  - Added `TryRelocateSpikeInBand(...)` inside `ValidateSpikePositions(...)` so off-screen spikes that conflict with newly placed platforms or items try 6 nudged Y offsets (`±0.6u, ±1.1u, ±1.6u`) before deactivating.
- **3. Unified Wall-Blocker Tracking & Drought-Breaking Wall Platforms ([`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
  - Added `GetHighestWallBlockerY(bool leftWall, float maxY, GameObject ignorePlatform)` combining both active wall-intruding platforms and active wall spikes in `WallManager`.
  - Consolidated `InitializePool()` and `RecyclePlatform()` placement logic into `SelectPlatformPlacement(...)` with:
    - **Hard Drought Cap (`TryPlaceFlushOnWall`)**: when `leftEmptySpan >= maxEmptySpan` or `rightEmptySpan >= maxEmptySpan`, actively places a valid wall-flush platform (automatically switching from tall vertical pillars to compact Square `0.8×0.8` if needed) onto the neglected wall while preserving `IsValidPlacement` fairness rules (`MinLaneStagger = 1.6u`, `MinPassableGap = 1.0u`).
    - **Soft Pity Ramp**: smoothly ramps wall-flush probability from `15%` up to `48%` once a wall's empty span exceeds `60%` of `maxEmptySpan`.
- **4. Automated Unit Tests ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Added test case #12 verifying `GetHighestWallBlockerY` across Left/Right walls and confirming `SelectPlatformPlacement` snaps a platform flush to a neglected wall when `emptySpan >= maxEmptySpan`.
- Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Platform Design Variety (4 Variants per Shape) & Dedicated Night Theme Platform Skin Set
- **1. Generated 21 New Aspect-Compensated `128×128` Platform Variant Sprites (`Assets/_MyProject/Sprites/` & `Assets/_MyProject/Resources/`)**:
  - **Day Theme (3 new variants per shape joining `GroundSquare.png`, `GroundVertical.png`, `GroundHorizontal.png`)**:
    - `GroundSquare_V1..V3.png`, `GroundVertical_V1..V3.png`, `GroundHorizontal_V1..V3.png`
    - **V0**: Classic Grassy Turf & Staggered Cobblestone/Brickwork
    - **V1**: Wildflower Turf & Cracked Interlocking Flagstone Masonry
    - **V2**: Ivy-Draped Running-Bond Brickwork with Bottom Stone Sill
    - **V3**: Carved Keystone Relief & Clover-Tufted Ashlar Masonry
  - **Night Theme (4 matching variants per shape = 12 Night sprites)**:
    - `GroundSquare_Night_V0..V3.png`, `GroundVertical_Night_V0..V3.png`, `GroundHorizontal_Night_V0..V3.png`
    - Uses a dedicated **Moonlit Teal-Indigo Turf + Midnight Slate-Blue & Dusky Plum Stone** palette with silver-cyan moonlight highlights and starlight/blossom accents.
- **2. Multi-Variant Selection & Live Sky-Theme Switching ([`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [`BiomeManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs))**:
  - Added `EnsurePlatformVariantSpritesLoaded()`, `GetPlatformVariantSprite(int shapeChoice, int variantIndex, bool isDayMode)`, and `RefreshAllPlatformsForSkyTheme()` in `PlatformManager.cs`.
  - Updated `ConfigurePlatformShape(...)` to randomly assign one of the 4 variants (`0..3`) per platform and apply the active Day or Night skin set.
  - Updated `BiomeManager.ApplySelectedSkyTheme()` to call `PlatformManager.Instance.RefreshAllPlatformsForSkyTheme()`, so switching between Day Mode and Night Mode in the Wardrobe updates all platforms immediately.
- **3. Automated Unit Tests ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Added test case #13 verifying that all 4 Day variants and all 4 Night variants across all 3 platform shapes (`24` total sprites) resolve to valid, distinct `128×128` sprites.
- Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Remove Night-Themed Platform Skins & Keep 4 Classic Block Variants per Shape
- Removed the 12 Night-themed platform sprite files (`GroundSquare_Night_V0..V3.png`, `GroundVertical_Night_V0..V3.png`, `GroundHorizontal_Night_V0..V3.png` and their `.meta` files) from `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/`.
- Simplified [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) (`EnsurePlatformVariantSpritesLoaded`, `GetPlatformVariantSprite`, `RefreshAllPlatformsForSkyTheme`, and `ConfigurePlatformShape`) so both Day and Night sky modes use the 4 classic green-turf + warm sandstone/terracotta block variants (`V0` original + `V1..V3` across Square, Vertical, and Horizontal = 12 sprites total).
- Updated test #13 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) and verified 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Streamline Cat Wardrobe Flow (Option 2: Preview on Card Tap, Buy/Equip via Bottom Button)
- Refactored [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs) grid cards to remove redundant interactive child buttons inside each tile.
- Enlarged the central item preview slot (`96×84`) and icon (`76×76`) inside each card for improved clarity.
- Converted card status labels into clean information tags (`✓ EQUIPPED`, `OWNED`, or price/milestone info) styled with theme accent colors.
- Changed grid tile tap behavior (`OnCardTileSelected`) so tapping any card selects and previews it in the top stage without immediate auto-equip.
- Established the large bottom button as the single primary action point for `EQUIP`, `BUY & EQUIP`, or locked status.
- Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Connected Folder-Tab Wardrobe Cabinet & Multi-Page Grid (Idea 1A)
- Implemented a unified `WardrobeCabinet` (`936×548`) frame with an inner recessed dark tray (`CabinetInnerTray`, `908×456`) in [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs).
- Mounted `CosmeticTabsBar` directly onto the top rim of `WardrobeCabinet` (`y = -6px` overlap), with active tabs expanding to `74px` height (`64px` for inactive) to form seamless physical folder tabs with zero gap to the cabinet body.
- Arranged all 6 grid cards inside `WardrobeCabinet` with tight, consistent pixel spacing (`16px` between cards, `22px` below tabs), ensuring the layout never stretches apart across different screen aspect ratios.
- Added a built-in pagination system inside the cabinet (`CabinetPageBar` at `y = -228px`) with `◄` / `►` buttons and `● ○ PAGE X / Y` indicator, supporting unlimited future pages of 6 items per tab.
- Verified compilation with 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Expand Wardrobe Cabinet Grid to 3x3 (9 Items per Page)
- Updated `ITEMS_PER_PAGE` from 6 to 9 in [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs) to accommodate 3 columns × 3 rows of cosmetic cards per page.
- Expanded `WardrobeCabinet` size to `936×634` (inner tray `908×556`) and tuned card dimensions to `282×168` with `14px` vertical spacing.
- Repositioned the top preview stage to `Y = 0.775` (`936×248`) and bottom pagination bar to `Y = -278px` to maintain balanced hierarchy with zero overlap.
- Verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Dedicated 2-Stage "Cracked Brittle Ruin Stone" Crumbling Platform Skins
- Generated 4 dedicated pixel-art sprite assets (`GroundSquare_Fragile.png`, `GroundSquare_Fragile_Break.png`, `GroundHorizontal_Fragile.png`, `GroundHorizontal_Fragile_Break.png`) in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/` featuring withered dry straw turf, pale bone-sandstone body, jagged fissure cracks, and chipped bottom corners.
- Updated [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to load fragile sprites and provide `GetFragilePlatformSprites(...)` for Square and Horizontal shapes.
- Updated [`FragilePlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs) to display the Idle Cracked sprite when fragile, and dynamically swap to the Shattering (`_Break`) sprite the moment the player touches the top surface during the 0.55s wobble countdown.
- Extended test #13 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) and verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-04] Redesign Crumbling Platforms as High-Contrast "Cracked Rotten Wood Planks"
- Replaced the stone-block fragile platform sprites (`GroundSquare_Fragile.png`, `GroundSquare_Fragile_Break.png`, `GroundHorizontal_Fragile.png`, `GroundHorizontal_Fragile_Break.png` in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/`) with a high-contrast **Cracked Rotten Wood Planks** scaffold design.
- Removed the grass top and solid rectangular brick body completely in favor of two weathered reddish-mahogany wooden planks nailed to vertical timber posts with a wide see-through hollow window (`Alpha = 0`) through the middle, jagged splintered ends, bent steel-blue iron nails, and a center V-crack (`_Fragile.png`) that snaps completely open in half (`_Fragile_Break.png`) when stepped on.
- Updated [`PlatformManager.LoadPlatformSpriteByName`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs#L307-L343) to read the latest PNG bytes directly from disk first in Editor/dev environments so updated sprites appear immediately without stale `AssetDatabase` caching.
- Verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-07] Fix Recycled Platform Sprite Leakage & Non-Crumbling Wooden Platforms
- Fixed [`FragilePlatform.ResetFragile`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs#L82-L101) so it no longer overwrites `spriteRenderer.sprite` with the platform's previous lifecycle sprite (`normalSprite` or `fragileIdleSprite`) after `ConfigurePlatformShape` has already assigned the new shape's sprite.
- Updated [`FragilePlatform.ConfigureFragile`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs#L44-L80) to unconditionally replace `normalSprite`, `fragileIdleSprite`, and `fragileBreakSprite` and apply the matching sprite for the current lifecycle.
- Hardened [`FragilePlatform.TryTriggerCrumble`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs#L113-L138) to inspect all collision contact points in both `OnCollisionEnter2D` and `OnCollisionStay2D`, ensuring top landings after a side brush reliably trigger crumbling.
- Updated [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) (`GetFragilePlatformSprites`, `RefreshAllPlatformsForSkyTheme`, `InitializePool`, and `RecyclePlatform`) to pass the authoritative recorded variant sprite (`platformVisualAssignments[platform]`) into `ConfigureFragile` and return `null` fragile sprites for Vertical (`shapeChoice == 1`) pillars.
- Added deterministic self-test #14 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) and verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-07] Shape-Specific Wooden Crumbling Platform Designs & Side-Climb Crumbling
- Generated 6 shape-specific wooden crumbling platform sprites (`128×128`) in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/`:
  - **Square (`0.8 × 0.8`) — Cracked X-Braced Wooden Crate** (`GroundSquare_Fragile.png` & `GroundSquare_Fragile_Break.png`): Full 4-sided timber box frame with steel-blue iron corner brackets, a diagonal X-brace inside 4 open see-through triangles (`Alpha = 0`), and a splintered top lid that caves inward and snaps the X-brace apart when triggered.
  - **Horizontal (`1.5 × 0.3`) — Sagging Plank Catwalk Bridge** (`GroundHorizontal_Fragile.png` & `GroundHorizontal_Fragile_Break.png`): Wide 2-board plank catwalk with a see-through middle slot that snaps in half.
  - **Vertical (`0.5 × 1.5`) — Rickety Split Wooden Ladder / Scaffold Pillar** (`GroundVertical_Fragile.png` & `GroundVertical_Fragile_Break.png`): Tall wooden ladder tower with two vertical side-rails, 5 horizontal rungs, iron rivets, and 4 stacked see-through windows that splits and buckles outward when climbed or landed on.
- Updated [`FragilePlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs) (`NotifyPlayerContact`, `TryTriggerCrumble`, `sideClimbCrumbleDelay = 0.70f`) and [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1805-L1868) so both landing on top (`0.55s`) and climbing/wall-sliding on the left or right sides (`0.70s`, via physics contacts or ground/wall raycast sensors) reliably trigger crumbling while ignoring bottom head-bumps.
- Updated [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) so all 3 platform shapes (`Square`, `Vertical`, `Horizontal`) can roll as fragile platforms with their dedicated wooden sprites.
- Updated tests #13 and #14 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) and verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-11] Add Crisp Dark Pixel Outlines & Chiseled Stone Inner Rim to Climbable Walls
- Generated dedicated Left and Right outlined wall tile sprites (`WallTile_Left.png`, `WallTile_Right.png`, and updated `pixel_wall_tile.png` in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/` at `64×320` px, `160 PPU` = `0.40 × 2.00` world units).
- Added a continuous dark outer pixel outline (`#100E16`) along the playfield-facing edge (`X = -2.6125` on `LeftWall`, `X = +2.6125` on `RightWall`), a bright chiseled stone inner curbing rim (`#B6CEEC` / `#94AED2`) so the wall edge pops cleanly against both dark Night skies and bright Day skies, and properly scaled 10-course masonry blocks that tile `5×` per `10.0m` wall segment with zero seams.
- Updated [`WallManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs) (`EnsureWallTileSpritesLoaded`, `LoadWallTileSprite`, `ApplyOutlinedWallSprite`, `SetupWallPools`) to load and assign `WallTile_Left` and `WallTile_Right` to all pooled wall segments.
- Added self-test #15 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) and verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-11] Game Completion Plan: Phase 1 (Spring Cushion Boosts & Golden Fish Treats) and Phase 2 (Floating Popups & Resume Countdown)
- **1. Velvet Cat Cushion / Spring Pad (`SpringPad.cs`, `BouncePad.png`)**:
  - Generated `BouncePad.png` (`128×128`) in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/` featuring royal ruby velvet cushioning, gold stitched piping, tufted button paws, and coiled steel springs.
  - Implemented [`SpringPad.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SpringPad.cs) with 3-phase squash-and-stretch animation (squash `0.42x`, overshoot `1.30x`, settle).
  - Integrated with [`PlayerController.LaunchFromSpring`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) launching the cat upward at `10.5` velocity (`1.75×` standard jump) and granting `1.0s` upward invulnerability.
  - Added buoyant spring sound (`AudioManager.PlaySpring`), dust/sparkle bursts, medium haptic impulse, and floating `"BOING!"` text popup.
  - Updated [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to pool `SpringPad` on platforms, spawning on safe, non-fragile platforms above `12m` altitude (`~8%` spawn rate) with spike-clearance verification.
- **2. Shimmering Golden Fish Treat (`5× Value` on Risky Platforms)**:
  - Generated `FishTreat_Gold.png` (`128×128`) in `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/` featuring radiant golden scales, diamond star glints, and a royal ruby crown.
  - Updated [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs) (`IsGolden`, `CoinValue`, `SetGolden`) awarding `+5` coins when golden.
  - Updated [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs) to roll a `35%` chance for fish treats on Crumbling Wooden Platforms or Moving Platforms to spawn as Golden Fish Treats.
  - Added golden star particle bursts, distinct floating `"★ +5 GOLD!"` text, and haptic feedback on collection.
- **3. Floating World-Space Popups (`FloatingWorldText.cs`, `FXManager.cs`)**:
  - Implemented zero-allocation pooled [`FloatingWorldText.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FloatingWorldText.cs) using bold `TextMesh` at sorting order 30 with dynamic scale pop (`0.6 -> 1.25 -> 1.0`), smooth upward drift, and ease-out alpha fade.
  - Integrated `FXManager.SpawnFloatingText(...)` across key actions:
    - Normal fish pickup: `"+1"` (cyan)
    - Golden fish pickup: `"★ +5 GOLD!"` (radiant gold, 1.35x scale)
    - Melee mouse defeat: `"SMASH!"` (fiery orange, 1.30x scale) in [`Enemy.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Enemy.cs)
    - Spring pad launch: `"BOING!"` (spring green, 1.35x scale) in [`SpringPad.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SpringPad.cs)
    - Catnip Shield absorption: `"SAVED!"` (electric cyan, 1.35x scale) in [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs)
- **4. Snappy `3 - 2 - 1 - GO!` Resume & Revive Countdown (`CountdownUI.cs`, `UIManager.cs`, `GameManager.cs`)**:
  - Implemented [`CountdownUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/CountdownUI.cs) center-screen countdown with high-contrast outlined pixel typography, unscaled beats (`0.38s` per tick), punchy spring scale pop (`1.55 -> 1.0`), and pitch tick / chime audio triggers.
  - Updated [`GameManager.ResumeWithCountdown`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) and [`PauseUI.OnContinueClicked`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs) to freeze cat velocity safely and grant `1.5s` invulnerability upon resuming.
  - Updated [`GameManager.RevivePlayer`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs) to execute the countdown on safe respawn and grant `2.0s` invulnerability on `GO!`.
- **5. Automated Unit Tests & Zero Build Warnings**:
  - Added self-test #16 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) validating sprite imports, `SpringPad` launch impulse (`10.5`), `FishTreat` golden vs normal coin values (5 vs 1), and floating text pooling.
  - Verified compilation with 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-11] Fix Cat Post-Revive Transparency & Bottom-Contact Crumbling Immunity
- **1. Fix Cat Staying Transparent After Revive ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`GameManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs))**:
  - Identified root causes:
    - `InvulnerabilityRoutine` previously used scaled `WaitForSeconds(0.12f)` which froze during `GameState.Revive` (`Time.timeScale = 0f`), locking the sprite in mid-blink at `alpha = 0.35f`.
    - Subsequent calls to `TriggerInvulnerability` sampled `spriteRenderer.color` while `alpha = 0.35f`, permanently setting `baseColor.a = 0.35f`.
  - Switched `InvulnerabilityRoutine` to `WaitForSecondsRealtime(0.12f)` so the blinking animation executes smoothly regardless of time scale.
  - Forced `baseColor.a = 1.0f` explicitly inside `InvulnerabilityRoutine` and unconditionally reset `spriteRenderer.color` with `alpha = 1.0f` in [`PlayerController.RespawnAt`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L2225-L2245), [`PlayerController.TriggerInvulnerability`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L2247-L2265), and [`PlayerController.OnDisable`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1210-L1225).
- **2. Fix Crumbling Platforms Triggering from Below ([`FragilePlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
  - Hardened [`FragilePlatform.TryTriggerCrumble`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs#L127-L185) with strict boundary enforcement:
    - If the cat's center is below the platform bottom edge (`player.transform.position.y < platBounds.min.y`), any contact is rejected immediately.
    - Contact points at or below the bottom edge (`point.y <= platBounds.min.y + 0.05f`) are explicitly ignored.
    - Top landing requires `normal.y < -0.4f` and `point.y >= platBounds.max.y - 0.15f`.
    - Side touches require `Mathf.Abs(normal.x) > 0.45f` and `point.y > platBounds.min.y + 0.08f`.
  - Removed indiscriminate `NotifyPlayerContact(true)` calls from the raw horizontal raycast loops in [`PlayerController.FixedUpdate`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1855-L1885).
  - Added dedicated [`PlayerController.NotifySideClimbingFragilePlatform`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1935-L1965) which only notifies fragile platforms when the player is actively climbing (`isClimbing`) or wall-sliding (`isWallSliding`), and only when the cat is level with the platform (`transform.position.y >= col.bounds.min.y + 0.05f`).
- **3. Verification**:
  - Added self-test #17 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) testing cat opacity recovery and bottom head-bump crumble immunity.
  - Verified 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-11] Tune Spring Pad Spawn Frequency & Vertical Spacing Gap
- **1. Balanced Spring Pad Frequency & Anti-Clustering Spacing ([`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
  - Reduced `springPadSpawnChance` from `0.08f` (8%) to `0.035f` (3.5%), pacing springs as rare, high-excitement boosts (~1 every 25–35 platforms).
  - Raised the starting spawn altitude threshold `minSpringPadAltitude` from `12.0m` to `16.0m`.
  - Added strict anti-clustering spacing `minSpringPadVerticalGap = 18.0f` and `lastSpringPadSpawnY` tracking in [`CanSpawnSpringPadAt`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs#L125-L160) ensuring no two springs ever spawn closer than `18m` apart.
- **2. Verification**:
  - Updated test #17 in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs) validating altitude thresholds and spacing rules.
  - Verified 0 warnings and 0 errors on both `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-15] Game Completion Plan: Phase 3 (3x3 Wardrobe Cabinet Grid) and Phase 4 (Pre-Run Fish Boosters)
- **1. Phase 3: Complete 3x3 Wardrobe Cabinet Grid (9 Breeds, 9 Hats, 9 Trails, Sunset Sky)**:
  - **9 Cat Breeds**:
    - Integrated 4 new breeds: `bengal` (Bengal Leopard, 75m, 80 coins), `persian` (Persian Snow, 130m, 150 coins), `maine_coon` (Maine Coon, 170m, 190 coins), and `lucky_cat` (Golden Lucky Cat, 250m, 280 coins).
    - Expanded [`ShopUI.AvailableSkins`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L38-L50) to exactly 9 breeds filling the 3×3 cabinet grid with zero empty holes.
    - Updated [`PlayerController.GetOrCreateRuntimeBreedPreviewSprite`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L475-L545) with disk PNG loading and `Resources.Load` fallbacks.
    - Updated [`PlayerController.CreateBreedRemappedSprite`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L630-L820) dynamically remapping climb, jump, crouch, and attack frames for Bengal leopard rosettes, Persian snow cloud fur, Maine Coon forest brindle, and Maneki-Neko lucky gold.
  - **9 Cosmetic Hats**:
    - Integrated 4 new hats: `chef` (Chef Toque, 40m, 45 coins), `wizard` (Wizard Star Hat, 90m, 95 coins), `viking` (Viking Horned Helmet, 160m, 165 coins), and `pirate` (Pirate Captain Tricorne, 190m, 200 coins).
    - Expanded [`ShopUI.AvailableHats`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L52-L64) to exactly 9 hats filling the 3×3 grid.
    - Added head anchor configurations in [`PlayerController.GetHatConfig`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L960-L1000) and runtime procedural pixel-art fallbacks in [`PlayerController.GetOrCreateRuntimeHatSprite`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1150-L1350).
  - **9 Particle Jump Trails**:
    - Integrated 5 new trails: `mint` (Mint Breeze, 20m, 25 coins), `ember` (Ember Flame, 60m, 70 coins), `frost` (Frost Crystal, 120m, 130 coins), `void` (Void Shadow, 200m, 210 coins), and `rainbow` (Rainbow Nyan, 260m, 270 coins).
    - Expanded [`ShopUI.AvailableTrails`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L66-L78) to exactly 9 trails filling the 3×3 grid.
    - Added custom 16×16 pixel preview icons in [`UIStyleKit.GetTrailPreviewIcon`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs#L1265-L1440).
    - Updated [`PlayerController.GetTrailColor`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1435-L1470) and created a 5-stop vibrant gradient for Rainbow Nyan trail in [`PlayerController.ApplySelectedTrail`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L1370-L1430).
  - **Sunset Dusk Sky Theme**:
    - Added `sunset` (Golden Dusk Mode, 100m, 100 coins) to [`ShopUI.AvailableSkies`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L80-L86).
    - Updated [`BiomeManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs) with warm golden-amber dusk sky palette (`#F58A42`, `#D1567C`, `#75347A`, `#231535`), warm wall/platform tints, sunset ember motes, and procedural preview icon.
- **2. Phase 4: Pre-Run Fish Boosters**:
  - Implemented the Pre-Run Booster Tray in [`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs#L395-L535) located at `Y = 0.366f` above the Play button with two toggle pills:
    - **Catnip Shield (`25 FISH`)**: Starts the run with a 15-second protective bubble shield.
    - **Super-Spring (`40 FISH`)**: Starts the run with a 17.0 launch impulse bounce to ~25m with upward invulnerability and `"SUPER BOOST!"` floating text.
  - Added coin check validation with toast feedback, haptic warnings, and active gold styling when selected.
  - Updated [`MainMenuUI.OnPlayClicked`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs#L585-L615) to deduct selected booster costs and trigger [`GameManager.StartGameWithBoosters`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs#L240-L255).
  - Updated [`GameManager.SetState(GameState.Playing)`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs#L198-L215) to trigger `player.ApplyPreRunShieldBooster()` and `player.ApplySuperSpringBooster()`.
  - Added tactile feedback alias in [`Haptics.Warning`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Haptics.cs#L88-L95).
- **3. Verification & Zero Build Warnings**:
  - Added automated test suites D and E in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs#L460-L490) asserting 9 breeds, 9 hats, 9 trails, sunset sky, booster costs (25 and 40), and game start triggers.
  - Verified 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-15] Fix Breed ID Normalization & Enhance Visual Contrast for Orange/Gold Breeds
- **1. Identified Root Cause of "No Difference Between Orange Breeds"**:
  - [`PlayerController.NormalizeSkinId`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L411-L432) previously only handled legacy IDs (`pink`, `ninja`, `gold`, `cyan`, `orange`), and its `default:` case unconditionally returned `"orange"`.
  - As a result, newly added breeds (`bengal`, `lucky_cat`, `persian`, `maine_coon`) were all normalized back to `"orange"`.
  - When viewing them in the Wardrobe or equipping them, [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs) and [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs) converted them to `"orange"`, causing the default Orange Tabby sprite (`pixel_cat_idle.png`) to be loaded and rendered for all of them.
- **2. Fixed ID Normalization & Robust Direct Disk Loading**:
  - Added explicit cases for `bengal`, `persian`, `maine_coon`, and `lucky_cat` to [`PlayerController.NormalizeSkinId`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L411-L435) preserving their distinct identities.
  - Added robust direct PNG disk loading in [`PlayerController.GetOrCreateRuntimeBreedPreviewSprite`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L540-L575) ensuring newly created or updated sprites on disk load immediately in runtime and development without waiting for Unity `AssetDatabase` re-import cycles.
- **3. High-Contrast Visual Redesign of Orange/Gold Breeds**:
  - **Orange Tabby (`orange`)**: Remains the classic ginger mackerel tabby with white muzzle/bib and white socks (`#F57D05`).
  - **Bengal Leopard (`bengal`)**: Enhanced with high-contrast dark espresso rosette rings (`#231006`) with cinnamon cores across the body and tail, cheetah-style facial tear stripes, warm tawny-honey coat, and piercing neon-emerald green eyes (`#00E65A`). Tint color in [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L43) set to energetic jade emerald (`#1FE073`).
  - **Maneki-Neko / Lucky Cat (`lucky_cat`)**: Redesigned as the iconic Japanese Lucky Cat featuring a pure 24K shimmering gold body, **bright scarlet vermilion ceremonial bib/collar (`#E51925`)**, **gleaming oval Koban coin (`#FFF59D`)** with kanji engraving on its chest, black lacquer ear tip, and sparkling cyan jewel eyes (`#00E1FF`). Tint color in [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L48) set to lucky scarlet red (`#EB2E38`).
- **4. Verification**:
  - Added unit test loop in [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs#L465-L475) asserting that all 9 breed IDs normalize to their unique IDs without collapsing to orange.
  - Verified 0 warnings and 0 errors across `Assembly-CSharp.csproj` and `Assembly-CSharp-Editor.csproj`.

## [2026-11-15] Standardize Cat Wardrobe Scale & Align All 9 Breed Sprites
- **1. Root Cause Analysis**:
  - Investigated the visual size discrepancy between cats in the Wardrobe UI (3×3 grid cards and top Preview Stage).
  - The first 5 breeds (`orange`, `calico`, `siamese`, `russian_blue`, `tuxedo`) were imported as `spriteMode: 1` (Single Sprite, full 128×128 canvas, `(0.5, 0.5)` center pivot, 100 PPU) where the sitting cat body occupies `85×78` centered pixels.
  - The 4 newer breeds (`bengal`, `persian`, `maine_coon`, `lucky_cat`) had meta files imported as `spriteMode: 2` (Multiple Sprite Sheet) with a tightly cropped sub-sprite (`rect: 87×80`, `pivot: (0, 0)`).
  - When rendered in UI `Image` elements with `preserveAspect = true`, the tightly cropped 87×80 sprites expanded to fill 100% of the UI icon bounds, appearing ~50% larger than the 128×128 sprites whose bodies occupied only ~66% of the canvas. This also misaligned hat positioning on the Preview Stage due to mismatched coordinate spaces and pivots.
- **2. Standardized Sprite Import Settings**:
  - Updated all 8 meta files across both `Assets/_MyProject/Sprites/` and `Assets/_MyProject/Resources/` (`Skin_Bengal.png.meta`, `Skin_LuckyCat.png.meta`, `Skin_MaineCoon.png.meta`, `Skin_Persian.png.meta`) to `spriteMode: 1` (Single Sprite), `spriteMeshType: 0` (Full Rect), `spritePivot: {x: 0.5, y: 0.5}`, `spritePixelsToUnits: 100`, and Point filtering (`filterMode: 0`), perfectly matching `Skin_Calico.png.meta` and `pixel_cat_idle.png.meta`.
- **3. Bulletproof Runtime Sprite Normalization in PlayerController**:
  - In [`PlayerController.GetOrCreateRuntimeBreedPreviewSprite`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L496-L630), added canvas size verification: any loaded sprite whose rect is smaller than its underlying texture dimensions is automatically wrapped into a clean, uniform 128×128 sprite centered at `(0.5, 0.5)` with `100 PPU`.
  - Added support for `"orange"` in resource and disk fallback loaders (`pixel_cat_idle.png`).
  - Updated [`PlayerController.Awake`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L353-L366) to prewarm all 9 breeds with uniform full-rect sprites.
- **4. Explicit UI Layout Enforcement in ShopUI**:
  - In [`ShopUI.RefreshCardSlot`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L1102-L1120), explicitly enforce `previewIcon.rectTransform.sizeDelta = new Vector2(68f, 68f)` and `previewIcon.preserveAspect = true` on every slot refresh.
  - In [`ShopUI.UpdatePreviewStage`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs#L1230-L1255), explicitly lock `stageCatBreedImg.rectTransform.sizeDelta = new Vector2(144f, 144f)` with `preserveAspect = true`.
  - Because all 9 breeds now share identical 128×128 dimensions, center pivots, and body bounding boxes, hat preview placement (`stageCatHatImg`) sits at the exact same proportional size and coordinate alignment across all 9 breeds.
- **5. Scene References & Verification**:
  - Serialized all 8 hat sprites and 8 custom skin sprites with their `fileID: 21300000` references directly on `PlayerController` in [`GameplayScene.unity`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/GameplayScene.unity#L9132-L9148) and [`PrototypeScene.unity`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/PrototypeScene.unity#L20058-L20074).
  - Verified compilation via `dotnet build Assembly-CSharp.csproj && dotnet build Assembly-CSharp-Editor.csproj` with 0 warnings and 0 errors.

## [2026-11-16] Complete Offline (Self) & Online Ranking Cabinet System
- **1. Personal Run History & Custom Player Nickname ([`SaveData.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs#L14-L58), [`SaveData.RecordRunCompleted`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs#L295-L325))**:
  - Added `[Serializable] public class PersonalRunRecord` storing `meters`, `fishCollected`, `maxCombo`, `skinId`, and `dateStr`, plus `public string playerName = "YOU"` and `public List<PersonalRunRecord> personalBestRuns` (capped at `MAX_PERSONAL_RECORDS = 12`) inside `SaveData.SaveModel`.
  - Added `EnsurePersonalRecordsSeeded()` to automatically seed the player's existing `bestMeters` record on load if `personalBestRuns` is empty.
  - Updated `RecordRunCompleted(...)` to record every completed run (`runMeters > 0`), sort `personalBestRuns` descending by `meters` (then `fishCollected`), and trim to the top 12 personal climbs.
- **2. Connected 2-Tab Ranking Cabinet (`★ MY RECORDS (SELF)` & `🌐 GLOBAL ONLINE`) ([`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs))**:
  - Redesigned `RankingUI` into a connected 2-tab folder cabinet (`RankingCabinet`, `936×700`) matching the Cat Wardrobe's visual hierarchy.
  - **Offline (Self) Mode (`★ MY RECORDS`)**: Displays the player's Top 12 personal climbs (6 per page across 2 pages) with their equipped Cat Breed avatar icon, run date/time (`MM/dd HH:mm`), fish collected (`🐟`), max combo (`🔥`), altitude (`m`), and lifetime career stats in the bottom summary banner (`RUNS`, `WALL KICKS`, `MICE DEFEATED`).
  - **Online Mode (`🌐 GLOBAL ONLINE`)**: Displays a 20-climber Global Season leaderboard (with the player's live rank dynamically sorted in) across 4 pages, featuring each rival's Cat Breed avatar, climber title badge, altitude (`m`), a **Next-Rival Tracker Banner** (`NEXT RIVAL: #X NAME (+Ym TO PASS)`), and optional keyless `UnityWebRequest` cloud leaderboard sync (`onlineLeaderboardEndpointUrl`) with graceful offline fallback.
  - **Custom Nickname Modal (`[ ✎ NAME ]`)**: Added a top-right header button that opens a clean modal (`NameModalOverlay`) with an `InputField` (up to 12 characters, auto-trimmed) so players can customize their climber tag on the leaderboard without hardcoded keys.
- **3. Automated Self-Test & Build Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs#L497-L527))**:
  - Added Section F (`Offline (Self) & Online Ranking Validation`) to `FishSpikeClearanceValidator.cs` verifying nickname persistence, top-12 sorting, and `MAX_PERSONAL_RECORDS` capping while snapshotting and restoring existing save state.
  - Verified `dotnet build Assembly-CSharp.csproj && dotnet build Assembly-CSharp-Editor.csproj` passes with `0 warnings, 0 errors`.

## [2026-11-16] Refine Ranking Lifecycle: Death-Only Recording with Post-Revive In-Place Update, Per-Run Nicknames & Empty Online Tab Until Google Sign-In
- **1. Fixed All Rows Showing `0m` in Ranking UI ([`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs#L202-L208))**:
  - Updated `EnsurePixelRankingLayout()` to bind `(cardTr.Find("Score") ?? cardTr.Find("ScoreText"))?.GetComponent<Text>()` so `scoreTexts[i]` properly updates every row with `${entry.score}m`.
- **2. Death-Only Recording & In-Place Post-Revive Update ([`GameManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs#L455-L565), [`SaveData.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs#L315-L420))**:
  - Removed mid-run recording from `GameManager.ReturnToMainMenu()` so exiting via Pause -> Main Menu never records an unfinished run.
  - Assigned a unique `currentRunId` on `GameManager.StartGame()`.
  - On **first death** (`ProcessDefeat` -> `Revive` state), `RecordCurrentRunSnapshot()` records the run under `currentRunId` via `SaveData.RecordOrUpdateRun(currentRunId, currentRunStats, currentScore)`.
  - If the player **revives** and dies a **second time** (`TriggerGameOver`), `SaveData.RecordOrUpdateRun(currentRunId, ...)` finds the existing record with `runId == currentRunId` and **updates it in-place** with the higher post-revive score and delta stats without creating a duplicate entry.
- **3. Per-Run Custom Nicknames on Game Over & Offline Leaderboard ([`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs#L475-L570), [`SaveData.UpdateRunNickname`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs#L422-L455), [`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs#L790-L810))**:
  - Added a `RecordNameRow` (`RecordNameInput` + `SaveRecordNameBtn`) directly inside the Game Over `SummaryCard` so players can save each finished run with a different nickname.
  - `SaveData.UpdateRunNickname(runId, newNickname)` updates **only** that specific run's `playerName` (and sets the default pre-fill for the next run) without overwriting the nicknames of earlier offline runs.
- **4. Empty Global Online Ranking Until Google Sign-In ([`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs#L555-L620), [`RankingUI.BuildOnlineLeaderboard`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs#L880-L915))**:
  - Removed all 20 hardcoded bot entries (`globalSeasonClimbers`).
  - When not signed in with Google (`!SaveData.Current.isGoogleSignedIn`), `BuildOnlineLeaderboard()` returns an empty list (`Count == 0`), hides all row cards, and displays `OnlineAuthGatePanel` (`GOOGLE SIGN-IN REQUIRED` + `[ G  SIGN IN WITH GOOGLE ]`).
- **5. Automated Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs#L497-L560))**:
  - Updated Section F to verify in-place post-revive record updates, independent per-run nicknames (`ALICE` vs `CHARLIE`), empty online ranking when signed out, and top-12 sorting with `0 warnings, 0 errors`.

## [2026-11-17] Position GameOver Nickname Input Cleanly Inside SummaryCard Box & Enlarge GAME OVER Title (~2x)
- **Fixed Nickname Row Sitting on SummaryCard Border ([`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs#L260-L605))**:
  - **Root Cause**: `SummaryCard` used a fixed pixel height (`sizeDelta = 840×620`, bottom border at `Y = 0.3285`), while `RecordNameRow` was parented to `gameOverPanel` using a screen-percentage anchor (`Y = 0.335`), which placed the 68px-tall nickname input bar directly across the bottom border of `SummaryCard`.
  - **Fix**: Parented all 5 interior elements (`FinalScoreText` at `+195px`, `FishEarnedPillBg`/`FishEarnedText` at `+76px`, `HighScoreText` at `-6px`, `RunStatsText` at `-72px`, and `RecordNameRow` at `-182px`) directly inside `SummaryCard` (`840×620`, spanning `-310px .. +310px`) using local center anchors `(0.5, 0.5)`. The nickname input row now spans `-214px .. -150px` inside the card, leaving a crisp **`96px` inner margin** above `SummaryCard`'s bottom border across all aspect ratios.
- **Doubled "GAME OVER" Title Size ([`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs#L286-L315))**:
  - Increased `titleText` ("GAME OVER") font size from `64` to **`124`** (~2× larger), expanded its `RectTransform` bounds to `1020 × 180` (`Overflow` enabled), and nudged `CelebrationBanner` to `Y = 0.875` so there is clean vertical spacing above and below the title.

## [2026-11-17] Complete Step 1 (Android Build Readiness, Runtime Asset Hardening & Option A GPGS v2 Bridge)
- **1. Android Runtime Asset Hardening & Spring SFX Asset ([`WallManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs#L132-L285), [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs#L381-L417), [`BiomeManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs#L421-L445), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs#L546-L580), [`AudioManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs#L84-L87))**:
  - Wrapped `Application.dataPath` file-system reads inside `#if UNITY_EDITOR` so Android builds never attempt raw filesystem probes inside `base.apk` and seamlessly use scene-serialized assets + `Resources.Load`.
  - Generated [`sfx_spring.wav`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Audio/sfx_spring.wav) (44.1kHz 16-bit mono bouncy spring chime) and wired Editor fallback loading onto `AudioManager.springClip`.
  - Exposed `leftWallTileSprite` and `rightWallTileSprite` on `WallManager` for explicit scene serialization.
- **2. Android PlayerSettings, App Icon & Full Scene Serialization Helpers ([`SceneSetup.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs#L106-L180), [`AndroidBuildValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/AndroidBuildValidator.cs))**:
  - Upgraded `SceneSetup.ApplyMobilePlayerSettings()` to configure `NamedBuildTarget.Android` (`com.StudioPawprint.CatClimb`, Portrait lock, `minSdkVersion = AndroidApiLevel25`, `targetSdkVersion = AndroidApiLevelAuto`, `IL2CPP`, `ARM64 | ARMv7`, and Adaptive Android launcher icons from `AppIcon_CatClimb.png`).
  - Updated `SceneSetup.CreateScene()` to wire `fishTreatGoldSprite`, `springPadSprite`, `leftWallTileSprite`, `rightWallTileSprite`, `springClip`, and all 8 hats + 8 cat breeds, plus set `FilterMode.Point` on `BouncePad` and `WallTile_` textures.
  - Added [`AndroidBuildValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/AndroidBuildValidator.cs) (`Tools/MyProject/Validate Android Build Readiness` & `Tools/MyProject/Build Android Debug APK`) auditing 31 `Resources` assets, all 13 audio files, `isReadable` texture flags, `GameplayScene.unity` serialization, PlayerSettings readiness, and GPGS v2 SDK detection.
- **3. Option A (GPGS v2) Google Play Games Foundation ([`PlayGamesLeaderboardService.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayGamesLeaderboardService.cs))**:
  - Added `PlayGamesLeaderboardService` (reflection bridge to `GooglePlayGames.PlayGamesPlatform`) listening to `RankingUI.OnGoogleSignInRequested` and `GameManager.OnHighScoreChanged` with zero external SDK compile dependency until Step 2's `.unitypackage` import.
- **4. Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs#L555-L561))**:
  - Added Section G checks and verified compilation of all existing and newly added runtime & editor scripts (`0 warnings, 0 errors`), plus on-disk verification of 31/31 Resources assets, 13/13 WAV audio assets, and `isReadable: 1` across all cat animation & breed textures.

## [2026-11-20] Android Playtest Overhaul (10 Playtest Fixes + UI Consistency Pass)
- **1. Dynamic 23-Pose Hat Alignment ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
  - Replaced static hat offset/0° rotation in `UpdateHatTransform()` and `GetIdleHatPreviewPlacement()` with a 23-frame `(headX, headY, tiltDeg)` lookup table spanning Idle, Walk, Jump, Fall, WallSlide, WallClimb, and Attack frames, including `localRotation`, `flipX` mirroring, and sprite-name fallback.
- **2. Full-Screen Safe-Area Peripheral Bleed for Modals ([`SafeAreaFitter.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SafeAreaFitter.cs), [`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [`PauseUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs), [`ReviveUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs), [`SettingsUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SettingsUI.cs), [`DailyRewardUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/DailyRewardUI.cs))**:
  - Upgraded `SafeAreaFitter` with 4 non-overlapping edge bleed strips (`SafeBleed_Top/Bottom/Left/Right`) synced via `LateUpdate()` and `OnEnable()` (including deferred-tint re-creation) so modal dark overlays extend behind Android cutouts and gesture bars without double-darkening inside the safe zone.
- **3. Empty Preview Stage for Locked Wardrobe Items ([`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs))**:
  - Updated `UpdatePreviewStageAndPrimaryAction()` to hide the preview stage cat/hat/trail/sky and display `StageLockedOverlay` whenever a selected item is locked (`!isUnlocked`), while keeping 3×3 grid icons visible with a darkened tint and lock badge.
- **4. Simplified Settings & 3-Way Control Mode Selector ([`SettingsUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SettingsUI.cs))**:
  - Removed volume sliders/step buttons while preserving `BGM` and `SFX` `ON`/`OFF` toggles, added a 3-way `CONTROL MODE` selector (`JOYSTICK` / `DRAG` / `TILT`), and changed `DONE` from red to green (`UIStyleKit.BtnGreen`).
- **5. Multi-Touch Virtual Joystick & Switchable Controls ([`VirtualJoystickUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/VirtualJoystickUI.cs), [`SaveData.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`UIManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs), [`TutorialUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/TutorialUI.cs))**:
  - Added `ControlScheme` (`VirtualJoystick = 0`, `TouchDrag = 1`, `Tilt = 2`) in `SaveData`.
  - Built `VirtualJoystickUI` with a bottom-left floating thumbstick and bottom-right 1-button `JUMP` pad; branched `PlayerController.Update()` per scheme and made `TutorialUI` (`anchorY = 0.72f`) adapt its hints to the selected control mode.
- **6. Minimalist App Icon (`Assets/_MyProject/Sprites/AppIcon_CatClimb.png`)**:
  - Replaced the busy store artwork with a clean `512×512` close-up pixel Orange Tabby Cat head on a 2-tone indigo backdrop.
- **7. Responsive Portrait Layouts for Wardrobe, Missions & Ranking ([`ButtonPressFeedback.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs), [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs), [`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs))**:
  - Standardized all subscreens on a shared `104px` `SubscreenHeaderBar` (`UIStyleKit.ConfigureSubscreenHeader`) and converted `ShopUI` (`WardrobeCabinet`), `MissionUI` (`MissionListContainer`), and `RankingUI` (`RankingCabinet`) to vertical stretch anchoring with proportional internal cards to eliminate portrait blank gaps.
- **8. Upgraded Pre-Run Booster Cards ([`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), `Assets/_MyProject/Resources/ShieldItem.png`)**:
  - Replaced tiny booster pills with `270×98` beveled booster cards displaying recessed `ShieldItem`/`BouncePad` sprites, fish cost, and `"READY!"` feedback; copied `ShieldItem.png` into `Resources/` with unique GUID `e3330001000000000000000000000301`.
- **9. Foreground Platform & Wall Spike Contrast ([`BiomeManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs), [`WallManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs), `Sprites/Ground*.png`, `Resources/Ground*.png`, `Sprites/WallSpike.png`)**:
  - Dimmed/cooled sky panoramas in `BiomeManager.GetActiveBackdropTint()` (including clamping bright serialized scene tints).
  - Added bold dark outlines and crisp top rims across all 20 `Ground*.png` textures (verified synced between `Sprites/` and `Resources/`) and redesigned `WallSpike.png` (`128×128`) with hazard chevron bases, bright silver blades, crimson tips, and subtle `WallManager` danger sheen.
- **10. Enlarged Gameplay HUD & Font Glyph Cleanup ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs), [`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs), [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [`BestHeightMarker.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BestHeightMarker.cs))**:
  - Enlarged `ScoreCard` (`44pt` altitude, `28pt` `BEST`), `CoinCard` (`44×44` `FishIcon`, `31pt` coin count) in a pixel-pinned top-left stack, and removed all 11 unsupported `PixelifySans.ttf` Unicode glyphs (`★`, `✓`, `✎`, `🐟`, `🌐`, `👑`, `📅`, `◄`, `►`, `●`, `○`) across `Assets/_MyProject/Scripts/`.
- **11. Verification**:
  - Missing-glyph grep across `Assets/_MyProject/Scripts/`: `GLYPH_CHECK_OK` (0 matches).
  - Asset check: `ASSETS_OK` (20/20 `Ground*.png` synced SHA256, `Resources/ShieldItem.png` synced with unique GUID, `AppIcon_CatClimb.png` `512×512`, `WallSpike.png` `128×128`).
  - `dotnet build` via scratch verification: `Scratch_Assembly-CSharp.csproj` succeeded with `0 Error(s)` (29 pre-existing `[SerializeField]` `CS0649` warnings when building outside VSTU analyzer), and `Scratch_Assembly-CSharp-Editor.csproj` succeeded with `0 Warning(s), 0 Error(s)`.

## [2026-11-21] Android Playtest Follow-Up Refinements (One-Hand Center Joystick, Seamless City Floor, Thin Platform Borders, Square Boosters, 6 Missions & Wall-Climbing Icon)
- **1. Seamless City Sidewalk & Cobblestone Starting Floor ([`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [`GroundSprite.png`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/GroundSprite.png), [`GroundDirtOnly.png`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/GroundDirtOnly.png))**:
  - Redesigned `GroundSprite.png` (`128×128`) with a continuous urban concrete sidewalk curb and horizontally seamless staggered slate cobblestones (`0px` left/right dark divider border) so `Floor` tiling across 5 tiles has no vertical seam cuts and matches the city alley theme.
  - Added `PlatformManager.RefreshStartingFloorVisual()` in `Start()` and `RefreshAllPlatformsForSkyTheme()` to apply the refreshed floor sprite and active biome tint.
- **2. Thin, Crisp Original Borders on Floating Platforms (`Sprites/Ground*.png` & `Resources/Ground*.png`)**:
  - Restored all 18 floating platform textures (`GroundSquare*`, `GroundVertical*`, `GroundHorizontal*`, `Ground*_Fragile*`) from original pixel art without adding extra outer/inner dark border expansion, retaining a light interior midtone lift and subtle `1–2px` top landing highlight.
- **3. Square Pre-Run Booster Buttons ([`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs))**:
  - Reshaped `ShieldBoosterBtn` and `SpringBoosterBtn` into `148×148` square beveled cards (`BoosterTray` at `Y = 0.395`, `TAP TO PLAY` nudged to `Y = 0.235`) with centered `72×72` icon slots, title label, fish cost, and `"READY!"` state.
- **4. Consistent `64px` Bottom Margin & Enlarged Ranking Pagination ([`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs), [`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs))**:
  - Raised Wardrobe `PrimaryActionButton` (`88px` tall) to `Y = 64f` (`WardrobeCabinet.offsetMin.y = 168f`), raised `MissionListContainer.offsetMin.y` to `64f`, and raised `RankingCabinet.offsetMin.y` to `64f`.
  - Enlarged `RankingUI` `PrevPageBtn` and `NextPageBtn` to `236×68` with `25pt` bold labels (`RankingPageBar` height `74px`, `CabinetInnerTray.offsetMin.y = 96f`).
- **5. 6 Daily Mission Slots & Compact Claim Buttons ([`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs))**:
  - Increased daily missions from `5` to `DAILY_MISSION_COUNT = 6` in `EnsureDailyMissionsGenerated()`, auto-cloning the 6th card in `CacheDynamicCardLabelsIfNeeded()` with `12f` layout spacing.
  - Shrunk each card's `ClaimButton` to `(0.76, 0.24)..(0.96, 0.76)` (`18pt` text) and expanded title/description/progress width to `0.735`.
- **6. One-Hand Center Joystick Mode ([`VirtualJoystickUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/VirtualJoystickUI.cs), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`TutorialUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/TutorialUI.cs))**:
  - Moved the virtual joystick to bottom-center (`anchor = (0.5, 0)`, `defaultRingPos = (0, 195)`) across a full-width lower touch zone and removed the separate right jump button.
  - Quick taps (`<= 0.25s`, drag `<= 38px`) trigger Jump / Wall-Kick / Mid-Air Attack (`TriggerVirtualJumpAction()`), while holding the thumbstick while touching a wall climbs automatically unless pulling away or downward (`IsPullingAwayFromWall`).
  - Updated `TutorialUI` Virtual Joystick prompts for one-hand center play.
- **7. Wall-Climbing Pixel App Icon Option A ([`AppIcon_CatClimb.png`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/AppIcon_CatClimb.png))**:
  - Replaced `AppIcon_CatClimb.png` (`512×512`) with the classic city wall-climbing orange tabby scene in twilight skyline/crescent moon style without cape, fish swarm, stars, or text.
- **8. Verification**:
  - Missing-glyph grep across `Assets/_MyProject/Scripts/`: `GLYPH_CHECK_OK` (0 matches).
  - Asset sync check: `ALL_ASSETS_SYNCED_OK` (`20/20` `Ground*.png` SHA256-matched across `Sprites/` and `Resources/`, `AppIcon_CatClimb.png` `512×512`).
  - `dotnet build` via scratch verification: `Scratch_Assembly-CSharp.csproj` succeeded with `0 Error(s)` (29 pre-existing `[SerializeField]` `CS0649` warnings outside VSTU analyzer) and `Scratch_Assembly-CSharp-Editor.csproj` succeeded with `0 Warning(s), 0 Error(s)`.
- **9. Fixed-Height Empty Slots in Ranking UI ([`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs))**:
  - Updated `PopulateVisibleCards()` to keep all 6 card slots active with styled empty slot placeholders (`--- EMPTY SLOT ---` / `NO RECORD YET` / `-- m`, dim silhouette icon & muted dark card panel) whenever `displayList` has fewer than 6 items on a page, preventing `VerticalLayoutGroup` from vertically stretching partial pages (while still hiding all 6 cards when the `OnlineAuthGatePanel` is shown on an empty signed-out `OnlineGlobal` tab).
  - Re-verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Error(s)`), and `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s), 0 Error(s)`).
- **10. Fix Pre-Game & Revive Countdown Cat Shrinkage ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs))**:
  - Fixed root cause where `FixedUpdate()` -> `OnLanded()` squashed `spriteRenderer.transform.localScale` (`0.85 * baseVisualScale.y`) and `LateUpdate()` switched to crouch/jump-tuck sprites while `Update()` returned early whenever `GameManager.Instance.CurrentState != GameState.Playing` (`MainMenu` and `Revive` countdown), leaving the cat shrunken until active gameplay resumed.
  - Snapped `spriteRenderer.transform.localScale = baseVisualScale` when `CurrentState != GameState.Playing` in `Update()`, guarded `OnLanded()` and `LateUpdate()` landing transitions to active gameplay only (`CatState.Idle` outside `Playing`), and updated `RespawnAt()` to cancel active transition coroutines, zero velocity, restore `baseVisualScale`, and apply `CatState.Idle` + `UpdateHatTransform()` immediately.
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Error(s)`, 29 pre-existing `[SerializeField]` `CS0649` warnings outside VSTU analyzer), and `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s), 0 Error(s)`).
- **11. Fix Inactive `GameplayHUDPanel` Coroutine Error & Reparent `ToastBanner` ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
  - Reparented `ToastBanner` onto the always-active root `Canvas` (`UIManager.Instance.transform` via `GetToastHostParent()`) in `EnsureToastBanner()` and `ShowToast()`, bringing it to the front (`SetAsLastSibling()`) and sizing it (`560×68` with best-fit wrapping) so toast banners display cleanly over any screen (Main Menu, Ranking, Game Over, Gameplay).
  - Updated `ShowToast()` to execute `ToastRoutine()` on an active `MonoBehaviour` host (`UIManager.Instance` when active, falling back to `this` only if `isActiveAndEnabled`) and track `toastCoroutineHost` for stopping/clearing, preventing `"Coroutine couldn't be started because the the game object 'GameplayHUDPanel' is inactive"` errors when toasts fire while `GameplayHUDPanel` is hidden.
  - Guarded `UpdateComboBadge()` with `!isActiveAndEnabled` before starting `PulseBadgeRoutine()` and added `OnDisable()` to reset `comboPulseCoroutine`, badge scale, and fallback host references cleanly.
  - Verified via `dotnet build` on `Scratch_Assembly-CSharp.csproj` (`0 Error(s)`, 29 pre-existing `CS0649` warnings) and `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s), 0 Error(s)`).

## [2026-11-24] Restore Original Oct 25 App Icon (`AppIcon_CatClimb.png`)
- Restored [`AppIcon_CatClimb.png`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/AppIcon_CatClimb.png) to the very first `512×512` RGBA pixel-art app icon created on Oct 25, 2026 (caped wall-kicking orange tabby cat with floating fish, stars, crescent moon, and neon city skyline).
- Preserved [`AppIcon_CatClimb.png.meta`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Sprites/AppIcon_CatClimb.png.meta) (`guid: 14a51c618067f40538c60ec6a907401d`) so all Android Adaptive and Legacy app icon slots in `ProjectSettings/ProjectSettings.asset` remain wired automatically.

## [2026-11-24] Audio & Animation Polish Overhaul (Cat Death SFX/Tumble + Gameplay & UI Juice)
- **1. 17 New 16-Bit Retro WAV SFX Assets & `AudioManager` Upgrade ([`AudioManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs), `Assets/_MyProject/Audio/sfx_*.wav`)**:
  - Synthesized 17 crisp 44.1 kHz 16-bit mono PCM WAV clips with matching `.meta` GUIDs (`d111000a...` – `d111001a...`): `sfx_cat_death.wav`, `sfx_fall_death.wav`, `sfx_gameover.wav`, `sfx_claw_swipe.wav`, `sfx_enemy_defeat.wav`, `sfx_land.wav`, `sfx_crack.wav`, `sfx_shield_up.wav`, `sfx_shield_break.wav`, `sfx_powerup_end.wav`, `sfx_golden_fish.wav`, `sfx_revive.wav`, `sfx_tick.wav`, `sfx_purchase.wav`, `sfx_equip.wav`, `sfx_error.wav`, and `sfx_new_record.wav`.
  - Wired all 17 clips into `AudioManager` (serialized fields, Editor fallback loaders, and zero-allocation `SynthesizeRuntimeSFX` standalone fallbacks), added rising-pitch fish coin pickup streaks (`PlayCoin` within `0.85s`), speed-scaled landing thumps (`PlayLand`), ascending jump combo chimes (`PlayComboStep`), and explicit-pitch `PlayTick`.
- **2. Pooled Visual FX & Slash/Ring Pools ([`FXManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FXManager.cs))**:
  - Added `deathBurstPS` and `softPuffPS` particle systems plus zero-GC pools of `ClawSlashFX` (procedural 3-claw pixel slash arc) and `RingPulseFX` (procedural expanding shockwave halo).
  - Exposed `EmitDeathBurst`, `EmitFallPuff`, `EmitEnemyDefeat`, `EmitWallSlideDust`, `EmitCrackChips`, `EmitShieldBreak`, `EmitReviveBurst`, `EmitRecordCelebration`, `EmitBiomeBurst`, `SpawnClawSlash`, and `SpawnRingPulse`.
- **3. Cat Death Sequences & Core Gameplay Juice ([`GameManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`Enemy.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Enemy.cs), [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [`FragilePlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [`MagnetItem.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs), [`BestHeightMarker.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BestHeightMarker.cs), [`BiomeManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BiomeManager.cs))**:
  - **Hazard & Fall Deaths**: Hazard hits trigger `PlayCatDeath()` + hit-stop + a snappy `0.42s` unscaled knockback tumble (`PlayDeathTumbleAnimation` with red/white flash, hop, spin, and star burst) cleanly reset via `ResetDeathVisualState`; off-screen falls trigger `PlayFallDeath()`, medium haptics, bottom-edge puff + `"MEOW!"` popup, and a `0.28s` beat before opening Revive/Game Over. Revive plays `PlayRevive()` + `EmitReviveBurst`.
  - **Combat, Movement & Power-Ups**: Added claw swipe SFX/slash VFX + micro hit-stop (`0.03s`) on enemy hits; bouncy idle scurry & defeat pop/SFX on `Enemy` (synced across pooling in `PlatformManager`); grounded idle breathing on the cat (including Main Menu); landing paw thump SFX; wall-slide/climb dust wisps; instant fracture `PlayCrack()` + pebble chips on `FragilePlatform`; pulsing red/gold `MagnetAuraVisual` ring + `"MAGNET!"` popup; dedicated Shield up/break SFX + shatter ring; power-up expiration chime; `PlayGoldenFish()` + golden scale pulse; and `PlayNewRecord()` + confetti celebration on `BestHeightMarker` / biome bursts on `BiomeManager`.
- **4. UI Micro-Animations & Sound Feedback ([`ReviveUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs), [`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs), [`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs), [`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [`DailyRewardUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/DailyRewardUI.cs), [`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs))**:
  - Added `EaseOutBack` modal pop-ins on `ReviveUI`, `GameOverUI`, and `DailyRewardUI`; per-second tick SFX & digit scale bounce on Revive countdown; odometer count-up ticks, `PlayGameOver()`/`PlayNewRecord()`, and final meter scale punch on Game Over; Fish Coin card pop, 25m milestone score pop, and low-time `<2s` badge pulse on `GameplayHUDUI`; floating title logo & bouncing Mission `!` badge on `MainMenuUI`; squash-stretch preview bounce + `PlayEquip()`/`PlayPurchase()`/`PlayError()` on `ShopUI`; and `PlayPurchase()` + pulsing today card on `DailyRewardUI` / `MissionUI`.
- **5. Scene Serialization & Verification ([`GameplayScene.unity`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/GameplayScene.unity), [`PrototypeScene.unity`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scenes/PrototypeScene.unity), [`SceneSetup.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs), [`AndroidBuildValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/AndroidBuildValidator.cs))**:
  - Serialized `springClip` and all 17 new SFX clips onto `AudioManager` in `GameplayScene.unity`, `PrototypeScene.unity`, and `SceneSetup.cs`; expanded `AndroidBuildValidator` audio checklist to all 30 files.
  - Verified all 30 WAV files (`WAV_CHECK_OK`: 1ch 16-bit PCM, 44.1kHz SFX, non-clipping peaks) and ran Unity `6000.3.28f1` batchmode `AndroidBuildValidator.ValidateAndroidReadiness` (`11 passed, 0 failed, 1 advisories`, exit code `0`, 0 compiler errors).

---

## [2026-11-24] Full UI Redesign — Warm Cozy Pixel Art Theme

Cohesively redesigned the entire UI across CAT CLIMB from its dark-navy dashboard theme into a unified **warm cream & wood-toned cozy pixel art theme** (inspired by *Stardew Valley* and *Cats & Soup*), executed incrementally across all screens while preserving existing gameplay physics, input handling, event bindings, and save logic:

- **1. Shared Design System & Assets ([`ButtonPressFeedback.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs), [`SafeAreaFitter.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SafeAreaFitter.cs))**:
  - Replaced `UIStyleKit`'s dark-navy palette with warm cozy wood & cream tokens (`WoodFrameBase #7A4B2A`, `WoodHighlight #A66D3F`, `WoodShadow #4E2E18`, `CreamCardBg #FFF6E0`, `CreamSecondaryBg #F3E2C0`, `PixelOutline #3B2314`, `TextDarkBrown #3B2314`, `TextMutedBrown #6E4E37`, `AccentGold #F4B41A`, `AccentMint #54C79B`, `AccentCoral #E86A58`, `AccentSilver`, `AccentBronze`, and pastel tab accents).
  - Generated cached, point-filtered (`FilterMode.Point`), pre-colored 9-sliced pixel-art sprites featuring 3D 4–6px bottom bevel shadows and crisp dark brown outlines (`GetColoredButtonSprite`, `GetWoodFramePanelSprite`, `GetWoodPlankBackdropSprite`, `GetWoodSignBannerSprite`, `GetCreamCardSprite`, `GetGoldCreamCardSprite`, `GetSelectedCreamCardSprite`, `GetClaimedCreamCardSprite`, `GetCreamPillSprite`, `GetWoodCoinPillSprite`, `GetWoodCubbySprite`, `GetWoodRecessedTraySprite`, `GetProgressTrackSprite`, `GetBevelBarFillSprite`, `GetCornerRibbonSprite`, `GetVineCornerSprite`, `GetColoredTabSprite`), plus `UIStyleKit.GetPlayIcon()` and `UIStyleKit.GetCheckIcon()` pixel icons to avoid missing font glyphs in `PixelifySans.ttf`.
  - Tuned `ButtonPressFeedback` (`pressedScale = 0.97f`, `pressedYOffset = -3.0f`, `SetSuppressed(bool)`) with no drag handlers so mobile `ScrollRect` gestures remain smooth. Added `ResponsiveGridSizer` for dynamic 3-column `GridLayoutGroup` cell sizing inside viewports.
  - Added dual-font typography (`GetDisplayFont()` = `PixelifySans` for headers; `GetReadableFont()` = `LegacyRuntime.ttf` / OS fallback for digits and descriptions via `StyleBodyText` and `StyleNumberText` so numerals like `8, 9, 0, 6` remain razor sharp).
  - Updated `SafeAreaFitter` with `SetBleedColorOverride(Color? overrideColor)` and effective-alpha bleed logic so notched screens bleed warm wood (`#7A4B2A`) behind pre-colored (`Color.white`) 9-sliced wood backdrops.
- **2. Main Screen Redesign & Title Cleanup ([`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs), [`WallManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/WallManager.cs), [`BestHeightMarker.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/BestHeightMarker.cs))**:
  - Subscribed `PlatformManager.SetTitleScreenVisibility` and `WallManager.SetTitleSpikeVisibility` to `GameManager.Instance.OnGameStateChanged` and guarded `BestHeightMarker` so center platforms, collectibles, wall spikes, and the best-height line are hidden during `MainMenu` while keeping brick walls and the idling cat clear.
  - Replaced top dark boxes with warm cream pills (`MenuCoinPill`, `MenuBestPill`) + square wood settings gear button, updated `GetMainMenuTitleLogoSprite()` with warm `#3B2314` outlines and pixel vines, styled `SHIELD` / `SPRING` boosters as square wood-framed cream beveled cards, replaced the green play rectangle with softly pulsing `TAP TO PLAY` text + pixel `PlayIcon` (`CenterTapToPlayArea`), unified the bottom dock (`WARDROBE`, `MISSIONS`, `RANKING`) with warm wood beveled buttons and coral/mint corner ribbons, and exposed `RefreshCoinPill()`.
- **3. Wardrobe Screen Redesign ([`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs))**:
  - Styled `ShopPanel` with a warm wood plank backdrop, corner pixel vines, wooden signboard header (`CAT WARDROBE`), wood coin pill, warm cream preview stage with wooden viewport, pastel category tabs, and chunky mint `EQUIP` / `EQUIPPED` bottom action bar.
  - Removed bottom `< PAGE 1/1 >` pagination and converted the catalog grid into a smooth vertical `ScrollRect` (`WardrobeScrollView`) with a 3-column `GridLayoutGroup` and `ResponsiveGridSizer`. Highlighted the equipped item with a `#F4B41A` gold border and pixel `CheckIcon`.
- **4. Ranking Screen Redesign ([`RankingUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/RankingUI.cs))**:
  - Applied wood plank backdrop, wooden signboard header (`TOP CLIMBERS`), warm wood cabinet, gold edit-name button, cream `UserRankBannerCard`, and warm-styled `OnlineAuthGatePanel` & `ClimberNameModal`.
  - Removed `< PREV / NEXT >` pagination and converted the leaderboard into a vertical `ScrollRect` (`RankingScrollView`) with dynamic card pooling (`EnsureRankCardPoolCount`), Gold/Silver/Bronze beveled badges for #1–#3, wood avatar cubbies, and sharp outline-free height records.
- **5. Daily Missions Screen Redesign ([`MissionUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MissionUI.cs))**:
  - Applied wood cabin backdrop, wooden signboard (`DAILY MISSIONS`), cream summary card, wood cabinet + vertical `ScrollRect` (`MissionScrollView`), mint beveled progress bars, and clear visual hierarchy across states: Claimable cards get a gold border + bright coral `CLAIM` button; Claimed cards drop to `CanvasGroup.alpha = 0.75f`, use desaturated `CreamClaimedBg`, and swap the heavy button for a lightweight `ClaimedBadge` (`CheckIcon` + `"CLAIMED"`).
- **6. Supporting HUD & Modals ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs), [`PauseUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/PauseUI.cs), [`SettingsUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/SettingsUI.cs), [`GameOverUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameOverUI.cs), [`ReviveUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ReviveUI.cs), [`UIManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs), [`DailyRewardUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/DailyRewardUI.cs), [`TutorialUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/TutorialUI.cs), [`CountdownUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/CountdownUI.cs), [`VirtualJoystickUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/VirtualJoystickUI.cs))**:
  - Restyled all in-game HUD cards, toast banners (`GetWoodSignBannerSprite`), Pause/Settings/GameOver/Revive/DailyReward/Tutorial/Countdown modals, and `VirtualJoystickUI` to the warm cream & wood palette, and wired `UIManager.HandleCoinsChanged` to call `mainMenuUI.RefreshCoinPill()`.
- **7. Verification**:
  - Compiled `Scratch_Assembly-CSharp.csproj` and `Scratch_Assembly-CSharp-Editor.csproj` with `dotnet build --no-restore` (`0 Warning(s)`, `0 Error(s)`).
  - Verified `0` missing glyph characters (`✓`, `✔`, `▶`, `►`, `★`) across all 16 UI scripts, `0` remaining dark-navy panel/button styles or active pagination controls, and `ScrollRect`/`GridLayoutGroup` presence in `ShopUI.cs`, `RankingUI.cs`, and `MissionUI.cs`.
  - Confirmed via `git status --short` that all modified files stay strictly inside `Assets/_MyProject/Scripts/`. Unity batchmode was skipped because `Temp/UnityLockfile` indicates the Unity Editor is open.


## [2026-12-02] Implement Combo Fever Mode ("Catnip Rush") & Commit Cozy UI Checkpoint
- **1. Checkpoint Commit (`702cf48`)**:
  - Committed all 20 Warm Cozy Pixel UI redesign files under `Assets/_MyProject/` (`Redesign full UI with warm cozy pixel art theme and ScrollRect layouts`).
- **2. Fever Audio & Particle FX ([`AudioManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/AudioManager.cs), [`FXManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FXManager.cs), [`sfx_fever_start.wav`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Audio/sfx_fever_start.wav), [`SceneSetup.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/SceneSetup.cs), [`AndroidBuildValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/AndroidBuildValidator.cs))**:
  - Generated `sfx_fever_start.wav` (`44.1 kHz`, 16-bit mono PCM, `0.550s`, `24,255` samples, peak `0.8000`) and `sfx_fever_start.wav.meta` (`guid: d111001b00000000000000000000001b`).
  - Added `feverStartClip`, `PlayFeverStart()`, `SetFeverMode(bool)` (dynamic `1.14x` BGM pitch boost during Fever), and standalone runtime SFX synthesis fallback to `AudioManager.cs`; serialized `feverStartClip` in `GameplayScene.unity`, `PrototypeScene.unity`, and `SceneSetup.cs`, and added `sfx_fever_start.wav` to `AndroidBuildValidator.cs`.
  - Added `EmitFeverActivation` (24 starburst particles + dual gold/mint shockwave rings) and `EmitFeverTrailSparkle` to `FXManager.cs`.
- **3. Core Combo Fever Mechanics ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [`GameManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/GameManager.cs))**:
  - Added `FEVER_TRIGGER_COMBO = 10` charge build-up on consecutive upward platform landings (`OnFeverChargeChanged`, `OnFeverStateChanged`) leading into `DEFAULT_FEVER_DURATION = 5.0f` of **CATNIP RUSH**.
  - During Fever Mode: boosts move speed (`1.25x`), jump force (`1.22x`), wall climb speed (`1.65x`), and wall-kick force (`1.18x`); pauses combo fall decay; enables local `4.5u` fish suction (`AttractNearbyFish(float radius)`); renders a rotating golden starburst `FeverAuraVisual` and wide golden-rainbow `CatTrailVisual` (restoring the player's equipped trail on exit); grants full hazard immunity (preserving active Catnip Shield, smashing mouse enemies with `"FEVER SMASH!"`, and bouncing off wall spikes with `"CLANG!"`); and awards `1.2s` post-Fever grace invulnerability.
  - Updated `FishTreat.Collect()` to multiply Fish Coin payouts by `PlayerController.CoinMultiplier` (`2x`) with `"2x +2!"` / `"2x +10 GOLD!"` popups, and added `ResetFeverState()` calls on `MainMenu`, `StartGame`, `PlayDeathTumbleAnimation`, `RespawnAt`, and `OnDisable`.
- **4. Cozy Pixel-Art Fever HUD Bar & Edge Glow ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
  - Added `EnsureFeverGauge()` creating `FeverGaugeCard` top-center between `ScoreCard` and `PauseButton` (`FEVER  0/10` progress track -> `CATNIP RUSH! 2x` + tenths countdown using 3 cached beveled fill sprites) and non-blocking 4-strip `FeverEdgeGlow`.
- **5. Automated Tests & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Added Section H validating Fever constants, `ActivateFeverMode` (`CoinMultiplier == 2`), `ResetFeverState`, `AudioManager` Fever hooks & `sfx_fever_start.wav`, and `GameplayHUDUI.EnsureFeverGauge()`.
  - Verified `WAV_OK`, `GLYPH_CHECK_OK` (`0` unsupported Unicode glyphs), `Scratch_Assembly-CSharp.csproj` & `Scratch_Assembly-CSharp-Editor.csproj` compiled via `dotnet build --no-restore` with `0 Warning(s)` and `0 Error(s)`, and `git status --short` confirms all changes stay inside `Assets/_MyProject/` (Unity batchmode skipped while `Temp/UnityLockfile` is present).

## [2026-12-02] Fix RingPulseFX Missing-Script Error, Pause Power-Ups During Fever & Switch Fever Gauge to Altitude
- **1. Fix `RingPulseFX` / `ClawSlashFX` Missing-Script Scene Serialization Error ([`FXManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FXManager.cs), [`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Replaced private nested `MonoBehaviour` subclasses (`ClawSlashFX`, `RingPulseFX`) with plain C# pool entry classes (`ClawSlashEntry`, `RingPulseEntry`) driven centrally from `FXManager.Update()` so pooled FX child GameObjects carry only `Transform` + `SpriteRenderer` (zero custom `MonoBehaviour`s).
  - Marked dynamically instantiated FX/particle/floating-text pool children with `HideFlags.DontSave` and guarded `FXManager.Instance` to return `instance` directly when `!Application.isPlaying`, preventing EditMode validation tests from polluting or mutating the open scene.
  - Added `FXManager.CleanupOrphanedEditorFXObjects()` and invoked it at the top of `FishSpikeClearanceValidator.RunLaneSelfTest()` (and `FXManager.Awake()`) to purge any orphaned `RingPulseFX_*` / `ClawSlashFX_*` children from open Editor scenes.
- **2. Altitude-Driven Fever Gauge ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
  - Replaced platform-landing Fever charging with climbed-altitude charging (`FEVER_TRIGGER_ALTITUDE = 30.0f`, `UpdateFeverAltitude()`, `AddFeverAltitude()`, `OnFeverAltitudeChanged`), allowing wall-climbing, wall-kicks, jumps, and springs to fill the Fever gauge cleanly via high-water Y tracking without double-counting altitude gained during Fever or on `RespawnAt`.
  - Updated `GameplayHUDUI` to display `"FEVER  {meters}/30m"` (coral `"!"` highlight + gold bar at `>= 80%`) with gentle pops every `5m`.
- **3. Fever vs. Power-Up Item Harmony ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs), [`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
  - Paused both Magnet and Catnip Shield timers and hid `MagnetAuraVisual` / `ShieldBubbleVisual` while `IsFeverActive` (`IsMagnetPausedByFever`, `IsShieldPausedByFever`), updating `FishTreat.Update()` so Magnet's wider pull (`!player.IsFeverActive`) never overrides Fever's `4.5u` suction; picking up Magnet/Shield mid-Fever queues `"MAGNET SAVED!"` / `"SHIELD SAVED!"` and automatically resumes cleanly when Fever finishes.
  - Updated `ActivateFeverMode()` to clear prior `invulnerabilityCoroutine` blinking and updated `LaunchFromSpring()` (`velocity * 1.12f` without blinking invulnerability during Fever).
  - Updated `GameplayHUDUI.UpdateMagnetHUD()` to show `"MAGNET: PAUSED"` / `"SHIELD: PAUSED"` without low-time pulsing during Fever and dynamically pack active left-side badges (`MagnetBadge`, `ShieldBadge`, `ComboBadge`) starting at `y = -250f` (`64f` spacing).
- **4. Tests & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Updated Section H to verify `FEVER_TRIGGER_ALTITUDE == 30.0f`, `AddFeverAltitude(15f)` -> `30m` activation, Magnet/Shield pausing & aura hiding during Fever, zero nested `MonoBehaviour` subclasses in `FXManager`, and zero `MonoBehaviour` components on `RingPulseFX_0` / `ClawSlashFX_0`.
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Warning(s)`, `0 Error(s)`), `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s)`, `0 Error(s)`), and `git status --short` strictly inside `Assets/_MyProject/` (Unity batchmode skipped while `Temp/UnityLockfile` is present).

## [2026-12-02] Switch Fever Gauge to Dual-Source Charging (Altitude Climbed + Fish Eaten)
- **1. Unified 0–100% Dual-Source Gauge ([`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`FishTreat.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FishTreat.cs))**:
  - Replaced `FEVER_TRIGGER_ALTITUDE` with unified `FEVER_MAX_CHARGE = 100.0f` driven by both climbed altitude (`FEVER_CHARGE_PER_METER = 2.0f`, `2%/m`) and eaten fish (`FEVER_CHARGE_PER_FISH = 6.0f` for normal fish, `FEVER_CHARGE_PER_GOLDEN_FISH = 18.0f` for golden fish), exposing `FeverChargePoints`, `FeverMaxCharge`, `FeverChargePercent`, `AddFeverAltitude`, `AddFeverFromFish`, and `OnFeverChargeProgressChanged`.
  - Updated `FishTreat.Collect()` to snapshot `wasFever` and `multiplier` before calling `player.AddFeverFromFish(isGolden)` so fish pickups never double-count themselves when crossing `100%`.
- **2. Percentage HUD & Fish Pop Feedback ([`GameplayHUDUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/GameplayHUDUI.cs))**:
  - Updated `FeverGaugeCard` to display `"FEVER  0%"` .. `"FEVER  99%!"` (gold bar + coral highlight at `>= 80%`), popping immediately (`1.09x`) when eating fish and gently (`1.06x`) at `25%` altitude milestones.
- **3. Tests & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Updated Section H to verify `FEVER_MAX_CHARGE == 100`, `FEVER_CHARGE_PER_METER == 2`, `FEVER_CHARGE_PER_FISH == 6`, `FEVER_CHARGE_PER_GOLDEN_FISH == 18`, and combined `25m` -> `+1 normal fish` -> `+1 golden fish` -> `+13m` activation (`50% -> 56% -> 74% -> 100%`).
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Warning(s)`, `0 Error(s)`), `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s)`, `0 Error(s)`), and `git status --short` strictly inside `Assets/_MyProject/`.

## [2026-12-03] Stop Moving Fragile Platform After Crumble
- **1. Halt Movement & Guard Wobble ([`FragilePlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/FragilePlatform.cs), [`MovingPlatform.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MovingPlatform.cs))**:
  - Added `isCrumbled` (`IsCrumbled`), cached `MovingPlatform`, and extracted `CompleteCrumble()` in `FragilePlatform.cs` so when `CrumbleRoutine()` collapses a platform, it hides `SpriteRenderer`, disables `BoxCollider2D`, sets `isCrumbled = true`, and stops `MovingPlatform` via `SetMoving(false)` while preserving child collectibles (`FishTreat`, `MagnetItem`, `ShieldItem`) hovering stationary at the crumble position.
  - Updated `FragilePlatform.ResetFragile()` to clear `isCrumbled` and re-enable collider/renderer cleanly on recycle without touching `MovingPlatform`, preserving the `ConfigureMover()` -> `ResetFragile()` call order in `PlatformManager.RecyclePlatform()`.
  - Added `CanStepMovement()` to `MovingPlatform.cs` (with lazy `GetComponent<FragilePlatform>()` fallback for initialization order), preventing movement steps whenever the platform is inactive/disabled, `boxCollider.enabled` is `false`, or `fragilePlatform` is triggered (`IsTriggered`) or crumbled (`IsCrumbled`), and guarded `MovePlatform()`'s player-carry overlap check with `boxCollider.enabled`.
- **2. Regression Test & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Added Section I automated checks covering Moving + Fragile platform movement before trigger, pausing during pre-crumble wobble (`NotifyPlayerContact`), halting movement while keeping child `FishTreat` active on `CompleteCrumble()`, and clean recycle restoration (`ConfigureMovement` followed by `ResetFragile`).
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Warning(s)`, `0 Error(s)`), `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s)`, `0 Error(s)`), and `git status --short` strictly inside `Assets/_MyProject/`.

## [2026-12-03] Commit Fever Checkpoint & Implement Permanent Fish Coin Upgrades (Lv.1-5)
- **1. Checkpoint Commit (`8faf55e`)**:
  - Committed all 16 Fever Mode, `FXManager` serialization fix, and moving-crumbling platform bug-fix files under `Assets/_MyProject/` (`Implement dual-source Fever Mode, fix FX serialization and moving fragile crumble bug`).
- **2. Persistence & Upgrade Economy ([`SaveData.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/SaveData.cs))**:
  - Added 4 backward-compatible `SaveModel` fields (`magnetUpgradeLevel`, `shieldUpgradeLevel`, `goldenFishUpgradeLevel`, `feverUpgradeLevel`) plus `UpgradeType`, `UpgradeDefinition`, and `PermanentUpgrades` (`MAX_LEVEL = 5`).
  - Configured Lv.0->Lv.5 scaling and coin costs: `Fish Magnet` (`8.0s -> 15.5s`, `+1.5s/lv`), `Catnip Shield` (`8.0s -> 15.5s` & pre-run booster `15.0s -> 22.5s`, `+1.5s/lv`), `Golden Fish Luck` (`35% -> 75%`, `+8%/lv`), and `Catnip Rush / Fever` (`5.0s -> 9.0s`, `+0.8s/lv`), alongside `TryPurchaseUpgrade`, formatting, and affordability query helpers.
- **3. Gameplay Integration ([`MagnetItem.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/MagnetItem.cs), [`PlayerController.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlayerController.cs), [`PlatformManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/PlatformManager.cs))**:
  - Wired `PermanentUpgrades.GetMagnetDuration` and `GetShieldDuration` into pickup activations, `GetPreRunShieldDuration` into `PlayerController.ApplyPreRunShieldBooster`, `GetFeverDuration` into `PlayerController.FeverDuration`, and `GetGoldenFishChance` (`EffectiveGoldenFishSpawnChance`) into both `PlatformManager` golden-fish spawn rolls.
- **4. Pixel Icons, Cozy `POWER` Shop Tab & Main Menu Badge ([`ButtonPressFeedback.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ButtonPressFeedback.cs), [`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs), [`MainMenuUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/MainMenuUI.cs), [`UIManager.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/UIManager.cs))**:
  - Added `UIStyleKit.TabMintGreen`, `GetMagnetIcon()`, `GetGoldenFishIcon()`, `GetFeverIcon()`, and `GetUpgradeIcon()`.
  - Expanded `ShopUI` (`CosmeticCategory.Upgrades`) to 5 evenly-spaced tabs adding the `POWER` tab, `POWER UPGRADES` signboard header, `StageUpgradeView` top preview card, vertical `UpgradesContent` list of 4 interactive cards with 5-pip progress meters and inline purchase buttons, bottom CTA action wiring, and affordable `"!"` tab alert badge.
  - Updated `MainMenuUI`'s bottom-left dock button label from `"WARDROBE"` to `"SHOP"` with a bouncing golden `"UP!"` badge whenever any permanent upgrade is affordable, and added `UIManager.ShowShopCategory(CosmeticCategory)`.
- **5. Tests & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Added Section J automated checks covering Lv.0 base values, Lv.1 purchases & `SaveData.Reload()` persistence, Lv.5 Fever cap (`PlayerController.FeverDuration == 9.0f`) & over-max rejection, insufficient-coin blocking, `UIStyleKit` icon creation, and `ShopUI` `POWER` tab / `UpgradeCard_*` instantiation.
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Warning(s)`, `0 Error(s)`), `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s)`, `0 Error(s)`), and `git status --short` strictly inside `Assets/_MyProject/` (Unity batchmode skipped while `Temp/UnityLockfile` is present).

## [2026-12-03] Enlarge POWER Tab Upgrade Cards (~2x UI Scale)
- **1. Fix Height Control & Enlarge Card Elements ([`ShopUI.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/UI/ShopUI.cs))**:
  - Enabled `vlg.childControlHeight = true` (`padding(12, 12, 14, 18)`, `spacing = 18f`) on `UpgradesContent` so `VerticalLayoutGroup` respects each card's `LayoutElement.preferredHeight` instead of clamping rows to `100px`.
  - Added `UPGRADE_CARD_HEIGHT = 270f` and extracted shared `ApplyUpgradeRowLayout` + `ConfigureUpgradeTextBox` helpers used by both `CreateUpgradeRow` and `BindExistingUpgradeRow`, scaling up the cubby (`0.025..0.225` x `0.12..0.88`), upgrade icon (`128x128`), 5-pip bar (`0.12..0.35`), inline buy button (`0.715..0.975` x `0.14..0.86`, `42x42` fish icon, `48x48` check icon), and dynamic typography (`27pt–32pt`) across `RefreshUpgradesUI`.
- **2. Regression Test & Verification ([`FishSpikeClearanceValidator.cs`](file:///Users/minwookang/cat_climb/Assets/_MyProject/Scripts/Editor/FishSpikeClearanceValidator.cs))**:
  - Extended Section J checks to assert `UpgradesContent` has `VerticalLayoutGroup.childControlHeight == true` and `UpgradeCard_magnet` has `LayoutElement.preferredHeight >= 260f`.
  - Verified `GLYPH_CHECK_OK`, `Scratch_Assembly-CSharp.csproj` (`0 Warning(s)`, `0 Error(s)`), `Scratch_Assembly-CSharp-Editor.csproj` (`0 Warning(s)`, `0 Error(s)`), and `git status --short` strictly inside `Assets/_MyProject/`.
