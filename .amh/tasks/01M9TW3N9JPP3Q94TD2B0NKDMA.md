---
id: 01M9TW3N9JPP3Q94TD2B0NKDMA
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 11
slug: cyan-axe-path-look
title: Apply Axe Master's cyan identity to held and returning axes
stage: mobile
acceptance:
  commands:
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory
        AxeMasterLook -testResults Logs/AxeMasterLook.xml'
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Authoring/PathLook.cs
        Assets/_Project/Game/Views/PathLookView.cs
        Assets/_Project/Game/Views/AxeView.cs
        Assets/_Project/Game/Views/AxeViews.cs
        Assets/_Project/Game/Composition/RunScope.cs
        Assets/_Project/Tests/Game/Views/AxeViewsTests.cs
        Assets/_Project/Tests/Game/Views/PathLookViewTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - Fresh Unity results include all 8 AxeViewsTests and 10 PathLookViewTests,
      including the Axe Master cases, with all 18 passing and none skipped.
    - On actual Beastmaster and axe prefab instances, bright cyan edges, a short
      spin trail, a stationary spinning hover and a heavier paired silhouette
      remain distinguishable at landscape phone scale.
    - Repeated catches, look changes and stage resets restore original
      materials, scales and trails without increasing the eight-view pool
      capacity or modifying source assets.
    - Plain Beastmaster, Packleader, Ranger and the original Hound retain their
      established appearance and existing combat and audio cues remain intact.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKD
  - 01M9TW3N9JPP3Q94TD2B0NKDKQ
requires: []
touches:
  - Assets/_Project/Data/Paths/AxeMasterLook.asset
  - Assets/_Project/Data/Paths/AxeMasterLook.asset.meta
  - Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat
  - Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat.meta
  - Assets/_Project/Game/Authoring/PathLook.cs
  - Assets/_Project/Game/Views/PathLookView.cs
  - Assets/_Project/Game/Views/AxeView.cs
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Composition/RunScope.cs
  - Assets/_Project/Tests/Game/Views/AxeViewsTests.cs
  - Assets/_Project/Tests/Game/Views/PathLookViewTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Data/Paths/AxeMasterLook.asset
  - Assets/_Project/Data/Paths/AxeMasterLook.asset.meta
  - Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat
  - Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat.meta
  - Assets/_Project/Game/Authoring/PathLook.cs
  - Assets/_Project/Game/Views/PathLookView.cs
  - Assets/_Project/Game/Views/AxeView.cs
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Composition/RunScope.cs
  - Assets/_Project/Tests/Game/Views/AxeViewsTests.cs
  - Assets/_Project/Tests/Game/Views/PathLookViewTests.cs
needs: []
needsUserInput: false
covers:
  - FR-16
  - FR-12
  - FR-22
builds:
  - arena
  - hero_identity
  - arena_combat
evidence: []
---

# Apply Axe Master's cyan identity to held and returning axes

## Goal
Make ordinary Axe Master throws visually identifiable, including Long Arc turns and Splitter pairs, while preserving other hero and path appearances. Deliver the rendering portion of FR-16, FR-12 and FR-22. Retain the completed implementation and verify it using the corrected PowerShell command.

## Scope
### Blueprint placement
Extend **Campaign arena (`arena`)** on **Soulvail campaign game (`android_game`)**. Use the landscape Play and Continue entry and existing full-screen arena and safe-area HUD supplied by `01M9TW3N9JPP3Q94TD2B0NKDKD`. The player enters through Play or Continue, fights through waves, opens the tree from the star or Pause, returns to combat and proceeds through stage exits, bosses and results.

**Purpose**

Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection.

**Layout**

The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.

Deliver **Distinct hero and specialization identity (`hero_identity`)** through the existing weapon, companion, movement ability and effects. Preserve **Movement, targeting and automatic attacks (`arena_combat`)**. Support `unlock_and_enter`, `choose_axe_master`, `owner_campaign_review`, `editor_normal_review` and `editor_full_build` through the same arena.

### Implementation
- Inspect retained changes first. Both earlier reports confirm successful implementation. Restore missing work or correct a demonstrated in-scope regression only if necessary.
- Provide `Data/Paths/AxeMasterLook.asset` and `Materials/Characters/M_AxeMasterEdge.mat` with metadata. Reuse Beastmaster and his axe props. Keep optional `PathLook` styling fields neutral by default. Preserve bow, projectile, body and pet styling.
- Emphasize bright cyan blade edges on both held `axe_1handed` props and pooled projectiles while retaining handles and silhouettes. Use existing URP material features, cached renderer slots or a bounded reusable edge accent. Keep shared source materials, meshes and prefabs immutable.
- Use `PathLookView` and `RunScope` to propagate the run-local look to held axes and `AxeViews` before run-start events. Use `PathChosen` for immediate application and `RunStarted` for silent restoration. Applying null, a different look, or disposing restores originals. Avoid duplicate pools and circular DI resolution.
- Consume flight readings from `Core/Combat/AxeSystem.cs`, `Splitter.cs` and `Core/Events/AxeEvents.cs` supplied by `01M9TW3N9JPP3Q94TD2B0NKDKQ` through the existing read-only view delegate. Give both heavy axes a thicker silhouette throughout flight. Show the spinning pause at each actual hover point, including early turns at cover. Return motion follows core positions. Keep collision, damage and timing in Core.
- Preserve ordinary Beastmaster's cyan trail and brief turn flash. Give Axe Master distinct edges and short spin trails without obscuring danger, health or the Hound. Preserve hand visibility and Wild Swap animation. Reset scale, materials, property blocks, trail emission and history, flash, spin state and IDs on catch, silent disappearance, stage reset and disposal. Cache base scale before heavy or flash scaling.
- Keep `AxeViewsTests.cs` and `PathLookViewTests.cs` under NUnit category `AxeMasterLook`. Cover direct look application before path installation, live flight, asymmetric phases, heavy-to-normal reuse, repeated look changes, cleanup and existing path behavior.
- Exclude path installation, skill casts, HUD, camera, inputs, audio and campaign data. Leave the unrelated baseline `RunBodyTests` AnimatorController warning at `ApexView.cs:211` outside acceptance and unchanged.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Use Unity Universal Render Pipeline 17.3.0, Unity TrailRenderer, Unity Particle System, Unity Transform and the Soulvail AxeViews object pool. Respect Soulvail.Core in pure C# 10, System.Numerics, AxeSystem, PlayerCombat, SkillRunner and PetSystem. Wire through VContainer 1.19.0, RunSession, BootScope, RunScope and DomainEventHub. Preserve Unity ScriptableObject authoring, Unity Physics 3D, Unity AI Navigation 2.0.14, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer and Soulvail LocalJsonSaveStore. Use Unity Profiler, Unity Console, NUnit through Unity Test Framework 1.6.0, Unity Test Runner and the Existing single Unity project with Git base branch main, Git LFS, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md`, `Docs/CoreCombat.md`, `Docs/Invariants.md`, `Docs/Architecture.md` and `Docs/GameDesign.md`. Preserve `.amh/rules.md` R1–R8 and the approved landscape and main-only decisions. Use player cyan `#22D3EE`. Pool views without instantiating during a wave. Retain block namespaces for Unity object types and scoped subscription lifetimes.

## Acceptance
Run both acceptance commands locally as supplied. PowerShell requires the leading call operator.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml
```

Verify fresh XML containing all 8 AxeViewsTests and 10 PathLookViewTests, with zero failures or skips. Require passing scoped formatting. Reuse recorded 1280×720 Play Mode evidence for unchanged visuals and compatibility, repeating affected observations if implementation changes. Record actual results. The separate path installation task supplies the selectable gameplay preview.

## Hints
Paths are beneath `Assets/_Project/`. Inspect `Prefabs/Characters/Beastmaster.prefab`, `Prefabs/Projectiles/Axe.prefab`, `Game/Views/BeastmasterAnimatorView.cs` and `Data/Paths/PackleaderLook.asset` without changing them. Bare `Unity` resolves to incompatible CLI 1.3.0. Preserve the quoted Editor path and leading `&`. No PATH, tooling or harness plan edits are required.



## Report — attempt 1 (2026-12-15T00:05:29.188Z)

- Outcome: blocked — its plan needs a change: Replace the bare Unity executable in the acceptance command with the installed pinned Editor executable. Use "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml. This executable was verified with exit code 0 and fresh XML containing 18 passing tests. Keep the formatting command unchanged.
- Sessions: `01a276f4-eb05-73c2-9e3f-968db4196c6c`, `01a27703-a939-7233-8db7-4e38a079ad7e` · cost $7.5563 (list price)
- Reported status: blocked
- Summary: Implementation is complete. The harness resolves Unity to CLI 1.3.0, which rejects -batchmode. With the pinned Unity Editor first on the process PATH, the exact acceptance command passed all 18 tests in fresh XML, including 8 AxeViewsTests and 10 PathLookViewTests. Formatting passed. Play Mode renders at 1280×720 confirmed cyan edges, short spin trails, stationary spinning hover and heavier pairs. Repeated catches, look changes and stage resets restored the original visuals without increasing the eight-view pool. Plain Beastmaster, Packleader, Ranger and Hound compatibility checks passed. Combat and audio code remain unchanged. No additional product edits were needed in this fix round.
- Changed files: `Assets/_Project/Data/Paths/AxeMasterLook.asset`, `Assets/_Project/Data/Paths/AxeMasterLook.asset.meta`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat.meta`, `Assets/_Project/Game/Authoring/PathLook.cs`, `Assets/_Project/Game/Views/PathLookView.cs`, `Assets/_Project/Game/Views/AxeView.cs`, `Assets/_Project/Game/Views/AxeViews.cs`, `Assets/_Project/Game/Composition/RunScope.cs`, `Assets/_Project/Tests/Game/Views/AxeViewsTests.cs`, `Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`
- Commands run: `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (default PATH reproduced CLI error)`, `$env:Path = "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor;" + $env:Path; Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`, `dotnet run --file Tools/UnityChecks.cs -- EditMode AxeViewsTests PathLookViewTests PackleaderLookTests BeastmasterBodyTests RangerAnimatorViewTests WildSwapLeapTests WildSwapTests AxePairTests AxeCoverTests LongArcTests SplitterTests AxeMasterLifecycleTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode RunBodyTests PoolingLifecycleTests`, `Unity 6000.3.23f1 -batchmode -projectPath . -executeMethod Soulvail.Tests.Game.Views.AxeViewsTests.Review (temporary rendering diagnostic removed after inspection)`, `git diff --check -- Assets`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: feat(views): add cyan Axe Master edges and spinning return trails
- Blocker: The harness acceptance command selects the incompatible Unity CLI. Changing its executable requires an acceptance-plan correction outside the permitted product files.
- Failed before any change: dotnet run --file Tools/UnityChecks.cs -- PlayMode RunBodyTests PoolingLifecycleTests — three RunBodyTests reproduce the baseline AnimatorController warning at ApexView.cs:211. All four pooling tests pass.
- Verification round 0: failed
  - ✗ Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (exit 2, 9.8 s)
  - – dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs (skipped, 0.0 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdma.
- Context pack: ~10831 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T00:15:36.746Z)

- Outcome: blocked — its plan needs a change: Prefix the quoted Unity executable with the PowerShell call operator. Use exactly: & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml. This command exited 0 and produced 18 passing tests. Keep the formatting command unchanged.
- Sessions: `01a27708-2b50-7182-ad33-ae2c08b0b47c`, `01a2770c-ec4c-7e22-b20f-a8bf18cac3e8` · cost $2.4253 (list price)
- Reported status: blocked
- Summary: Confirmed the acceptance failure is a PowerShell parsing error. Adding the call operator & before the quoted Unity executable passed all 18 tests in fresh XML at 00:15:03 UTC, including 8 AxeViewsTests and 10 PathLookViewTests. Formatting passed. Previous 1280×720 Play Mode captures confirm cyan blade edges, short spin trails, stationary spinning hover and heavier Splitter pairs. Repeated catches, look changes and stage resets restore original materials, scales and trails without expanding the eight-view pool or modifying source assets. Plain Beastmaster, Packleader, Ranger and the original Hound retain their appearances. Combat and audio cues remain intact. No additional product edits were necessary.
- Changed files: `Assets/_Project/Data/Paths/AxeMasterLook.asset`, `Assets/_Project/Data/Paths/AxeMasterLook.asset.meta`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat.meta`, `Assets/_Project/Game/Authoring/PathLook.cs`, `Assets/_Project/Game/Views/PathLookView.cs`, `Assets/_Project/Game/Views/AxeView.cs`, `Assets/_Project/Game/Views/AxeViews.cs`, `Assets/_Project/Game/Composition/RunScope.cs`, `Assets/_Project/Tests/Game/Views/AxeViewsTests.cs`, `Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`
- Commands run: `"C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (reproduced PowerShell parser error)`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`, `git diff --check -- Assets`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: feat(views): add cyan Axe Master edges and spinning return trails
- Blocker: The harness executes the acceptance command as PowerShell source. The quoted executable requires the & call operator. The task contract prohibits editing the harness plan directly.
- Verification round 0: failed
  - ✗ "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (exit 1, 9.8 s)
  - – dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs (skipped, 0.0 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdma.
- Context pack: ~12359 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md), over budget; convention files inlined: 0, by path: 18.

## Report — attempt 1 (2026-12-15T00:26:12.487Z)

- Outcome: done — verified
- Sessions: `01a27711-eeae-78f1-948d-05795ddbe51f` · cost $1.9950 (list price)
- Reported status: done
- Summary: Retained the completed Axe Master visuals. Fresh Unity results at 00:24:57 UTC confirm all 8 AxeViewsTests and 10 PathLookViewTests passed, with zero failures or skips. Scoped formatting passed. Recorded 1280×720 Play Mode captures confirm bright cyan blade edges, short spin trails, stationary spinning hover and heavier Splitter pairs on the actual prefabs. Repeated catches, look changes and stage resets restore original materials, scales and trails without expanding the eight-view pool or modifying source assets. Plain Beastmaster, Packleader, Ranger and the original Hound retain their established appearances. Combat and audio cues remain intact. No additional product edits were necessary.
- Changed files: `Assets/_Project/Data/Paths/AxeMasterLook.asset`, `Assets/_Project/Data/Paths/AxeMasterLook.asset.meta`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat`, `Assets/_Project/Materials/Characters/M_AxeMasterEdge.mat.meta`, `Assets/_Project/Game/Authoring/PathLook.cs`, `Assets/_Project/Game/Views/PathLookView.cs`, `Assets/_Project/Game/Views/AxeView.cs`, `Assets/_Project/Game/Views/AxeViews.cs`, `Assets/_Project/Game/Composition/RunScope.cs`, `Assets/_Project/Tests/Game/Views/AxeViewsTests.cs`, `Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`
- Commands run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (sandbox launch stalled, retry outside sandbox exited 0)`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs`, `git diff --check -- Assets`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: feat(views): add cyan Axe Master edges and spinning return trails
- Verification round 0: passed
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml (exit 0, 18.2 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Game/Authoring/PathLook.cs Assets/_Project/Game/Views/PathLookView.cs Assets/_Project/Game/Views/AxeView.cs Assets/_Project/Game/Views/AxeViews.cs Assets/_Project/Game/Composition/RunScope.cs Assets/_Project/Tests/Game/Views/AxeViewsTests.cs Assets/_Project/Tests/Game/Views/PathLookViewTests.cs (exit 0, 1.4 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdma.
- Context pack: ~13317 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md), over budget; convention files inlined: 0, by path: 18.
- Commit `4bc98ed5c5d0` on `phase/03-playable-axe-master`: feat(views): add cyan Axe Master edges and spinning return trails.
