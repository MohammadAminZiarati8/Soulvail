# Soulvail — final requirements

## Summary

Soulvail is a top-down action roguelite for Android. This round covers a one-time cleanup of the game developer's local workspace at `C:\Programing\Projects\Soulvail\Soulvail-wt`. The owner receives a disk usage inventory, an itemized proposal for approval and, after approved removals, a report of measured savings. The game, including the completed Axe Master specialization, stays unchanged.

## Users and roles

- **Project owner and developer** reviews what occupies space, what would need rebuilding and what must be kept. The owner can approve all, some or none of the proposed removals.
- **Auto Meta Harness** accounts for disk usage, verifies candidates, carries out only approved removals and reports the outcome.

## Functional requirements

### FR-1 — Limit cleanup to the named directory (must)

- Inspection for cleanup and removal are confined to `C:\Programing\Projects\Soulvail\Soulvail-wt` and its descendants. Preserve the directory itself, the active checkout and unrelated paths.
- Do not follow links, junctions or other redirects outside that boundary. Exclude and report paths whose identity or location cannot be verified.
- If the root is missing, inaccessible or unverifiable, report the limitation and make no changes. Do not substitute another directory.

### FR-2 — Account for disk usage (must)

Expected of the kind: Give the owner a read-only inventory that explains where the space goes.

- Show the measured total, list top-level entries from largest to smallest by disk usage and break down the largest entries enough to identify their main contributors.
- Identify inaccessible or unmeasured paths and the reason for each gap. Mark incomplete totals as partial and unknown sizes as unknown. Do not infer current contents from past task records.

### FR-3 — Identify disposable generated artifacts (must)

- For each proposed artifact, provide evidence that it is generated, no longer in use, free of unique data and reproducible from inputs that will remain after all proposed removals.
- Describe what would regenerate it and the likely cost, including any asset reimport or compilation. Retain the item if any required evidence is missing.
- Size, age, a familiar directory name or ignored status alone never qualifies an item.

### FR-4 — Verify obsolete worktrees (must)

- A whole worktree qualifies only if it is a confirmed obsolete linked checkout, unlocked and unused by the owner, Auto Meta Harness, the Editor and any build or test process.
- Check staged and unstaged changes, untracked files and ignored contents. Any unfinished work, unique data or unchecked contents disqualify the worktree.
- Verify that all commits, including detached and worktree-only history, remain independently preserved after the proposed cleanup. Confirm that the checkout's source, assets and metadata can be recovered from retained project data.
- Retain the worktree if its registration cannot be verified and safely removed within authorized scope. Removing a worktree must leave no stale registration and must preserve other checkouts and their registrations.

### FR-5 — Preserve project data and history (must)

- Preserve the active checkout, branches, commits, local changes, source, assets, metadata, packages, settings, saves, backups, unique test evidence and project records including `.amh`. A parent directory cannot qualify if removing it would lose any protected data.
- Keep uncertain items. Never discard changes, force removal, delete branches or prune the repository as a whole. The sole project baseline remains `main`.

### FR-6 — Obtain approval for specific removals (must)

Expected of the kind: Let the owner review the consequences and choose the exact items to remove.

- For each eligible item show its full path, measured size, evidence for removal and consequences. Give a combined estimate of recoverable space without counting overlapping or shared data twice. Explain why significant items were excluded.
- If nothing qualifies, report that outcome and remove nothing. Otherwise, wait for explicit owner approval of the listed items or an identified subset. Silence, earlier general permission and approval of this specification grant no deletion authority.

### FR-7 — Remove only approved items that still qualify (must)

Expected of the kind: Enforce the owner's selection against the current state of the workspace.

- Immediately before each removal, verify that the path, identity, contents, activity, scope and eligibility still match the approved proposal. Remove only items that pass every check.
- Skip and explain any changed, newly active, inaccessible or unsafe item. Record failures and any partial removal. Leave unapproved items intact. A replacement, additional item or broader scope requires a new proposal and approval.

### FR-8 — Verify results and report reclaimed space (must)

Expected of the kind: Give the owner a verifiable account of what changed and how much space became available.

- Confirm actual removals and the integrity of retained checkouts and registrations within authorized access. Report any verification gap. List removed, skipped, partially removed and failed paths, with reasons for exceptions.
- Show comparable readings immediately before and after execution. Report the reduction in the target's allocated size separately from the change in free space on its volume.
- State the measured space attributable to cleanup where reliable. Disclose missing readings, concurrent activity or other uncertainty. Never substitute the proposal estimate for a measured result.

## Non-functional requirements

- **Safety.** Inspection and approval leave the workspace unchanged. An incomplete check excludes the affected item. A partial failure must leave unrelated data and worktrees intact.
- **Measurement.** Use consistent units and boundaries. Distinguish logical file size from allocated space. Count shared storage once and exclude space still held by retained links from projected savings.
- **Privacy.** Keep project data and inspection results local.
- **Language.** Present the proposal and outcome in plain Persian, with right-to-left prose and exact, readable left-to-right paths and identifiers.

## Integrations and services

- **Local Windows filesystem.** The owner specified `C:\Programing\Projects\Soulvail\Soulvail-wt`. The interview used [Microsoft Disk Usage](https://learn.microsoft.com/en-us/sysinternals/downloads/du) and [hard links and junctions](https://learn.microsoft.com/en-us/windows/win32/fileio/hard-links-and-junctions) for disk accounting and path boundaries.
- **Existing Git worktrees and Auto Meta Harness lanes.** The owner's latest branch instruction was “نه. برنچ dev دیگه نداریم، حذفش کردم. میتونی فقط با برنچ main کار کنی. اینجور درنظر بگیر ک انگار هیچوقت برنچ dev نداشتیم و فقط برنچ main داریم.” The interview used the task reports in `.amh/tasks/` and the Git references for [worktrees](https://git-scm.com/docs/git-worktree), [status](https://git-scm.com/docs/git-status), [commit ancestry](https://git-scm.com/docs/git-merge-base) and [cleanup previews](https://git-scm.com/docs/git-clean).
- **Existing Unity project.** The owner described Soulvail as “a game that is developing by unity.” The interview used [Unity project directories](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/project-configuration/default-directories) and `Tools/UnityChecks.cs`. The latter checks for an Editor lock under `Temp` and writes test evidence under `Logs/UnityChecks`. Neither folder name establishes that its contents are disposable.
- No external account, service or deployment is required. The owner's development scope was “so no google play or server here.”

## Answers to the interview questions

- **Cleanup interview, round 1.** No questions were asked.
- **Cleanup interview, round 2.** No questions were asked.

The December 14 answer in `.amh/analysis/answers.md` selected Axe Master for the completed game feature. It supplies historical context only. Approval of a live removal list remains a separate decision.

## Assumptions

- This is a single cleanup with no minimum space target. Keeping everything is acceptable if nothing qualifies.
- A live inventory requires authorized access to the named sibling directory. No current entry, size or removal candidate is assumed. There are no unanswered interview questions.

## How the user's words were read

> توی این آدرس:
> C:\Programing\Projects\Soulvail\Soulvail-wt
> کلی حجم سیستم استفاده شده. الان اگه چیزی هست ک دیگه نیاز نداری رو لطفا حذف کن

“توی این آدرس” limits cleanup to the specified directory. “الان اگه چیزی هست ک دیگه نیاز نداری” limits it to material demonstrably no longer needed. The cleanup brief restricts that to regenerable artifacts and verified obsolete worktrees. Disk usage alone cannot establish that work is expendable.

“لطفا حذف کن” requests execution after review. The earlier “here i give you all the permissions and access you may need for this work.” concerned the game feature. The cleanup brief requires explicit approval of the actual list because the owner has yet to see what would be removed.

The later instruction “میتونی فقط با برنچ main کار کنی.” supersedes “برنچ بیس باید برنچ dev باشه نه main”. It establishes the baseline without authorizing any branch changes.

## Out of scope

- Changes to gameplay, Axe Master, the approved product profile or the development workflow.
- A recurring cleanup utility, a system-wide sweep, removal of the target root or cleanup outside it.
- Branch or history changes, repository-wide pruning, publishing, servers and deployment.

## Risks and open points

- The earlier directory listing was rejected. No live inventory, proposal, approval, deletion or space measurement has occurred. The current contents and possible savings remain unknown.
- Past reports identify `lane-1` through `lane-6`. A lane can be reused between inspection and removal. A clean checkout can still hold unique commits or ignored evidence.
- Linked registrations may lie outside authorized scope, preventing whole-worktree removal. Regenerating Unity data can take substantial time and consume space again. Shared storage and concurrent writes can obscure actual savings.

## Glossary

- **Worktree** — a separate checkout with its own working files and shared Git history.
- **Lane** — a workspace Auto Meta Harness can reuse across tasks.
- **Regenerable artifact** — generated data that can be recreated from retained inputs without losing unique work.
- **Allocated space** — storage occupied on disk, which can differ from the sum of file lengths.
- **Reclaimed space** — disk capacity made available by removal, measured after execution.

## Technology stack (final)

Generated by Auto Meta Harness from `.amh/product-profile.json` (the technology decision the user approved). Precedence, highest first: the user's words (per topic and for every topic), the convention files, the product's approved blueprint (`.amh/blueprint/blueprint.md`, when the project has one), the project's rules (`.amh/rules.md`, set during the work), the established best practices of the product's kind and of the chosen technology, the conventions already in the code. Never deviate from a convention file, the blueprint or a rule silently: a task whose specification contradicts one says so in the TaskReport (`planChange` with `contradicts`) instead of building against it, and any other departure goes into the TaskReport `departures`.

- Platforms: Mobile (iOS/Android), Desktop
- Target markets: IR
- Right-to-left layout: no
- The user's words for every topic (verbatim):

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

- Convention file for every topic: `AGENTS.md` — Soulvail — notes for coding agents (Codex and others)
- Convention file for every topic: `CLAUDE.md` — Soulvail — project notes for Claude

### Android game engine: Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64

- Source: the user's choice
- The user's words (verbatim):

> a game that is developing by unity.

- References: https://unity.com/legal/terms-of-service
- Conventions: established best practices of the technology

### Desktop development review: Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel

- Source: the user's choice
- The user's words (verbatim):

> at the end i will check this new feature in unity.

- Conventions: established best practices of the technology

### Combat and gameplay simulation: Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem

- Source: Claude's decision, approved by the user (Extend the existing engine-independent simulation for all six skills, including returning axe flight, timed effects, damage attribution and automatic casting. Keeping these rules together preserves Hound behavior and makes overlapping effects independently testable)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Run state and dependency injection: VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub

- Source: Claude's decision, approved by the user (Use the existing run lifecycle and scoped dependencies to own specialization choice, counters, cooldowns and temporary effects. This gives pause, stage changes and fresh runs a consistent place to preserve or clear state)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Skill tree and content authoring: Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow

- Source: Claude's decision, approved by the user (Author Axe Master in Beastmaster's second path slot using six ordered skills and twenty rank assets with unique stable identifiers. The existing catalog supports level gates, previews, purchases and restoration from learned ranks)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills

### 3D rendering and combat effects: Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool

- Source: Claude's decision, approved by the user (Reuse the existing Beastmaster model and pooled axe views with cyan materials, short trails and distinct motion and scale for each attack. Bounded effects keep enemy warnings and the Hound visible during dense encounters)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Characters.md` — Soulvail — Characters and Skills
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document

### Spatial queries and navigation: Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry

- Source: Claude's decision, approved by the user (Retain Unity's existing sensing and navigation adapters alongside the core's axe simulation. This preserves cover interception, target eligibility, Hound movement and enemy displacement rules)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/Invariants.md` — Soulvail — Invariants

### Touch and Editor controls: Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers

- Source: Claude's decision, approved by the user (Extend the current skill arc's tap and hold handling while preserving movement, focus and Wild Swap. The same actions remain accessible through touch and the Editor's pointer, WASD and Space controls)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document

### Menus, skill tree and battle HUD: Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas

- Source: Claude's decision, approved by the user (Extend the existing stone panels, path cards, skill arc and status row with rank pips, cooldowns and temporary-effect indicators. Reuse safe-area layouts, 48 dp touch targets and the established color and typography rules)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/GameDesign.md` — Soulvail — Game Design Document
- File: `Docs/Characters.md` — Soulvail — Characters and Skills

### Game audio: Unity Audio + AudioSource + AudioClip

- Source: Claude's decision, approved by the user (Preserve the game's existing local audio playback and encounter cues. The specialization requires no audio middleware, external asset service or broader sound-design project)
- Conventions: established best practices of the technology

### Localization and text layout: Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset

- Source: the user's choice
- The user's words (verbatim):

> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.

- Conventions: established best practices of the technology

### Local profiles, checkpoints and Continue: Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8

- Source: Claude's decision, approved by the user (Keep profile.json and run.json compatible with existing saves. Stable purchased rank IDs and manual skill IDs restore Axe Master at checkpoints without persisting temporary attacks, stacks or buffs)
- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture

### Backend: None — only the client is built

- Source: the user's choice
- The user's words (verbatim):

> so no google play or server here.

- Conventions: established best practices of the technology

### Gameplay and integration testing: NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review

- Source: the user's choice
- The user's words (verbatim):

> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

- Conventions: established best practices of the technology

### Local diagnostics and performance: Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert

- Source: Claude's decision, approved by the user (Inspect frame time, allocations and pooled object counts during repeated maximum-rank casts and stage transitions. Local diagnostics preserve the offline requirement without introducing telemetry)
- Conventions: established best practices of the technology

### Repository and development tooling: Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format

- Source: the user's choice
- The user's words (verbatim):

> میتونی فقط با برنچ main کار کنی.

- Conventions: the files below win where they speak; best practices fill the rest
- File: `Docs/Architecture.md` — Soulvail — Architecture

### Hosting and deployment: None — local Unity development review only

- Source: the user's choice
- The user's words (verbatim):

> so no google play or server here. we are just in developing stage.

- Conventions: established best practices of the technology

### Continuous integration: None — every check runs on this computer through the project's own scripts

- Source: the user's choice
- The user's words (verbatim):

> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

- Conventions: established best practices of the technology

### Product licensing: Existing private project licensing

- Source: Claude's decision, approved by the user (Preserve ownership of Soulvail and the existing third-party asset and package licenses. This development feature requires no new distribution license or asset purchase)
- Conventions: established best practices of the technology
