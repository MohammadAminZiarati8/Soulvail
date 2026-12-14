---
id: 01M9TW3N9JPP3Q94TD2B0NKDKV
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKJ
index: 8
slug: axe-master-skill-icons
title: Create six distinguishable Axe Master skill icons
stage: design
acceptance:
  commands: []
  checks:
    - Six original PNGs with transparent backgrounds exist at the assigned
      paths, accompanied by six unique Unity metadata files.
    - Unity imports a single usable Sprite from each PNG, with stable GUID/file
      ID on reimport and no missing textures or importer errors.
    - At compact card-strip, node, skill-arc and status sizes, the six
      silhouettes remain distinguishable in color, greyscale and the existing
      locked tint.
    - Battle Rhythm and Axe Storm leave space for runtime status overlays, and
      all icons remain readable against the existing UI without obscuring pips,
      locks or cooldown indicators.
    - No gameplay, data catalog, prefab, package, scene or project-setting
      changes are included.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Art/UI/Icons/Icon_LongArc.png
  - Assets/_Project/Art/UI/Icons/Icon_LongArc.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_Hurl.png
  - Assets/_Project/Art/UI/Icons/Icon_Hurl.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_Splitter.png
  - Assets/_Project/Art/UI/Icons/Icon_Splitter.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_BattleRhythm.png
  - Assets/_Project/Art/UI/Icons/Icon_BattleRhythm.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_WhirlingAxes.png
  - Assets/_Project/Art/UI/Icons/Icon_WhirlingAxes.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_AxeStorm.png
  - Assets/_Project/Art/UI/Icons/Icon_AxeStorm.png.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Art/UI/Icons/Icon_LongArc.png
  - Assets/_Project/Art/UI/Icons/Icon_LongArc.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_Hurl.png
  - Assets/_Project/Art/UI/Icons/Icon_Hurl.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_Splitter.png
  - Assets/_Project/Art/UI/Icons/Icon_Splitter.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_BattleRhythm.png
  - Assets/_Project/Art/UI/Icons/Icon_BattleRhythm.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_WhirlingAxes.png
  - Assets/_Project/Art/UI/Icons/Icon_WhirlingAxes.png.meta
  - Assets/_Project/Art/UI/Icons/Icon_AxeStorm.png
  - Assets/_Project/Art/UI/Icons/Icon_AxeStorm.png.meta
needs: []
needsUserInput: false
covers:
  - FR-14
  - FR-15
  - FR-16
---

# Create six distinguishable Axe Master skill icons

## Goal

Supply the six original, reusable Unity sprites required by FR-14, FR-15 and FR-16. Give each Axe Master skill a readable silhouette within Soulvail's existing illustrated UI.

## Scope

Use t1's `.amh/context/repo-map.md` and updated `CLAUDE.md` to locate the project's icon art, Unity importer conventions, Git LFS configuration and `SkillIconBook` registration flow. Consult `.amh/progress.md` for existing import issues. Deliver exactly six PNGs and their six matching Unity `.meta` files in `Assets/_Project/Art/UI/Icons/`.

Create a coherent family of original transparent icons. Build each around its skill's distinct action so it remains recognizable in a small card strip, a dimmed locked node, an active circle and, where applicable, a status cell.

- `Icon_LongArc.png` — a narrow returning axe following an extended curved flight with a distinct turning point.
- `Icon_Hurl.png` — one oversized travelling axe with a bold forward silhouette.
- `Icon_Splitter.png` — a visibly heavy paired silhouette with thick edges and an impact cue.
- `Icon_BattleRhythm.png` — a rhythmic sequence of marks or pulses associated with an axe, readable beside a changing stack count.
- `Icon_WhirlingAxes.png` — a circling pair with an open center and visible rotational direction.
- `Icon_AxeStorm.png` — multiple rapid directional streaks with an axe motif, clearly distinct from the round Whirling Axes motion.

Match the existing chunky illustrated style, dark ink contours, bone/ash and white highlights, and player cyan #22D3EE. Use shape and motion as well as color. Keep the focal silhouette large and centered with enough transparent margin for masks, outlines and rank pips. Preserve clean alpha edges and contrast against the existing stone and dark HUD backgrounds. Do not bake in words, numerals, cooldowns, borders, skill levels, locks, Auto badges, timers or stack counts. Avoid red-orange danger cues, reward gold and violet corruption effects.

Use the existing project-owned art as the visual reference. Create new artwork without adding third-party asset dependencies. Deliver each icon as a single centered UI Sprite with a unique, stable GUID and a valid sprite reference. Match the appropriate existing texture import settings, including transparency, sRGB, no mipmaps, bilinear filtering, clamp wrapping and compatible Android compression. Preserve the project's binary asset tracking.

Each skill's later rank assets will reuse the same sprite. Battle Rhythm and Axe Storm will also reuse their own icons in the status row. Report the six resolved asset paths and sprite GUID/file IDs to support those tasks. Leave `SkillIconBook`, rank definitions, path registration, prefabs, HUD code and combat effects unchanged. Do not create a new icon catalog or temporary source files inside the repository.

## Directives

Use Unity 6.3 (6000.3.23f1), Unity Editor 6000.3.23f1 Play Mode, Unity Game view, Unity UI (uGUI) 2.0.0, Soulvail Palette and Unity Universal Render Pipeline 17.3.0. Provide sprites compatible with the existing Unity ScriptableObject skill definitions and the Existing single Unity project with Git base branch main and Git LFS.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> a game that is developing by unity.
> at the end i will check this new feature in unity.

## Conventions

Read `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §§3.6–3.7, `Docs/GameDesign.md` §§5, 16.4–16.5 and 17.1, and `Docs/CoreCombat.md` §6. Apply `.amh/blueprint/blueprint.md`'s illustrated look and player color language. Follow `Docs/Workflow.md` §5's `Icon_Name` convention for this folder. Respect the approved main-only workflow and existing private asset ownership.

## Acceptance

Inspect the six images side by side at their actual small UI display sizes and in greyscale. Check active, passive, locked and status contexts with existing frame and overlay dimensions using temporary Editor previews. Verify each imports as one usable Sprite, has a distinct GUID, keeps its reference after reimport and has no import errors. Confirm that the six PNGs and six metadata files are the only deliverables. The assets become visible in normal gameplay after later content registration.

## Hints

Reference `Assets/_Project/Art/UI/Icons/Icon_Volley.png`, `Icon_QuickDraw.png`, `Icon_Swap.png` and `Status_Marked.png` in that directory, and inspect their corresponding `.meta` files. Read `Assets/_Project/Game/Authoring/SkillIconBook.cs`, `Assets/_Project/Game/Authoring/SkillDefinition.cs`, `Assets/_Project/Game/Presentation/PathCardsView.cs` and `Assets/_Project/Game/Presentation/TreeNodeButton.cs`. The book is built from authored references and keyed by ContentId. Missing references silently fall back to placeholders, so verify a real sprite object for every asset. Reuse importer settings without copying the reference file's GUID or obsolete sprite-sheet entries.
