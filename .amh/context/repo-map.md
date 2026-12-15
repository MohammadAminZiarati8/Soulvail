# Soulvail repository map

See [project instructions](../../CLAUDE.md) for the approved scope and [onboarding results](../progress.md) for the baseline revision and check evidence. The checked-in implementation establishes the current game. Use the [approved blueprint](../blueprint/blueprint.md) and [final requirements](../requirements.final.md) for the planned Axe Master work. The approved `main` decision supersedes historical branch references.

## Project and assembly boundaries

Open the repository root in Unity 6000.3.23f1 with Git LFS assets materialized. `ProjectSettings/ProjectVersion.txt` pins the Editor, and `Packages/manifest.json` and `Packages/packages-lock.json` define dependencies. Android uses IL2CPP, ARM64 and landscape. Desktop review runs in the Unity Editor.

Paths in the table are relative to `Assets/_Project/`.

| Path | Responsibility |
| --- | --- |
| `Core/Soulvail.Core.asmdef` | Engine-independent C# simulation with `noEngineReferences`. Owns run state, combat, AI, progression, economy, save DTOs and ports. |
| `Game/Soulvail.Game.asmdef` | References Core, VContainer, Input System, Navigation, uGUI and TMP. Contains Unity composition, adapters, authoring, presentation and views. |
| `Editor/Soulvail.Editor.asmdef` | Editor-only asset tools, validation and Android build entry point. References Core and Game. |
| `Tests/Core/Soulvail.Tests.Core.asmdef` | EditMode NUnit tests of Core with seeded random streams, `RecordingEvents` and `AllocationAssert`. |
| `Tests/Game/Soulvail.Tests.Game.asmdef` | EditMode integration tests of authoring, scene wiring, adapters, views and presentation. |
| `Tests/PlayMode/Soulvail.Tests.PlayMode.asmdef` | PlayMode NUnit and coroutine tests of real scenes, frame order, animation, movement and pooling. |

Keep dependencies pointed Game → Core. Preserve asset GUIDs and paired `.meta` files. Every asmdef has an adjacent `csc.rsp` pinning C# 10. Use block namespaces for `MonoBehaviour` and `ScriptableObject`. Use `Stat` for tunables, `ContentId` for identity, `LocKey` for visible strings and named random streams. Keep allocations out of Core tick paths and verify with `AllocationAssert.None`.

## Boot, Menu and Run

`ProjectSettings/EditorBuildSettings.asset` enables `Assets/_Project/Scenes/Boot.unity`, `Menu.unity` and `Run.unity` in that order. The following paths are relative to `Assets/_Project/`.

- `Game/Composition/BootScope.cs` owns the shared root. Its serialized definitions feed `Core/Content/ContentCatalog.cs`. `Game/Composition/BootFlow.cs` restores the profile and saved run and loads Menu from Boot. `Settings/VContainerSettings.asset` in Preloaded Assets points to `Prefabs/Composition/BootScope.prefab`.
- `Scenes/Menu.unity` wires `Game/Composition/MenuScope.cs`, `Game/Presentation/MenuPresenter.cs`, `HeroesTabPresenter.cs`, `PlaceList.cs` and `TestStartPanel.cs` (presenters under `Game/Presentation/`). Play and Continue hand their launch data to `Game/Composition/PendingRun.cs`, then use `Game/Composition/SceneLoader.cs` to open Run. The Play tab is the return destination.
- `Scenes/Run.unity` wires `Game/Composition/RunScope.cs` to the arena adapters, player, `Prefabs/Projectiles/Axe.prefab`, HUD, tree, Skills, Pause and results presenters. `Game/Composition/RunTicker.cs` samples through `Game/Adapters/SnapshotBuilder.cs`, drives `Core/Run/RunSession.cs` and applies buffered intents. `Game/Adapters/IntentBuffer.cs` and `DomainEventHub.cs` carry requests and events to Unity views. Core owns decisions and gameplay time. The adapters supply Unity-specific facts about movement, cover and navigation.

## Content and gameplay

| Area | Where to work |
| --- | --- |
| Campaigns and heroes | `Data/Modes/Jungle.asset` and `Data/Modes/Sunscar.asset` each define 30 stages. `Core/Progression/PlaceUnlocks.cs` and `ClassUnlocks.cs` govern availability. Ranger, Oathbound and Beastmaster have assets under `Data/Characters/`. Jungle completion opens Sunscar. Defeating Jungle's stage-30 Apex or spending 5,000 Shards unlocks Beastmaster. Ranger has Marksman, Skirmisher and Echo Archer. |
| Content authoring | `Game/Authoring/CharacterDefinition.cs`, `SkillTreeDefinition.cs`, `PathDefinition.cs`, `SkillDefinition.cs` and effect definitions convert assets into specs for Core. `Data/Trees/Beastmaster.asset` holds the nine base nodes under Axe, Beast and Wild. Path assets use ordered skills with unlock levels and ordered, stable rank IDs. `Data/Localisation/English.asset` and `Pseudo.asset` share keys resolved by `Game/Adapters/TableLocalizer.cs`. |
| Beastmaster and the Hound | `Data/Characters/Beastmaster.asset` binds the returning axes, pet and Wild Swap. `Core/Ai/PetSystem.cs` and `PetAgent.cs` own hunting and companion behavior, including the priority for marked targets, retreat, healing, downing and rescue. `Core/Effects/Pounce.cs` implements Pounce. Wild Swap and Bond Barrier are resolved by `Core/Combat/PlayerCombat.cs` with the pet system. `Game/Views/PetViews.cs` and `PetHealthBar.cs` present the pets. |
| Targeting and axes | `Core/Combat/Targeter.cs` and `TargetScorer.cs` handle focus, acquisition and retargeting. `Game/Adapters/LineOfSightSense.cs` and `NavPathSense.cs` report spatial facts. `Core/Combat/PlayerCombat.cs` starts the standing throw. `AxeSystem.cs` simulates both axes and applies per-pass hit limits, early cover turns and a return to the moving player. Base acquisition and flight ranges are each 8 m. Axes fly at 14 m/s, launch about every 1.2 s when the previous pair has returned, and hit at most three enemies per axe per pass. Hits apply a four-second Mark for the Hound. `Core/Events/AxeEvents.cs` and `Game/Views/AxeViews.cs` connect simulation to pooled rendering. |
| Progression and choice | `Core/Progression/SkillTree.cs` and `PathFlow.cs` manage points, gate availability and attach the chosen path to the base tree. `Game/Presentation/TreeViewPresenter.cs` and `PathCardsView.cs` separate preview and confirmation. Beastmaster's first slot points to `Data/Paths/Packleader.asset`, with 20 ranks for Pack Hounds, Howl, Boar, Thick Pelts, Hawk and Frenzy in `Data/Skills/Packleader/`. Effects live under `Data/Effects/Packleader/`, and `Data/Paths/PackleaderLook.asset` supplies the appearance. The second and third slots are null and appear as two disabled Coming soon cards. |
| Controls and HUD | `Game/Adapters/InputAdapter.cs` maps input, while `Core/Combat/SkillRunner.cs` owns cast conditions and cooldowns. `Game/Presentation/SkillArc.cs`, `SkillArcButton.cs`, `StatusRow.cs`, `PausePresenter.cs`, `SkillsPresenter.cs` and `FirstActiveHint.cs` expose readiness, tap and hold behavior, per-skill Auto/Manual switches and the first-active hint. `RunEndPresenter.cs` shows results and rewards. |
| Saves and Continue | `Game/Adapters/LocalJsonSaveStore.cs` stores `profile.json` and `run.json` in `Application.persistentDataPath`. `Core/Save/SaveDtos.cs` and `SaveMigrations.cs` cover profile v5 and run snapshot v8. `Game/Adapters/SaveWriter.cs` writes checkpoints at run start and stage boundaries. Continue uses stable purchased rank IDs to infer the path and restore its effects, and tracks manual skill IDs. A choice with zero purchased path ranks leaves no saved rank to identify the path. |

## Local review, build and tests

1. Open `Assets/_Project/Scenes/Boot.unity` and press Play with the Game view in landscape. From Play, select an owned hero and an available place, then use Play or Continue. Use pointer controls, WASD and Space in the Editor.
2. In Menu the existing **Test start (dev)** panel selects campaign and stage. `Game/Presentation/TestStartPanel.cs` uses `Core/Save/TestStart.cs` to pass an accelerated snapshot through the Continue flow. Stage 25 in either campaign gives level 30 and 29 unspent points. This path writes ordinary checkpoints and rewards. Use a disposable playtest profile when experimenting.
3. With the pinned Editor's Android Build Support, SDK, NDK and OpenJDK modules available, use **Soulvail → Build → Android APK (Development)**. This calls `Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk` in `Assets/_Project/Editor/Build/AndroidBuild.cs` and writes `Builds/Android/Soulvail-dev.apk`. Use an empty build folder in an isolated worktree, or call `AndroidBuild.Build(true, outputPath)` with a fresh destination from the Editor. For a lane-local batch build, use the versioned Editor executable with `-batchmode -quit -projectPath <lane-root> -buildTarget Android -executeMethod Soulvail.Editor.Build.AndroidBuild.BuildDevelopmentApk -logFile <fresh-log>`.

Use Window → General → Test Runner for an open Editor or use the following commands at the root of an unlocked worktree with .NET 10.

```text
dotnet run --file Tools/UnityChecks.cs -- --check
dotnet run --file Tools/UnityChecks.cs -- --check EditMode AxePairTests
dotnet run --file Tools/UnityChecks.cs -- EditMode AxePairTests PackleaderPathTests
dotnet run --file Tools/UnityChecks.cs -- PlayMode SaveShelterTests
```

The launcher finds the versioned Editor under `%ProgramFiles%/Unity/Hub/Editor` on Windows or `~/Unity/Hub/Editor` on Linux. Set `UNITY_EDITOR_PATH` to the pinned Editor executable for a custom location. Fixture names can be short or namespace-qualified. Each invocation writes separate NUnit XML and Editor logs under ignored `Logs/UnityChecks/`. Look at the log if the Editor does not compile or exit normally. Use the versioned Editor executable and `-runTests -testPlatform EditMode|PlayMode -testResults <fresh-xml> -logFile <fresh-log>` to run a whole suite in an unlocked lane. Keep one Editor per project and avoid the beta `unity command run_tests` route.

For PlayMode, keep other sessions using the same player saves idle. Each PlayMode fixture uses `Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs` to park the live profile and checkpoint and restore them after the run. `SaveShelterTests.cs` checks that all fixtures opt in and that restoration preserves prior saves and their absence. If the Editor is interrupted, check for `PlayModeShelter` under the save directory before using the profile again.

| Coverage | Fixtures under `Assets/_Project/Tests/` |
| --- | --- |
| Axe flight, pets and controls | `Core/Combat/AxePairTests.cs`, `AxeSystemTests.cs`, `AxeCoverTests.cs`, `WildSwapTests.cs` and `SkillRunnerTests.cs` in the same folder, plus `Core/Ai/PetSystemTests.cs`. |
| Tree, progression and authored content | `Core/Progression/PathFlowTests.cs`, `Game/Authoring/PackleaderPathTests.cs`, `Game/Content/CampaignProgressionTests.cs` and `Core/Save/TestStartTests.cs`. |
| Views and scenes | `Game/Views/AxeViewsTests.cs`, `Game/Presentation/SkillsPresenterTests.cs`, `PlayMode/BootSmokeTests.cs` and `PlayMode/FrameOrderTests.cs`. |

## Governing references

- [AGENTS.md](../../AGENTS.md) and [CLAUDE.md](../../CLAUDE.md) for current onboarding, workflow precedence and Editor handoff.
- [Architecture](../../Docs/Architecture.md) and [Invariants](../../Docs/Invariants.md) for assembly boundaries, VContainer lifetimes, IDs, tick order and allocation rules.
- [Characters](../../Docs/Characters.md) for the base tree, Packleader and the planned Axe Master.
- [Core Combat](../../Docs/CoreCombat.md) and [Game Design](../../Docs/GameDesign.md) for controls, target selection, enemy behavior and campaign UI.
- [Workflow](../../Docs/Workflow.md) §§2–3 and [Traps](../../Docs/Traps.md) for Editor verification, formatting and batch or focus limitations.
