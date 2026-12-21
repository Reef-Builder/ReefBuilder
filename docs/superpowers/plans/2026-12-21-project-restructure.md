# Reef Builder Project Restructure Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reorganize Reef Builder into conventional Unity structure (text assets, `_Project`/`ThirdParty` split, namespace, asmdefs, clear names) with zero broken references and old saves still loading.

**Architecture:** Every asset move/rename runs inside the open Editor through `unity command script eval` (AssetDatabase APIs), so GUIDs and references survive. One commit per task; each task ends with a recompile, a missing-reference scan, and EditMode tests via `unity test`.

**Tech Stack:** Unity 6000.7.1f1 (Built-in RP), Unity CLI 1.4.0 + `com.unity.pipeline` 1.2.0, Unity Test Framework 1.9.0, C#.

**Spec:** `docs/superpowers/specs/2026-12-21-project-restructure-design.md`

## Global Constraints

- All moves/renames via `AssetDatabase.MoveAsset` / `RenameAsset` in the Editor, never `git mv`/Finder.
- `Resources/Prefabs/GameObjects/**` keeps its relative paths and prefab names (they are in save files and `Resources.Load` calls in `RockScript.cs:59`, `CoralScript.cs:158`).
- Save files (`savedGame{n}.gd`, BinaryFormatter) written before this refactor must still load.
- Renamed MonoBehaviours keep their `.meta` GUID; renamed serialized fields get `[FormerlySerializedAs("old")]`.
- No gameplay or visual changes; no URP migration; save format stays BinaryFormatter.
- Pass `--caller plugin --skill unity-cli --project-path /Users/timothyking/Projects/ReefBuilder-github` on every `unity command`.

## Review Focus

1. A save file written by the pre-refactor build loads after the refactor → pinned by `LegacySaveLoadsTests` (Task 1 fixture, Task 4 binder).
2. Scenes/prefabs show no "Missing (Mono Script)" after renames and asmdef split → pinned by `MissingReferenceScan` run at the end of Tasks 3–6.
3. `Resources.Load("Prefabs/GameObjects/<name>")` still resolves every coral/rock prefab → pinned by `ResourcesPrefabPathsTests` (Task 3).
4. Materials keep their shaders/textures after moves (no pink) → `MissingReferenceScan` also reports null shader and null texture slots.
5. Editor-only code (iTweenPathEditor) stays out of player builds after asmdef split → Task 4 verifies with a macOS player build compile.

---

### Task 1: Legacy save fixture + test assembly

**Files:**
- Create: `Assets/_Project/Tests/EditMode/Fixtures/legacy_save.gd` (generated)
- Modify: `Assets/Scripts/SaveLoad.cs`
- Create: `Assets/_Project/Editor/Diagnostics/MissingReferenceScan.cs` (temporarily in Assembly-CSharp-Editor; moves into the editor asmdef in Task 4)

**Interfaces:**
- Produces: `MissingReferenceScan.Run() : string` — scans all scenes in build settings, every prefab and material under `Assets/`, returns one line per missing script, null object reference with a non-zero instanceID, or material with null/`Hidden/InternalErrorShader` shader. Empty string = clean.
- Produces: fixture `legacy_save.gd` = `GameData { polyps=123, fossils=4, gameCounter=56, lastTime=2020-01-02T03:04:05, fish=[1 FishData], coral=[CoralData{prefab="BrainCoral", relativeSize=1.5}], objects=[RockData{prefab="Rock1"}] }` serialized with BinaryFormatter by the current (Assembly-CSharp) types.

- [ ] Step 1: Generate the fixture with `script eval` using the current types, before any code moves. Commit it as binary (`.gd` → add `*.gd binary` to `.gitattributes`).
- [ ] Step 2: Extract `public static GameData Deserialize(Stream s)` from `SaveLoad.Load` (Load calls it). Verify via `script eval` that `SaveLoad.Deserialize` on the fixture returns polyps==123, coral[0].prefab=="BrainCoral". (NUnit tests need an asmdef, which can't reference Assembly-CSharp, so the automated test arrives in Task 4.)
- [ ] Step 3: Run `MissingReferenceScan.Run()` and record the baseline (pre-existing issues are not ours to fix; later tasks must not add lines).
- [ ] Step 4: Commit.

### Task 2: Force Text serialization

**Files:** Modify: `ProjectSettings/EditorSettings.asset` and every asset (reserialized).

- [ ] Step 1: `EditorSettings.serializationMode = SerializationMode.ForceText; AssetDatabase.ForceReserializeAssets(); AssetDatabase.SaveAssets();`
- [ ] Step 2: Verify: `head -1` of `Assets/MainGame.unity` and `ProjectSettings/ProjectSettings.asset` is `%YAML 1.1`; scan for any remaining non-YAML `.unity/.prefab/.mat/.asset` (expect only `NetworkManager.asset`).
- [ ] Step 3: Also set `EditorSettings.externalVersionControl = "Visible Meta Files"`. Recompile, re-run tests + scan (no new lines vs baseline).
- [ ] Step 4: Commit separately ("Switch to text serialization") so the restructure diff stays readable.

### Task 3: Folder restructure

**Files:** move only, via a committed editor script `Assets/_Project/Editor/Tools/ProjectRestructure.cs` holding the move table (deleted at end of task).

Target layout:
```
Assets/_Project/
  Scenes/            MainGame, Menu, Store (+ their .lighting, MainGame/ lighting data folder)
  Scripts/{Core,Camera,Coral,Fish,Rocks,Audio,UI,Store,Effects,Utilities}
  Editor/{Diagnostics,Tools}
  Prefabs/           (Assets/Prefabs content)
  Resources/Prefabs/ (Assets/Resources/Prefabs, subtree unchanged)
  Art/Models/        (Environment/Models, Island/Meshes, nautilus_seashell.fbm)
  Art/Textures/      (Images/*, Sprites/*, Materials/*.jpg, Island/Textures, Environment/skybox, Effects/CausticImages)
  Art/Materials/     (Materials/*.mat, Images/Materials, Sprites/Materials, Environment/Materials)
  Art/Shaders/       (Materials/Shaders)
  Audio/  Fonts/  Tests/
Assets/ThirdParty/
  RocksAndBoulders2/   SkyFXPack/   StandardAssets/ (Effects/Standard Assets)   iTween/ (Plugins/Pixelplacement)
```
Rocks and Boulders' own nested `Standard Assets` stays inside `RocksAndBoulders2/`.

**Interfaces:**
- Produces: `ResourcesPrefabPathsTests.AllSavedPrefabNames_Resolve` — for every prefab under `_Project/Resources/Prefabs/GameObjects`, `Resources.Load("Prefabs/GameObjects/" + relativePathWithoutExtension) != null`, plus explicit asserts for the Rocks folder.

- [ ] Step 1: Before moving, record via `script eval` the `Resources.Load` result for every prefab path under `Resources/Prefabs/GameObjects` (all non-null). The NUnit `ResourcesPrefabPathsTests` is written in Task 4 once the test asmdef exists.
- [ ] Step 2: Create folders with `AssetDatabase.CreateFolder`; perform moves with `AssetDatabase.MoveAsset`, failing loudly on any non-empty return string. Textures with junk names get descriptive names in the same pass (`th.jpg` → `GoldTile.jpg`, `hd-gold-….jpg` → `Gold.jpg`, `clownfish, uv.png` → `Clownfish_UV.png`, `stingray, uv.png` → `Stingray_UV.png`; confirm by opening each image first).
- [ ] Step 3: Update `EditorBuildSettings.scenes` paths (MoveAsset keeps GUIDs, verify the list still has 3 enabled scenes in the same order).
- [ ] Step 4: Delete empty source folders. Recompile; repeat the Resources.Load check (all non-null) and scan (no new lines).
- [ ] Step 5: Commit.

### Task 4: Assembly definitions + save compatibility binder

**Files:**
- Create: `Assets/ThirdParty/iTween/ThirdParty.iTween.asmdef`, `.../iTween/iTweenPath/Editor/ThirdParty.iTween.Editor.asmdef` (Editor platform only)
- Create: `Assets/ThirdParty/StandardAssets/Effects/ImageEffects/ThirdParty.ImageEffects.asmdef`
- Create: `Assets/_Project/Scripts/ReefBuilder.asmdef` (refs: ThirdParty.iTween, ThirdParty.ImageEffects)
- Create: `Assets/_Project/Editor/ReefBuilder.Editor.asmdef` (Editor only; refs ReefBuilder)
- Create: `Assets/_Project/Tests/EditMode/ReefBuilder.Tests.EditMode.asmdef` (Editor only; refs ReefBuilder, UnityEngine.TestRunner, UnityEditor.TestRunner; `overrideReferences` + `nunit.framework.dll`)
- Create: `Assets/_Project/Tests/EditMode/LegacySaveLoadsTests.cs`, move `ResourcesPrefabPathsTests.cs` here
- Create: `Assets/_Project/Scripts/Core/LegacySaveBinder.cs`
- Modify: `SaveLoad.cs` (`Deserialize` sets `bf.Binder = new LegacySaveBinder()`)

**Interfaces:**
- Produces: `sealed class LegacySaveBinder : SerializationBinder` — `BindToType(string assemblyName, string typeName)`: if assemblyName starts with `Assembly-CSharp`, resolve `typeName` (including generic args like `System.Collections.Generic.List`1[[CoralData, Assembly-CSharp, …]]`) against the `ReefBuilder` assembly, mapping bare names `GameData|CoralData|RockData|FishData` to `ReefBuilder.<Name>` (namespace added in Task 5; binder written to handle both).

- [ ] Step 1: Add the asmdefs and write `LegacySaveLoadsTests.LegacyFixture_Deserializes` (reads fixture via `SaveLoad.Deserialize`; asserts polyps==123, fossils==4, gameCounter==56, coral[0].prefab=="BrainCoral", objects[0].prefab=="Rock1"); recompile, run `unity test --platform editmode`. Expected: FAILS (`SerializationException`, assembly `Assembly-CSharp` not found).
- [ ] Step 2: Implement `LegacySaveBinder`; rerun → PASS. Add test `LegacySaveBinder_RoundTrip_NewSave` (serialize a fresh `GameData`, deserialize, fields equal).
- [ ] Step 3: Verify player compile: `unity build` macOS dry/compile-only (see `build-run-test.md`); expect no editor-only types in player.
- [ ] Step 4: Scan (no new lines). Commit.

### Task 5: Namespace and renames

**Files:** every first-party `.cs` under `_Project/Scripts` and `_Project/Editor`.

Rename table (file + class together via `AssetDatabase.RenameAsset`, GUID kept):
`GameScript→GameManager`, `MenuScript→MainMenu`, `TutorialScript→Tutorial`, `CoralScript→Coral`, `PolypScript→Polyp`, `RockScript→Rock`, `FishScript→Fish`, `RayScript→LightRay`, `AudioSettings→AudioSourceSettings` (collides with `UnityEngine.AudioSettings`), `Placeable→IPlaceable`. Data classes keep names (`GameData`, `CoralData`, `RockData`, `FishData`).

- [ ] Step 1: Wrap every first-party type in `namespace ReefBuilder` (sub-namespaces not used—keep it flat; YAGNI).
- [ ] Step 2: Apply the rename table; update call sites. No serialized field renames in this task (avoids `FormerlySerializedAs` churn); private fields that are serialized stay as-is.
- [ ] Step 3: Recompile (0 errors); tests PASS; scan shows no new missing scripts in MainGame/Menu/Store and all prefabs.
- [ ] Step 4: Commit.

### Task 6: Obsolete-API cleanup (first-party only)

- [ ] Step 1: Replace `FindObjectOfType<T>()`→`FindAnyObjectByType<T>()`, `FindObjectsOfType<T>()`→`FindObjectsByType<T>(FindObjectsSortMode.None)` (Singleton, Tutorial, SpawnPolyps); remove unused fields reported by CS0414 (MouseOrbit, SpawnPolyps, FullControl) after confirming they are not serialized into scenes (they are private → safe); drop needless `new` on `CausticsProjector.renderer`.
- [ ] Step 2: Leave `Projector`, `BinaryFormatter` (suppress UAC0023 with `#pragma` in `SaveLoad.cs` only), and ThirdParty warnings as-is; list them in the README "Known tech debt".
- [ ] Step 3: Recompile: zero CS0618/CS0414/CS0109 warnings from `_Project`. Tests PASS. Commit.

### Task 7: Unused content cleanup (needs user approval)

- [ ] Step 1: Compute unused assets: everything under `Assets/` not in `AssetDatabase.GetDependencies` of (build scenes ∪ all of `_Project/Resources`) and not a script/asmdef/editor file. Group by folder with sizes.
- [ ] Step 2: Show the user the list (expected: iTween Sample scene, TessellationSample scene, Rocks and Boulders demo content, unused Sky FX prefabs). **Stop and wait for approval.**
- [ ] Step 3: Delete approved items with `AssetDatabase.DeleteAssets` (goes to git history, recoverable). Recompile, tests, scan. Commit.

### Task 8: Final verification + docs

- [ ] Step 1: Open each build scene, enter Play mode briefly via `unity command editor.playmode start`, read console errors since cursor (expect none new), exit.
- [ ] Step 2: Update `README.md`: Unity version, folder layout, where to put new code/assets, how to run tests via CLI, known tech debt.
- [ ] Step 3: Delete `ProjectRestructure.cs` tool (keep `MissingReferenceScan`). Commit.
