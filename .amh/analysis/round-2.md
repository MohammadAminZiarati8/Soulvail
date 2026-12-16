# Analysis of Soulvail — round 2

_Written by Auto Meta Harness from the session's structured output._

## Summary

Unity game development workspace cleanup for Soulvail. This round covers a one-time reduction in disk usage under C:\Programing\Projects\Soulvail\Soulvail-wt. Historical records identify six worktrees, but their current contents and sizes remain unverified. The requirements are recorded in .amh/analysis/round-1.md. The target directory is outside this interview's permitted read scope. No inventory or deletion has taken place.

## Personas

- **Project owner and developer** — Wants to reclaim disk space while preserving the game, development history and unfinished work. Approves specific removals after reviewing their consequences.

## Functional requirements

- **FR-1** (must) Limit cleanup scope — Inspect only the specified Soulvail-wt directory and its descendants for cleanup. Preserve the root, active checkout and unrelated paths. Do not follow links outside the authorized boundary. Report inaccessible or unverifiable locations without modifying them.
- **FR-2** (must) Account for disk usage — Expected of the kind: Provide a read-only inventory showing total disk usage, top-level entries ordered by size and the largest contributors. Identify inaccessible or unmeasured areas separately.
- **FR-3** (must) Identify disposable artifacts — Require positive evidence that each proposed artifact is generated, unused, reproducible from retained inputs and free of unique data. Explain regeneration costs. Size, age, directory names and Git ignore status alone are insufficient.
- **FR-4** (must) Verify obsolete worktrees — Consider whole worktrees only when verified obsolete, inactive, unlocked and free of unique work. Confirm independent preservation of commits, including detached history, and inspect staged, unstaged, untracked and ignored contents. Retain worktrees whose Git registration cannot be safely handled within authorized access.
- **FR-5** (must) Protect project data — Preserve the active checkout, branches, unique commits, source, assets, metadata, packages, settings, saves, backups, unique test evidence and project records including .amh. Never discard changes, force removal, delete branches or perform repository-wide pruning.
- **FR-6** (must) Obtain specific cleanup approval — Expected of the kind: Present exact candidate paths, sizes, reasons, consequences and a non-overlapping estimate of recoverable space. Explain significant exclusions. Require explicit owner approval of the listed removals before deletion. Report when nothing qualifies.
- **FR-7** (must) Honor the approved removal list — Expected of the kind: Recheck each candidate's identity, location, activity and safety immediately before removal. Remove only approved items that still qualify. Skip and explain changed or unsafe candidates.
- **FR-8** (must) Verify and report cleanup results — Expected of the kind: Confirm actual removals and retained checkout integrity. Report removed, skipped and failed paths, comparable before-and-after measurements and measured reclaimed space. Distinguish directory size reduction from changes in available disk space.

## Non-functional requirements

- **Safety** — Inspection and approval leave the target unchanged. Incomplete verification excludes the affected item. Partial failures must preserve unrelated data and worktrees.
- **Measurement accuracy** — Use consistent units and measurement boundaries. Distinguish logical size from allocated disk space, avoid double-counting linked or nested files and disclose unreliable measurements.
- **Privacy** — Keep project data local. No external service, account or deployment is required.
- **Communication** — Present the cleanup proposal and results in plain Persian while preserving exact filesystem paths.

## Contradictions

- none

## Risks

- Previously idle worktrees may be reused between inspection and deletion.
- Ignored or untracked directories may contain unique local changes, backups or verification evidence.
- A clean worktree may still contain commits that are not preserved elsewhere.
- Removing generated Unity data can require substantial reimport and compilation time.
- Filesystem links and concurrent disk activity can distort estimated and measured savings.
- Repository-only access prevents a live inventory during this interview. Additional repository lookups were also declined, and no removal candidate has been verified.

## Assumptions

- The request concerns a one-time cleanup of unused material within the named directory. It does not introduce gameplay changes or a recurring cleanup utility.
- The owner's latest branch instruction establishes main as the sole baseline.
- The existing Axe Master implementation and approved product profile remain unchanged.
- The previous project records establish historical use of lane-1 through lane-6. Their present existence, activity and size require live verification.
- The inventory requires an authorized execution context with access to the sibling directory. Approval of these requirements does not authorize deletion.
- The requested December 14 archive history files were absent. The available December 15 archive and task reports supplied historical evidence.

## Glossary

- **Worktree** — A separate Git checkout with its own working files and shared repository history.
- **Lane** — A workspace used by Auto Meta Harness for development tasks and potentially reused.
- **Reclaimed space** — Disk capacity actually made available through removal, distinct from estimated candidate sizes.

## Questions

No open questions.
