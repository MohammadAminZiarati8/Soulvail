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
