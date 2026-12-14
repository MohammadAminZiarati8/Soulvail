---
id: 01M9TW3N9JPP3Q94TD2B0NKDMF
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 0
slug: axe-master-skill-arc
title: Integrate the full build into the battle skill arc
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testCategory AxeMasterArc
        -testResults Library/t33-editmode.xml -logFile Library/t33-editor.log
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/SkillArc.cs
        Assets/_Project/Game/Presentation/SkillArcButton.cs
        Assets/_Project/Game/Presentation/HudLayout.cs
        Assets/_Project/Game/Adapters/SkillArcInput.cs
        Assets/_Project/Tests/Game/Presentation/SkillArcTests.cs
        Assets/_Project/Tests/Game/Presentation/HudLayoutTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - Fresh NUnit XML contains passing cases from both changed fixtures,
      including the complete Beastmaster build and gesture boundaries.
    - In both landscape orientations the full arc remains clear of the stick,
      boss band and Wild Swap, with readable icons and usable touch targets.
    - A hold changes one mode without casting. A ready tap requests a cast
      without stealing movement or changing focus.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
requires: []
touches:
  - Assets/_Project/Game/Presentation/SkillArc.cs
  - Assets/_Project/Game/Presentation/SkillArcButton.cs
  - Assets/_Project/Game/Presentation/HudLayout.cs
  - Assets/_Project/Game/Adapters/SkillArcInput.cs
  - Assets/_Project/Tests/Game/Presentation/SkillArcTests.cs
  - Assets/_Project/Tests/Game/Presentation/HudLayoutTests.cs
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Game/Presentation/SkillArc.cs
  - Assets/_Project/Game/Presentation/SkillArcButton.cs
  - Assets/_Project/Game/Presentation/HudLayout.cs
  - Assets/_Project/Game/Adapters/SkillArcInput.cs
  - Assets/_Project/Tests/Game/Presentation/SkillArcTests.cs
  - Assets/_Project/Tests/Game/Presentation/HudLayoutTests.cs
needs: []
needsUserInput: false
preview: The full Beastmaster skill arc shows Pounce, all three Axe Master
  actives, passive icons and Wild Swap with tap and hold controls.
covers:
  - FR-2
  - FR-13
  - FR-15
builds:
  - battle_hud
  - battle_feedback
  - cast_control
  - phone_readability
evidence: []
---

# Integrate the full build into the battle skill arc

## Goal
Complete FR-2, FR-13 and FR-15 on the existing battle HUD. A Beastmaster with all 29 points spent can identify and operate every active while retaining movement, focus and Wild Swap.

## Scope
Use t30's `Assets/_Project/Data/Paths/AxeMaster.asset` and `Assets/_Project/Data/Characters/Beastmaster.asset`, their catalog identities and the working campaign frame inherited from t2.

On **Soulvail campaign game** (`android_game`), extend **Battle HUD and skill arc** (`battle_hud`). Its purpose is to read readiness and progress while moving. Tap an available skill to cast, or hold once to switch Auto or Manual. Hurl targets a group, Whirling Axes travels with Beastmaster and Axe Storm accelerates returning throws.

XP spans the top. Level star, available points, HP and status timers sit left, with stage, wave and Pause right. Circle actives above and left of Wild Swap, including Pounce. Show locks and levels, cooldown sweeps, ready glow and A badges. Passives sit below and right. Rhythm has a count and timer, Storm a timer. The timed row is t34's responsibility.

The player enters from Play or Continue into Campaign arena, can open the tree from the star or Pause from the upper right, and returns to the same battle controls after learning or adjusting skills. Follow `choose_axe_master`, `control_actives` and `owner_campaign_review` in `.amh/blueprint/blueprint.md`.

- Extend **Readable battle HUD** (`battle_feedback`) and **Automatic and manual skill control** (`cast_control`). Bind each authored skill root once, preserving base order and path order. Show Pounce, Hurl, Whirling Axes and Axe Storm as four separate active circles at full build. Keep Wild Swap permanently accessible as the independent movement action. Exclude upgrade ranks from the root count and preserve the existing handling of Ranger's Volley.
- Keep specialization roots absent before choice. Show padlocks and localized unlock levels for locked actives, and the correct owned state, icon, sweep, remaining time, ready indication and Auto badge after learning. Handle purchases, cooldown changes, restored modes and refreshes without duplicate controls. Keep learned passives untappable and out of the raycast path.
- Retain the existing 0.45 s hold threshold. A short completed press requests one cast in either mode, even when the automatic enemy count is unmet. A completed hold toggles only that skill once, including while cooling, with no cast on release. Reject locked, disabled or cancelled interactions and wrong-pointer releases. Clear stale holds and queued gestures when a modal takes control or the run ends. Avoid overwriting distinct accepted gestures before polling. Retain the existing haptic preference and slot-capacity behavior.
- Use command-phase dispatch and the runner's authoritative eligibility, cooldown and 0.5 s automatic gap. Respect the separate movement pointer, stick zone, focus raycast exclusions, mouse, WASD and Space. Do not introduce a second combat input loop or change skill balance.
- Deliver **Touch accessibility and readable text** (`phone_readability`). Both landscape orientations respect display cutouts. Icons, labels, shapes and timers convey state alongside color, with at least 48 dp for new touch targets. Adapt the existing arc and corner geometry to the safe dimensions and canvas scale. Fit four actives and all eleven base/path passive roots clear of Wild Swap, the stick, top band and boss band. Preserve existing mirroring and six-circle support for other builds.

## Directives
Use Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers, Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Soulvail TableLocalizer and NUnit through Unity Test Framework 1.6.0. Preserve Unity Physics 3D focus queries. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7 and 13–15, and `Docs/GameDesign.md` §§5 and 16. Apply `.amh/decisions.md` and the approved landscape blueprint over obsolete portrait and four-button descriptions. Preserve the current six-slot runner limit.

`Docs/Invariants.md` requires command adapters to be polled from `CommandPhase`. Pointer callbacks record gestures. Keep active backgrounds raycastable, decorative children and passive icons transparent to input. Use block namespaces for MonoBehaviours, injected dependencies and cached layout references. Keep steady HUD updates allocation-free.

## Acceptance
Extend `SkillArcTests` and `HudLayoutTests` with focused NUnit cases tagged `AxeMasterArc`. Use the real path and HUD prefab. Assert root identities and counts before selection, at level gates, after upgrades and at all 29 points. Check locks, labels, sweeps, badge changes, hold boundary, cancellation, ready taps and retained cooldowns. Include landscape geometry with short heights, asymmetric cutouts and mirrored positions. Exercise existing Ranger/Volley and six-circle behavior where the shared layout changes. The commands run the tagged tests locally and verify whitespace in changed C# files.

## Hints
Start with `Assets/_Project/Game/Presentation/SkillArc.cs` methods `Rebuild`, `Draw` and `Refresh`. The current root walk already uses the first path rank. Preserve that behavior. `SkillArcButton.StepHold` and `SkillArcInput.Poll` already divide gesture collection and command delivery. The current single pending value can lose intervening input. `HudLayout.ArcCentreDp` currently grows vertically with count and `PassiveCentreDp` grows a single column after six. Measure the actual available rectangle. Keep `RunTicker.CommandPhase`, `RunState.SkillIdAt`, `SkillCooldownFraction`, `SkillCooldownSeconds`, `IsSkillReady` and `IsAutoCast` as the existing contracts. Use the local Editor executable mapped during t1 for `Unity` and inspect fresh NUnit XML with a nonzero test count. Never use `unity command run_tests`.
