# B06c · Bladedancer checkpoint review

The owner approved B06b at `481a360d` on 2026-12-23. [Implementation plan](Dervish-Implementation.md) · [Unity recording](../../art/Dervish/Review/B06c-Continue.mp4)

## What survives

The checkpoint is taken at the start of a run and when a nonfinal stage clears. The latter already names the next stage. Walking through the gate preserves the current live path and the existing cooldown policy. **Quit keeps the last completed write.** Purchases or toggles made later in an unfinished stage are not automatically saved. Defeat and final victory retire Continue.

The current v5 profile and v8 run contain all the required permanent information. No schema, migration, combat, art, camera, balance or UI changes were needed.

1. `RunRecorder` records ordered node IDs, six Manual slots including holes, HP, persistent shield, level, XP, points, clock, economy and progression lists, mode, stage, hero, seed and all five random streams. `SaveWriter` updates the boot-scoped `SavedRun` and queues the JSON write. It retires once on death or campaign completion. Ordinary disposal leaves it intact.
2. On cold boot `LocalJsonSaveStore` decodes the files through `SaveMigrations`. Menu Continue sends the saved snapshot through `PendingRun`. The run installer recreates the random streams. Mode and stage select the difficulty curves and enemy depth. There is no separate difficulty field.
3. `RunSession.Start` calls `PathFlow.TryDerive` on the purchases, installs the matching path silently, restores level growth and replays gated ranks once. It then registers learned active skills in purchase order before `SkillRunner.Restore` applies Manual slots. Unlisted skills default to Auto. Stale IDs leave holes. Health restoration sees the final maximum.
4. `RunStarted` sees the complete build. `PathLookView` applies B02 without `PathChosen` or a shimmer. Startup immediately writes the opening snapshot using the pre-spawn stream positions. The tests read disk at Clear and again in Menu **before** tapping Continue.
5. The free choice has no v8 marker. It persists across a live gate even without path purchases. Loading that checkpoint reopens the choice at an eligible level. A single purchased path rank identifies Bladedancer, even with no base purchases.

### Windows write failure

A rapid overwrite in the first disposable full-build test failed with “Unable to remove the file to be replaced.” The in-memory snapshot could be newer than the disk file. The same symptom occurred during earlier Dervish rehearsals. [LocalJsonSaveStore](../../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) now retries the same atomic replacement on Windows at most twice, waiting 1 ms per retry, only for an I/O exception while both names exist. It never deletes the destination to get past a lock. A persistent failure still reaches the caller. [Store tests](../../Assets/_Project/Tests/Game/Adapters/LocalJsonSaveStoreTests.cs) read back 30 successive stage numbers and held a file exclusively, verified the prior stage survived the fault, then wrote successfully after release. The resume test also checks the timestamp against the mirror to catch a stale same-build read.

## Build and combat evidence

[BladedancerResumeTests](../../Assets/_Project/Tests/Game/Composition/BladedancerResumeTests.cs) used temporary directories and fresh run scopes. The control bought skills through live commands. Each of three successive restarts read a newly written file before repeating the same 360 moving ticks at 20 ms against a durable target. Each pass compared ordered purchases, points, HP, XP, Manual slots, active IDs, modes, cooldowns and 23 calculated stats with modifier counts. Combat comparisons included each emitted wave, applied damage, casts, cuts and per-tick Flow, Trance, Rhythm and orbit state.

| Case | Result |
|---|---|
| Level 11, one purchase | Blade Mastery alone or Manual Fan of Blades alone. Nine spare points and 1.25 XP survived. |
| Partial and full | 14, 21 and 29 purchases, including interleaved tiers, base first and path first. No additional choice event during restoration. |
| Level 30, four Manual | Each of the four matched runs recorded 42 waves and 893.0161 damage, including 14 Fan waves, Razor follow-ups and a Cuts finisher. |
| Invalid purchases | A level 10 path rank and an orphan second rank failed before RunStarted. Missing and stale slots did not displace a valid sixth slot. |
| Older heroes | First ranks from every branch of Marksman, Skirmisher, Echo Archer, Packleader, Axe Master and Soul Bond derived the original path. Existing v1–v8 and profile fixtures ran through the supported migration chain. |

| Full build | Live and each replay |
|---|---|
| Level growth | Max HP 187, weapon damage 15.8, 29 modifiers each |
| Movement and attacks | 3.41 m/s, 1.54 attacks/s, Glide cooldown 1.5 s |
| Blade Mastery | Damage ×1.12, width ×1.15, 12 + 2 m range, one additional hit |
| Razor Dance | Damage ×0.35, side upgrade 1, two hits |
| Flow and Trance | Four hits to trigger, four shots, Finale damage factor 1, radius 4, push 1.5 |
| Perfect Rhythm | Five stacks maximum, 3% speed per stack, 8% full bonus |
| Wind Barrier | 15% for 2 s when granted. Dervish has zero permanent shield capacity. The shared resume suite covers a nonzero persistent shield. |
| Active cooldowns | Crosswind 6 s, Fan of Blades 7 s, Dancing Blades 10 s, Thousand Cuts 16 s |

**Transient work.** Forced recorder samples during protected Glide with Trance, Rhythm and waves, during a pending cast with five orbiters and during an active cut sequence with poison and Wind Barrier all reopened with the permanent build intact. No granted shield, Glide protection, poison, status, orbit, wave, Finale, pending swing, Flow, Trance or Rhythm remained. All four skills were ready. An additional 90 ticks without a target produced no delayed cuts, cast endings or waves. The matched combat replay checks Rhythm timing without carrying prior stacks or decay. [D11 cold-start tests](../../Assets/_Project/Tests/Game/Composition/DervishResumeTests.cs) separately recreate Boot, advance all five streams, retain the earlier base-only build and check profile history, locale, settings, unlocks, selections, best stage and Shards.

## Unity checkpoint and appearance

[DervishCampaignTests](../../Assets/_Project/Tests/PlayMode/DervishCampaignTests.cs) uses the sheltered Boot scene, Heroes selection, Places, the production dev start handlers, Pause, real tree buttons, Skills toggles, the gate, Quit and Menu Continue. The fixture supplies an unlocked disposable profile, protects the player during setup, damages spawned enemies to shorten clears and supplies five durable targets for the Jungle overlap. The stage director, payouts, disk reads, new scopes and UI are live. Normal Play after Home starts at level 1.

| Stage 25 → 26 | Jungle | The Sunscar |
|---|---|---|
| Purchase order | Nine base ranks then 20 path ranks | 20 path ranks then nine base ranks |
| Manual S1 → S4 | Thousand Cuts, Dancing Blades, Fan of Blades, Crosswind | Crosswind, Dancing Blades, empty, empty |
| Auto | None | Fan of Blades, Thousand Cuts |
| Disk and two Continues | Level 30, HP 187, shield 0, XP 0, points 0 | Level 30, HP 187, shield 0, XP 0, points 0 |

The p5 disposable v8 files under `Logs/B06c/p5` matched byte for byte within each place after excluding `writtenAt`. Both showed 180 Essence, 2.20 s of run time, 186.99997 HP before display rounding, no rerolls and empty banish, pact and ordeal lists. The stage-26 saves contained these stream positions.

| Place | Seed | Spawn | Offers | Affixes | Drops | Misc |
|---|---|---|---|---|---|---|
| Jungle | 12770218 | 12582855229161732051 | 1348706673159872627 | 3226405398476115339 | 1249360048262742934 | 6968303059658223694 |
| The Sunscar | 12795750 | 7628689711426179855 | 14361312770383605168 | 18404219351187520571 | 4912946647433532290 | 16664235370125753595 |

The 28.7 s silent video at 1280 × 720 and 30 fps combines 403 live frames with stills held for reading. Each place includes 30 consecutive close-up frames during passage and after each Continue. The two gameplay sections contain 139 and 84 consecutive frames. The review camera uses a temporary close-up for equipment. The normal Run camera shows gameplay. The Menu preview was resized to the capture canvas before rendering. Inspect the skin in Run since Menu shows the base hero. The full video decoded cleanly. Set `SOULVAIL_CAPTURE` to an empty local output folder and run `BladedancerCheckpoint` to reproduce the frames and disposable saves.

[DA10 before choice](../../art/Dervish/Review/B06c-Base.jpg) · [B02 before Quit](../../art/Dervish/Review/B06c-BeforeQuit.jpg) · [Menu at 26](../../art/Dervish/Review/B06c-Quit1.jpg) · [First Continue](../../art/Dervish/Review/B06c-Continue1.jpg) · [Second Continue](../../art/Dervish/Review/B06c-Continue2.jpg) · [Fresh Play](../../art/Dervish/Review/B06c-Fresh.jpg)

[All 29 purchases](../../art/Dervish/Review/B06c-Tree.jpg) · [Manual HUD](../../art/Dervish/Review/B06c-Continue1-Run.jpg) · [Manual Skills](../../art/Dervish/Review/B06c-Skills.jpg) · [Mixed HUD](../../art/Dervish/Review/B06c-Sunscar-Continue1-Run.jpg) · [Mixed Skills](../../art/Dervish/Review/B06c-Sunscar-Skills.jpg) · [Combat after Continue](../../art/Dervish/Review/B06c-Combat.jpg)

[DervishLookCheck](../../Assets/_Project/Tests/PlayMode/Support/DervishLookCheck.cs) compares the actual resumed body with the live pre-choice rig. The hierarchy, secondary paths, local scales, bone order, root, controller, bounds and Pearl material matched. B02 replaced exactly three existing renderers, with one material each, no props and no residual tint. Both fan trackers referenced the current mesh and transformed tip. The first moving primary released Right. Glide Pearl appeared during protection, turned off by landing and followed the current skin. Death, Flinch, Glide and cast layers started clear. A fresh Play after defeat restored DA10. The shared [look fixture](../../Assets/_Project/Tests/Game/Views/BladedancerLookTests.cs) also checks reapplication, mask and bind pose compatibility, tip histories and disposal.

The unranked live 24 → 25 kept its choice. The ranked 24 → 25 and 29 → 30 checks quit at Clear, before walking through the gate. The first Fan rank alone restored B02. A second Fan rank survived into the final boss. Defeat and final victory each paid once, removed the checkpoint in memory and on disk and hid Continue. The same profile then started Beastmaster, Ranger and a fresh Dervish. The previous base-only D11 cases also ran in both places.

### Verification notes

Unity 6000.3.23f1 Windows batch, 2026-12-23. The worktree was unlocked. Scope followed the persistence, path, skill and shared writer risks. No migration or broad combat change was needed. Full campaign regression, physical devices, performance and balance remain with B07. Interruption here means dropping the scopes after a completed disk write or quitting before gate traversal. No physical power loss or mobile process kill was simulated.

- e1 failed `BladedancerResumeTests.PurchasesAndCombatMatchThroughThreeDiskRestarts(29,True)` during replacement. The bounded Windows retry and latest-write assertions passed on repeat.
- p1 and p2 each failed `DervishCampaignTests.BladedancerCheckpoint("mode.jungle")` and `("mode.sunscar")`. The first probe indexed an enemy before the arrival delay elapsed. The second sampled the Pearl before LateUpdate. The fixture now checks for an available target and observes the rendered protected frame. No changes to gameplay timing.
- The class-only summary in `Tools/UnityChecks.cs` cannot match method filters in p1–p3. Counts use the fresh NUnit test-case records. The final PlayMode checks used the pinned Editor directly with explicit method filters. The Editor also emitted existing inactive enemy animator warnings during pool construction (ApexView and DuneclawView).
- e4's launcher also flagged two source filenames as unmatched fixture names. Both `StageFlowEntryTests.cs` and `StageFlowClearGuideTests.cs` declare the partial `StageFlowTests` fixture. Its 76 executed cases include `Arrival_WithEntry_WalksToStart` and `Clear_SlowMotionAfterCleared`.
- **989/989 EditMode and 47/47 PlayMode** by latest unique case in the final fixtures. Zero remaining failures, skips or inconclusive results. This excludes the earlier unparameterized stale-slot test superseded by both disk cases. All XML starts followed submission in UTC. The final PlayMode run repeated the two capture cases after adding the arrival sequence, preview sizing and disk copies.

| Run | Submit UTC | Start UTC | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---:|---:|---:|---:|---:|
| e1 | 14:47:39 | 14:48:04 | 9 | 8 | 1 | 0 | 0 |
| e2 | 14:49:11 | 14:50:38 | 841 | 841 | 0 | 0 | 0 |
| e3 | 14:55:20 | 14:55:49 | 16 | 16 | 0 | 0 | 0 |
| e4 | 15:06:48 | 15:07:28 | 175 | 175 | 0 | 0 | 0 |
| p1 | 14:52:10 | 14:52:28 | 5 | 3 | 2 | 0 | 0 |
| p2 | 14:54:15 | 14:54:32 | 2 | 0 | 2 | 0 | 0 |
| p3 | 14:56:01 | 14:56:18 | 2 | 2 | 0 | 0 | 0 |
| p4 | 14:57:44 | 14:58:00 | 47 | 47 | 0 | 0 | 0 |
| p5 | 15:07:59 | 15:08:13 | 2 | 2 | 0 | 0 | 0 |

EditMode covered the local JSON adapter, migrations, recorder, writer, saved run, resume, install, progression, path, tree, skill runner, controls, visual binding, combat, scaling, terminal and stage fixtures. PlayMode covered SaveShelter (10), BootSmoke (6), DervishCampaign (11), DervishMotion (1), DervishVisual (3), AxeMasterCheckpoint (4), BondG10 (4) and SoulBondCampaign (8). Exact filters and local XML paths are in `Logs/B06c/{e1–e4,p1–p5}` under `filters.txt` and `run.txt`. The stage 7 check previewed at level 10 before granting XP through LevelTracker. The stage 25 check exercised choice, shimmer and live casting.

C# formatting, links and whitespace passed. The original save set contained only `profile.json`. Its SHA-256 remained identical before and after the sheltered tests. No run file or shelter remained. Local manifests are in `Logs/B06c/before.txt` and `after.txt`. Stop for owner playtest and approval before B07a.

## Safe owner review

**Automatic isolation.** In Unity use Window → General → Test Runner → PlayMode, select `DervishCampaignTests.BladedancerCheckpoint` or `ChoiceAcrossPassage` and let the runner finish. These use [SaveShelter](../../Assets/_Project/Tests/PlayMode/Support/SaveShelter.cs). It parks both original files before Play, records absence and restores them after Play. Avoid a concurrent session. If the Editor is killed and a `PlayModeShelter` directory remains, keep ordinary Play closed and recover the sheltered files first.

**Hands-on isolation.** Ordinary Play and Test start (dev) both write real progress. The test shelter does not run when pressing Play manually.

1. Close Unity and the game. Open `%USERPROFILE%\AppData\LocalLow\Soulvail`. Verify there is no pending shelter. Rename the inner `Soulvail` folder to a unique unused backup name. Keep a second copy elsewhere. Record the names and SHA-256 hashes of any `profile.json` and `run.json`. Leave the original path empty for a disposable profile.
2. Open [Boot](../../Assets/_Project/Scenes/Boot.unity) and press Play. If locked, use the Test start (dev) place arrows to reach `mode.sunscar` at stage 30 with an available hero, spend points and defeat the Buried King. Return Home. Select Heroes → Dervish → Select, then choose Jungle or The Sunscar. Check that the dev panel names the intended place, since its place arrows override the menu. Use its stage arrows to reach 25 and press Start.
3. Open Pause → View Tree. Spend the nine base points, select Bladedancer → Choose and buy all 20 path ranks. The free choice leaves points unchanged. Alternatively buy the path first. Open Pause → Skills. Switch to Manual in the order Thousand Cuts, Dancing Blades, Fan of Blades, Crosswind. For a mixed run use only Crosswind and Dancing Blades. Note the slot numbers.
4. Clear the boss and enter stage 26 through the gate. While paused, inspect a copy of the disposable `run.json` before continuing. Expect v8, stage 26, level 30, zero points, 29 node IDs and the chosen slot order. Use the skills and Space to gain temporary effects. Quit from Pause before clearing 26. The menu shows Continue · Stage 26. A change to a toggle since Clear should roll back.
5. Press Continue. Check the B02 guard, headpiece and both fans immediately, with no choice flash. Verify the filled tree, the Skills ranks and slots, HUD badges and cooldowns. Move and attack, then Glide. Flow and Rhythm start empty, temporary protection and effects must be earned again. Repeat Quit and Continue. The same four hits should trigger four Trance attacks. Compare exact hidden stats with the EditMode fixture above.
6. For the unranked case choose without buying a path rank. Cross a stage live, then Quit and Continue. The live choice survives, the restored tree may offer it again. Repeat with one rank to keep the appearance. After defeat or victory use Home and Play. Check the empty DA10 run and missing Continue.
7. Close the Editor. Rename the entire disposable folder to a separate unused name. Restore the original folder name and compare the file set and hashes before reopening Unity. Do not merge the two folders.
