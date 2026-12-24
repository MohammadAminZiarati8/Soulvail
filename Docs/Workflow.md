# Soulvail — Workflow reference

See [CLAUDE.md](../CLAUDE.md) for project instructions and the [repository map](../.amh/context/repo-map.md) for build and test commands.

## 1. Git

- Use `main` for current work. [ADR-0013](adr/0013-git-flow-owner-commits.md) describes the retired Git workflow. The implementing agent commits verified task changes and pushes to `origin/main` without separate approval. Use `ALLOW_DIRECT_COMMIT=1` for the commit and verify the remote commit after pushing.
- Check `git status` and `git log --oneline -5` before starting. Keep unrelated work out of the change. Track assigned tasks through [harness progress](../.amh/progress.md).
- Follow the [commit hooks](../.githooks/README.md). Use a Conventional Commit subject up to 72 characters with no trailing period or co-author trailer.
- `ProjectSettings/TimeManager.asset` re-serialises whenever the Editor opens; revert it before every commit.
- Binary assets go through Git LFS (see `.gitattributes`). Never commit `Library/`, `Temp/`, `Logs/`, `*.csproj`, `*.slnx`.
- Git hooks live in `.githooks/` (see its README). Enable once per clone: `git config core.hooksPath .githooks`. They enforce the branch rule, Conventional Commits, no `Co-Authored-By`, Unity `.meta` consistency, large-file/LFS checks, deliberate `ProjectSettings/` changes (`ALLOW_PROJECT_SETTINGS=1` to stage one on purpose), and forward to LFS.
- Unity YAML merge driver, once per clone:
  ```
  git config merge.unityyaml.name "Unity SmartMerge"
  git config merge.unityyaml.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %A %B %A"
  ```

## 2. Verifying in the Editor

**Test selection.** The implementing agent chooses coverage based on the change and its risks. This policy supersedes blanket suite instructions in older plans.

- Start with the acceptance criteria, changed behavior and affected callers. Filter EditMode for logic and PlayMode for scene wiring, timing and player journeys. Include relevant compatibility cases for shared systems. Documentation-only changes use §3 and skip Unity.
- Expand coverage when a dependency or failure points beyond the initial selection. If the affected behavior cannot be isolated reliably, run the full suite for the affected mode. Run both only when the risk spans both. A migration or milestone alone does not trigger a full run.
- After a fix, rerun failed cases and those affected by the fix. Reuse valid evidence for unchanged behavior on the same build. Record the reasoning for any broader run.

**Open project.** Use the Unity Test Runner or Unity MCP. Keep one Editor per project. Check `unity status` for readiness. If the Editor stops responding, see [Traps §3](Traps.md#3-the-unfocused-editor). Do not use `unity command run_tests`, which can wedge the pipeline server.

For MCP, follow [AGENTS.md](../AGENTS.md) and [Traps §4](Traps.md#4-the-unity-mcp). Refresh, verify compilation, then submit the selected tests in a separate call. Verify the XML start time against submission and confirm the expected cases ran.

**Unlocked worktree.** Use [Tools/UnityChecks.cs](../Tools/UnityChecks.cs) with the pinned Editor. Examples from the [local review guide](../.amh/context/repo-map.md#local-review-build-and-tests) follow.

```powershell
dotnet run --file Tools/UnityChecks.cs -- --check
dotnet run --file Tools/UnityChecks.cs -- EditMode AxePairTests PackleaderPathTests
dotnet run --file Tools/UnityChecks.cs -- PlayMode SaveShelterTests
```

Record the filters or suites chosen, why they cover the change, totals, failures and checks that could not run. See the [release checklist](plan/ROADMAP.md) for gameplay and device verification.

- **Never hand-roll a GC allocation probe** — `GC.GetAllocatedBytesForCurrentThread()` is inert on Unity's Mono. Use `AllocationAssert.None` (`Tests/Core/Support/`, [Traps §7](Traps.md)).

## 3. Lint and format

- `Microsoft.Unity.Analyzers` (v1.27.0) at `Assets/Plugins/Analyzers/`, labelled `RoslynAnalyzer`, all platforms disabled. Runs inside Unity's compiler (Console) and the IDE. `.editorconfig` carries the style rules.
- For C# edits run `dotnet format whitespace --folder --verify-no-changes --include <files>`. For documentation, check local links and run `git diff --check`.

## 4. Unity project facts

- Force-text serialization, LF line endings for new scripts, root namespace `Soulvail`.
- **Domain reload is disabled on Play.** Safe only because statics are banned. If a static is ever unavoidable, reset it in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. Scene reload stays enabled.
- URP mobile assets: `Assets/Settings/Mobile_Renderer` / `Mobile_RPAsset`.
- Android development uses IL2CPP and ARM64. See the [Android build method](../Assets/_Project/Editor/Build/AndroidBuild.cs).
- Check touch, frame time, recovery and heat on a [physical phone](plan/ROADMAP.md#physical-android-checks). Device Simulator helps with layout.
- Confirm the release identifier before publishing. The development identifier is `com.soulvail.dev`.
- `Screen.sleepTimeout` is `NeverSleep` only during a run (set in `RunTicker.Start`, restored on dispose).

## 5. Asset naming

Folders say the *kind* (`Prefabs/Enemies/`, `Data/Characters/`); file names are PascalCase nouns with no spaces. Prefix only where the folder can't disambiguate:

| Kind | Pattern | Example |
|---|---|---|
| Prefab, scene, ScriptableObject data | `Name` | `Husk.prefab`, `Run.unity`, `Oathbound.asset` |
| Variant of a base | `Base_Variant` | `Husk_Elite.prefab` |
| Material | `M_Name` | `M_BoneGrey.mat` |
| Texture | `T_Name_Map` | `T_Husk_Albedo.png` |
| Shader / shader graph | `S_Name` | `S_Dissolve.shadergraph` |
| Animation clip / controller | `A_Name` / `AC_Name` | `A_Husk_Windup.anim` |
| VFX prefab | `VFX_Name` | `VFX_SwingCone.prefab` |
| Audio | `SFX_Name` / `MUS_Name` | `SFX_Charge.wav` |
| UI prefab | `Name` under `Prefabs/UI/` | `Hud.prefab` |
| UI sprite | `Name_Part` under `Art/UI/<Screen>/`, or `Icon_Name` under `Art/UI/Icons/` — no `T_` | `HealthBar_Frame.png`, `Icon_Volley.png` |
| Font / TMP font asset | the foundry's file name, and `<Family>_SDF` beside it with its licence, under `Art/UI/Fonts/` | `LilitaOne-Regular.ttf`, `LilitaOne_SDF.asset` |
| Test file | `TypeTests.cs` | `PlayerMotorTests.cs` |

A data asset's file name matches the last segment of its `ContentId`: `Oathbound.asset` ↔ `character.oathbound`.
