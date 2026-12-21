# Reef Builder

Build and grow a coral reef: place corals and rocks, collect polyps, and watch fish move in.

- **Unity:** 6000.7.1f1 (Built-in Render Pipeline)
- **Build scenes:** `Menu`, `MainGame`, `Store` (in `Assets/_Project/Scenes`)

Working on the project (people or coding agents)? See **[AGENTS.md](AGENTS.md)** for how to add models, corals, rocks, fish and menu buttons, and the rules that keep saves working.

## Project layout

```
Assets/
  _Project/                 Everything made for Reef Builder
    Scenes/                 Menu, MainGame, Store (+ their lighting settings)
    Scripts/                Runtime code → ReefBuilder.dll, namespace ReefBuilder
      Core/                 GameManager, SaveLoad, Singleton, settings, dragging/placing
      Camera/  Coral/  Fish/  Rocks/  Audio/  UI/  Store/  Effects/  Utilities/
    Editor/                 Editor tools → ReefBuilder.Editor.dll
    Tests/EditMode/         NUnit tests → ReefBuilder.Tests.EditMode.dll
    Prefabs/
    Resources/              Loaded by name at runtime (see "Saves" below)
    Art/                    Models, Materials, Textures, Sprites, Shaders, Skybox, Effects
    Audio/  Fonts/
  ThirdParty/               Store packs, kept as close to stock as possible
    iTween/                 → ThirdParty.iTween.dll
    StandardAssets/         Image effects → ThirdParty.ImageEffects.dll
    RocksAndBoulders2/  SkyFXPack/   Their scripts compile into Assembly-CSharp
```

## Conventions

- **New code** goes in `Assets/_Project/Scripts/<Feature>/`, in `namespace ReefBuilder`, one public type per file, with the file named after the type.
- **New assets** go under `Assets/_Project/` (art under `Art/`). Don't add files to the `Assets/` root or inside `ThirdParty/`.
- **Moving or renaming assets:** do it in the Unity Editor (or through `AssetDatabase`), never in Finder or with `git mv` alone, so `.meta` GUIDs and references survive.
- **Serialization** is Force Text, with visible `.meta` files. Scenes, prefabs and materials diff as YAML. Commit each `.meta` with its asset.
- **Renaming a serialized field:** add `[FormerlySerializedAs("oldName")]`, or scenes and prefabs lose the value.

## Saves

- Saves are written with `BinaryFormatter` to `Application.persistentDataPath/savedGame{n}.gd`.
- `GameData`, `CoralData`, `RockData` and `FishData` are the save format. Renaming them, or moving them to another namespace or assembly, needs a matching mapping in `LegacySaveBinder`.
- Saves store prefab **names**, which are loaded back with `Resources.Load("Prefabs/GameObjects/<name>")`. Keep `Assets/_Project/Resources/Prefabs/GameObjects/` paths and prefab names stable, or old saves will fail to load.
- `Tests/EditMode/Fixtures/legacy_save.gd` is a save written before the 2026 restructure. `LegacySaveLoadsTests` makes sure it keeps loading.

## Command line (Unity CLI)

The project includes `com.unity.pipeline`, so the [Unity CLI](https://unity.com) can drive an open Editor:

```bash
unity status                                                        # is the Editor connected and ready?
unity recompile                                                     # compile and list errors/warnings
unity command test run --mode editor --filter ReefBuilder.Tests.EditMode --filter-type Assembly
unity command script eval 'return ReefBuilder.MissingReferenceScan.Run();'   # broken references report
```

`Tools > Reef Builder > Scan Missing References` runs the same scan from the Editor menu.

## Known tech debt

- **Built-in Render Pipeline:** `Projector` (`AnimatedProjector`, `CausticsProjector`) and the Standard Assets image effects are deprecated in Unity 6. Moving to URP means replacing them.
- **BinaryFormatter saves:** deprecated in .NET (the warning is suppressed in `SaveLoad.cs`). A move to JSON needs a migration path for existing saves.
- **Static lifecycle warnings (UAL0010/UAL0013)** in `SoundManager`, `SpawnPolyps`, `DragHandler` and `Singleton`: each type with static state needs `[AutoStaticsCleanup]` or `[NoAutoStaticsCleanup]`. Which one is right depends on whether that state should survive Play-mode restarts.
- **Pre-existing broken references** (54, listed by the scan): references to assets that were deleted long ago, mostly in `MainGame.unity` and some Standard Assets materials.
- **`MainMenu.coralToggle` is unassigned** in `Menu.unity` and throws `UnassignedReferenceException` when the menu loads.
- The CLI test command refuses to run while an open scene has unsaved changes. Save first, or pass `--save`.
- **Unused first-party art** (dolphin, clam, starfish and nautilus models, spare textures and materials) is kept on purpose as possible future content.
