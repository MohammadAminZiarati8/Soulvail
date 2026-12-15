---
id: 01M9WWDV4JBYKXQC5B3X6NBER1
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 7
slug: fix-checks-verify-campaign-entry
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
  - 01M9TW3N9JPP3Q94TD2B0NKDKH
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

## Report — attempt 1 (2026-12-15T13:02:38.856Z)

- Outcome: done — verified
- Sessions: `01a279c7-0f86-7fc0-aa10-f247f940ca05` · cost $1.0387 (list price)
- Reported status: done
- Summary: All four acceptance checks passed on commit 8b65bb7f. Unity reported 8 EditMode passes and 18 PlayMode passes. The previously failing LockedHeroAndPlace_DoNotChangeTheCampaignPicks test passed in two complete PlayMode runs and once in isolation. The original failure could not be reproduced, and its assertion was absent from the harness report. No code, tests or timeouts were changed.
- Commands run: `dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests`, `dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests`, `dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs`, `git rev-parse --verify refs/heads/main`, `Unity.exe -batchmode -forgetProjectPath -projectPath . -runTests -testPlatform PlayMode -testFilter Soulvail.Tests.PlayMode.BeastmasterEntryTests.LockedHeroAndPlace_DoNotChangeTheCampaignPicks -testResults <fresh-results.xml> -logFile <fresh-editor.log>`
- Tests: 1 passed, 0 failed, 0 skipped
- Verification round 0: passed
  - ✓ dotnet run --file Tools/UnityChecks.cs -- EditMode CampaignProgressionTests (exit 0, 21.9 s)
  - ✓ dotnet run --file Tools/UnityChecks.cs -- PlayMode BootSmokeTests BeastmasterEntryTests SaveShelterTests (exit 0, 44.7 s)
  - ✓ dotnet format whitespace --folder --verify-no-changes --include Assets/_Project/Tests/PlayMode/BootSmokeTests.cs Assets/_Project/Tests/PlayMode/BeastmasterEntryTests.cs Assets/_Project/Tests/Game/Content/CampaignProgressionTests.cs (exit 0, 1.4 s)
  - ✓ git rev-parse --verify refs/heads/main (exit 0, 0.2 s)
- Switched the lane's worktree C:\Programing\Projects\Soulvail\Soulvail-wt\lane-1 to task/01m9wwdv4jbykxqc5b3x6nber1.
- Context pack: ~11817 tokens (trimmed: progress, progress, progress, progress, inline_budget, inline_budget, decisions, decisions, decisions, rules); convention files inlined: 0, by path: 18.
- No files changed: nothing to commit.
