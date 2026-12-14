---
id: 01M9TW3N9JPP3Q94TD2B0NKDMA
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKY
index: 11
slug: cyan-axe-path-look
title: Apply Axe Master's cyan identity to held and returning axes
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testCategory AxeMasterLook -testResults Logs/AxeMasterLook.xml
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
    - Fresh Unity results include both AxeViewsTests and PathLookViewTests,
      including the new Axe Master cases.
    - On actual Beastmaster and axe prefab instances, bright cyan edges, a short
      spin trail, a stationary spinning hover and a heavier paired silhouette
      remain distinguishable at landscape phone scale.
    - Repeated catches, look changes and stage resets restore original
      materials, scales and trails without increasing the ordinary pool capacity
      or modifying source assets.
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
---

# Apply Axe Master's cyan identity to held and returning axes

## Goal
Make ordinary Axe Master throws visually identifiable, including Long Arc turns and Splitter pairs, while preserving all other hero and path appearances. Implement the rendering portion of FR-16, FR-12 and FR-22.

## Scope
### Blueprint placement
Extend **Campaign arena (`arena`)** on **Soulvail campaign game (`android_game`)**, using t2's landscape Play and Continue entry and existing full-screen arena and safe-area HUD. The player enters through Play or Continue, fights through waves, opens the tree from the star or Pause, returns to combat and proceeds through stage exits, bosses and results.

Purpose from `.amh/blueprint/blueprint.md` — Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection.

Layout — The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.

Deliver **Distinct hero and specialization identity (`hero_identity`)** through the existing weapon, companion, movement ability and effects. Preserve **Movement, targeting and automatic attacks (`arena_combat`)** so positioning, optional focus and visible attack feedback remain clear on a touchscreen. Support `unlock_and_enter`, `choose_axe_master`, `owner_campaign_review`, `editor_normal_review` and `editor_full_build` through the same arena.

### Implementation
- Create `Data/Paths/AxeMasterLook.asset` and `Materials/Characters/M_AxeMasterEdge.mat` with their metadata. Use the existing Beastmaster body and axe props. Add optional, neutral-by-default axe styling fields to `PathLook` for the edge material and short cyan spin trail. Keep existing bow, projectile, body and pet styling compatible.
- Inspect both held `axe_1handed` props and the pooled projectile's mesh/material layout. Emphasize bright cyan blade edges while retaining the existing handles and recognizable silhouette. Use the existing URP material features, cached renderer slots or a bounded reusable edge accent appropriate to the actual mesh. Keep shared source materials, meshes and prefabs immutable.
- Extend `PathLookView` and the existing `RunScope` wiring to propagate the run-local look to held axes and `AxeViews` before run-start events. Use `PathChosen` for immediate application and `RunStarted` for silent restoration from the installed path. Applying null, a different look, or disposing restores originals. Avoid duplicate pool instances or circular DI resolution.
- Consume t11's `Core/Combat/AxeSystem.cs`, `Splitter.cs` and `Core/Events/AxeEvents.cs` flight readings through the existing read-only view delegate. Give both axes of a heavy pair a thicker silhouette throughout flight. Show the spinning pause at each actual hover point, including an early turn at cover. Return motion follows core positions. No independent collision, damage or gameplay timer in Unity.
- Preserve the existing ordinary cyan trail and brief turn flash for unmodified Beastmaster. Give the specialization a distinct edge and short spin trail without obscuring red-orange danger, player health or the Hound. Keep the existing hand visibility events and Wild Swap animation intact. Reset model scale, material/property blocks, trail emission and history, flash, spin state and IDs on catch, silent disappearance, stage reset and disposal. Cache base scale before any heavy or flash scaling.
- Extend `AxeViewsTests.cs` and `PathLookViewTests.cs`. Mark these focused fixtures with NUnit category `AxeMasterLook` for the acceptance command. Exercise direct application of the new look before t30 installs it, live flight, asymmetric phases, heavy-to-normal reuse, repeated look changes, cleanup and unchanged existing path behavior. Keep the path slot, skill casts, HUD, camera, inputs, audio and campaign data outside this task.

## Directives
Use Unity 6.3 (6000.3.23f1), C# 10, IL2CPP and Android ARM64. Use Unity Universal Render Pipeline 17.3.0, Unity TrailRenderer, Unity Particle System where already appropriate, Unity Transform and the Soulvail AxeViews object pool. Respect Soulvail.Core in pure C# 10, System.Numerics, AxeSystem, PlayerCombat and PetSystem. Wire through VContainer 1.19.0, Soulvail.Core RunSession, BootScope, RunScope and DomainEventHub. Keep Unity ScriptableObject authoring, Unity Physics 3D, Unity AI Navigation 2.0.14, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0 and Unity Audio with existing AudioSource and AudioClip cues unchanged outside the look. Check in Unity Editor 6000.3.23f1 Play Mode and Unity Game view when integrated. Use Unity Profiler and Unity Console for local diagnostics, NUnit through Unity Test Framework 1.6.0 with Unity Test Runner, and the Existing single Unity project with Git base branch main, Git LFS, Unity Assembly Definitions, EditorConfig and dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.
> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–4, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3, 7–8 and 13–15 and `Docs/GameDesign.md` §§5, 11 and 16. The approved main-only and landscape decisions supersede older workflow and portrait references. “Unity reports facts. Core decides outcomes. Unity renders consequences.” Use player cyan `#22D3EE`. “Views pool everything; no `Instantiate` during a wave.” Retain block namespaces for Unity object types and scoped subscription lifetimes.

## Acceptance
The focused view fixtures and scoped formatting check pass. Inspect a local Editor rendering of the actual body and pooled prefab with the look applied. Verify visible edges, distinct heavy and hover movement, clean reuse, no leaked materials or subscriptions, unchanged Hound and other path appearance, and no new Console errors. Record what was actually observed. t30 supplies the selectable gameplay preview.

## Hints
Paths are beneath `Assets/_Project/`. Read t2's `Game/Presentation/MenuPresenter.cs` for entry context. Inspect `Prefabs/Characters/Beastmaster.prefab`, `Prefabs/Projectiles/Axe.prefab`, `Game/Views/BeastmasterAnimatorView.cs` and `Data/Paths/PackleaderLook.asset` without changing them. `AxeView.Show` currently captures scale, `Turn` briefly scales it, and `AxeViews.Draw` handles silent disappearance. Preserve these behaviors without cumulative scaling. A registered VContainer entry point may need explicit self exposure for reuse. Use t1's local Editor binary for `Unity`, or the existing TestRunnerApi with the same category in an open worktree. Verify fresh XML counts.
