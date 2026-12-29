# AR37 · Prove device and rendering budgets

**AR37 engineering complete · 29 December 2026.** The measured Editor rendering budgets pass across all three forced policies. Physical Android certification remains mandatory before production. See the [implementation status](Arena-Implementation.md#performance-envelope) and [device checklist](#outstanding-release-gate--physical-android-checklist).

## Decision and contract

| Target | FPS and interval | Draws / frame | Triangles / frame | Lighting |
| --- | --- | --- | --- | --- |
| Low Android | 30 · 33.333 ms | <50 | <100,000 | Ambient only, no shadows or post |
| Mid Android | 60 · 16.667 ms | <100 | <300,000 | At most one directional, no realtime shadows |
| High Android | 60 · 16.667 ms | <100 | <300,000 | Same as Mid |

[GameDesign §11](../GameDesign.md) describes generic crowds. The specific Arena plan controls admission on **every** tier. Keep 18 combined active or reserved bodies including summons, 32 projectiles, full indicators and unchanged skill, damage, progression, reward and save rules. Require zero warmed simulation allocations and <1 ms Core Tick at 18 on Low hardware. Equality with a strict limit fails. Count draws separately from batches, SetPass and debugger events. A cap, a desktop GPU timing or an Editor run cannot certify Android FPS or the Low Tick limit.

## Continuation from `eb5cd7be` · 29 December 2026

### What changed

- **HUD and bars.** Used the production Run scene, skill arc, status rows, boss and objective UI. Disabled only the diagnostic overlay that is absent in a non-development player. A Unity bake packs 83 source sprites, including the built-in control masks, with source pivots, borders and density. Rebuild through **Soulvail → Art → Rebuild Arena HUD atlas** after changing the art. Unknown art and tiled fills keep their own bindings. The 2048² page also contains one small solid fill. Sprite dimensions round to whole texels during packing. The shared world canvas carries the health, ghost, badge and status graphics of pooled actors. The animated anchors remain with each actor. Visible bars are ordered far to near. Fixed status slot sizes are assigned at construction and unchanged positions and icon bindings are left alone. Cooldowns, changing fills, text and camera motion still update. These changes apply to Arena.
- **Effects.** Kept the previous opaque projectile instancing. The new path captures prepared views once, restores their previous visibility before collection and reuses dynamic output meshes. Opaque groups require the same whitelisted material, layer, tint and emission. Trails and lines use camera-baked geometry. The arrow, spit and volley trail materials write depth. The additive Shaman pulse stays on its original renderer. Straight-alpha spans combine compatible particle, mask and posed skin geometry. They carry per-vertex tints, gradient colours, front-face policy and warning mask UVs. Sort by order and descending camera distance, split at incompatible submissions and keep marks on their own order. Keep the span centred on its first sort key and expand the bounds for the whole union. Emitters and animators continue while their source draws are suppressed. Singletons, unreadable static inputs, oversized groups and unsupported geometry retain ordinary renderers. Only suppress originals after an output is ready. This introduces CPU skinning and mesh upload work. Recheck both the CPU cost and transparent overlap on each target GPU.
- **Geometry.** Combined the seven matching Cloud Bell pieces once with Unity `CombineMeshes` using floor inverse × piece local-to-world. Kept all 18,484 triangles, per-vertex banner weights, original editable pieces, colliders and NavMesh. The wider bounds can submit 692 extra frieze triangles. The untextured Shade body went from 8,645 to 1,499 triangles. Blender 4.1 welded coincident positions within 0.00001 and applied triangulated collapse toward 1,500. Kept the strongest four interpolated weights per vertex, normalized them and retained bone indices, bind poses, bounds and separate animated bow. Slow Frost and Shade Burst use a radius 0.5 icosahedron (20 triangles per particle). No changes to particle counts or lifetimes, simultaneous statuses, summons, playable content or simulation.
- **Rejected experiments.** A first dynamic submission experiment produced attractive counters while losing visible bodies. Inspection caught it despite green gameplay assertions. Rejected those results. Corrected double application of skin scale, emitter culling when a source is suppressed and built-in mask sampling before the final passes. Retained checks compare combined enemy indices, packed sprite geometry and authored Bell positions and colours.

### How to reproduce the comparison

Pinned Unity 6000.3.23f1 on the same Windows host. Base is the previous commit with the release HUD configuration. Low, Mid and High force the shipping presentation policy on the same Mobile URP asset. Desktop D3D12 at 1280×720 with the automatic camera and root overlays attached to that camera for headless graphics. The separate D3D11 Game view pass leaves overlays in their native screen space. No manual rendering in the sample loop. Read back the existing target for inspection. Keep Editor time, screenshot IO, JIT, profiler and concurrent Android build work out of device claims.

Used the previous pressure driver and seed 4 route below. For each of the seven full trees, sustain 18 for 320 updates at 0.05 simulated seconds. Retain indices 2–319, including readback frames. Compare the same indices and use independent per-counter maxima. Record Rest and the projectile boundary separately. Reject shot 33, observe the next update, refill, hold simulation and sample the third render at 32. The injected shots share an origin and direction. The cap case verifies admission and simultaneous rendering, while ordinary skills provide moving trails. The W1–30 route includes native summons, W11 Hazard, solo bosses and the W20 pair. Warmed simulation allocation tests use Core boundaries, independent of allocations in these Editor probes.

### Results

[Render distributions](Arena-AR37/continuation-render.csv) · [Per-render samples](Arena-AR37/continuation-samples.csv) · [Pressure](Arena-AR37/continuation-pressure.csv) · [Waves](Arena-AR37/continuation-waves.csv) · [Seven builds](Arena-AR37/continuation-crowd.jpg) · [Encounters](Arena-AR37/continuation-waves.jpg)

Max **draws / triangles**. Each camera crowd cell covers 318 samples. Screen Low uses the production overlay and its own Game view dimensions. Base is the previous implementation on Mid. FinalLow, FinalMid and FinalHigh supply the D3D12 crowd and LiveLow supplies the native column. The route columns use Low, Mid and High, before the final tree extension. The route does not sample the open tree. The support pulse exclusion followed the Low and Mid route runs. No support pulse appeared in their sampled route inventory. The later High route and final crowd runs cover the exclusion.

| Path | Base | Low | Mid | High | Screen Low |
| --- | ---: | ---: | ---: | ---: | ---: |
| Marksman | 159 / 88,564 | 45 / 79,720 | 45 / 79,720 | 45 / 79,720 | 44 / 79,961 |
| Skirmisher | 139 / 75,640 | 37 / 76,332 | 37 / 76,332 | 37 / 76,332 | 37 / 77,403 |
| Echo Archer | 164 / 208,176 | 37 / 94,734 | 37 / 94,754 | 37 / 94,714 | 39 / 95,235 |
| Packleader | 162 / 103,355 | 48 / 96,305 | 48 / 96,305 | 48 / 96,305 | 48 / 96,746 |
| Axe Master | 155 / 89,817 | 44 / 82,469 | 44 / 82,469 | 44 / 82,469 | 36 / 82,950 |
| Soul Bond | 141 / 87,993 | 47 / 91,484 | 48 / 91,548 | 48 / 91,548 | 47 / 91,965 |
| Bladedancer | 108 / 89,164 | 44 / 89,856 | 44 / 89,856 | 44 / 89,856 | 44 / 90,097 |

- On all three policies the held-cap sample with 18 bodies and 32 simultaneous projectiles gave 31 / 81,884. Native Low gave 34 / 83,737. The earlier post-admission poll with 31 remaining was 93 / 102,260 before and 30 / 81,514 after. Each camera policy set the intended 30 / 60 / 60 target with 0 / 1 / 1 enabled lights and zero sampled shadow casters.
- All 3,316 combat samples per route matched the Base body and shot census. Peak draws went from 82 to 38, peak triangles from 51,358 to 52,062. Low W5 solo went from 46 / 33,088 to 14 / 33,780, W10 solo from 61 / 32,275 to 16 / 32,967, W11 Hazard from 55 / 42,159 to 22 / 42,851 and W20 pair from 82 / 42,255 to 31 / 42,947. W16 Elite retained the highest triangle count. All 30 waves matched objective, adds, warnings, kills and payout, including 310 due at W20 and 505 at W30.
- All seven stress paths matched peak workload, cast sets and duration. Independent scene starts are not locked to identical simulation timestamps. Low and Mid had one extra live shot on Axe Master indices 296–301 compared with Base and High. Native Low had one fewer Echo shot at 291 and 305. The same variation occurred within a single tier across runs. Keep these samples. The deterministic check is the separate identical-fact replay, including the state, plan, RNG and reservation boundaries described below. No policy enters simulation.
- The D3D12 draw recorder agreed with UnityStats throughout. In the interactive LiveLow pressure window 84 of 2,226 draw samples differed from the recorder. The recorded counter spans Editor frames. No draw or triangle budget is derived from averaging or subtracting diagnostic overhead.

### HUD and CPU evidence

[Native overlay deltas](Arena-AR37/continuation-hud.csv) · [Paused panels](Arena-AR37/continuation-panels.csv) · [Profiler markers](Arena-AR37/continuation-profiler.csv) · [Frame Debugger](Arena-AR37/continuation-debugger.csv)

The earlier development-overlay M2 Echo peak was **165 draws / 208,688 triangles**. Repeating with only the release HUD brought that to **164 / 208,176**. The development diagnostic accounted for very little of the excess. For the separate native D3D11 test, freeze at pressure index 201, record the twelfth frame with everything visible, then temporarily disable the root screen canvases, then the world canvases, waiting twelve frames each. Restore before continuing. These diagnostic subtractions isolate actual HUD cost. The budget measurements always keep all gameplay UI.

| Frozen view | Full draws before → after | Screen contribution | World contribution | Remaining scene |
| --- | ---: | ---: | ---: | ---: |
| Marksman | 143 → 38 | 25 → 6 | 48 → 1 | 70 → 31 |
| Skirmisher | 90 → 33 | 26 → 7 | 16 → 1 | 48 → 25 |

The visible HUD triangle differences stayed identical at 254 screen and 174 world for Marksman, 238 and 52 for Skirmisher. The native Skirmisher frame debugger at index 225 recorded 34 events including skinning dispatches, batched scene meshes and six screen-UI events. Event count differs from draw count. The HUD isolation and Profiler runs preceded the final paused panel additions to the sheet. The final native seven-build run includes them.

A fresh seed-4 Ranger reached Rest with a full point bank. Hold each path preview, fully bought tree and skills panel across four native Low renders. The first atlas attempt cut choice from 53 to 43 and tree from 57 to 51. Packing otherwise white rank fills brought the tree to exactly 50, still a failure. Including the window chrome brought choice to **33**, tree to **41** and kept skills at **40**. Triangle counts remained 31,134, 31,147 and 30,611. The panel test buys ranks through the public buttons. Paused measurements cover these screens at Rest. They do not exhaust arbitrary combinations of paused combat, content and screen size.

Native Mid Skirmisher raw CPU profile, frames 2–47 of the same capture window. Nearest-rank frame sums in milliseconds. Marker scopes nest. The machine was shared and compilation overlapped the new trace, so compare broad costs with care.

| Main-thread marker | Before p50 / p95 | After p50 / p95 |
| --- | ---: | ---: |
| Canvas.BuildBatch | 0.040 / 0.071 | 0.032 / 0.042 |
| PlayerUpdateCanvases | 0.414 / 0.633 | 0.430 / 0.847 |
| WillRenderCanvases | 0.390 / 0.606 | 0.410 / 0.826 |
| RunScope.LateUpdate | 0.042 / 0.061 | 2.212 / 2.634 |
| CombineMeshes | absent | 1.002 / 1.250 |
| MeshSkinning.Skin | absent | 0.195 / 0.240 |

Canvas batching remains active on all 46 frames. Reduced submissions did not eliminate rebuilds or bring down total canvas time. Posed meshes cost additional CPU and dynamic uploads. The new draw budget has little room for extra submissions. Measure this tradeoff on Low before production, including the additive pulse, individual trail colours, contact overlap, particle gradients and the atlas footprint. The seven-build D3D12 diagnostic uses one render per update. In the interactive multithreaded Editor, the recorder occasionally reports zero then the sum of adjacent frames. Keep its raw readings separate from per-render UnityStats.

### Real-time soak and ownership

[Intervals](Arena-AR37/continuation-soak.csv) · [Memory and owners](Arena-AR37/continuation-memory.csv) · [Pool census](Arena-AR37/continuation-pools.csv). The isolated Mid D3D11 run used the same continuous callback and assistance as S3, from 12:47:14 UTC. Reached W95 at 1,800 s and W100 at 31 min 19.342 s. Across 103,498 intervals through the last callback, 100 clears and 277 casts, no observed divergence in the checked combat windows. Peak combat counters were 42 draws and 59,602 triangles. Two W12 Rest frames during specialization reached 52 and 57 draws. This run preceded the final support pulse exclusion. A separate pressure replay covers that effect.

| Window in seconds | Intervals | Mean Editor FPS | p50 / p95 / p99 / max interval in ms | >50 ms |
| --- | ---: | ---: | --- | ---: |
| 60–360 | 17,514 | 58.384 | 16.667 / 22.194 / 42.798 / 144.990 | 100 |
| 1500–1800 | 17,942 | 59.804 | 16.659 / 18.307 / 22.204 / 86.157 | 4 |
| 0–1800 | 98,781 | 54.880 | 16.678 / 38.925 / 56.183 / 425.216 | 1,761 |

The 205 observed writer busy periods had p50 / p95 / max of 49.75 / 87.60 / 797.89 ms, including scheduling and acknowledgement. They include time off the main thread. The average missed 60 on a shared desktop. Concurrent IL2CPP compilation and other Editor runs overlap the poor middle windows. Compiler priority was lowered during the run. The worst interval ended in W51 without an observed busy writer. Attribution needs a dedicated trace. The Editor GC generation counter changed from 195 to 232. These intervals include Editor and probe work. They establish neither a phone frame rate nor thermal behaviour.

All 59 pools held the same creation counts (419 combined) from entry through W100 and returned to zero active at Finish. Between minute 5 and minute 30, mesh count stayed 962, particle systems 273, canvases 149, materials 157, transforms 10,393, writer and enemy listeners 5 and 3. Graphics allocations rose 0.61 MiB. Process private bytes grew 63.75 MiB from minute 10 to minute 30. External sampling began after minute 5 because in-process OS counters returned zero. Do not infer native leak freedom. Home had no Run scope, player owner, run input device, enemy listener or Arena slot, and the isolated wallet held 2,055 Shards.

### Visual inspection and test ledger

[Mirrored combat](Arena-AR37/continuation-landscape.jpg) · [Test executions](Arena-AR37/continuation-tests.csv) · [Fixtures](Arena-AR37/continuation-fixtures.csv)

In Unity, mirrored the simulated 5% side cutout and 2.5% vertical insets at 1280×720. Froze the scene and let it render three frames per orientation. All nine pairs matched on draws and triangles. Inspected W5, W11, W20, Echo Archer and Packleader. Both boss tracks, warning edges, arrows, cyan Shades, pulse and summon silhouettes were visible. As before, bars and status icons overlap where several bodies share the same contact point. These tests use desktop input and simulated insets.

The CLI used a separate NUnit XML per invocation, checking submission UTC, selected cases and counts. No owner Editor or MCP session was available. The unlocked original workspace and a local test copy used the pinned Editor. The copy redirected saves to a disposable directory. Raw traces, test-only instrumentation and APKs stay out of version control. The historical Life2, process restart, storage fault and compatibility results below still apply to unchanged code. They are separate from these executions.

- Selected EditMode **855 total, 836 passed, 0 failed, 0 inconclusive, 19 skipped**. All skips were HudArt source comparisons requiring the absent external UI_v2 PNG directory. Includes 300 ArenaFlow cases, all seven PresentationCannotChangeArena full replays and all seven ContinuousBuild allocation checks with 250 measured clears. Warmed Core simulation met zero allocations. This excludes presentation, storage and Editor instrumentation. New coverage checks the Bell vertex and banner data, atlas pivot, density, border and fallback, and blend compatibility in the Run scene.
- The initial Low diagnostic passed the full route but two Boot waits timed out under concurrent compilation (Marksman and Axe Master). Both passed with the same timeout in LowCrowd and FinalLow. A temporary native probe missed an EventSystems import. Fixed the probe and verified NativeMid. The seven path tests in each final pressure run use the original caps. The eighth case holds the paused panels. The first stage of each panel capture uses the untouched production binding. Separate, subsequent experiments reapply the atlas for comparison.
- Regression PlayMode **180 total, 179 passed, 1 failed, 0 inconclusive, 0 skipped**. All seven full-crowd checks, 20 public retries and 12 paired victories passed. The failure was `Soulvail.Tests.PlayMode.BladedancerCampaignTests.EarnAndSpendAcrossEveryGate("mode.sunscar")` at 183.752 s against a 180 s timeout.
- PublicViews PlayMode **12 total, 12 passed, 0 failed, 0 inconclusive, 0 skipped**. Includes both slots, storage faults, pause and focus loss during a drag, Retry and double bosses. Inspected left and right landscape captures of the pseudo-localized menu, pause, Save, Finish and results.

- CampaignReplay PlayMode **2 total, 2 passed, 0 failed, 0 inconclusive, 0 skipped**. Fresh Editor after compilation. Jungle took 118.307 s and Sunscar 156.351 s with the same 180 s timeout. All 180 distinct regression cases passed across executions. The broad run itself had the timeout recorded above.

Before running in the original workspace, copied the original profile and Arena files outside the project. The PlayMode shelter parked and restored them. After the last Editor exited, both files matched their original SHA-256 hashes, the other ten checked save and recovery paths remained absent and no shelter remained.

### Android build verification

Both variants built with the existing AndroidBuild.Build entry point on the pinned Editor using the isolated Android project, with task files matched to the workspace. The cache and Gradle work stayed local. Both APKs passed ZIP entry CRC checks, SDK badging and v2 signature verification. ARM64 only, IL2CPP, Vulkan then GLES3, min SDK 25, target 36, application ID `com.soulvail.dev`, version 0.1.0 code 1. Both reported the same two warnings about RuntimePipelineConfig and crash symbols as the first pass.

| APK | Debuggable | Bytes on disk | BuildReport time |
| --- | --- | ---: | ---: |
| [Development](Arena-AR37/continuation-DevF.txt) | Yes | 332,521,344 | 161.30 s |
| [Non-development](Arena-AR37/continuation-ReleaseB.txt) | No | 113,729,478 | 1,112.76 s |

The final Development attempt reused compiled objects. Its warm build time excludes earlier retries. Its compressed entries sum to 219,636,166 bytes, with gaps between local ZIP entries of up to 43,877,983 bytes. No such gaps in ReleaseB. Do not treat the Development file-size difference as a runtime memory increase. Earlier attempts hit the unavailable proxy, a resource failure loading compiler metadata, a native linker failure under disk pressure and insufficient space copying symbols. Used the existing task-local Gradle cache and compressed generated intermediates in the temporary projects to recover. No package or project settings changes. No handset or emulator execution, production signing or distribution.


## Historical evidence · first AR37 pass through `eb5cd7be`

The following results, including the open rendering failures in the original scenario register, describe the earlier pass from `bedecb0d` on 28–29 December. The continuation above supersedes its rendering status. Preserve the controls, failed experiments and earlier lifecycle coverage for comparison. [AR36](Arena-AR36-Verification.md) · [Evidence directory](Arena-AR37/).

## Production changes

- Boot selects the Android policy once. Missing or lower capabilities (reported memory <5,000 MB, <6 logical processors or graphics shader level <45) select Low. At least 9,000 MB, 8 processors and level 50 select High. The remainder select Mid. These are conservative engineering heuristics, pending handset calibration. Memory and core count cannot identify actual GPU throughput. No per-frame switching, new preference or save field. The design draft mentions a settings override and Mid/High post effects. No such override exists in production. AR37 does not add a graphics menu or enable optional bloom and vignette. Texture limits, renderer features, variants, animation evaluation and effect emission are shared across tiers. No dynamic resolution controller was added.
- Android quality index 0 already selects `Mobile_RPAsset`. Keep URP at 0.8 scale, 1× MSAA, SRP batching and no required depth/opaque copy. Disable main-light shadows in this asset. Boot, Menu and Run cameras have no post. Apply light limits at scene load. Low uses trilight ambient to keep faces and equipment readable after removal of direct light. The first flat ambient experiment lost contrast. High uses the same effects as Mid. Desktop Boot keeps the existing 60 target.
- The system power saver requests 30 at startup, scene change and unpaused focus return. The existing pause owner freezes time, requests 30 and restores the previous cap. There is no live battery broadcast listener. Confirm OEM behaviour during a pause and after focus returns. Neither Core nor the admission path references device policy.
- **Shaman** was the main triangle defect. The runtime FBXs carried 179,970 body + 146,765 wood + 33,231 seed triangles. A single enemy already broke both budgets before the floor or HUD. The pinned Blender recipe welds coincident positions, keeps per-corner UVs and collapses the existing meshes to 4,400 + 950 + 350 triangles. Preserve the 23-bone rig, six clips, skinning, staff socket, seed and textures. Tests now check the runtime bounds and UV diversity alongside rig, socket, animation and silhouette tests. No source sculpt changes.
- **Small effects** shared a high-resolution sphere. Replace each 768-triangle sphere on Slow Frost, Stun Sparks and Pitcher Spit with the existing 80-triangle icosphere. Keep all three spark and spit parts, colours, offsets, trails, emission, lifetimes and hit logic.
- **Echo Archer** had seven skinned body submissions per Shade plus a separate bow. Bake matching single-material parts into one mesh in body space. The bake checked bone order, transformed bind poses, absence of blend shapes and the shared material, transformed positions for the unlit shader and kept UVs, bone weights and indices. The serialized 8,645-triangle body shares the old skeleton. Keep the separately animated bow. Two renderers per clone replace eight. No runtime mesh assembly.
- **Opaque projectiles** now collect compatible mesh/material/layer groups during pool preparation and submit matrices per camera in LateUpdate, including frozen frames. Each group uses arrays sized from prewarm. Singletons, overflow, custom property blocks (binding tint), unsupported hardware, trails and transparent feedback retain normal rendering. Each submission lasts one frame. Prior suppression resets before collection. Enable instancing on the shared Ranger and Pitcher materials. No new per-shot material or unbounded matrix queue.
- Keep The Bell Above the Clouds, follow camera, palette, landscape controls, Campaign, Test Start, rigs, combat, content data, save version and settlement architecture. No packages or ProjectSettings changes. The remaining draw pressure comes from multiple distinct skins, trails, world indicators, layered effects and UI. Dropping enemies, hiding warnings or treating all transparent objects as one unordered batch would invalidate the test.

## How to read the measurements

Unity 6000.3.23f1 on Windows, i7-13620H, RTX 3050 Laptop 6 GB. No owner Editor was open when work began. Used the pinned Editor CLI with graphics and separate test logs and XML, including interactive Editor profiling controlled by code. No window input. The original workspace hosted the real-time soak and regression suites. A separate local project copy used disposable save paths, temporary timing hooks and the same production assets. Diagnostic code, binary traces, players and saves are excluded from the commit.

| ID | Purpose and limits |
| --- | --- |
| B1 | Original Mobile pipeline, D3D12, automatic camera. B0 also rendered manually each tick and is excluded. |
| L0 / L1 | Intermediate mesh and lighting experiments, D3D11. Dynamic batching gave negligible draw savings. Retained the ambient gradient. |
| L2 / M2 / H1 | Final Low / Mid / High forced policies. D3D12, explicit Mobile asset even where the copy's desktop quality name reads PC. M2 includes storage timing and snapshot copying. |
| F7 | Interactive D3D11 multithreaded Editor, forced Mid. Frame Debugger and frame timings. F4 used the PC asset and F5 preceded final geometry and instancing. |
| S3 | Original project, Mobile pipeline, D3D11 multithreaded, continuous elapsed-time render callbacks. No screenshots in the timing loop. Other local Unity sessions and Android compilation overlap. |

The automated camera rendered a 1280×720 target with root overlay canvases moved to the camera for batch rendering. The development overlay is visible in many shots. This changes canvas batching compared with a release screen. The counters are genuine UnityStats with ProfilerRecorder draw cross-checks, sampled around the last rendered frame. Actor/shot census and render counters can differ by one frame. The setup poll and first pressure settling poll are excluded. Explicit screenshot rendering can double or triple counts. Exclude its following counter sample at the captured indices. Render-texture readback, file IO, raw profiling, Editor pacing, test allocations and JIT can still affect timings. Never use a diagnostic peak as a shipping-device time.

- [Render distributions](Arena-AR37/render.csv) use nearest-rank p50, p95, p99 and max. `mainMs` includes waiting. Percentages use the exact 1/30 or 1/60 boundary. [Matched samples](Arena-AR37/matched.csv) retain individual integer counters. [Inventory](Arena-AR37/inventory.csv) counts active components and mesh sizes, including repeated parts. Culling, passes and batching prevent direct translation into actual draws.
- [Waves](Arena-AR37/waves.csv) use the production seed 4 Ranger route, assisted survival and controlled damage to reach Rest. Sample the opening 10 or 2 simulation seconds, then clear, save, specialize after W12, finish W30, Retry, lose and return. Fixed 0.05 s capture delta accelerates simulation. These recordings measure workload, not wall-clock throughput. W12 reaches 10 in the measured route. W20 has two bosses and up to three native adds. W20 and W30 pay schedules reach 310 and 505 base due.
- [Pressure](Arena-AR37/stress.csv) sustains 18 bodies for 320 frames (16 simulated seconds per path), including a Shaman and three Pitchers. These are assisted full builds and a synthetic distribution through live production systems. Every frame checks enemy and projectile view ownership against simulation. The driver waits for five natural W1 admissions, calls the normal summon path for 13 extra actors in a ring (one Shaman, three Pitchers and nine frogs), holds their HP high, grants XP and buys 29 ranks. The separate capacity injection reaches 32 and rejects shot 33. One update later some shots have already landed. The cap assertion and that later screenshot have different timestamps.

## Before and after

Each cell gives **draws / batches / SetPass / triangles**. These are matched Unity counters on one desktop, including the Editor HUD. The intermediate column also changes backend and light policy, so the final B1 to M2 comparison carries more weight.

| Workload and sample | B1 before | L0 intermediate | M2 final |
| --- | --- | --- | --- |
| W16 Elite 75 | 64 / 64 / 31 / 397,584 | — | 64 / 64 / 31 / 43,318 |
| Marksman 201 | 148 / 140 / 45 / 551,090 | 148 / 140 / 45 / 88,120 | 145 / 137 / 45 / 87,880 |
| Skirmisher 23 | 152 / 124 / 38 / 435,252 | 151 / 123 / 38 / 76,858 | 122 / 94 / 36 / 75,130 |
| Echo Archer 213 | 179 / 165 / 45 / 616,044 | — | 152 / 138 / 41 / 148,226 |

The W16 decrease exactly equals the 354,266 triangles removed from one Shaman. Skirmisher's 94 batches still cost 122 draws. Across Echo Archer pressure, median / peak draws fell from 157 / 218 to 118 / 165. Peak triangles fell from 625,262 to 208,688. A Mid triangle pass on that workload leaves both a Low triangle failure and a draw failure.

### Frame Debugger and Profiler

[Frame Debugger event list](Arena-AR37/debugger.txt) came from Unity's enabled local Frame Debugger at Skirmisher sample 225. It froze the Editor to read the event list. Of 102 events, seven are skinning compute dispatches, one clears, 40 are in the opaque pass, one draws the sky, 44 are transparent, one blits to the backbuffer and eight are screen GUI. Event 41 is `InstancedMesh`. Five events are SRP batches. No shadow pass. One event can represent multiple draws. The dump leaves unnamed objects blank.

At M2 Skirmisher 23 the inventory includes 26 skinned renderers, 25 trails (23 named Tail), 12 mesh renderers, four lines and five particle renderers reporting seven live particles. Repeated opaque shots benefited from instancing. Individual trail geometry, skin deformation, tint/property blocks and transparent ordering remain costly. The environment is already grouped by structural part and shares Cloud Bell material. A further pass should first isolate the actual release canvas and trail submissions, then test a shared dynamic trail mesh with correct per-shot colour and depth ordering. Compare warning overlap against the same frames. For Low, profile the transparent Shade silhouettes and simultaneous status meshes separately. Preserve their identity and count. A new crowd skinning architecture or graphics settings rewrite is outside this focused correction.

[F7 frame timing](Arena-AR37/timing.csv) uses samples 2–214 with capture counter exclusions, strictly before the debugger pause. Main time p50/p95/p99/max was 16.606/19.578/24.668/33.421 ms across 207 samples. FrameTimingManager returned 199 positive desktop GPU values at 0.173/0.474/18.974/23.670 ms. The timing can lag the camera and include Editor work. Zero GPU samples in batch and the missing Render Thread counter are unavailable data. No Android GPU capture, GPU overdraw timer, power or temperature data was available.

## Tier and workload comparison

[Threshold counts](Arena-AR37/limits.csv). Each route has 3,233 retained combat polls. Each pressure series has 2,170 polls across seven paths (indices 2–319 less 8, 14, 32, 76, 126, 151, 241, 276). The separate shot-cap check is excluded. No shadow casters or mismatches between the two draw counters occurred in these samples. Maxima across columns need not belong to one frame.

| Run | Peak draws / batches / SetPass | Peak triangles | Draw / triangle violations | Main p50 / p95 / p99 / max ms | Over interval |
| --- | --- | ---: | --- | --- | ---: |
| B1 route, Mid limits | 86 / 83 / 40 | 406,136 | 0 / 123 | 16.65 / 16.75 / 19.18 / 1,013.70 | 31.27% |
| B1 pressure, Mid limits | 218 / 202 / 83 | 625,262 | 1,773 / 2,170 | 16.65 / 20.38 / 22.19 / 49.19 | 36.73% |
| Low route | 82 / 80 / 40 | 51,870 | 1,837 / 0 | 33.32 / 33.36 / 33.61 / 47.49 | 28.15% |
| Low pressure | 165 / 155 / 57 | 208,688 | 2,170 / 324 | 33.32 / 33.37 / 33.50 / 44.73 | 32.12% |
| Mid route | 82 / 80 / 40 | 51,870 | 0 / 0 | 16.65 / 16.72 / 18.19 / 1,298.88 | 30.99% |
| Mid pressure | 165 / 155 / 56 | 208,688 | 1,564 / 0 | 16.65 / 16.73 / 22.24 / 104.97 | 35.81% |
| High route | 82 / 80 / 40 | 51,870 | 0 / 0 | 16.65 / 16.71 / 18.30 / 37.08 | 29.04% |
| High pressure | 165 / 155 / 57 | 208,688 | 1,565 / 0 | 16.65 / 16.72 / 21.53 / 37.00 | 35.39% |

The isolated long frames at B1 W9 sample 50 and M2 W1 sample 142 have only 45 and 44 draws respectively. No checkpoint is due at those samples. Cause unresolved. Keep them in the results. A paced interval crossing by microseconds also counts as over budget.

| Mid at 18 | Median → max draws | Peak SetPass / triangles | Peak projectiles / impacts | Evidence |
| --- | --- | --- | --- | --- |
| Ranger · Marksman | 117 → 160 | 54 / 89,076 | 21 / 18 | Volley, Rain, Binding, Snare, Killshot |
| Ranger · Skirmisher | 92 → 140 | 42 / 76,152 | 29 / 14 | Ricochet, Whirlwind, Storm Run, Volley |
| Ranger · Echo Archer | 118 → 165 | 55 / 208,688 | 17 / 20 | Mirror Image, Crossfire, Hall of Mirrors, Volley |
| Beastmaster · Packleader | 134 → 163 | 52 / 103,867 | 3 / 2 | Four companions, Frenzy, Hawk, Pounce |
| Beastmaster · Axe Master | 140 → 156 | 56 / 90,329 | 3 / 2 | Hurl, Whirling Axes, Axe Storm, Pounce |
| Beastmaster · Soul Bond | 121 → 142 | 39 / 88,505 | 3 / 2 | Apex, Challenge, Pounce, Maul |
| Dervish · Bladedancer | 100 → 109 | 44 / 89,676 | 3 / 2 | Crosswind, Fan of Blades, Dancing Blades, Thousand Cuts |

For every final pressure path the diagnostic confirmed 30 FPS target and zero lights on Low, 60 and one light on Mid and High. B1, L2, M2 and H1 match on wave, objective, sampled body/add/warning/shot/impact/ring peaks, kills and due for all 30 waves. Their independently scheduled wall times and simulation clocks differ slightly. The stricter retained fixture replays an identical prepared attempt through W20 for each path and policy. It compares warnings by step, ordinal, position and progress, admissions and IDs, skill casts, projectile facts, boss and player health, enemy positions and summon flags, progression, cooldowns and each acknowledged snapshot including its plan and random state. It holds input and damage fixed. All seven paths reached 310 due. The shared simulation has no quality input.

## Unity Profiler detail

[Inclusive marker timings](Arena-AR37/markers.csv). The Unity Profiler recorded binary frames in the 18-body Skirmisher window from samples 151–199. Read with ProfilerDriver and RawFrameDataView, aggregating repeated marker instances within a thread and frame. Compare the 46 interior frames 2–47. An unnamed marker interrupted the first export. Re-exporting with an explicit unnamed bucket preserved the other samples. Times overlap. Do not sum parent and child markers. The samples include Editor and profiler overhead and are short, with different concurrent system load.

| Main-thread marker | B1 p50 / p95 ms | M2 p50 / p95 ms |
| --- | --- | --- |
| Render pipeline loop | 2.009 / 2.804 | 1.707 / 2.024 |
| Animators.Update | 0.220 / 0.360 | 0.174 / 0.210 |
| UpdateAllSkinnedMeshes | 0.273 / 0.390 | 0.241 / 0.323 |
| ParticleSystem.Update | 0.025 / 0.033 | 0.019 / 0.030 |
| Physics.Simulate | 0.537 / 0.756 | 0.342 / 0.521 |
| NavMeshManager | 0.0028 / 0.0039 | 0.0021 / 0.0038 |
| PlayerUpdateCanvases | 1.164 / 2.309 | 0.857 / 2.110 |
| Canvas.BuildBatch | 0.488 / 0.740 | 0.367 / 0.612 |

M2 had one 21.422 ms Canvas.BuildBatch maximum, despite the lower median. Profile release HUD dirtiness separately. No navigation, physics, animator or particle simulation changes are justified by these samples. F7 Render Thread p50/p95 markers show 0.412/0.622 ms for the main camera, 0.223/0.346 opaque, 0.123/0.206 transparent and 7.379/8.137 waiting for main-thread commands. No total render-thread duration was returned by ProfilerRecorder.

The temporary marker around the production session tick at 18 reports p50/p95/max **0.139/0.706/1.041 ms Low, 0.147/0.729/0.903 Mid and 0.125/0.543/0.853 High**. Low's maximum crossed 1 ms even on this desktop. These are profiled Editor session callbacks including dispatched work, not isolated physical Low Core timings. The physical limit remains open.

## Persistence cost and recovery

[Storage stages](Arena-AR37/storage.csv) and [boundary samples](Arena-AR37/boundaries.csv) are temporary Stopwatch measurements in the isolated M2 copy. Thread 1 is the main thread. The others are background workers. Staging includes the flush. The encode timer for Arena covers JSON generation. Total also includes other validation and file work. Output and disposable snapshot copies occur after the measured write, so they can prolong observed busy time. The first 61 boundary pairs run from Rest 1 to Terminal 30, including the extra first-credit journal.

| Operation | Median ms | p95 ms | Max ms |
| --- | ---: | ---: | ---: |
| Main immutable capture | 0.0865 | 0.6688 | 8.9987 |
| Main acknowledgement | 0.0018 | 0.0028 | 0.4062 |
| Prior file read | 1.4182 | 1.9989 | 2.1438 |
| JSON encode | 0.2466 | 0.3495 | 0.9850 |
| Stage including flush | 14.9484 | 16.9185 | 17.5230 |
| Flush alone | 3.3389 | 4.4942 | 5.8615 |
| Replacement | 1.7575 | 2.6624 | 3.0344 |
| Read-back | 0.2656 | 0.3737 | 0.4125 |
| Entire worker write | 18.8342 | 21.8500 | 22.2169 |

Cold first capture and acknowledgement were the respective maxima. The other 60 peaked at 1.9563 and 0.0034 ms. M2 writer-busy samples across the route had a median 51.12 ms and peak 94.28 ms. W20 credit took 0.5877 ms capture, 19.9142 ms background write and 0.0012 ms acknowledgement. Terminal W30 took 17.8988 ms on the worker. First preparation, first opening, settlement profile, Retry preparation and Retry opening took 28.0362, 17.5388, 14.0425, 13.5825 and 15.1803 ms on thread 1. These transitions can exceed a 60 Hz interval. Keep the existing ordered transition and replacement guarantees. Retest synchronous transition work and UI waiting on target storage before changing ownership. Save & Home / Resume / Home navigation is exercised separately. No individual device latency is inferred from this run.

## Continuous Editor soak

S3 began at 21:27:24 UTC. A Stopwatch at endContextRendering sampled once per frame with timeScale 1 and captureDeltaTime 0. No application reset, simulated clock substitution or joining runs. Stationary seed 4 Ranger, healing assistance, normal combat for eight simulation seconds per wave then controlled high damage while objectives and timers resolve, full Marksman after W12. Includes natural waits, HUD, skills, saves, bosses and Rest. The first 30 minutes reached W96 with 95 clears and 266 casts. Peak live census 10, shots 6, impacts 5 and rings 8. This route supplements the separate sustained 18-body stress.

[Elapsed windows](Arena-AR37/soak.csv) · [Largest stalls](Arena-AR37/stalls.csv) · [Writer intervals](Arena-AR37/busy.csv) · [Memory](Arena-AR37/memory.csv) · [Pools](Arena-AR37/pools.csv). The elapsed samples measure callbacks, not display presents. Percentages use unrounded intervals.

| Seconds | Intervals | FPS | p50 / p95 / p99 / max ms | >16.667 / >33.333 ms | >50 / >100 ms |
| --- | ---: | ---: | --- | --- | --- |
| 60–360 | 17,915 | 59.717 | 16.662 / 17.849 / 19.398 / 472.677 | 49.579% / 0.262% | 4 / 3 |
| 1,500–1,800 | 17,968 | 59.895 | 16.662 / 17.635 / 18.432 / 47.051 | 49.377% / 0.167% | 0 / 0 |
| First 30 min | 107,699 | 59.834 | 16.660 / 17.716 / 18.901 / 472.677 | 49.324% / 0.227% | 9 / 3 |

The worst interval occurred at W13, 158.072 s. Two more over 100 ms occurred at W12 Rest around specialization. No busy writer at those three samples. Attribution is unresolved. The first 30 minutes peaked at 91 draws, 58,912 triangles and 40 SetPass calls. Main-thread p50/p95/p99/max 16.654/16.698/16.836/460.184 ms. No late slowdown observed in these windows. This does not measure phone throttling.

| Minute | Unity used / reserved MiB | Managed used MiB | Graphics MiB | OS working set / private MiB | Materials |
| --- | --- | ---: | ---: | --- | ---: |
| Warm-up | 475.42 / 843.61 | 1,032.46 | 112.51 | 2,777.82 / 3,090.06 | 144 |
| 1 | 477.16 / 845.61 | 1,129.75 | 113.01 | 3,057.77 / 3,513.86 | 145 |
| 5 | 498.09 / 861.61 | 1,178.52 | 137.19 | 3,034.26 / 3,571.89 | 150 |
| 10 | 498.06 / 861.61 | 1,162.93 | 136.95 | 3,057.77 / 3,575.83 | 151 |
| 15 | 498.51 / 861.61 | 1,177.76 | 137.58 | 3,060.34 / 3,578.63 | 151 |
| 20 | 498.68 / 861.61 | 1,161.89 | 137.94 | 3,063.14 / 3,581.45 | 151 |
| 25 | 498.42 / 861.61 | 1,168.89 | 137.51 | 3,065.32 / 3,583.74 | 152 |
| 30 | 498.53 / 861.61 | 1,033.96 | 138.04 | 1,951.06 / 3,585.91 | 152 |

These are separate, overlapping Editor counters. OS samples come from the nearest external process sample because the in-Editor process API returned zeros. Unity allocator totals are not a full native heap census. Do not treat the working-set drop as a leak fix. From minute 5, private bytes grew 14.02 MiB and graphics 0.85 MiB. Materials rose by two and held at 152 in the last two samples. Exact ownership of those increments is unresolved. Meshes 863, render textures 3, particle systems 273, canvases 148, transforms 10,258, textures 254, animators 159, writer listeners 5 and enemy listeners 3 held from minute 5. The managed heap stayed 1,356.61 MiB. Generation-zero collection counter rose from 204 to 263. Per-frame GC includes the test loop, Editor, diagnostic formatting and output. It does not replace the isolated warmed allocation assertions.

S1 stopped after an Editor pipeline error. S2 reached W80 but a five-second diagnostic wait failed at Rest 79 during Android compilation. The observed busy period was about 9.8 s. The save was acknowledged later. S3 waited for actual acknowledgement and started again from zero. These failures are retained separately. The production writer was unchanged.

### Wave 100 and Home

[End marker](Arena-AR37/soak-end.txt) and [ownership census](Arena-AR37/ownership.csv). S3 passed at **30:58.124** with 100 clears, 277 casts and zero observed view-count divergences in the checked combat windows. 111,172 frame intervals through the last sampled callback. All 59 inspected pools had identical creation counts at minute 5 and W100. All 59 had zero active rentals at Finish. Home had zero Run scopes, player owners, run input devices and enemy listeners, no Arena slot and 2,055 Shards.

Across the complete S3 route, 203 visible busy intervals measured 44.805 ms median / 46.483 p95 / 913.277 max from callback observations. Peak individual frame gap intersecting any busy interval was 55.764 ms. The longest wait occurred in W28 with a largest intersecting frame of 46.574 ms. The separate writer listener also observed transitions outside the render loop, 205 waits at 49.71 ms median, 50.06 p95 and 916.54 max. Neither wait series measures continuous main-thread blocking.

## Forced process loss

[Six independent recovery cases](Arena-AR37/restart.csv). Captured disposable committed Arena/profile pairs from the live M2 route. The test staged separate stores in an isolated project, exercised real LocalJsonSaveStore and ArenaSettlement, and killed **only its own** batch Editor process after the opening temporary file was flushed and before replacement. Cut1 submitted 21:49:57 UTC, process 17768 ended at 21:50:49 UTC. The expected hard stop produced no result XML. The previous file and temporary file both existed. A new process (38360, Restore1) loaded all six stores and verified snapshot equality including identity, build, XP, kills, plan and available credits. Reconciliation ran twice and reread the committed payment.

| At interruption | Restart result |
| --- | --- |
| Active W3 | Reopen revision 6 with 11 kills, 10 due |
| Rest W4 | Restore revision 9 with 28 kills, 20 due |
| W8 opening flushed | Remain at committed W7 Rest revision 15, 45 kills, 62 due |
| W20 first credit | Revision 41, one credit, 185 kills, four bosses and 261 due |
| Terminal derived from that journal | Revision 42, pay 261 once |
| Already paid | Revision 42, balance stays 261 |

One abrupt OS process death covers six independent disk states. The active and Rest fixtures are frozen boundaries. Only the opening write is in flight at termination. This checks persistence semantics across a real process boundary, with separate public navigation and fault tests. Android app death, background scheduling and OS-specific durability remain deferred.

## Lifecycle, environment and progress after interruption

[Background exercise](Arena-AR37/background.csv) · [Sanctuary and off-screen markers](Arena-AR37/sanctuary.jpg) · [Late waves](Arena-AR37/late.jpg).

Life2 sends Unity focus loss, duplicate pause, resume and focus return to scene roots, across 25 sampled interruptions. Real production receivers and broadcaster messages, assisted combat and accelerated time. W1 active and writing, W5/10 solos, W11 Hazard, W12 Horde, Rest, pause, tree, W20 pair and journal window, W50/75/100, pending settlement and results. The test holds for two frames, compares game time, views and ring count during suspension, checks bounded return and restoration of the prior time scale and cap outside a changing writer hold. A write completing while paused can legitimately restore 60. The results state stayed paid, with one settled attempt. Separate focus/drag cases release the original pointer and acquire another. Real Android focus ordering and audio interruption remain unverified.

Life1's first driver left the pause panel open after closing the tree and tried to open Pause again. Fixed only the diagnostic by resuming before the next interaction. Its separate held-drag traversal passed. Bell37 captured all four boundaries in an assisted positioning fixture using the production camera. The static HUD and moving edge captures differ in timing. W100 visuals are from the accelerated lifecycle pass, not the continuous soak.

## Visual review

[Before and all tiers](Arena-AR37/tiers.jpg) · [Seven full builds and capacity](Arena-AR37/crowd.jpg) · [Regular objectives](Arena-AR37/objectives.jpg) · [Bosses and retirement](Arena-AR37/bosses.jpg).

Real Unity renders, rescaled and grouped with captions. The W16 orange diamond, cyan health, Hunt reticle, Hazard lane changing from red warning to orange impact and W20 bars and attack areas remain distinguishable in these views. W5 is Old Croaker, W10 Duneclaw. W20 includes the first journal credit (261 due) before leaving, then recovery and a single payment. The W20 Rest shot is at the transition and can still show outgoing effects. A manual camera capture can precede LateUpdate's instanced bodies. Check projectile presentation in the automatic Skirmisher and shot-cap render-texture frames. The 18-body driver injects actors outside the authored W1 plan, so its objective widget still describes the plan. These images do not certify physical contrast, reach or touch.

## Android build and toolchain

Embedded OpenJDK 17.0.18, SDK platforms 34/35/36, build-tools 36.0.0, adb, Gradle 9.1.0, NDK r27c 27.2.12479018 and Unity IL2CPP available. No connected target, running authorized emulator or usable AVD found. An installed emulator folder alone supplies no execution evidence. Android device, emulator and desktop standalone player measurements are absent.

Built from a separate local project copy with matching production assets, scripts and project settings, excluding temporary test probes. The project AndroidBuild path selects the enabled scenes and ARM64, restoring the prior architecture in finally. Vulkan then GLES3. Kept the Mobile shadow prefilter regenerated by the Android build. Package `com.soulvail.dev`, version 0.1.0 code 1, minimum SDK 25 and target 36. No device shell, install, upload or application-data operation. BuildReport total includes non-shipping files, so use the APK on disk for byte size.

- Dev1 compiled native code but failed during Gradle resolution. The configured local proxy refused the Kotlin 2.2.10 dependency downloads. Recovered with a task-local Gradle user home seeded from cached modules and the existing mirror init script, without copying the unavailable proxy setting. `gradle help` succeeded. The user's network and Gradle configuration were unchanged. The configured mirrors remain a supply-chain consideration before release.
- [Dev2 APK inspection](Arena-AR37/Dev2.txt) succeeded on a warm build in 125.22 s. APK 218,021,831 bytes, debuggable, ARM64 only, `libil2cpp.so` 408,105,432 bytes uncompressed. The two build warnings concern missing RuntimePipelineConfig for the editor pipeline integration and symbol configuration for crash diagnostics. No ProjectSettings changes to hide them.

- [Release1 APK inspection](Arena-AR37/Release1.txt) succeeded in 663.88 s. Non-development, debuggable false, ARM64 only, APK 112,068,400 bytes, `libil2cpp.so` 101,602,488 bytes uncompressed. Same two warnings. Both outputs passed Android SDK `apksigner verify` (v2, exit 0). The non-development variant retains the project's development application ID. This is local build validation, not production signing or distribution approval.

## Regression selection and interpretation

[Run ledger](Arena-AR37/tests.csv) · [Fixture counts](Arena-AR37/fixtures.csv) · [Exact failures and inconclusive cases](Arena-AR37/failures.csv). Submission UTC precedes NUnit start. The launcher checks matched case names, full requested filter coverage, nonzero count and XML totals. Each row is an execution. Overlapping reruns are never added together as distinct tests. B, F, L, M, H, S, Life, Bell and Restore rows include disposable diagnostic fixtures. E1 was the initial focused edit selection. The complete EditMode run covers shared materials, animation, rendering and compatibility beyond the Arena assembly. PlayMode expands AR36's integration selection across the callers of the changed views, seven builds, both campaigns, real scene transitions and the public loop.

| EditMode run | Total | Passed | Failed | Inconclusive | Skipped |
| --- | ---: | ---: | ---: | ---: | ---: |
| E1 focused | 53 | 53 | 0 | 0 | 0 |
| SuiteE full, before test correction | 9,832 | 9,721 | 19 | 1 | 91 |
| E2 focused after correction | 606 | 605 | 0 | 1 | 0 |
| BaseE control on `bedecb0d` | 55 | 37 | 17 | 1 | 0 |

- The new Slow Frost geometry assertion looked only for MeshFilters. The asset uses ParticleSystemRenderer in Mesh mode. Corrected the test to inspect both actual component types, keeping the geometry bound. E2 passed. SuiteE's `OfflineOrdinalAndReceipt(1)` lost its temporary restart destination during a file copy. Both ordinal cases passed unchanged in E2 and BaseE. Cause of the original directory failure remains unconfirmed.
- Re-exported baseline scripts and assets into the isolated copy. The same 17 failures reproduce there. One stale LowerControls HUD count (61 vs 43), two Campaign boss removal assertions (Colossus and Hierophant), twelve HeroGrid expectations and two Palette assertions. None was waived as a pass or modified for AR37. The same PlayerAnimatorView Editor-clock test remained inconclusive. The 91 skips were missing external UI reference files, UI v2/v3/v4/v5 respectively 49/17/13/12.
- Diagnostic setup failures are separate. Early F1/F2 package startup (20:56:36 and 20:58:33 UTC), F3 path substitution (21:00:03) and F6 compilation (21:11:16) attempts had no valid test results. Corrected the harness and verified F7. M1 hit boot waits while building. M2 allowed more startup time in the isolated driver and passed all nine. S1/S2, Life1 and Cut1 are accounted for above.


SuiteP ran **180/180** selected PlayMode cases with no failures, inconclusive cases or skips. This includes 16 Arena combat, 40 Arena menu, 28 opening, 2 routing, 3 warning, 21 frame-order, 6 pooling and 17 SaveShelter cases. The balance covers Boot, boss ownership, Axe Master pause and Bladedancer, Dervish and Soul Bond campaign paths. Twelve PairVictory combinations passed (three heroes, both kill orders and seeds 4/5), along with three interruption and three pin cases. All 12 settlement logs report 810 including the test wallet. These differ from the zero-wallet M2 result. Muting and sound restoration were exercised in the pair fixture.

E2 covers all 300 ArenaFlow cases including the seven deterministic tier traces and seven warmed ContinuousBuild cases. The latter retain `AllocationAssert.None` at each boundary with six 25-clear paths and one 100-clear Bladedancer path, 250 measured clears. Reused the AR36 allocation assertions, without claiming a fresh count of the historical 99,316 steps. Repeated public Retry ×20, Campaign Continue, first-credit recovery, save faults, pending payment, native brood ownership and new-run disposal all passed in SuiteP.

Counting each retained test name once with E2 superseding its matching SuiteE cases gives 9,832 EditMode names, 9,723 passed, 17 baseline failures, one inconclusive and 91 skipped. This is a union of runs. No single full EditMode invocation was green.

## Scenario register

| Scope | Evidence and result |
| --- | --- |
| A · Before | B1 measured. Shaman dominated triangles, Echo and arrow effects drove peak submissions. |
| B · Android | Both ARM64 IL2CPP packages built, inspected and signature-checked. No target execution. |
| C · Low | 30, no realtime lights, no shadows. **Failed** draws and triangles. |
| D · Mid | 60, one directional, no shadows. **Failed** pressure draws. |
| E · High | 60, one directional, no shadows. **Failed** pressure draws. |
| F · Invariance | Seven identical-fact replays, full boundary comparisons and 30-wave sampled comparisons passed. |
| G · Maximum | 18 assisted bodies, 32 projectiles, rejection of 33, up to 20 impacts and four pets. Native summons separately in pair and solo combat. Finish assertions return bodies, rings and shots to zero. |
| H · Heroes | Seven paths across Ranger, Beastmaster and Dervish. All seven retain gameplay at full capacity. Rendering limits above still apply. |
| I · Regular waves | Normal, Horde, Ambush, Elite, Survival, Hunt and Hazard in B1/L2/M2/H1. Marker and edge tests in SuiteP. |
| J · Solo | Both types, phases, adds, defeat and retirement via SoloSequence, SunscarBrood, W5/10/75/100. |
| K · Double Boss | PairVictory, PairPin, PairInterruption, simultaneous indicators, major ownership, journal, first retirement and full completion. |
| L · HUD and touch | Automated UI, held drag, focus release, mirrored asymmetric 5% inset, 960×720 and 1600×720 pseudo-localized layouts. Physical touch, orientation and outdoor readability deferred. |
| M · Storage | M2 staged costs, S3 frame overlap and UI fault tests. Synchronous transition costs and outlier writer waits need handset traces. |
| N · Soak | 30:58.124 real elapsed, W100, no observed census divergence. |
| O · Pacing | Early/late distribution above. No phone GPU, thermal or energy claim. |
| P · Background | Life2 passed, 25 controlled interruptions. Android OS action deferred. |
| Q · Process loss | One isolated hard stop, six disk cases reloaded in a fresh process. Physical restart deferred. |
| R · AR36 | Warmed allocations, 59 pool counts, Home, Retry ×20 and W100 passed. Two additional materials and private-byte drift remain under observation. |
| S · Campaign | Jungle, Sunscar, both slots, Test Start, shared renderers and Continue passed in PlayMode. Two existing Campaign unit assertions also fail at baseline. |
| T · Public smoke | FirstJungleToRetry, SunscarAndDifferentHeroes and RestAndDoubleBoss passed in SuiteP. Final captures below. |

## Final public smoke and integrity

[Public Jungle journey](Arena-AR37/public.jpg) · [Sunscar and other heroes](Arena-AR37/sunscar.jpg) · [Mirrored safe areas](Arena-AR37/layouts.jpg)

The final Public run passed 12/12 selected PlayMode cases with zero failed, inconclusive or skipped. They repeat SuiteP names with screenshots enabled. Automated button presses, real production scenes and disk adapters, isolated profile, accelerated time, assisted wave clears and controlled defeat. The driver waits for damage from a real opening attack, uses skills, saves W5, navigates both independent slots, resumes, finishes, verifies 50 paid, retries, loses and returns Home. Continue reaches Jungle stage 7 or Sunscar stage 3. Fault cases separately retry failed writes. Long-number UI captures use synthetic totals and pseudo-localization. Bonus tests use isolated confirmations only.

The captures show the transient shared “Stage 1” splash on entry, including W5 Resume. The wave badge and saved state remain W5. This can briefly obscure the centre. It is an existing presentation limitation to review alongside HUD submission costs. The visual pass does not resolve physical readability.

After the final Editor process exited, the PlayMode shelter was absent. Restored the original profile after comparing both protected copies with its pre-run SHA-256. The post-run comparison matched all twelve positions. Profile was byte-identical. Profile temporary, bak and backup and all four positions for each of Campaign run and Arena remained absent. No personal data, save files, user identifiers, APKs or raw profiler dumps are checked in. The Editor-only TimeManager serialization change was reverted. No changes to Packages, ProjectSettings or the next phase.

## Outstanding release gate · Physical Android checklist

**Deferred for every tier.** No physical Android handset is available per owner instruction. No connected Android target was used, no APK installed and no existing Android package, save or app state changed. Editor automation does not exercise a touchscreen, OEM process management, driver costs, thermal control or battery drain. Complete this checklist on authorized test hardware before production release.

1. **Isolate data.** Use dedicated test devices or a disposable Android user with no owner data. Inspect the artifact's application ID, package signature, ABI and version. Verify the selected adb serial, Android user and package inventory before any installation. If an install would replace another user's saves or signature, stop and isolate. Never clear a shared package or remove owner data. Use a clean test profile plus a known independent Campaign Continue and record hashes. Keep snapshots, recordings and logs outside the repository.
2. **Build both variants from the same commit.** Use the project's AndroidBuild entry points with the pinned Editor, embedded SDK/NDK/JDK, IL2CPP ARM64, scene list and unchanged quality settings. Save BuildReport, APK digest, size, symbols and developer flag. Confirm only the test target launches. Capture Boot → Menu → Run → Home on each. Reproduce hotspots with Development + attached Profiler, then repeat uninstrumented with the non-development build. Do not compare a debug-only frame directly with retail acceptance.
3. **Classify and record.** For a representative Low, Mid and High, log model, SoC, GPU, OS, driver, RAM reported to Unity, core and shader levels, automatic tier, API (Vulkan or GLES3), native resolution, render scale, refresh rate, brightness, charge, power mode, connectivity, ambient conditions and cooling. Verify the actual chosen URP asset, target rate, pause cap, saver and return from background. Record any forced presentation separately.
4. **Real FPS and GPU.** Repeat seed 4, every objective, both solos, W20, 18 bodies, 32 projectiles, pets and the seven full builds. Capture render thread, main thread, warmed simulation Tick, actual presents, missed intervals, GPU frame time, overdraw and shader stalls. Use Unity Profiler, Frame Debugger where supported, system trace or the GPU vendor's tools. Record unavailable counters. Compare per-workload maxima with the strict draw, triangle, lighting and 1 ms Low Tick contract above. Report p50/p95/p99/max and percentages over 16.667 and 33.333 ms separately by tier and variant. Repeat with the shipping HUD.
5. **Thermal throttling and battery.** Start cool on battery, standardize brightness and refresh, disable charging during the power run, then play continuously for at least 30 real minutes. At warm-up and 1/5/10/15/20/25/30 minutes record presented frames, CPU/GPU clocks where available, thermal status, supported temperatures, battery level and energy/current counters, memory, object and pool counts and checkpoint times. Compare matched early and late density, repeat without profiler tether. State measurement uncertainty and unavailable sensors. Investigate sustained degradation.
6. **Physical touch.** Play muted in landscape left and right with gesture insets, cutout, tablet and narrow layouts. Hold and release movement, dash, aim, use all manual slots, rotate with a held finger, interrupt contacts, pause, reopen tree, use shortcuts, Retry and Home. Record touch-to-visible response and missed/ghost presses. Capture Hazard, Elite, Hunt, telegraphs near the edge, summons, two boss bars and simultaneous indicators. Preserve readability and HUD bounds.
7. **Device storage.** Time first launch, recurring opening, Rest, first boss credit, Terminal, profile, Save & Home, Resume, Retry and Home. Correlate capture, serialization, flush, replacement, read-back, acknowledgement, worker busy duration, actual main stalls and button availability with frames. Test interrupted writes in isolated data. Confirm ordering, same attempt identity and independent Campaign bytes.
8. **Physical lifecycle.** Repeat actual Home, lock, background, foreground and focus changes during active drag, regular and dense waves, Hazard, each boss state, writing, Rest, tree, pause, pending payment and results. Check no elapsed catch-up, stuck input, duplicated listeners, altered light/rate policy, missing effects or duplicate reward. Terminate only the isolated test app at active, Rest, opening write, first credit, Terminal and paid result. Cold launch and compare revision, lineage, XP, kills, credits, Shards and receipt through two reconciliations. Keep the intact save when evidence is ambiguous. Verify Campaign Continue.
9. **Sign off by device and build.** Retain raw traces, HUD screenshots, hardware conditions, test results and failed cases. Reproduce defects, fix and remeasure. Clear this release obligation only with explicit per-tier physical evidence.
