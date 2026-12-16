# Soulvail — cleanup interview, round 1

## Existing product and workspace

Soulvail is a top-down action roguelite for Android developed in Unity. Players choose a hero and campaign, build skills during a run and resume from local checkpoints. The completed Axe Master specialization sits alongside Packleader for Beastmaster. The owner reviews the game locally in Unity Editor. The approved product profile and the game stay unchanged.

The prior task reports record the use of `lane-1` through `lane-6` under `C:\Programing\Projects\Soulvail\Soulvail-wt` as linked Git worktrees. The last project state records 55 completed tasks and no active lanes. An earlier Android build ran out of disk space. These records establish past use only. They do not establish which directories exist now, how much space they occupy or whether any are disposable.

The target is a sibling of the repository allowed for this interview. The earlier listing was rejected. No live inventory, removal proposal, deletion or space measurement has taken place. No directory is approved for removal.

## Summary

Unity game development workspace cleanup for Soulvail. The owner wants a one-time reduction in disk use under `C:\Programing\Projects\Soulvail\Soulvail-wt` alone. Identify what occupies space, justify each proposed removal, obtain approval for the specific list and report measured results. Keep all unique work and the active project intact.

## Persona

**Project owner and developer** needs disk space back, wants to see what would be lost or rebuilt, and decides which verified items may be removed.

## Functional requirements

| ID | Priority | Requirement | Description |
| --- | --- | --- | --- |
| FR-1 | must | Limit the scope | Inspect only the named directory and its descendants for cleanup. Preserve the root, active checkout and unrelated paths. Do not follow junctions or links outside the boundary. If the root cannot be verified or accessed, report the limitation and make no changes. |
| FR-2 | must | Account for disk use | Expected of the kind: Provide a read-only inventory with total disk use, top-level entries ordered by size and a breakdown of the largest contributors. Identify inaccessible or unmeasured areas and distinguish unknown sizes from zero. |
| FR-3 | must | Identify disposable artifacts | Require evidence that each proposed artifact is generated, unused, reproducible from retained inputs and free of unique data. Explain the cost of regenerating it. Size, age, a familiar folder name or Git ignore status alone never qualifies it. |
| FR-4 | must | Verify obsolete worktrees | A whole worktree qualifies only if it is an obsolete linked checkout, unused by the owner, harness, Editor or builds, unlocked and free of work in progress. Verify that its commits, including detached or worktree-only history, are preserved independently and its source and assets are recoverable. Check staged, unstaged, untracked and ignored contents. If verification or proper removal of its Git registration is outside authorized access, retain the worktree. |
| FR-5 | must | Protect project data | Preserve the active checkout, branches and history, source, assets and metadata, packages, settings, saves, backups, unique test evidence and project records including .amh. Never discard changes, force removal, delete branches or perform repository-wide pruning. Retain anything uncertain. |
| FR-6 | must | Obtain specific approval | Expected of the kind: Present exact candidate paths, sizes, reasons, consequences and a non-overlapping estimate of recoverable space. Explain significant exclusions. Remove nothing without explicit owner approval of the listed items. If none qualify, report that outcome. |
| FR-7 | must | Honor the approved list | Expected of the kind: Recheck identity, scope, activity and safety immediately before removal. Remove only approved items that still qualify. Skip and explain changes or failures. Approval never transfers to another item or a broader scope. |
| FR-8 | must | Verify and report results | Expected of the kind: Confirm actual removals and retained checkout integrity. Report paths removed, skipped or failed with reasons, comparable before and after readings and measured space reclaimed. Distinguish the target's size reduction from the change in free disk space. Disclose missing or unreliable readings. |

## Non-functional requirements

- **Safety.** Inspection and approval must leave the target unchanged. An incomplete check excludes the affected item. A partial failure must leave unrelated files and worktrees intact.
- **Measurement.** Use consistent units and measurement boundaries. Distinguish logical bytes from space on disk, avoid counting shared files or nested candidates twice and flag concurrent disk activity that could affect attribution.
- **Privacy and clarity.** Keep project data local. Use plain Persian for the owner's cleanup proposal and report, preserving exact paths. No external service, account or deployment is involved.

## Contradictions

No unresolved conflict. The owner's later instruction on December 14 supersedes the earlier dev baseline and specifies main alone. The older broad delegation concerned the game feature. The present cleanup requires approval of the actual removal list.

## Risks

- The harness can reuse a previously idle lane between inspection and deletion.
- Ignored folders may contain the only copy of a test result, backup or local change. A clean checkout can still point to a unique commit.
- Unity can incur a long reimport. Links and concurrent writes can distort projected savings.
- The sibling directory and linked worktree registration may require access unavailable in this interview. No inference from project history can substitute for live checks.

## Assumptions

- The owner's words “اگه چیزی هست ک دیگه نیاز نداری” limit this round to unused material. No new game feature, recurring cleanup tool, system-wide sweep or disk-space quota is requested.
- Main remains the sole baseline. The completed specialization and existing development workflow remain intact.
- The actual inventory requires a later authorized context with access to the named folder. Approval of requirements or silence never authorizes deletion.

## Glossary

- **Worktree** — a separate checkout with its own working files that shares Git history with the project.
- **Lane** — a workspace used by Auto Meta Harness for a task and potentially reused.
- **Reclaimed space** — disk capacity made available by removal, distinct from the estimated size of candidates.

## Research and evidence

- **Project history.** `.amh/requirements/requirements.typed.md`, `.amh/archive/2026-12-15-round-1/analysis/answers.md`, `requirements.final.md` and `progress.md` in that archive, `.amh/product-profile.json`, `.amh/plan.json` and `.amh/STATE.md` establish the existing game and completed work. There was no current answers file. The three requested history files were absent from `.amh/archive/2026-12-14-previous/`. A separate combined repository lookup was declined, so it supplied no evidence.
- **Local evidence.** The lane records in `.amh/tasks/` include `01M9WYZBWH2GA1WAQW7B7ED14W.md` and the files beginning `01M9TW3N9JPP3Q94TD2B0NKD` ending in `KK.md`, `KM.md`, `KN.md`, `KF.md` and `KV.md`. The report ending in `KC.md` records the failed build. `Tools/UnityChecks.cs` checks for an Editor lock in Temp and writes evidence under Logs/UnityChecks. Folder names cannot establish disposability.
- [Unity 6.3 project directories](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/default-directories) distinguishes generated data from project inputs and warns that recreating Library requires compilation and asset imports. No such directory has been observed in the target.
- [Git worktrees](https://git-scm.com/docs/git-worktree), [Git status](https://git-scm.com/docs/git-status) and [Git ancestry](https://git-scm.com/docs/git-merge-base) establish separate checks for registration, locks, ignored files and retained commits. Linked registrations can live outside the target. Leave the checkout intact if those checks or registration changes cannot be authorized.
- [Git cleanup preview](https://git-scm.com/docs/git-clean) and [Microsoft Sysinternals Disk Usage](https://learn.microsoft.com/en-us/sysinternals/downloads/du) provide reference behavior for a dry run and directory-level accounting. [Windows hard links and junctions](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) explain how several names can share storage and a directory can redirect elsewhere.

## Interview questions

None. The scope and preservation rules are settled. The owner can decide on removal only after seeing a live, itemized proposal.
