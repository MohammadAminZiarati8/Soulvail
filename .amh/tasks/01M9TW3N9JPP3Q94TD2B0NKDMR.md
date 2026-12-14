---
id: 01M9TW3N9JPP3Q94TD2B0NKDMR
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 0
slug: stage-passage-and-continue
title: Complete stage passage and ranked Continue restoration
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testFilter AxeMasterResumeTests -testResults
        Logs/AxeMasterResumeTests.xml -logFile Logs/AxeMasterResumeTests.log
      timeoutSec: 480
      expectExitCode: 0
  checks:
    - The filtered results are current, contain the intended cases and have no
      new failures or unexpected Console errors.
    - A ranked Continue restores cyan held and flying axes without a new choice
      shimmer, stale trails, active spins or inherited temporary status icons.
    - Quit retains the checkpoint taken at the last normal boundary, including
      the saved stage number and manual choices.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
  - 01M9TW3N9JPP3Q94TD2B0NKDMF
  - 01M9TW3N9JPP3Q94TD2B0NKDMG
  - 01M9TW3N9JPP3Q94TD2B0NKDMK
  - 01M9TW3N9JPP3Q94TD2B0NKDMM
requires: []
touches:
  - Assets/_Project/Core/Run/RunSession.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Views/HurlView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs
  - Assets/_Project/Game/Views/BeastmasterAnimatorView.cs
  - Assets/_Project/Game/Views/PathLookView.cs
  - Assets/_Project/Tests/Game/Composition/AxeMasterResumeTests.cs
  - Assets/_Project/Tests/Game/Composition/AxeMasterResumeTests.cs.meta
  - Docs/Invariants.md
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Run/RunSession.cs
  - Assets/_Project/Core/Combat/AxeMasterCombat.cs
  - Assets/_Project/Game/Views/AxeViews.cs
  - Assets/_Project/Game/Views/HurlView.cs
  - Assets/_Project/Game/Views/AxeSpinView.cs
  - Assets/_Project/Game/Views/BeastmasterAnimatorView.cs
  - Assets/_Project/Game/Views/PathLookView.cs
  - Assets/_Project/Tests/Game/Composition/AxeMasterResumeTests.cs
  - Assets/_Project/Tests/Game/Composition/AxeMasterResumeTests.cs.meta
  - Docs/Invariants.md
needs: []
needsUserInput: false
preview: Clear a stage, quit and Continue to see your ranked Axe Master build,
  cyan axes and saved casting modes in the next arena.
covers:
  - FR-4
  - FR-18
  - FR-19
builds:
  - stage_passage
  - play_home
  - arena
  - encounter_progress
  - local_progress
evidence: []
---

# Complete stage passage and ranked Continue restoration

## Goal
Complete FR-4, FR-18 and FR-19 for the installed Axe Master build. A player can cross a stage boundary or resume a ranked checkpoint with the same permanent build and a clean encounter.

## Scope
Extend the existing Soulvail campaign game (`android_game`) frame, inherited through t30 from t2. Preserve its landscape menu, full-screen arena, safe-area HUD and frozen pause overlays.

- **Stage clear and next-stage arrival (`stage_passage`)** — Finish an encounter, secure the next checkpoint and advance with the learned build. Clear outgoing attacks and temporary effects before the next fight. The final threats disappear and the existing cyan gate opens toward the north. Follow the gate cue to advance. The transition briefly identifies the incoming stage before the wave readout resumes. Preserve the level, points, path and skill modes across the change.
- **Play and Continue (`play_home`)** — Start a campaign with the selected hero and place or resume the saved attempt. This is also the game's title screen and return destination. A large rotatable hero occupies the illustrated stage. The place pill shows destination and best stage, and Info opens Heroes. Center the green Play action above the bottom tabs, with blue Continue and its saved stage immediately above when available.
- **Campaign arena (`arena`)** — Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.

Complete the blueprint's `checkpoint_return` route. Confirm the path, buy ranks, choose Manual on an owned active, clear a non-final stage, advance, Quit through Pause, then Continue from Play. Check the restored tree, HUD and appearance. This supplies Waves, bosses and stage exits (`encounter_progress`) and Local progress and Continue (`local_progress`).

Use the existing stage-clear snapshot of the next one-based stage and pre-composition random state. Preserve the live choice across stages even if it has no purchases. On Continue derive a path only from purchased IDs. A choice with no purchased path rank can be made again at an eligible level. Restore level, growth, points, base nodes, ranks, permanent effects, owned actives and saved manual slots exactly once before the opening HUD reads them. Preserve the existing health, economy and random-state contracts.

Complete any missing Axe Master cleanup in the existing clear, transition, arrival and End paths. Cancel both ordinary axes, hover hits, Hurl, Whirling Axes, pending attack work, Rhythm and Storm contributions and their visual indicators. Restore the hands and retire pooled trails without duplicate catches, hits or rewards. Preserve learned modifiers, ordinary stage cooldown behavior and independent effects. Pause must freeze the active simulation and presentation without performing cleanup. Quit retains the last normal checkpoint. Keep the v5/v8 formats and existing checkpoint frequency.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore and NUnit through Unity Test Framework 1.6.0. Preserve the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7–10 and `Docs/GameDesign.md` §§5, 7 and 16, subject to the approved main-only and landscape decisions. Preserve the rule “The boundary snapshot is taken on entering `Clear`”. Keep simulation in Core and presentation in Game. Record the new cleanup and restore invariant in `Docs/Invariants.md`.

## Acceptance
Add focused EditMode coverage in AxeMasterResumeTests for ranked, base-only and choice-only starts, repeated restore, paused attacks and interrupted stage passage. Assert the live choice remains exclusive, an unranked checkpoint reopens eligible selection, and a ranked restore neither spends a point nor multiplies an effect or replays a choice celebration. Exercise two different interrupted attack states and verify a clean first tick in the new room. Run the filtered fixture locally and verify fresh results contain the expected cases.

## Hints
Use t30's `Assets/_Project/Data/Paths/AxeMaster.asset` and `Data/Characters/Beastmaster.asset`, t33's `Game/Presentation/SkillArc.cs`, t34's `Game/Presentation/StatusRow.cs`, t37's `Game/Views/HurlView.cs` and `AxeViews.cs`, and t38's `Game/Views/AxeSpinView.cs` and `BeastmasterAnimatorView.cs`. These and subsequent shortened asset paths are relative to `Assets/_Project/`.

Inspect `Core/Save/RunRecorder.cs`, `Core/Progression/PathFlow.cs`, `Game/Adapters/SaveWriter.cs` and `Tests/Game/Composition/ResumeFlowTests.cs`. Reuse `RunSession.Start`'s existing restore ordering and `PathLookView`'s silent `RunStarted` path. Preserve the current distinction between `PathChosen` shimmer and resume. Adapt existing hooks instead of adding a second restore pipeline. The acceptance executable `Unity` means the pinned Editor resolved using `.amh/context/repo-map.md`, on the task's unlocked working copy. For an already-open matching Editor use the same fixture filter through TestRunnerApi. Never use `unity command run_tests` or close the owner's Editor.
