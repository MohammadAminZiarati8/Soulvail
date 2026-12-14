---
id: 01M9TW3N9JPP3Q94TD2B0NKDMN
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDME
index: 6
slug: verify-controls-and-pause
title: Verify the arc, Skills, hint and pause together
stage: test
acceptance:
  commands:
    - run: Unity -batchmode -projectPath . -runTests -testPlatform EditMode
        -assemblyNames Soulvail.Tests.Game -testFilter
        Soulvail.Tests.Game.Presentation.AxeMasterControlTests -testResults
        Library/t39-editmode.xml -logFile Library/t39-editmode.log
      timeoutSec: 255
      expectExitCode: 0
    - run: Unity -batchmode -projectPath . -runTests -testPlatform PlayMode
        -assemblyNames Soulvail.Tests.PlayMode -testFilter
        Soulvail.Tests.PlayMode.AxeMasterPauseTests -testResults
        Library/t39-playmode.xml -logFile Library/t39-playmode.log
      timeoutSec: 285
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs
        Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - The two fresh test reports contain executed EditMode and PlayMode cases
      with no new failures or unexpected Console errors.
    - Full-build controls work while moving. Arc and Skills settings agree
      immediately, and no held gesture leaks through a modal.
    - Pause freezes the measured gameplay readings through Skills and View Tree,
      and only Resume restarts the encounter from the captured state.
    - The original local profile and run files, including their prior absence
      where applicable, are restored after PlayMode cleanup.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDMF
  - 01M9TW3N9JPP3Q94TD2B0NKDMG
  - 01M9TW3N9JPP3Q94TD2B0NKDMH
  - 01M9TW3N9JPP3Q94TD2B0NKDMJ
requires: []
touches:
  - Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs
  - Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs.meta
resources:
  - unity:playmode
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs
  - Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs.meta
  - Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs
  - Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs.meta
needs: []
needsUserInput: false
evidence: []
---

# Verify the arc, Skills, hint and pause together

## Goal
Establish focused cross-component NUnit coverage of the completed Axe Master controls and paused gameplay. Verify FR-2, FR-9, FR-11, FR-13, FR-15, FR-19 and FR-23 through existing production interfaces without adding new gameplay or changing product UI.

## Scope
Create `Assets/_Project/Tests/Game/Presentation/AxeMasterControlTests.cs` and `Assets/_Project/Tests/PlayMode/AxeMasterPauseTests.cs` with their Unity metadata. Use these dependency outputs together.

- t33's `Game/Presentation/SkillArc.cs`, `SkillArcButton.cs`, `HudLayout.cs` and `Game/Adapters/SkillArcInput.cs` provide real gesture handling and command-phase dispatch.
- t34's `Game/Presentation/StatusRow.cs` and `Data/StatusIconBook.asset` provide actual duration and stack indicators.
- t35's `Game/Presentation/SkillsPresenter.cs`, `PausePresenter.cs`, `Game/Controls/SkillRow.cs` and `Prefabs/UI/Skills.prefab` provide the modal and individual switches.
- t36's `Game/Presentation/FirstActiveHint.cs` supplies visibility, dismissal and persistent hint behavior. Paths above are relative to `Assets/_Project/`.

Follow the campaign `control_actives` and `owner_campaign_review` paths in `.amh/blueprint/blueprint.md`. Exercise a real selected Beastmaster and installed Axe Master catalog using a deterministic funded run. Include a separate partial build in which Hurl is learned before Pounce. Reuse existing test helpers and setup patterns. Limit PlayMode to interactions requiring the integrated frame loop, real pause ownership or live input.

### EditMode

- Use actual root IDs and rank assets with the HUD, Skills and tree prefabs. Verify the level-gated, partially learned and complete builds. Check one circle per active, non-interactive passives, movement accessibility, four owned list rows and all 20 ranks without duplicate switches. Validate meaningful localized labels, thresholds and effective cooldowns in English and Pseudo.
- Simulate pointer down/up, hold below and at the existing threshold, sustained hold, pointer exit, wrong-pointer up, disable and cancellation while opening Pause. Assert command counts and emitted skill IDs. No cast may escape a consumed hold or reappear after cancelling. Preserve independent movement and focus behavior and the existing haptics preference.
- Exercise ready taps in Auto and Manual below the automatic count where the skill remains usable. Check automatic suppression in Manual, refusal while locked or cooling, retained cooldown after rank and mode changes, and independent casting with Pounce. Observe mode changes both from the arc to Skills and from Skills to the arc. Check alternate acquisition order and repeated open/close cycles.
- Exercise first-active history using an in-memory profile, including a first free-pick Hurl, later Pounce, further ranks, resumed ownership and an already-seen profile. Verify the star route, Menu → View Tree route, no hidden flag consumption and exactly one visible hint with tap and timeout dismissal.

### PlayMode

- Exercise the actual Menu pause, Skills and View Tree through the existing scene or run composition and UI callbacks. Verify each child closes to Pause and Resume returns to battle. A tree opened through the star returns directly to battle.
- Capture simulated time, remaining cooldowns, ordinary axe positions/hover, Hurl spin or return, Whirling Axes phase, Rhythm stacks and Storm remaining time where active. Use separate legal scenarios for mutually exclusive phases. Advance several rendered frames while paused and inspect the same values through Skills and View Tree. Verify zero simulated advancement, no duplicate hits, no unintended commands and correct continuation after Resume.
- Check the localized UI with representative landscape safe areas and the existing input path. Use the public presentation state or the fixtures' existing inspection conventions. Do not add a production debug surface or expand assembly references.
- Protect local `profile.json` and `run.json` with the existing `SaveShelter` prebuild/postbuild pair. Keep fixtures deterministic, restore any modified time, frame-rate, locale and input state, dispose scopes, unload created scenes and clean up GameObjects even on failure. Serialize PlayMode access through the shared resource.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel, Soulvail.Core in pure C# 10 + SkillRunner, VContainer 1.19.0, Unity ScriptableObject, Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers, Unity UI (uGUI) 2.0.0 + TextMeshPro, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, and NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review. Work in the Existing single Unity project with Git base branch main.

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
Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md` §§3 and 6, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§4, 7, 8 and 15 and `Docs/GameDesign.md` §§5 and 16. Preserve the current landscape free-pick journey and single pause holder. Use run commands, snapshots and public readings in tests. Avoid constructing mutable `RunState` or bypassing the frame order under test.

## Acceptance
Run only `AxeMasterControlTests` in EditMode and `AxeMasterPauseTests` in PlayMode followed by the focused format check. Require fresh nonempty XML for both, record counts and failing names and distinguish pre-existing issues recorded in `.amh/progress.md`. Confirm save restoration and clean teardown. Record visual or manual observations separately from automated assertions in the TaskReport.

## Hints
Use `Tests/Game/Presentation/SkillArcTests.cs`, `SkillsPresenterTests.cs`, `PausePresenterTests.cs`, `FirstActiveHintTests.cs`, `Tests/Game/Authoring/AxeMasterPathTests.cs`, `Tests/PlayMode/BootSmokeTests.cs` and `Tests/PlayMode/Support/SaveShelter.cs` as references under `Assets/_Project/`. Keep InputTestFixture and direct TMP assertions in the existing Game EditMode assembly. Use unscaled waits with bounded frame counts in PlayMode. Resolve `Unity` as the t1-mapped Editor binary against this task's worktree and never run the beta `unity command run_tests` route.
