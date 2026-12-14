---
id: 01M9TW3N9JPP3Q94TD2B0NKDMJ
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 3
slug: first-active-free-pick-hint
title: Show the one-time Skills hint after free-pick learning
stage: mobile
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.FirstActiveHintTests -testResults
        Library/t36-editmode.xml -logFile Library/t36-editor.log
      timeoutSec: 480
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Game/Presentation/FirstActiveHint.cs
        Assets/_Project/Tests/Game/Presentation/FirstActiveHintTests.cs
      timeoutSec: 90
      expectExitCode: 0
  checks:
    - A first active learned from the star produces the hint only after
      returning to battle. A first active learned through Pause waits for
      Resume.
    - The hint can be dismissed without blocking gameplay, and a later rank,
      Continue or fresh run on the same profile cannot show it again.
    - Fresh NUnit results include both existing offer-driven and new free-pick
      scenarios.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKS
requires: []
touches:
  - Assets/_Project/Game/Presentation/FirstActiveHint.cs
  - Assets/_Project/Tests/Game/Presentation/FirstActiveHintTests.cs
resources: []
parallelSafe: true
estimate: s
filesHint:
  - Assets/_Project/Game/Presentation/FirstActiveHint.cs
  - Assets/_Project/Tests/Game/Presentation/FirstActiveHintTests.cs
needs: []
needsUserInput: false
preview: Learning a first active through the skill tree now reveals the brief
  Pause → Skills hint when combat resumes.
covers:
  - FR-13
  - FR-23
builds:
  - first_skill_hint
  - first_use_guidance
evidence: []
---

# Show the one-time Skills hint after free-pick learning

## Goal
Complete the first-use guidance for FR-13 and FR-23 when the first active is learned through the free-pick tree, including an Axe Master active learned before Pounce.

## Scope
Use the free-pick close behavior of t13's `Assets/_Project/Game/Presentation/TreeViewPresenter.cs` and the campaign frame inherited from t2. Work only in the existing hint component and its EditMode fixture. This task uses the generic active-learning sequence and can be completed independently of the final Axe Master catalog.

On **Soulvail campaign game** (`android_game`), complete **First active skill hint** (`first_skill_hint`). Teach the player where to switch casting modes when their first active is learned, including an Axe Master active learned before Pounce. A single brief callout beneath Pause points to Pause → Skills after returning to combat. It leaves controls usable, disappears on a tap or timeout and never repeats for the same profile.

The player enters the Beastmaster skill tree from the level star or Pause → View Tree, purchases their first active in Skill and rank details, and closes the tree. The star route returns to combat. The Pause route first returns to Pause, where the hint must wait until Resume. The player can then follow `control_actives` to Skills. Deliver **Contextual first-use guidance** (`first_use_guidance`) using the existing dismissible hint and profile history.

- Retain `NodeTaken` as the learning signal and use the existing pre-registration active count. Ignore passives, upgrades, later actives, restored purchases and profiles with `SeenFirstActiveHint`. Preserve an armed first purchase across multiple picks in the same visit.
- The current `LevelUpClosed` handler covers offers but the free-pick path bypasses that event. Extend the existing component to detect the actual return to a running, unobstructed battle through run-scoped `RunPause` and session state. Carry the armed state through a Menu → Tree → Menu handoff. Never spend the flag beneath a modal or during the transient pause handoff. Preserve the existing offer-driven route and avoid a second notification if both paths are observed.
- Use one guarded show path. Recheck the profile before display, persist `WithSeenFirstActiveHint(true)` through `ProfileStore` exactly once on display and resolve `ui.hint.firstActive` with the existing localizer. Preserve the authored unscaled dwell, four-second fallback, opening-tap protection, tap dismissal and non-interactive CanvasGroup. Leave movement, skill input, focus and Pause usable.
- Retire pending work when the component or session ends, dispose subscriptions and avoid static state or retained references to an old run. Do not change the tree, profile version, menu, tutorial flow or save schema.

## Directives
Use Unity 6.3 (6000.3.23f1), Soulvail.Core in pure C# 10, VContainer 1.19.0 + Soulvail.Core RunSession + RunScope + DomainEventHub, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0 + TextMeshPro, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8, and NUnit through Unity Test Framework 1.6.0. Work in the Existing single Unity project with Git base branch main.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md` §6.3, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§7, 8 and 10, and `Docs/GameDesign.md` §§5 and 13. `Docs/CoreCombat.md` says “When a level-up grants your first-ever active skill, show a one-time hint pointing at the Skills screen. Once. Never again.” Follow `.amh/blueprint/blueprint.md` for the free-pick journey and existing landscape placement. Keep gameplay time separate from the hint's cosmetic dwell.

## Acceptance
Extend and run `FirstActiveHintTests`, preserving the existing offer, saved-history, dismissal and teardown checks. Add a real free-pick purchase without `LevelUpClosed`, a tree opened over Pause, multiple purchases before close, a profile already marked seen, a resumed run with owned actives, and an interrupted visit that never reaches combat. Verify one save on display, none on arming or dismissal, the existing localized line and no blocked raycasts. Run the targeted whitespace check.

## Hints
Read `Assets/_Project/Core/Progression/LevelUpFlow.cs`, `Game/Composition/RunPause.cs`, `Game/Presentation/PausePresenter.cs`, and t13's `TreeViewPresenter.OpenHoldingPause` and `Close`. `RunInstaller` already registers the pause service and `RunScope` injects the hint. Preserve existing direct fixture construction when adding the dependency. In `FirstActiveHintTests`, adapt the real session and `InMemorySaveStore` fixture to a free-pick mode, with an active as its first learned node. Use `Tick` to exercise the post-close visibility check without relying on Editor wall time. Use the mapped local Editor executable and verify fresh XML.
