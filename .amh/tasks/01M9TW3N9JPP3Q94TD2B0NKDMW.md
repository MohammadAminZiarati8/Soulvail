---
id: 01M9TW3N9JPP3Q94TD2B0NKDMW
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 4
slug: calibrate-axe-master-combat
title: Calibrate Axe Master against ordinary throws and Packleader
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -testFilter AxeMasterBalanceTests -testResults
        Logs/AxeMasterBalanceTests.xml -logFile Logs/AxeMasterBalanceTests.log
      timeoutSec: 510
      expectExitCode: 0
  checks:
    - The comparison records reproducible ordinary, upgraded and equally funded
      Packleader measurements across near, far, crowd, cover and boss scenarios.
    - Any corrected loss has a regression case and preserves all approved rank
      numbers, cooldowns, defenses and pair-return rules.
    - The task report separates measured improvements, intentional hover
      trade-offs and any unresolved balance concerns without introducing an
      arbitrary performance threshold.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMB
  - 01M9TW3N9JPP3Q94TD2B0NKDMK
  - 01M9TW3N9JPP3Q94TD2B0NKDMM
requires: []
touches:
  - Assets/_Project/Core/Combat/AxeTargeting.cs
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs
  - Assets/_Project/Core/Combat/HurlSystem.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterBalanceTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterBalanceTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Core/Combat/AxeTargeting.cs
  - Assets/_Project/Core/Combat/AxeSystem.cs
  - Assets/_Project/Core/Combat/AxeHitResolver.cs
  - Assets/_Project/Core/Combat/HurlSystem.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterBalanceTests.cs
  - Assets/_Project/Tests/Game/Content/AxeMasterBalanceTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-24
  - FR-12
  - FR-17
builds:
  - arena
  - boss_encounter
  - arena_combat
  - encounter_progress
evidence: []
---

# Calibrate Axe Master against ordinary throws and Packleader

## Goal
Deliver the FR-24 balance comparison and correct demonstrated combat losses within FR-12 and FR-17. Establish whether the full Axe Master build offers useful offensive gains in crowds and boss openings while preserving the need to reposition.

## Scope
Use the existing Soulvail campaign game (`android_game`) frame inherited through t30. Keep its landscape arena, safe-area HUD, encounter cues and input arrangement.

- **Campaign arena (`arena`)** — Dodge threats, stop to throw an ordinary pair, move to redirect its return and use cover to change the turn point. Mark guides the original Hound, while Wild Swap exchanges positions or assists a fallen companion and grants protection. The top-down camera follows Beastmaster across the arena. Keep the central fighting space open, with the movement stick lower left and skills lower right. Tap an enemy to focus. Cyan-edged axes leave short trails, with a spinning pause at Long Arc's turn and a heavier silhouette for Splitter.
- **Boss encounter (`boss_encounter`)** — Recognize protected phases and dodge attacks while exploiting damage windows. Compare the path's reach, returning hits and burst against resistant targets without losing the need to reposition. Retain the arena and skill arc with the boss health band above the fight. Keep hostile ground warnings and phase cues visible through friendly trails. The Hound's health remains readable. Use the existing encounter layouts, including Jungle's Gravemaw at stage 25 and Apex at stage 30.

Follow `owner_campaign_review`, `editor_full_build` and the combat portion of `finish_and_replay`. Enter the arena through Play or Test Start, choose a build, compare throws across distances and cover, fight the boss, then follow the gate into a crowd stage or finish the campaign. Preserve Movement, targeting and automatic attacks (`arena_combat`) and Waves, bosses and stage exits (`encounter_progress`).

Build deterministic comparison cases in AxeMasterBalanceTests. Use actual authored values, fixed seeds, identical target layouts, equal levels and equivalent point investment for the two specializations. Include an ordinary Beastmaster reference and isolate the incremental effects of Swift Hands, Long Arc ranks 1–4, Splitter, Rhythm and Storm. Compare a complete Axe Master against a complete Packleader including the latter's animal damage. Separate ordinary-pair measurements from total build performance.

Measure short-range encounters, the old 8 m boundary, targets in the extended 9–10 m band, a cover interception, clustered light enemies, a resistant target and a boss with protected and exposed phases. Capture actual launches, outbound/hover/return hits, per-source damage, kills, elapsed active time and encounter completion or damage during comparable windows. Include a moving-return case and an interrupted target. Use bounded deterministic scenarios that fit the local acceptance budget.

Correct only measured defects in target selection, spread, phase stepping, hit accounting, damage attribution or Hurl overlap using the assigned Core files. Preserve the documented rank values, base damage, standing launch, three distinct enemies per pass, simultaneous heavy pair, cover return, both-axes requirement, fixed 0.3/0.5 s hover, 0.5 s automatic cast spacing and defensive windows. Storm doubles the otherwise applicable speeds while both returns still govern relaunch. Hurl remains independent with four spin hits and one eligible return hit. Retain the Hound's targeting, Mark and light-only displacement rules.

Do not invent a required DPS ratio, shorten the intentional hover trade-off, rebalance Packleader, change enemy data, alter rank assets or grant extra attacks to force parity. Distinguish expected positional trade-offs from lost hits or broken progression. If the fixed design constrains an observed comparison, record the evidence and limitation in the task report.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10 with System.Numerics, AxeSystem, PlayerCombat, SkillRunner and PetSystem, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity AI Navigation 2.0.14, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Retain the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/CoreCombat.md` §§3–6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§3, 11 and 14–15, and `Docs/GameDesign.md` §§5, 7, 9, 12 and 16. The approved returning-axe behavior governs the weapon-specific firing rule. Preserve “Core decides every outcome.” Use XZ geometry and the existing Unity cover facts. Keep hot paths allocation-free.

## Acceptance
Run the focused balance fixture. Assert mechanical boundaries and reproducible comparisons, including a positive extended-range opportunity, correct hover gains at the turn and improved applicable flight speed under Storm. Confirm that bosses retain protected phases, placement still matters and neither overlapping hits nor movement produce duplicate credit or extra pairs. Supply a compact comparison table in the TaskReport with setup, measured results, any corrections and remaining design trade-offs. Every gameplay correction must have a regression case.

## Hints
Use t30's `Assets/_Project/Data/Paths/AxeMaster.asset`, `Data/Paths/Packleader.asset` and `Data/Characters/Beastmaster.asset`, t37's `Game/Views/HurlView.cs` and `AxeViews.cs`, and t38's `Game/Views/AxeSpinView.cs` and `AxeView.cs`, relative to `Assets/_Project/`. Compare visual cues against actual simulation timing without editing the presentation layer. Follow `Tests/Core/Combat/AxePairTests.cs` and `Tests/Game/Content/CampaignProgressionTests.cs` for real session setup and bounded ticks. Use the pinned Editor mapped in onboarding on the unlocked working copy or the equivalent TestRunnerApi filter in its open Editor. Preserve the existing audio cues and avoid adding telemetry.
