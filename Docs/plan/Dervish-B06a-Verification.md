# B06a · Bladedancer path and level gates

Verified on 2026-12-23 with Unity 6000.3.23f1 on Windows, starting at `0eb5f15a`. [Plan](Dervish-Implementation.md#b06a)

## Review in Unity

Open [Boot](../../Assets/_Project/Scenes/Boot.unity) and press Play. Defeat the Buried King at stage 30 of The Sunscar to unlock Dervish. An earlier Sunscar completion counts. Return Home and use **Heroes → Dervish → Select**. The unlock check also ran from a sheltered profile through the victory screen and Home.

Use **Test start (dev)** on the menu to set the place and stage, then press **Start**. It uses the selected hero, writes a real checkpoint and can grant rewards. Use a disposable profile for manual experiments. Each accelerated start begins with all points unspent. The same stage entries apply to both campaigns.

| Start stage | Hero level | Check |
|---|---|---|
| 7 | 10 | Open the star or **Pause → View Tree**. Tap Bladedancer to preview. **Choose** is disabled. Save the nine points or spend them on the base branches. |
| 7 during combat | 11 | Reopen the tree as soon as the star reads 11. Tap **Bladedancer → Choose**. The counter stays at 10 or 1 respectively. Close and resume to see the costume. |
| 8 | 12 | Quick selection with 11 points. Only Blade Mastery and Fan of Blades are available on the path. |
| 9 | 13 | Razor Dance and Dancing Blades unlock when combat brings the hero to 14. |
| 11 / 12 | 16 / 17 | Check Perfect Rhythm immediately below and at its gate. |
| 14 / 15 | 19 / 20 | Check Thousand Cuts immediately below and at its gate. |
| 25 | 30 | Buy all 20 path ranks and the nine base ranks in any legal order. Expect zero points and four learned actives including Crosswind. |

Tap a branch, read the current and next rank, then press **Learn** once per point. Rows run from level 11 above the base skills up to 20 at the top. The two-skill rows follow the order above from left to right. The six path icons use the existing placeholder until B06b. Use **Pause → Skills** to switch Auto or Manual. Return to combat and tap a learned skill with a legal target. Wind Glide stays separate.

## Unity evidence

[Level 10 preview](../../art/Dervish/Review/B06a-Locked.jpg) · [Level 11 selection](../../art/Dervish/Review/B06a-Selection.jpg) · [Arena after selection](../../art/Dervish/Review/B06a-Run.jpg) · [Costume and War Fans](../../art/Dervish/Review/B06a-Look.jpg) · [Level 30 tree](../../art/Dervish/Review/B06a-Full.jpg)

[DervishCampaignTests.BladedancerChoiceAndEquipment](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs) uses SaveShelter, an owned hero, the Heroes and Places menus, Test Start, the live Run scope and the tree buttons. At stage 7 the test grants the remaining XP to reach 11 through LevelTracker and waits for run synchronization. Stage 25 uses the ordinary 29-point start. The test protects the player from damage. Set `SOULVAIL_CAPTURE` to an output directory for the optional 720p and 1080p camera renders. The close-up temporarily moves the camera after the shimmer and level toast finish. The arena capture uses the normal camera. The tree canvas renders through the camera for capture.

Preview leaves the base body in place. Confirmation triggers one path choice and the shimmer. The test checks one bound PathLookView, the original root and bones, body scale, approved skin mesh and material, both original War Fan objects, parents, scales, replacement meshes and materials. It repeats these checks after each of 29 purchases and after the shimmer ends. On the compact tree the rank comparison can scroll. In the full-tree image the base row sits tight against the detail panel. Custom art and layout review belong to B06b.

## Content and combat

[Dervish](../../Assets/_Project/Data/Characters/Dervish.asset) registers [Bladedancer](../../Assets/_Project/Data/Paths/Bladedancer.asset) in slot one at level 11. BootInstaller discovers the [20 definitions](../../Assets/_Project/Data/Skills/Bladedancer/) through that reference. The base list stays at 63 and the catalog contains 203 distinct skills. Each upgrade links to its immediate predecessor and contributes only its own effects. English and Pseudo each gained 42 rows for the path and rank names and descriptions. The existing comparison card displays the changes.

[BladedancerPathTests](../../Assets/_Project/Tests/Game/Authoring/BladedancerPathTests.cs) checks ownership, ordering, keys, Pseudo generation, gates, all passive changes, cast settings, trigger readings and upgrade ranks. [BladedancerProgressionTests](../../Assets/_Project/Tests/Game/Authoring/BladedancerProgressionTests.cs) exercises the installed tree at indices 3–8, blocked purchases, predecessor skips, duplicate ranks, empty and foreign choices, a second confirmation and point retention. The Jungle build buys all path ranks first and retries them while nine points remain. The Sunscar build interleaves ranks. Both reach 29 unique purchases, preserve the expected cumulative stats and accept four Manual slots.

| Active | Auto condition | Cooldown | Purchased maximum observed in Auto and Manual |
|---|---|---|---|
| Fan of Blades | 3 eligible enemies in a cluster or a targetable boss | 7 s | 14 blades with three hits each |
| Dancing Blades | Nearest enemy below 4 m with an eligible threat | 10 s | Five blades orbiting at 2.85 m |
| Thousand Cuts | 5 eligible enemies in the ranked area or a vulnerable boss | 16 s | Heavy X after the sequence |

The runner checks use controlled enemy senses and durable targets. Existing B03–B05 tests cover individual flight, timing, damage and overlap rules. Gameplay tuning, animation, equipment, movement, camera behavior and saves are unchanged.

## Local results

The project was unlocked. Focused Editor runs covered the content changes, progression, combat handlers, tree callers, hero unlock, live scene and existing Dervish input. The change adds data to existing systems without changing shared combat logic or the save schema. Full suites, device testing, path restoration and final balance remain outside B06a.

The job prefixes identify local `Logs/UnityChecks/<job>/results.xml`. Each start was later than submission. Every run had zero inconclusive and zero skipped cases.

| Job | UTC start | Mode and scope | Total | Passed | Failed |
|---|---|---|---:|---:|---:|
| 68556 | 12:42:09 | EditMode · path, tree, catalog, roster, localization, campaign, base resume, controls, Heroes and look | 282 | 280 | 2 |
| 27f15 | 12:45:49 | EditMode · B03–B05 combat, base skills, runner, level flow, both new fixtures, Dervish controls and text | 243 | 241 | 2 |
| 2f054 | 12:47:18 | PlayMode · SaveShelter, level-one Dervish in both places, initial choice and equipment checks | 14 | 14 | 0 |
| 9d170 | 12:49:21 | EditMode · progression, unlock, HUD, TreeScreenTests, PathLookViewTests | 122 | 122 | 0 |
| 8597b | 12:58:14 | PlayMode · final stage 7 and 25 choice cases, Buried King unlock, focus/cast/Glide by keyboard and pointer | 5 | 5 | 0 |
| 5a65f | 12:59:58 | EditMode · final path fixture with per-rank passive assertions | 3 | 3 | 0 |

**Final scope** uses the latest result per fixture for EditMode, replacing both earlier full-build parameters with the campaign cases. PlayMode keeps the 12 shelter and level-one cases plus the final five. EditMode recorded **623 total, 622 passed, 1 failed, 0 inconclusive**. PlayMode recorded **17 total, 17 passed, 0 failed, 0 inconclusive**. All 19 new EditMode and both live choice cases passed.

- `LocalisationSweepTests.Pseudo_IsTheGeneratorsOutput` still reports padding in `ui.menu.continue.stage`, `ui.home.info` and `ui.home.roleInfo`. Those three rows match the B05 baseline. They were left untouched. All 42 added rows match the generator.
- `DervishControlTests.BothDoors_BaseRowWithLockedChoiceAndNinePurchases("English",False)` expected the larger single-row comparison with no scrolling. The updated check requires scrolling exactly when the text exceeds the viewport. Both languages passed in 27f15.
- `BladedancerProgressionTests.PurchasedActive_ReleasesMaxRankThroughRunner(3,True)` and `(3,False)` compared the computed radius to a literal by exact tuple equality. The radius now uses a 0.0001 m tolerance. Both passed in 9d170.
- The launcher checks fixture names after Unity finishes. The initial layout filename did not identify its partial class. The correct TreeScreenTests ran in 9d170. Method filters in 2f054 also caused launcher diagnostics despite the passing XML. The final PlayMode run used the pinned Editor directly with method filters.

Profile and checkpoint SHA-256 values matched before and after PlayMode. SaveShelter left no pending folder. C# whitespace and Git diff checks passed. Stop before B06b.
