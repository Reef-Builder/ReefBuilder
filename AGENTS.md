# Reef Builder: guide for coding agents

How to work on this project safely. Read it before changing assets or code. `README.md` has the overview: layout, conventions and tech debt. This file covers how to do things and what breaks if you get them wrong.

- **Engine:** Unity 6000.7.1f1, Built-in Render Pipeline (not URP). Shaders are hand-written `.shader` files, not Shader Graph.
- **Scenes:** `Menu` → `MainGame` → `Store`. All placeable content lives in `MainGame`.
- **Game loop:** the player drags corals and rocks from the side menu onto the sea floor. Corals cost **polyps** and generate more over time. Rocks cost **fossils**. Corals attract fish.

## 1. How the game is wired

| Piece | Where | What it does |
|---|---|---|
| `GameManager` | `Scripts/Core`, on the `GameController` object in `MainGame` | Holds polyps, fossils, the game counter and lists of placed corals, rocks and fish. Saves and loads. Access it with `GameManager.Instance`. |
| `DragHandler` | On each menu button (`Canvas/.../CoralMenu/<Button>`, `MiscMenu/<Button>`) | Spawns `prefab` on drag start, and on drop calls `SnapToTerrain.SetLocked(true)` and charges the cost. Its prefab's **tag** decides the type: `Rock` means a rock paid in fossils; anything else is a coral paid in polyps. |
| `SnapToTerrain` | On every placeable | While it's being dragged, follows the pointer over the terrain `MeshCollider` and tilts to the surface normal. Refuses placement if its `Collider` overlaps another placed object. |
| `Coral` (implements `IPlaceable`) | Coral prefab root | Holds the icon, cost, polyp spawn rate and amount, `fishRate` and `fishPrefab`, and `sandPlacement`. Deletes itself when clicked in delete mode. Serializes to `CoralData`. |
| `Rock` (implements `IPlaceable`) | Rock prefab root | Holds the icon and cost. Serializes to `RockData`. |
| `SpawnPolyps`, `CollectPolyps`, `Polyp` | Coral prefab, scene | Corals eject polyp pickups; the player taps them to collect. |
| `ParticleBurst` | Coral prefab | Plays the bubble burst when the coral is placed. |
| `Fish` | Fish prefabs in `Resources/Prefabs/GameObjects/<Species>/` | A coral spawns its `fishPrefab` after `fishRate` ticks. Fish swim around and come to eat corals. **Fish are not saved** (`FishData` is empty), so they respawn from corals after a load. |
| `AnemoneTouch` | `SwayingAnemone` prefab | Drives the `Custom/Anemone Sway` shader's `_Retract` value with a `MaterialPropertyBlock`. The anemone closes when tapped (`OnMouseDown`) or when a trigger touches it. |

## 2. Rules that keep old saves and scenes working

1. **Placeable prefab names are part of the save format.** A save stores the placed object's name with `(Clone)` removed, then loads it with:
   - corals: `Resources.Load("Prefabs/GameObjects/" + name)`
   - rocks: `Resources.Load("Prefabs/GameObjects/Rocks/" + name)`

   So a coral prefab must sit **directly** in `Assets/_Project/Resources/Prefabs/GameObjects/`, and a rock prefab directly in `.../GameObjects/Rocks/`. Never rename or move an existing one; players' saves would fail to load. To change the look, edit the prefab in place.
2. **Never rename or move the save types** (`GameData`, `CoralData`, `RockData`, `FishData`) or their fields. Old saves name them as `Assembly-CSharp` types, and `LegacySaveBinder` maps those names to the `ReefBuilder` assembly. Adding a field is fine. Renaming or removing one isn't. `LegacySaveLoadsTests` loads a pre-2026 save as a guard.
3. **Move or rename assets only through Unity** (`AssetDatabase.MoveAsset` or `RenameAsset`, or the Editor). Never use `mv` or `git mv` alone. References are by GUID in `.meta` files, so a `.meta` must always travel with its asset. Commit both.
4. **Renaming a serialized field** (a public or `[SerializeField]` field) loses its value in every scene and prefab unless you add `[FormerlySerializedAs("oldName")]`.
5. **UI events (Button `OnClick`)** call methods by name. Renaming a method that's wired in the Inspector breaks the button without any error. Search `.unity` and `.prefab` files for the method name first.

## 3. Adding content

All paths below are under `Assets/_Project/`.

### A model, with its materials and textures

1. Put the `.fbx` in `Art/Models/`, textures in `Art/Textures/`, materials in `Art/Materials/` (or `Art/Models/Materials/` beside the model's other materials) and custom shaders in `Art/Shaders/`.
2. In the model's import settings, use **Material Creation Mode: Import via Material Description** with **Location: Use Embedded Materials**, then remap each embedded material to the `.mat` you made (the `externalObjects` remaps in the `.meta`). Don't use the legacy "search project" material import. It made duplicate materials when folders moved (see the three coral models fixed in the restructure).
3. Use the **Standard** shader, or a custom one in `Art/Shaders/`. This is the Built-in pipeline, so URP or HDRP shaders render pink.
4. Optional: make a visual-only prefab in `Prefabs/` (like `Prefabs/AnemoneSway.prefab`) and nest it inside the gameplay prefab. Gameplay data then stays separate from art.

### A placeable coral

Use `Resources/Prefabs/GameObjects/SwayingAnemone.prefab` as the worked example.

1. Copy an existing coral prefab in `Resources/Prefabs/GameObjects/` (`AssetDatabase.CopyAsset`) under a new, permanent name. Its file name is its save ID.
2. The root needs: `Coral`, `SnapToTerrain`, `ParticleBurst` (`particleSystemPrefab` = `BubbleParticles`), `SpawnPolyps` (`polypPrefab` = `Polyp`) and **one `Collider`** sized to the visual. `SnapToTerrain` uses the root collider for overlap checks, and taps hit it.
3. Swap the visual children for your model or visual prefab. The root's origin should sit at the base of the coral, because the root is what gets snapped to the sea floor.
4. Set the `Coral` fields:
   - `icon`: the menu sprite (from `Art/Sprites/`)
   - `cost`: polyps
   - `spawnRate` and `spawnAmount`: how polyps are produced
   - `fishRate` and `fishPrefab`: which fish this coral attracts
   - `sandPlacement`: whether it can go on bare sand
5. Leave the tag as **Untagged** (only rocks use the `Rock` tag).
6. Add a menu button: see "A menu button" below.

### A rock or decoration

Same as a coral, with these differences:
- Put the prefab directly in `Resources/Prefabs/GameObjects/Rocks/`.
- Tag the root `Rock`.
- Use `Rock` (icon, cost in fossils) instead of `Coral`/`SpawnPolyps`/`ParticleBurst`.
- Keep `SnapToTerrain`, a collider, and usually `CameraCanSnapTo`.
- Its button goes in `MiscMenu`.

### A menu button

Buttons live in `MainGame.unity` under the `Canvas` prefab instance (`.../Scrollable/CoralMenu` or `MiscMenu`). Both menus use a `GridLayoutGroup` + `ContentSizeFitter`, so you only need to append a child.

1. Duplicate an existing button in the same menu (`Object.Instantiate(existing, existing.transform.parent)`). The copy keeps the scene-only `DragHandler.terrain` reference, which the `Canvas` prefab can't hold, plus its `costText` child.
2. Rename it, `SetAsLastSibling()`, and set `DragHandler.prefab` to your prefab. The icon and cost text fill in at runtime from the prefab's `Coral` or `Rock`.
3. Save `MainGame.unity`. Only do this when the scene had no unsaved changes before your edit (see §5).

### A fish

1. Make `Resources/Prefabs/GameObjects/<Species>/<species>.prefab` with `Fish` and a `BoxCollider`. Add an `Animator` with a controller in the same folder if it's animated (see `Nemo/`).
2. Set it as `fishPrefab` on the coral(s) that should attract it.

### Code

- Runtime code: `Scripts/<Feature>/`, `namespace ReefBuilder`, one public type per file, with the file named after the type. It compiles into `ReefBuilder.dll`.
- Editor-only code: `Editor/`, in the `ReefBuilder.Editor` assembly. Never use `UnityEditor` from `Scripts/`.
- Tests: `Tests/EditMode/` (NUnit, `ReefBuilder.Tests.EditMode`). Add a test when you add logic or anything save-related.
- Avoid deprecated `FindObjectOfType` and `FindObjectsSortMode`. Use `FindAnyObjectByType<T>()` and `FindObjectsByType<T>()`.
- Statics survive between Play sessions here: Enter Play Mode Options are on and domain reload is off. Reset static state explicitly, or a second Play session in the Editor can misbehave.

## 4. Driving Unity from the command line

The Unity CLI is at `~/.unity/bin/unity` and isn't on `PATH`. The project includes `com.unity.pipeline`, so the CLI talks to the open Editor. Agents should pass `--caller plugin --skill unity-cli` on every `unity command`.

```bash
U=~/.unity/bin/unity
$U status --until-ready --project-path "$PWD"            # wait for the Editor to be idle
$U command script eval 'UnityEditor.AssetDatabase.Refresh(); return "ok";'   # after editing files on disk
$U recompile --project-path "$PWD"                        # compile; prints errors and warnings
$U command test run -- --mode editor --filter ReefBuilder.Tests.EditMode --filter-type Assembly
$U command script eval 'return ReefBuilder.MissingReferenceScan.Run();'      # broken-reference report
$U command script eval --file path/to/script.cs           # run editor C# (top-level statements; `return` a string)
```

**Play-mode check:**

```bash
$U command editor set_auto_tick -- --enabled true
$U command editor.playmode set_run_in_background -- --enabled true
$U command editor.playmode start
# ...script eval against the running game, e.g. Resources.Load + Instantiate in front of Camera.main...
$U command capture game_view -- --output-path /tmp/shot.png
$U command console get -- --since <cursor> --since-session <session> --level warn   # cursor from `console status` before you start
$U command editor.playmode stop
# then turn auto_tick and run_in_background back off
```

### Testing on an iPhone

The target device is an iPhone, and the game runs landscape only.

**One-time setup (a person has to do this):**
1. Install the current Xcode from the App Store, then run `sudo xcode-select -s /Applications/Xcode.app`.
2. In Xcode, go to Settings > Accounts and sign in with an Apple ID. A free personal team is enough for USB installs; those apps expire after 7 days. TestFlight needs the paid program.
3. Copy the team ID shown there and `export REEF_APPLE_TEAM_ID=<team id>` in your shell profile.
4. On the iPhone, turn on Settings > Privacy & Security > Developer Mode, connect it by USB once, and trust the Mac.

**Each iteration:**

```bash
tools/ios-run.sh          # Unity → Xcode project (Builds/iOS) → xcodebuild → install → launch
tools/ios-run.sh --xcode  # reuse the existing Xcode project (skips the Unity step)
```

- The Unity step runs `ReefBuilder.Builds.BuildIOS()`. It goes through the open Editor when there is one; otherwise it runs a batch-mode Editor.
- After the first build it *appends* to `Builds/iOS`, so Xcode only recompiles what changed. The first build also switches the Editor to the iOS platform, which takes several minutes.
- `Builds/` is ignored by git.
- For UI layout, use **Window > General > Device Simulator** with an iPhone selected. It applies the iPhone's resolution and notch safe areas in Play mode with no build.
- Custom shaders must compile for **Metal**. A shader that's fine in the macOS Editor can still fail on the device. Check the console after an iOS build for `Shader error ... (on metal)`.

## 5. Gotchas

- **Auto-refresh is off.** After you write files on disk, call `AssetDatabase.Refresh()` before you recompile, or Unity won't see the change.
- **A failed compile keeps the old assemblies loaded.** Tests and `script eval` then run against stale code and can pass. Check `recompile` for errors before trusting any result.
- **Don't save a scene you didn't mean to change.** Check `SceneManager.GetActiveScene().isDirty` before editing. If it was already dirty, the changes are the user's: don't save over them. Ask instead.
- **Opening scenes from a script** (for example in a scan) can bake lighting data and touch materials. Look at `git status` afterwards and revert anything you didn't intend.
- **The CLI test runner refuses to run while an open scene has unsaved changes.**
- **zsh doesn't word-split unquoted variables**, so `F="--a --b"; cmd $F` passes one argument. Write flags out in full.
- **The Terrain object's name is `"Terrain "`** (with a trailing space). Get it from a `DragHandler.terrain` reference rather than `GameObject.Find`.
- **Pre-existing problems, not caused by you:** 54 broken references reported by the scan, and `MainMenu.coralToggle` unassigned in `Menu.unity`. Compare your scan output against that baseline, not against zero.

## 6. Before you commit

1. `recompile`: 0 errors and no new warnings in `Scripts/`.
2. EditMode tests pass.
3. The missing-reference scan count hasn't gone up (baseline 54).
4. For content changes: a Play-mode check that the new thing spawns, looks right (`capture game_view`) and logs no errors.
5. `git status` shows only what you meant to change. Every new asset is committed with its `.meta`.
