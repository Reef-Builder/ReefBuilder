# Reef Builder project restructure — design

Approved 2026-12-21.

## Intent
Make the freshly upgraded (Unity 6000.7) Reef Builder project follow common Unity
conventions so it is easier to keep developing: predictable folders, first-party
content separated from store packs, readable diffs, and code with clear names,
a namespace, and assembly definitions.

## Goals
- Text (YAML) asset serialization so scenes/prefabs diff and merge in git.
- All first-party content under `Assets/_Project/` (Scenes, Scripts by feature,
  Prefabs, Art/Models, Art/Textures, Art/Materials, Audio, Fonts).
- Third-party packs (Rocks and Boulders 2, Sky FX Pack, Standard Assets copies,
  Pixelplacement iTween) under `Assets/ThirdParty/`.
- `ReefBuilder` namespace and assembly definitions for first-party code.
- Clearer class names (e.g. `CoralScript` → `Coral`) without losing serialized
  component data in scenes/prefabs.
- Fix obsolete-API compiler warnings in first-party code.
- Remove demo scenes / unused pack content, only after the user approves the list.

## Non-goals
- Gameplay or visual changes.
- Render pipeline migration (BiRP → URP).
- Replacing the BinaryFormatter save format.

## Anti-goals (failure even if it "works")
- Broken references: missing scripts, pink materials, empty prefab slots.
- Existing save files no longer loading.
- Lost inspector values after class/field renames.

## Constraints
- `Resources.Load("Prefabs/GameObjects/…")` paths and prefab names are stored in
  save files: the `Resources/Prefabs/GameObjects` subtree keeps its relative
  paths and prefab names (it may move under `_Project/Resources/`).
- All moves go through the Unity AssetDatabase (Editor driven by the Unity CLI)
  so GUIDs and references survive.
- Class renames keep the script's `.meta` GUID (rename file + class together);
  field renames use `[FormerlySerializedAs]`.
- Serialized types used by BinaryFormatter saves keep their full type names, or
  get a SerializationBinder mapping, so old saves still deserialize.

## Approach (chosen)
Incremental, one commit per step, verified in the Editor after each:
1. Force Text serialization.
2. Folder restructure via `AssetDatabase.MoveAsset`.
3. Namespace + asmdefs + renames.
4. Obsolete-API fixes.
5. Unused-content cleanup (user approves list).

Alternatives considered: a single big-bang move (rejected: hard to verify or
bisect); hand-moving files with `git mv` plus metas (rejected: bypasses Unity's
reference updates and Resources checks).

## Left to the builder
Exact feature grouping of scripts, asmdef split (runtime vs editor), and naming
of individual renamed classes.
