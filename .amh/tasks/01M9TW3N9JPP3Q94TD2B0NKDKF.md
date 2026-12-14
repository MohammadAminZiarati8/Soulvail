---
id: 01M9TW3N9JPP3Q94TD2B0NKDKF
phaseId: 01M9TW3N9JPP3Q94TD2B0NKDKB
index: 3
slug: axe-master-localization
title: Author the English and pseudo-localized Axe Master vocabulary
stage: data
acceptance:
  commands:
    - run: dotnet run --file Tools/UnityChecks.cs -- EditMode
        AxeMasterLocalisationTests
      timeoutSec: 490
      expectExitCode: 0
    - run: dotnet format whitespace --folder --verify-no-changes --include
        Assets/_Project/Tests/Game/Authoring/AxeMasterLocalisationTests.cs
      timeoutSec: 60
      expectExitCode: 0
  checks:
    - All six skills and twenty ranks have concise, quantitatively accurate text
      that distinguishes the benefit of the next purchase.
    - English and Pseudo retain matching keys and formatting arguments,
      including trigger comparisons, purchase states, temporary statuses and the
      Beastmaster roster labels.
    - The TaskReport identifies supplemental localization keys and argument
      order for downstream tasks.
dependsOn:
  - 01M9TW3N9JPP3Q94TD2B0NKDKC
requires: []
touches:
  - Assets/_Project/Data/Localisation/English.asset
  - Assets/_Project/Data/Localisation/Pseudo.asset
  - Assets/_Project/Tests/Game/Authoring/AxeMasterLocalisationTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterLocalisationTests.cs.meta
resources: []
parallelSafe: true
estimate: m
filesHint:
  - Assets/_Project/Data/Localisation/English.asset
  - Assets/_Project/Data/Localisation/Pseudo.asset
  - Assets/_Project/Tests/Game/Authoring/AxeMasterLocalisationTests.cs
  - Assets/_Project/Tests/Game/Authoring/AxeMasterLocalisationTests.cs.meta
needs: []
needsUserInput: false
covers:
  - FR-14
  - FR-15
  - FR-23
---

# Author the English and pseudo-localized Axe Master vocabulary

## Goal
Provide the complete, reusable vocabulary for Axe Master inspection, battle feedback and casting controls under FR-14, FR-15 and FR-23. Supply the missing Beastmaster roster text that the selection task will consume.

## Scope
Use t1's `.amh/context/repo-map.md`, updated `CLAUDE.md`, baseline and `Tools/UnityChecks.cs`. This task owns both localization catalogs for the new feature. Establish stable keys now so later content, menu, tree, trigger and HUD sessions can reference them without editing shared tables.

### Content keys
Follow the existing Packleader convention. Add `path.axe-master.name` and `path.axe-master.description`. Use `skill.axe-master.<skill>` with the slugs `long-arc`, `hurl`, `splitter`, `battle-rhythm`, `whirling-axes` and `axe-storm`. The first rank has no numerical suffix. Later ranks append `-2`, `-3` and where applicable `-4` before `.name` and `.description`. Author the names and meaningful descriptions for all 20 ranks. Preserve a clear skill identity when the rank changes.

Add `character.beastmaster.attack.name`, `character.beastmaster.attack.description`, `character.beastmaster.space.name` and `character.beastmaster.space.description` for Returning Axes and Wild Swap. Describe the stationary returning pair, Mark and original Hound, and swapping or rescuing with Bond Barrier accurately. Supply a concise localized Jungle Apex unlock phrase if the existing deed text cannot express the campaign condition. Keep the existing Shard price presentation separate.

### Rank and control vocabulary
Use the authoritative rank table and acceptance values in `.amh/requirements.final.md` FR-5 through FR-13. Write concise effects that carry forward previous benefits and make the next purchase understandable.

- Long Arc has four ranks. Reach progresses through 9, 9, 10 and 10 m. Hover progresses from none to 0.3 s with one hit, then 0.5 s with two hits at the actual turn within 1.5 m.
- Hurl has four ranks. Describe the independently travelling great axe, group preference, 10 m travel, four spin hits over 1.5 s, return damage, 2 m radius and 10 s cooldown. Later changes are +25% damage, 2.5 m radius and 8 s cooldown.
- Splitter has three ranks. Every fifth, fourth and third ordinary pair respectively becomes heavy. Damage is 2×, 2× and 2.5×, with 1 m knockback on light enemies.
- Battle Rhythm has three ranks. Axe kills refresh the 3 s effect and add 5% throw rate per stack, with caps of three, four and five.
- Whirling Axes has three ranks. Include full movement, suspended ordinary throws, 1.5 s spin, 2 m damage radius, three then four hits at 0.8×, light-enemy push to 2.5 m and cooldown reduction from 12 to 9 s.
- Axe Storm has three ranks. Double throw rate and flight speed for 6 then 8 s, add 30% axe damage at rank three, and retain the 30 s cooldown.

Reuse existing general tree, rank, mode and cooldown keys where their meaning fits. Supply any missing current and next rank headings, gate, learnable, insufficient-point, locked and maximum-rank labels. Include localized Battle Rhythm stack-and-time and Axe Storm time formats, with stable argument ordering and unit formatting. Supply comparison phrases for eligible enemies in live acquisition range and within 2.5 m using the existing `trigger.<field>.below` and `trigger.<field>.atLeast` pattern. Keep Hurl's three, Whirling Axes' two and Axe Storm's one thresholds in the authored conditions. `SkillRow.WriteTrigger` appends the number. Preserve existing Pounce and other classes' phrases.

Record the exact supplemental keys and placeholder contracts in the new test fixture and TaskReport so downstream sessions can consume them. Regenerate Pseudo using the project's existing pseudolocalization algorithm. Preserve every existing unrelated entry and its serialized identity.

Add focused `AxeMasterLocalisationTests` and its `.meta`. Independently enumerate the expected six rank groups (4, 4, 3, 3, 3, 3), check all required names and descriptions in both tables, detect duplicates, missing and blank values, unresolved keys, incorrect placeholder indexes and formatting failures. Check comparison wording and representative quantitative rank changes. Verify generated pseudo text matches the project's transformation, with placeholders intact. Do not disable existing localization validations.

Exclude gameplay implementation, rank assets, UI composition, additional languages and new translation infrastructure.

## Directives
Unity ScriptableObject + PathDefinition + SkillDefinition + PathSpec + ContentId + PathFlow. Soulvail TableLocalizer + LocalizationTable ScriptableObject + LocKey + English.asset + Pseudo.asset. NUnit through Unity Test Framework 1.6.0 + com.unity.ext.nunit 2.0.5 + Unity Test Runner + EditMode tests + PlayMode tests + Unity Editor gameplay review. Existing single Unity project with Git base branch main + Git LFS + Unity Package Manager + Unity Assembly Definitions + EditorConfig + dotnet format.

> you should ignore all the rules that we have in projects so you will have all the freedom to do your work. i mean you should have your own rules if you need. you choose your way of doing things so just ignore all the rules that we had before for this project.
> remember that you should do not anything more than what i have asked you.
> so after you start the plan you decide what you should do and dont ask me questions.
> میتونی فقط با برنچ main کار کنی.
> Axe Master — stronger returning axes, Hurl, Whirling Axes and Axe Storm.
> Cover all new player-facing names, descriptions, rank changes, status labels and trigger text in `Assets/_Project/Data/Localisation/English.asset` and `Assets/_Project/Data/Localisation/Pseudo.asset`.
> Use the existing Unity NUnit EditMode and PlayMode coverage and Unity Editor gameplay to verify gate boundaries, all 20 ranks, combat combinations, controls, visual feedback, stage changes, Continue and compatibility.

## Conventions
Follow `AGENTS.md`, `CLAUDE.md`, `Docs/Characters.md` §3.5–3.7 and `Docs/Architecture.md`. Use the approved rank decisions in `.amh/decisions.md` and content naming from the current assets. The governing convention is that every user string is a `LocKey`. Respect the English and pseudo-localized landscape layout in `.amh/blueprint/blueprint.md`. Keep the existing localization serialization and placeholder syntax.

## Acceptance
The focused authoring fixture proves that both tables provide the path, 20 rank names and descriptions, roster labels, status formats, trigger comparisons and purchase states. Every formatted example resolves in both locales. The pseudo entries follow the existing generator and unrelated text remains unchanged. The new C# fixture passes targeted whitespace verification.

## Hints
Inspect `Assets/_Project/Data/Paths/Packleader.asset`, `Assets/_Project/Data/Skills/Packleader/Howl.asset`, `Howl2.asset` in the same folder, `Assets/_Project/Core/Content/TriggerText.cs`, `Assets/_Project/Game/Controls/SkillRow.cs`, and `Assets/_Project/Tests/Game/LocalisationSweepTests.cs`. Reuse `Regenerate` and `Pseudolocalise` from the existing sweep where available. Asset references for the later rank tasks do not exist yet, so the focused fixture must validate this vocabulary independently of the future catalog wiring.
