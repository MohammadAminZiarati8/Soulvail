# Soulvail — project notes for coding agents

## Product and entry points

Top-down, auto-aim action roguelite for mobile

The [approved product blueprint](.amh/blueprint/blueprint.md) defines the surfaces, Screens and scope. The existing game and the [repo map](.amh/context/repo-map.md) establish the implementation baseline.

### Soulvail campaign game (`android_game`, Mobile (iOS/Android))

- Who uses it: Beastmaster player, Game owner and playtester
- How one gets in: Launch Soulvail in either landscape orientation. Boot restores the local profile and opens the Play tab. Unity Editor uses the same game screens in its Game view.
- Where a user starts: Play and Continue (`play_home`)
- The frame: The menu has a stone top bar with the current title, Soul Shards and existing settings icon, plus a bottom bar ordered Heroes, Play, Places. The active tab lights cyan. A run replaces the menu with a full-screen arena and safe-area HUD. Pause, the skill tree and Skills appear over the frozen arena. Quit and the results Home button return to Play. Progress belongs to the local player throughout.

### Unity Editor playtest (`unity_review`, Desktop)

- Who uses it: Game owner and playtester
- How one gets in: Open the existing project and Boot scene, then press Play in Unity Editor.
- Where a user starts: Boot in Unity Editor (`editor_boot`)
- The frame: Unity's Play controls surround the landscape Game view. The existing Test start (dev) panel appears at the upper left of Menu. Ordinary play and accelerated starts share the campaign screens, local profile, checkpoints and rewards. Use the game's Home and Quit controls between attempts or stop Play mode to leave the session.

## Working on the approved plan

Precedence, highest first: the user's words (per topic and for every topic), the convention files, the product's approved blueprint (`.amh/blueprint/blueprint.md`, when the project has one), the project's rules (`.amh/rules.md`, set during the work), the established best practices of the product's kind and of the chosen technology, the conventions already in the code. Never deviate from a convention file, the blueprint or a rule silently: a task whose specification contradicts one says so in the TaskReport (`planChange` with `contradicts`) instead of building against it, and any other departure goes into the TaskReport `departures`.

- Use `main` only. The implementing agent owns commits and pushes. After verifying each assigned task, commit only its changes, push to `origin/main` without waiting for separate approval and verify the remote commit. Preserve unrelated work. Report verification and the pushed commit.
- The approved landscape Android and Editor surfaces, `main` base, and harness task contract supersede the old portrait, `dev`, and task protocol references in repository notes. Use the assigned spec and [.amh progress](.amh/progress.md) in place of manual ROADMAP, PROGRESS and OWED updates. Plan approval and harness assignment authorize each named task.
- Read the assigned spec and governing references before editing. Keep edits within the task's file list. Preserve Unity metadata and existing saves. Use the [local verification procedure](.amh/context/repo-map.md#local-review-build-and-tests) and report counts, failing names and unavailable checks in the TaskReport.
- Consult [Workflow](Docs/Workflow.md) §§2–3 for local verification and formatting, and [Traps](Docs/Traps.md) when diagnosing Unity tools. The open Editor can use the Test Runner or Unity MCP when available. Run batch tests only in an unlocked worktree.

## General directives

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

## Token use and quality

For all Soulvail work, including art and animation, minimize total token and account usage. **Quality takes priority.** Preserve the full requested scope, required reading, testing, visual review and corrections.

- Break work into the smallest steps with a useful, verifiable result. Focus on one at a time and continue through the requested scope. Reuse the session and shared context across steps.
- Search narrowly. Read relevant sections and reuse findings unless something changed or needs verification. Keep updates brief. For long work, record decisions, results and the next step in the designated progress file.
- Use local scripts for repetitive work and measurements. Summarize large outputs, retaining failures and details needed for diagnosis. Avoid duplicate analysis and unnecessary delegation.
- Choose test coverage under [Workflow §2](Docs/Workflow.md#2-verifying-in-the-editor). Start with focused checks and expand when the risk warrants it. Explain the scope, including any full suite. This applies at milestones and supersedes blanket instructions in older plans.
- During iteration, regenerate affected outputs. Use previews and contact sheets for early review. Inspect final work at the fidelity needed to judge it and complete all required checks before delivery.

## Release scope

> i want you to add a new class to our beastmaster character.
> if you check the docs in game you can find about it.
> Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.

Axe Master is Beastmaster's second in-run specialization. The release integrates six skills and twenty ranks with the existing campaign, Hound, UI and local progression. Playtesting uses the existing Editor and Test Start panel.

## Approved technology

Full decisions and rationale are in the [product profile](.amh/product-profile.json) and [stack decision](.amh/stack/decision.md). The repository-wide convention files are [AGENTS.md](AGENTS.md) and [CLAUDE.md](CLAUDE.md).

### Android game engine

Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64

> a game that is developing by unity.

### Desktop development review

Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel

> at the end i will check this new feature in unity.

### Combat and gameplay simulation

Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem

- [Soulvail — Characters and Skills](Docs/Characters.md)
- [Soulvail — Core Combat Spec](Docs/CoreCombat.md)
- [Soulvail — Invariants](Docs/Invariants.md)

### Run state and dependency injection

VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub

- [Soulvail — Architecture](Docs/Architecture.md)
- [Soulvail — Invariants](Docs/Invariants.md)

### Skill tree and content authoring

Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow

- [Soulvail — Characters and Skills](Docs/Characters.md)

### 3D rendering and combat effects

Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool

- [Soulvail — Characters and Skills](Docs/Characters.md)
- [Soulvail — Game Design Document](Docs/GameDesign.md)

### Spatial queries and navigation

Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry

- [Soulvail — Core Combat Spec](Docs/CoreCombat.md)
- [Soulvail — Invariants](Docs/Invariants.md)

### Touch and Editor controls

Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers

- [Soulvail — Core Combat Spec](Docs/CoreCombat.md)
- [Soulvail — Game Design Document](Docs/GameDesign.md)

### Menus, skill tree and battle HUD

Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas

- [Soulvail — Game Design Document](Docs/GameDesign.md)
- [Soulvail — Characters and Skills](Docs/Characters.md)

### Game audio

Unity Audio + AudioSource + AudioClip

### Localization and text layout

Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset

> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.

### Local profiles, checkpoints and Continue

Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8

- [Soulvail — Architecture](Docs/Architecture.md)

### Backend

None — only the client is built

> so no google play or server here.

### Gameplay and integration testing

NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review

> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

### Local diagnostics and performance

Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert

### Repository and development tooling

Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format

> میتونی فقط با برنچ main کار کنی.

- [Soulvail — Architecture](Docs/Architecture.md)

### Hosting and deployment

None — local Unity development review only

> so no google play or server here. we are just in developing stage.

### Continuous integration

None — every check runs on this computer through the project's own scripts

> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

### Product licensing

Existing private project licensing

## Architecture in five lines

1. Hexagonal. `Soulvail.Core` is pure C# (`noEngineReferences`) and owns **all** game logic. `Soulvail.Game` is Unity: adapters, views, VContainer scopes. `Game → Core`, never the reverse.
2. **Core is the brain; Unity is the body and the senses.** Unity reports facts, core decides, Unity executes intents and renders events.
3. Commands and facts in; a per-frame `Tick(snapshot)` (`dt` on the snapshot); events and intents out.
4. **Nothing is static.** VContainer `BootScope` → `RunScope`. No singletons, no service locator, no global bus.
5. Every gameplay number is a `Stat`; every content reference a `ContentId`; every user string a `LocKey`; `IRandom` has named streams; save DTOs are versioned with migration tests.

## Unity code conventions

- Namespaces mirror folders. Private fields `_camelCase`. `[SerializeField] private`, never public fields. One class per file. `.editorconfig` enforces.
- **File-scoped namespaces, except every `MonoBehaviour`/`ScriptableObject`, which uses a block namespace** — otherwise assets referencing it load as null silently ([Traps §5](Docs/Traps.md)).
- **Every asmdef needs a `csc.rsp` with `-langversion:10` beside it.**
- Core: constructor injection, `System.Numerics`, no `UnityEngine`, no allocations in `Tick` paths (`AllocationAssert.None`, never raw `GC` probes).
- Game: `[Inject]`; views are dumb — read intents, render events.
- Banned: statics/singletons/service locator, static event bus, `FindObjectOfType`, `GetComponent` in `Update`, `Resources.Load`, `UnityEngine.Random`/`Time` in core, string-keyed blackboards, `switch (effect.Type)`, enum ordinals as content identity, raw UI strings, LINQ in hot paths.
