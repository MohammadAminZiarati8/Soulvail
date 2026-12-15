---
id: 01M9TW3N9JPP3Q94TD2B0NKDMY
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDMQ
index: 6
slug: review-axe-master-in-editor
title: Review normal progression and the full build in Unity Editor
stage: test
acceptance:
  commands:
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter
        AxeMasterProgressionTests -testResults
        Logs/AxeMasterReviewProgression.xml -logFile
        Logs/AxeMasterReviewProgression.log'
      timeoutSec: 210
      expectExitCode: 0
    - run: '& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com"
        -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter
        AxeMasterCheckpointTests -testResults Logs/AxeMasterReviewCheckpoint.xml
        -logFile Logs/AxeMasterReviewCheckpoint.log'
      timeoutSec: 380
      expectExitCode: 0
  checks:
    - Both pinned Editor commands discover their intended fixtures and produce
      fresh passing XML results. Record actual counts and investigate
      discrepancies from the earlier 27 progression and four checkpoint passes.
    - Docs/plan/AxeMasterReview.md records ordinary level-11 progression, the
      compact Pseudo observations and both stage-25 builds, including actual
      gameplay observations and evidence for all twenty ranks.
    - The walkthrough covers six skills, combat readability, controls, safe
      areas, localization, pause, bosses, stage-26 Continue, rewards and replay,
      identifying direct observations and any remaining gaps.
    - The report separates baseline failures, new regressions, automated
      evidence and unexecuted checks, includes measured balance and performance
      evidence, and documents the intermittent Test Start finding.
    - The interrupted Pseudo session and subsequent review sessions have
      verified save restoration, with original file hashes or recorded absence
      accounted for and no outstanding review shelter.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKH
  - 01M9TW3N9JPP3Q94TD2B0NKDKW
  - 01M9TW3N9JPP3Q94TD2B0NKDKX
  - 01M9TW3N9JPP3Q94TD2B0NKDMC
  - 01M9TW3N9JPP3Q94TD2B0NKDMD
  - 01M9TW3N9JPP3Q94TD2B0NKDMN
  - 01M9TW3N9JPP3Q94TD2B0NKDMP
  - 01M9TW3N9JPP3Q94TD2B0NKDMT
  - 01M9TW3N9JPP3Q94TD2B0NKDMV
  - 01M9TW3N9JPP3Q94TD2B0NKDMX
requires: []
touches:
  - Docs/plan/AxeMasterReview.md
resources:
  - unity:playmode
  - unity:saves
  - unity:profiler
parallelSafe: true
estimate: m
filesHint:
  - Docs/plan/AxeMasterReview.md
needs: []
needsUserInput: false
evidence: []
---

# Review normal progression and the full build in Unity Editor

## Goal
Complete the local gameplay review of FR-1 through FR-24 in `Docs/plan/AxeMasterReview.md`. Retain verified observations from the previous attempt and finish outstanding checks.

## Scope
Follow the approved `editor_normal_review`, `owner_campaign_review`, `editor_full_build`, `checkpoint_return` and `finish_and_replay` paths on the existing `unity_review` and `android_game` surfaces. The review record is the sole deliverable. Do not change runtime code, assets, tests, packages or settings, or add repository helper scripts.

### Recover and protect saves first
Before any Play Mode session or checkpoint fixture, ensure the interrupted session has stopped. Inspect the previous evidence and `profile.json`, `run.json` and `PlayModeShelter` under `Application.persistentDataPath`. Use existing `SaveShelter.Cleanup()` recovery for an outstanding shelter, respecting saved files and `.absent` markers. Compare restored files against original pre-review hashes where available. Never adopt an unverified test profile as the original or overwrite ambiguous saves. Record missing evidence or unresolved mismatches.

Protect each new gameplay session with the existing save shelter and restore it on exit, including failure. Never nest shelters. The checkpoint fixture owns its own shelter. Verify original file presence and hashes after each session and the final fixture. Reserve time for cleanup and the TaskReport.

### Consolidate evidence
Read the retained review, previous attempt report and focused dependency evidence. Record revision, Editor version, test modes, totals and failing or inconclusive names. Separate onboarding issues in `.amh/progress.md` from new findings. The earlier attempt reported 27 progression and four checkpoint passes with the pinned Editor. Run both corrected acceptance commands and inspect fresh XML and logs. Reuse substantiated observations on unchanged code. Repeat missing, inconclusive or invalidated checks.

### Review ordinary play
From `Assets/_Project/Scenes/Boot.unity`, use Play with an isolated eligible profile. Cover Heroes, Places, Beastmaster, the Hound, paired throws, pointer movement, focus, WASD, Space and Wild Swap. Verify ordinary XP progression, locked level-10 preview, free level-11 choice with an incomplete base tree, and earned-point Long Arc and Hurl purchases. Incorporate the compact Pseudo session's verified preview, free choice with zero base purchases, purchases and supported pointer observations. Check the first-active hint when eligible, Auto, tap, hold, Pause, Skills, View Tree return behavior, near and distant throws, cover, cyan appearance and absence of extra animals.

### Review the complete build
Cover Test start (dev) at stage 25 for Jungle and Sunscar. Verify level 30, 29 unspent points, free choice, nine base purchases, all twenty ordered ranks and final balance. Inspect four learned actives, passive icons, current and next values and trigger text. Exercise Long Arc, Hurl, Splitter, Battle Rhythm, Whirling Axes and Axe Storm, including overlaps with Pounce, Swift Hands, Mark and moving returns. Check heavy pairs, hovering, great axe, moving spin, accelerated throws, Hound health, status timers, boss warnings and both bosses' defensive and damage windows.

Prioritize outstanding direct observations of the stage-25 gate, stage-26 arrival, Quit and Continue, victory, landscape rotation, audio and continuous readability during overlapping effects. Check casting modes, pause timing, retained permanent build and appearance, cleared interrupted attacks, defeat, rewards, Home and fresh replay. Compare subsequent crowd combat with equivalently funded Packleader using existing balance evidence. Inspect both landscape orientations, short Game view sizes, English and Pseudo layouts, safe areas and pointer accessibility. Distinguish Editor simulation from physical device observations.

If Test Start stalls after a scene transition, capture the sequence and Console evidence and retry from fresh Boot. Document reproducibility and impact without repairing unrelated files. Bound retries to preserve cleanup and reporting time.

### Record the outcome
Maintain a concise scenario table with setup, expected behavior, observed result and evidence. Include measured balance and profiler observations, save restoration and defect reproduction steps. Distinguish previous and new gameplay observations, automated coverage, baseline issues, regressions and unexecuted checks. Cite focused fixtures. Never represent automated Continue or victory as direct gameplay observations or assign checks to the owner.

## Directives
Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, Soulvail TestStartPanel, Soulvail.Core in pure C# 10, VContainer 1.19.0, Unity ScriptableObject, Unity Universal Render Pipeline 17.3.0, Unity Physics 3D, Unity Input System 1.20.0, Unity UI (uGUI) 2.0.0, Unity Audio, Soulvail TableLocalizer, Soulvail LocalJsonSaveStore, NUnit through Unity Test Framework 1.6.0 and Unity Profiler. Retain the Existing single Unity project with Git base branch main.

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
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.5–3.7, `Docs/CoreCombat.md`, `Docs/Invariants.md` §§18.1–18.5, `Docs/Architecture.md` §§10 and 15, and `Docs/GameDesign.md` §§5, 7, 9, 11 and 16. Apply `.amh/rules.md` R1–R9, approved landscape and main-base decisions, and `.amh/blueprint/blueprint.md`. Never claim a pass you did not see.

## Acceptance
Run both pinned Editor commands on the unlocked task copy. Confirm fresh XML, fixture discovery, totals and Console findings. Cover both gameplay routes, distinguish evidence sources, identify unresolved observations and verify final save restoration. Report any inability to establish restoration. Keep the report as the only repository change.

## Hints
Use dependency fixtures for their evidence. `BeastmasterEntryTests` covers entry, `AxePassiveCombinationTests` returning combat, `RankedTreeLayoutTests` sizing, `AxeMasterProgressionTests` gates and ranks, `AxeMasterCombatTests` and `AxeMasterDefenceTests` combinations, `AxeMasterPauseTests` controls, `AxeMasterVisualTests` visual lifecycle, `AxeMasterSaveCompatibilityTests` and roster/reward cases compatibility, `AxeMasterCheckpointTests` and `AxeMasterCampaignDriver` continuation and terminal journeys, and `AxeMasterAllocationTests` and `AxeMasterPoolStressTests` performance. Consult `Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs` for recovery. Use existing local Editor tooling. PATH selects the management CLI, so invoke pinned `Unity.com` exactly as specified.


## Report — attempt 1 (2026-12-15T09:55:26.076Z)

- Outcome: blocked — its plan needs a change: Replace bare Unity in both acceptance commands with & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com". Keep the existing arguments, output paths and timeouts.
- Sessions: `01a2790b-a51b-7b30-86b1-62fcda389364` · cost $6.3544 (list price)
- Reported status: failed
- Summary: Recorded the Unity Editor review in Docs/plan/AxeMasterReview.md. With Unity 6000.3.23f1, all 27 progression tests and all 4 checkpoint tests passed. The separate Game view sessions reached level 11 through ordinary Jungle play, inspected all 20 ranks in both stage-25 builds, and observed both bosses, casting controls, Storm pause timing, defeat rewards and Home. The compact Pseudo pass also verified the locked level-10 preview, free level-11 choice with zero base purchases, and Hurl and Long Arc purchases. The report distinguishes live observations from automated Continue, victory, balance and performance evidence. Both original save hashes matched after the checkpoint fixture and the first gameplay session. The interruption left restoration after the final Pseudo pass unverified.
- Changed files: `Docs/plan/AxeMasterReview.md`
- Commands run: `Pinned Unity 6000.3.23f1 Unity.com -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterProgressionTests -testResults Logs/AxeMasterReviewProgression.xml -logFile Logs/AxeMasterReviewProgression.log`, `Pinned Unity 6000.3.23f1 Unity.com -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterReviewCheckpoint.xml -logFile Logs/AxeMasterReviewCheckpoint.log`, `Ran both acceptance commands with bare Unity to confirm default PATH resolution`, `Used Unity Pipeline and the local Unity relay for Boot, Play Mode, Game view captures and Console inspection`, `git diff --check`
- Tests: 31 passed, 0 failed, 0 skipped
- Commit message: docs: record Axe Master Unity Editor review
- Follow-up: Verify final Pseudo-session save restoration and record its level-10, level-11 and pointer observations in the review file.
- Follow-up: Investigate the intermittent Test Start stall after a scene transition. The Run scene loaded without initialized gameplay on the first Sunscar attempt, and a fresh Boot retry worked.
- Follow-up: Complete direct gameplay checks for the stage-26 gate and Continue, victory, device rotation, audio and continuous readability during overlapping effects.
- Blocker: The supplied acceptance commands select the management CLI. Both commands passed with the pinned Editor executable.
- Blocker: The session interruption prevented final verification of the last gameplay pass and its save restoration.
- Failed before any change: Both bare Unity -batchmode acceptance commands exited 2 before fixture discovery because PATH resolves to the Unity management CLI.
- Guard warned: Write — Logs/axe-review-relay.cjs is outside the task's touches (Docs/plan/AxeMasterReview.md)
- Guard warned: Write — Logs/axe-review-session.ps1 is outside the task's touches (Docs/plan/AxeMasterReview.md)
- Guard warned: Edit — Logs/axe-review-session.ps1 is outside the task's touches (Docs/plan/AxeMasterReview.md)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9tw3n9jpp3q94td2b0nkdmy.
- Merged phase/01-scaffold into task/01m9tw3n9jpp3q94td2b0nkdmy for dependency 01M9TW3N9JPP3Q94TD2B0NKDKH.
- Merged phase/02-returning-axes-and-tree into task/01m9tw3n9jpp3q94td2b0nkdmy for dependency 01M9TW3N9JPP3Q94TD2B0NKDKW.
- Merged phase/03-playable-axe-master into task/01m9tw3n9jpp3q94td2b0nkdmy for dependency 01M9TW3N9JPP3Q94TD2B0NKDMC.
- Merged phase/04-battle-controls-and-feedback into task/01m9tw3n9jpp3q94td2b0nkdmy for dependency 01M9TW3N9JPP3Q94TD2B0NKDMN.
- Context pack: ~10041 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- The TaskReport was missing or invalid: the session returned no TaskReport (reached the maximum number of turns (150)).

## Report — attempt 1 (2026-12-15T10:20:40.181Z)

- Outcome: done — verified
- Sessions: `01a27924-8cb8-7ac0-8089-2435a37338e1` · cost $2.2635 (list price)
- Reported status: done
- Summary: Completed the Axe Master Editor review record. It covers ordinary level-11 progression, the compact Pseudo walkthrough, and all 20 ranks in both stage-25 builds. Fresh Unity 6000.3.23f1 results show 27 progression passes and four checkpoint passes. The live review observed Sunscar’s stage-26 gate, Quit and Continue, simulated rotation in both landscape directions, and victory rewards and replay after an assisted Apex clear. The report distinguishes assisted clears from ordinary combat and records the intermittent Test Start stall, inconclusive pointer probes, and remaining gaps in audible playback, physical Android behavior and continuous combat readability. Both original save files matched the recovered SHA-256 hashes after the fixtures and gameplay sessions. The Editor is stopped and no save shelter remains.
- Changed files: `Docs/plan/AxeMasterReview.md`
- Commands run: `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterProgressionTests -testResults Logs/AxeMasterReviewProgression.xml -logFile Logs/AxeMasterReviewProgression.log`, `& "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterReviewCheckpoint.xml -logFile Logs/AxeMasterReviewCheckpoint.log`, `Unity Pipeline and local Unity relay for Play Mode, SaveShelter recovery, Game view, and Device Simulator`, `Get-FileHash for profile.json and run.json before and after the protected runs`, `git diff --check`, `git diff --no-index --check -- /dev/null Docs/plan/AxeMasterReview.md`
- Tests: 31 passed, 0 failed, 0 skipped
- Commit message: docs: complete Axe Master Unity Editor review
- Follow-up: Investigate the intermittent Sunscar Test Start stall after returning Home and verify the two missed pointer targets.
- Follow-up: Verify an unassisted final-stage victory, audible cues, continuous overlap readability, and physical Android touch and rotation.
- Verification round 0: passed
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter AxeMasterProgressionTests -testResults Logs/AxeMasterReviewProgression.xml -logFile Logs/AxeMasterReviewProgression.log (exit 0, 20.8 s)
  - ✓ & "C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.com" -batchmode -projectPath . -runTests -testPlatform PlayMode -testFilter AxeMasterCheckpointTests -testResults Logs/AxeMasterReviewCheckpoint.xml -logFile Logs/AxeMasterReviewCheckpoint.log (exit 0, 75.0 s)
- Reusing the worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 on task/01m9tw3n9jpp3q94td2b0nkdmy.
- Context pack: ~11583 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules, claude_md); convention files inlined: 0, by path: 18.
- Commit `59b58e8f0a06` on `phase/05-checkpoint-and-gameplay-review`: docs: complete Axe Master Unity Editor review.
