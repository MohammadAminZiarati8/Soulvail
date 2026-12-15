# Technology decision — Soulvail

ChatGPT decides the technology after the interview; the user approves it or answers with a message (text, attached files and a comment per choice). Written by Auto Meta Harness from `.amh/stack/review.json`; the approved decision is `.amh/product-profile.json`.

Status: round 3, approved by the user on 2026-12-14T17:37:16.155Z.

- Platforms: Mobile (iOS/Android), Desktop
- Target markets: IR
- Right-to-left layout: no

| Topic | Technology | Who | Why |
| --- | --- | --- | --- |
| Android game engine | Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64 | the user | Keep the existing Unity project, Android target and landscape configuration so Axe Master integrates directly into the current game. |
| Desktop development review | Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel | the user | Use the existing Boot scene, Game view and accelerated Test Start to review normal progression and the complete specialization locally. |
| Combat and gameplay simulation | Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem | ChatGPT | Extend the existing engine-independent simulation for all six skills, including returning axe flight, timed effects, damage attribution and automatic casting. Keeping these rules together preserves Hound behavior and makes overlapping effects independently testable |
| Run state and dependency injection | VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub | ChatGPT | Use the existing run lifecycle and scoped dependencies to own specialization choice, counters, cooldowns and temporary effects. This gives pause, stage changes and fresh runs a consistent place to preserve or clear state |
| Skill tree and content authoring | Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow | ChatGPT | Author Axe Master in Beastmaster's second path slot using six ordered skills and twenty rank assets with unique stable identifiers. The existing catalog supports level gates, previews, purchases and restoration from learned ranks |
| 3D rendering and combat effects | Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool | ChatGPT | Reuse the existing Beastmaster model and pooled axe views with cyan materials, short trails and distinct motion and scale for each attack. Bounded effects keep enemy warnings and the Hound visible during dense encounters |
| Spatial queries and navigation | Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry | ChatGPT | Retain Unity's existing sensing and navigation adapters alongside the core's axe simulation. This preserves cover interception, target eligibility, Hound movement and enemy displacement rules |
| Touch and Editor controls | Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers | ChatGPT | Extend the current skill arc's tap and hold handling while preserving movement, focus and Wild Swap. The same actions remain accessible through touch and the Editor's pointer, WASD and Space controls |
| Menus, skill tree and battle HUD | Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas | ChatGPT | Extend the existing stone panels, path cards, skill arc and status row with rank pips, cooldowns and temporary-effect indicators. Reuse safe-area layouts, 48 dp touch targets and the established color and typography rules |
| Game audio | Unity Audio + AudioSource + AudioClip | ChatGPT | Preserve the game's existing local audio playback and encounter cues. The specialization requires no audio middleware, external asset service or broader sound-design project |
| Localization and text layout | Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset | the user | Extend the existing English and pseudo-localized tables for all Axe Master text while retaining left-to-right layouts and readable descriptions on landscape phones. |
| Local profiles, checkpoints and Continue | Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8 | ChatGPT | Keep profile.json and run.json compatible with existing saves. Stable purchased rank IDs and manual skill IDs restore Axe Master at checkpoints without persisting temporary attacks, stacks or buffs |
| Backend | None — only the client is built | the user | All campaign logic, progression and persistence run locally within the existing Unity client. |
| Gameplay and integration testing | NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review | the user | Use the existing test suites and local gameplay review to verify all twenty ranks, combat interactions, checkpoint restoration, controls and compatibility with existing heroes. |
| Local diagnostics and performance | Unity Profiler + Unity Console + UnityEngine.Debug + Soulvail AllocationAssert | ChatGPT | Inspect frame time, allocations and pooled object counts during repeated maximum-rank casts and stage transitions. Local diagnostics preserve the offline requirement without introducing telemetry |
| Repository and development tooling | Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format | the user | Use main as the sole base and working branch for planning, implementation, testing and integration. Verify the main checkout before implementation and disregard conflicting historical branch instructions throughout the project. |
| Hosting and deployment | None — local Unity development review only | the user | The requested delivery is a locally playable development feature reviewed through Unity Editor, with no publishing or hosting work. |
| Continuous integration | None — every check runs on this computer through the project's own scripts | the user | Keep verification on the development computer using the project's existing scripts and Unity testing tools. |
| Product licensing | Existing private project licensing | ChatGPT | Preserve ownership of Soulvail and the existing third-party asset and package licenses. This development feature requires no new distribution license or asset purchase |

## For every topic

The user's words (verbatim):

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.

- Convention file `AGENTS.md` — Soulvail — notes for coding agents (Codex and others)
- Convention file `CLAUDE.md` — Soulvail — project notes for Claude

## The user's words, convention files and references per topic

### Android game engine: Unity 6.3 (6000.3.23f1) + C# 10 + IL2CPP + Android ARM64

> a game that is developing by unity.

- Reference: https://unity.com/legal/terms-of-service

### Desktop development review: Unity Editor 6000.3.23f1 Play Mode + Unity Game view + Soulvail TestStartPanel

> at the end i will check this new feature in unity.

### Combat and gameplay simulation: Soulvail.Core in pure C# 10 + System.Numerics + AxeSystem + PlayerCombat + SkillRunner + PetSystem

- Convention file `Docs/Characters.md` — Soulvail — Characters and Skills
- Convention file `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- Convention file `Docs/Invariants.md` — Soulvail — Invariants

### Run state and dependency injection: VContainer 1.19.0 + Soulvail.Core RunSession + BootScope + RunScope + DomainEventHub

- Convention file `Docs/Architecture.md` — Soulvail — Architecture
- Convention file `Docs/Invariants.md` — Soulvail — Invariants

### Skill tree and content authoring: Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow

- Convention file `Docs/Characters.md` — Soulvail — Characters and Skills

### 3D rendering and combat effects: Unity Universal Render Pipeline 17.3.0 + Unity TrailRenderer + Unity Particle System + Unity Transform + Soulvail AxeViews object pool

- Convention file `Docs/Characters.md` — Soulvail — Characters and Skills
- Convention file `Docs/GameDesign.md` — Soulvail — Game Design Document

### Spatial queries and navigation: Unity Physics 3D + Unity AI Navigation 2.0.14 + Soulvail.Core System.Numerics geometry

- Convention file `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- Convention file `Docs/Invariants.md` — Soulvail — Invariants

### Touch and Editor controls: Unity Input System 1.20.0 + Unity EventSystem + Unity UI pointer handlers

- Convention file `Docs/CoreCombat.md` — Soulvail — Core Combat Spec
- Convention file `Docs/GameDesign.md` — Soulvail — Game Design Document

### Menus, skill tree and battle HUD: Unity UI (uGUI) 2.0.0 + TextMeshPro + Lilita One + Soulvail Palette + Unity RectTransform + Unity Canvas

- Convention file `Docs/GameDesign.md` — Soulvail — Game Design Document
- Convention file `Docs/Characters.md` — Soulvail — Characters and Skills

### Localization and text layout: Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset

> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.

### Local profiles, checkpoints and Continue: Soulvail LocalJsonSaveStore + Unity JsonUtility + Application.persistentDataPath + SaveWriter + SaveMigrations + PlayerProfile v5 + RunSnapshot v8

- Convention file `Docs/Architecture.md` — Soulvail — Architecture

### Backend: None — only the client is built

> so no google play or server here.

### Gameplay and integration testing: NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review

> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

### Repository and development tooling: Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format

> میتونی فقط با برنچ main کار کنی.

- Convention file `Docs/Architecture.md` — Soulvail — Architecture

### Hosting and deployment: None — local Unity development review only

> so no google play or server here. we are just in developing stage.

### Continuous integration: None — every check runs on this computer through the project's own scripts

> This project does not use GitHub Actions (the user's choice: the account's Actions minutes are few): never add a file under `.github/workflows/`, never plan or rely on a hosted CI service, and run every check on this computer through the project's own scripts.

## Assumptions

- The latest main-only instruction supersedes all earlier branch references in the requirements, blueprint and repository conventions.
- The existing Unity project and its dependencies remain the implementation baseline on main.
- Desktop support remains limited to Unity Editor playtesting.
- Local JSON persistence covers the offline game without a database, authentication service or external API.

## Conversation

### Round 1 — ChatGPT (2026-12-14T15:06:15.935Z)

> Keep Soulvail on Unity 6.3 and the existing C# architecture, URP rendering, touch controls, local JSON saves and NUnit tests. Axe Master will use the current skill tree, combat systems and HUD for all six skills and twenty ranks.
>
> I followed your typed requirements in `.amh/requirements/requirements.typed.md`, including the dev baseline, Unity review and offline development scope. No new packages, servers, publishing or hosted CI are planned.
>
> One market caveat is that [Unity's terms](https://unity.com/legal/terms-of-service) restrict activities involving Iran. I retained your existing engine, but distribution eligibility needs separate review before publishing.
>
> The main assumption is that your existing Unity development environment remains available.

### Round 2 — the user (2026-12-14T15:15:45.772Z)

> همونطور ک تو توضیحات اولیه گفتم، برنچ بیس باید برنچ dev باشه نه main

### Round 2 — ChatGPT (2026-12-14T15:17:22.197Z)

> طبق توضیحات اولیه‌ات در `.amh/requirements/requirements.typed.md`، برنچ **`dev`** را به‌عنوان تنها برنچ پایه برای تمام مراحل برنامه‌ریزی، پیاده‌سازی، تست و ادغام ثبت کردم. از `main` به‌عنوان برنچ پایه استفاده نخواهد شد.
>
> وضعیت فعلی مخزن را هم بررسی کردم و `.git/HEAD` روی `dev` قرار دارد.
>
> بقیهٔ تصمیم‌های فنی بدون تغییر باقی ماندند.

### Round 3 — the user (2026-12-14T17:01:49.913Z)

> نه. برنچ dev دیگه نداریم، حذفش کردم. میتونی فقط با برنچ main کار کنی. اینجور درنظر بگیر ک انگار هیچوقت برنچ dev نداشتیم و فقط برنچ main داریم.

### Round 3 — ChatGPT (2026-12-14T17:03:09.789Z)

> طبق دستور جدیدت، **`main` تنها برنچ پایه و کاری پروژه** در تمام مراحل برنامه‌ریزی، پیاده‌سازی، تست و ادغام خواهد بود. تمام دستورهای قبلی مربوط به برنچ، از جمله موارد موجود در `requirements.typed.md` و قوانین قدیمی پروژه، لغو شدند.
>
> در نسخهٔ محلی که بررسی کردم، `.git/HEAD` هنوز به `dev` اشاره می‌کند. قبل از شروع پیاده‌سازی، وضعیت `main` بررسی خواهد شد و کار فقط روی آن انجام می‌شود. در این مرحله تغییری در مخزن ایجاد نکردم.
>
> تمام تصمیم‌های فنی دیگر بدون تغییر باقی ماندند.
