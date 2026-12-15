---
id: 01M9WWRSEDS0Z7HRBJQH2Z65J6
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 8
slug: fix-checks-fix-checks-verify-campaign-entry
title: Fix the failed checks of phase/01-scaffold
stage: fix
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests
      timeoutSec: 220
      expectExitCode: 0
    - run: dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests
        BeastmasterEntryTests SaveShelterTests
      timeoutSec: 320
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/PlayMode/BootSmokeTests.cs
        Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs
        Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs
      timeoutSec: 45
      expectExitCode: 0
    - run: git rev-parse --verify refs/heads/main
      timeoutSec: 15
      expectExitCode: 0
  checks: []
dependsOn:
  - 01M9WWDV4JBYKXQC5B3X6NBER1
requires: []
touches:
  - .
resources: []
parallelSafe: false
serialReason: the failed checks may need a change anywhere in the repository
estimate: s
filesHint: []
needs: []
needsUserInput: false
---

## Goal

Make the checks of the pull request https://github.com/MohammadAminZiarati8/Soulvail/pull/208 (branch `phase/01-scaffold`) pass on this computer: the commands below failed when Auto Meta Harness ran them on the branch. Auto Meta Harness runs them again after this session.

## Context from Auto Meta Harness

Auto Meta Harness ran the checks of pull request https://github.com/MohammadAminZiarati8/Soulvail/pull/208 (branch `phase/01-scaffold`) on this computer at commit `8b65bb7f1f6d`: the acceptance commands of the phase's tasks. These failed:

- `dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests` (in `C:\Programing\Projects\Soulvail\Soulvail-wt\checks`): exit code 1, expected 0

```text
Project requires Unity 6000.3.23f1. Editor: C:\Program Files\Unity\Hub\Editor\6000.3.23f1\Editor\Unity.exe
Editor log: C:\Programing\Projects\Soulvail\Soulvail-wt\checks\Logs\UnityChecks\cc90a07ab521416c957281c2efe7b2a1\editor.log
NUnit XML: C:\Programing\Projects\Soulvail\Soulvail-wt\checks\Logs\UnityChecks\cc90a07ab521416c957281c2efe7b2a1\results.xml
Unity Editor exited with code 2.
NUnit: 17 passed, 1 failed, 0 inconclusive, 0 skipped.
Failed: Soulvail.Tests.PlayMode.BeastmasterEntryTests.LockedHeroAndPlace_DoNotChangeTheCampaignPicks
```
- `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs`: not run (an earlier command failed)
- `git rev-parse --verify refs/heads/main`: not run (an earlier command failed)

The fix task runs the failed commands, fixes the cause on the phase branch and runs them again; Auto Meta Harness checks the branch on this computer again after it.

## Steps

1. Run the failed commands in your working directory to reproduce each failure.
2. Fix the cause in the code or the configuration, never by weakening, skipping or deleting a check, and run the commands again until they pass.
3. Report what failed, why, and what you changed.

## Report — attempt 1 (2026-12-15T13:08:38.986Z)

- Outcome: done — verified
- Sessions: `01a279cc-7e31-77b3-ac41-cb3fa7cda949` · cost $1.4341 (list price)
- Reported status: done
- Summary: All four acceptance checks passed, with 8 EditMode and 18 PlayMode tests passing. The original locked-selection failure did not reproduce in either PlayMode run, so its underlying cause remains unconfirmed. Updated UnityChecks to report NUnit failure messages and stack traces, and verified that failed results still return exit code 1. Gameplay, assertions and time limits remain unchanged.
- Changed files: `Tools/UnityChecks.cs`
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs`, `git rev-parse --verify refs/heads/main`, `dotnet format whitespace --folder --verify-no-changes --include Tools/UnityChecks.cs`, `Verified the result reader against archived passing and failing NUnit XML using a temporary local .NET probe`, `git diff --check -- Tools/UnityChecks.cs`
- Tests: 18 passed, 0 failed, 0 skipped
- Commit message: fix(checks): include NUnit failure details in Unity reports
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests (exit 0, 21.8 s)
  - ✓ dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests (exit 0, 43.5 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs (exit 0, 1.4 s)
  - ✓ git rev-parse --verify refs/heads/main (exit 0, 0.2 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9wwrseds0z7hrbjqh2z65j6.
- Context pack: ~11899 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules); convention files inlined: 0, by path: 18.
- Commit `493ca0de74e9` on `phase/01-scaffold`: fix(checks): include NUnit failure details in Unity reports.
