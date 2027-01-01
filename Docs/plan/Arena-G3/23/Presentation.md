# G3-23 · Muted visual review

[Verification and route measurements](Verification.md) · [Test logs and clocks](Filters.txt)

Graphics-enabled PlayMode, Unity 6000.3.23f1, actual Arena floor, camera, production marker and ring views, audio listener at zero. Images below are original ReadFloor captures. Dimensions are width × 720. Left and right denote the 60 px safe inset mirrored against 8 px on the other side. The two vertical anchors are .025 and .99. English and Pseudo are indicated. Single images use the 1280-wide reference layout. No new text. These are simulated phone layouts in the Windows Editor.

**Reading the sequence.** In stagger the Scorpion dies at run time 323.094635 and the Frog .25 s later. The fixed toothed rim is present at death, the pale arc fills clockwise and the inner disc expands. Frames 8, 15, 22 and 29 correspond to 26.7%, 50%, 73.3% and 96.7% of A. A flashes at 30 while B is 83.3% full. B flashes at 35. The spent star fades for .35 s. The pause and resume samples have the same simulation time. The floor capture focuses on the combat layer, not a proof of menu layout. “Bursts” is cumulative for that trial. In last, an earlier #5 explosion accounts for the one already on the counter. There is no new burst for #4.

**Visual inspection.** Checked both inset directions, narrow and wide, including the first flash behind the remaining clock. The dark bomb silhouette, fuse and spark on orange are distinct beside the Armored shield, Elite diamond and ordinary enemies. In crowd, eight additional ordinary rentals, a fired hostile projectile and one controlled pad presentation event test overlap. At frame 15 there are 15 views and four rings. The projectile lands left of the clocks, the extra pad is right. The hero, cyan health, wave text and thumb areas remain legible. The impact changes to a star rather than a new countdown. Both offset perimeters remain traceable. Equal centres and deadlines visibly coincide, so do not infer multiplicity from a single silhouette. The engine retains two identities. At edges the raised wall occludes the strip beyond the walkable surface. The interior cue remains visible. The immediate camera position after a setup teleport is transient. Edge review uses the settled pose. No claim for every occlusion, device or display.

An initial capture showed a plain disc after batching removed atlas coordinates. The final per-renderer flash and clock use separate nonzero sorting orders. On release the property block and original order are restored. Rechecked the muted sequence, reuse and cleanup.

| Case and sample | Run seconds | HP | Active / bursts | Images |
|---|---:|---:|---:|---|
| crowd-alive | 323.044647 | 168.3 | 0 / 0 | [1080-left-en](crowd-alive-1080-left-en.jpg) · [1600-right-pseudo](crowd-alive-1600-right-pseudo.jpg) |
| crowd-step15 | 323.844452 | 168.3 | 2 / 0 | [1080-right-en](crowd-step15-1080-right-en.jpg) · [1600-left-pseudo](crowd-step15-1600-left-pseudo.jpg) |
| crowd-step30 | 324.594269 | 168.3 | 1 / 1 | [1080-left-en](crowd-step30-1080-left-en.jpg) · [1600-right-pseudo](crowd-step30-1600-right-pseudo.jpg) |
| wall-step15 | 323.794464 | 168.3 | 1 / 0 | [1280](wall-step15.jpg) |
| wall-step30 | 324.544281 | 168.3 | 0 / 1 | [1280](wall-step30.jpg) |
| corner-step15 | 323.794464 | 168.3 | 2 / 0 | [1280](corner-step15.jpg) |
| corner-step30 | 324.544281 | 168.3 | 0 / 2 | [1280](corner-step30.jpg) |
| stagger-alive | 323.044647 | 168.3 | 0 / 0 | [1080-left-en](stagger-alive-1080-left-en.jpg) · [1600-right-pseudo](stagger-alive-1600-right-pseudo.jpg) |
| stagger-death | 323.094635 | 168.3 | 1 / 0 | [1280](stagger-death.jpg) |
| stagger-second | 323.344574 | 168.3 | 2 / 0 | [1280](stagger-second.jpg) |
| stagger-step8 | 323.494537 | 168.3 | 2 / 0 | [1280](stagger-step8.jpg) |
| stagger-step15 | 323.844452 | 168.3 | 2 / 0 | [1080-right-en](stagger-step15-1080-right-en.jpg) · [1600-left-pseudo](stagger-step15-1600-left-pseudo.jpg) |
| stagger-paused | 323.89444 | 168.3 | 2 / 0 | [1280](stagger-paused.jpg) |
| stagger-resume16 | 323.89444 | 168.3 | 2 / 0 | [1280](stagger-resume16.jpg) |
| stagger-step22 | 324.194366 | 168.3 | 2 / 0 | [1280](stagger-step22.jpg) |
| stagger-step29 | 324.544281 | 168.3 | 2 / 0 | [1280](stagger-step29.jpg) |
| stagger-step30 | 324.594269 | 168.3 | 1 / 1 | [1080-left-en](stagger-step30-1080-left-en.jpg) · [1600-right-pseudo](stagger-step30-1600-right-pseudo.jpg) |
| stagger-step35 | 324.8442 | 168.3 | 0 / 2 | [1280](stagger-step35.jpg) |
| stagger-clean | 325.2941 | 168.3 | 0 / 2 | [1280](stagger-clean.jpg) |
| stay-death | 323.044647 | 168.3 | 2 / 0 | [1280](stay-death.jpg) |
| stay-reuse | 323.044647 | 168.3 | 2 / 0 | [1280](stay-reuse.jpg) |
| stay-step15 | 323.794464 | 168.3 | 2 / 0 | [1280](stay-step15.jpg) |
| stay-step30 | 324.544281 | 156.3 | 0 / 2 | [1280](stay-step30.jpg) |
| reverse-step15 | 323.794464 | 168.3 | 2 / 0 | [1280](reverse-step15.jpg) |
| reverse-step29 | 324.4943 | 168.3 | 2 / 0 | [1280](reverse-step29.jpg) |
| reverse-step30 | 324.544281 | 168.3 | 1 / 1 | [1280](reverse-step30.jpg) |
| reverse-step35 | 324.79422 | 168.3 | 1 / 1 | [1280](reverse-step35.jpg) |
| reverse-step45 | 325.2941 | 168.3 | 0 / 2 | [1280](reverse-step45.jpg) |
| inset-warning | 324.394318 | 168.3 | 1 / 0 | [1280](inset-warning.jpg) |
| inset-impact | 325.893951 | 156.3 | 0 / 1 | [1280](inset-impact.jpg) |
| native-impact | 325.893951 | 168.3 | 0 / 1 | [1280](native-impact.jpg) |
| last-alive | 332.6923 | 138.3 | 0 / 1 | [1280](last-alive.jpg) |
| last-opening | 332.6923 | 138.3 | 1 / 1 | [1280](last-opening.jpg) |
| last-cancelled | 332.742279 | 138.3 | 0 / 1 | [1280](last-cancelled.jpg) |
| last-next | 335.241669 | 138.3 | 0 / 1 | [1280](last-next.jpg) |
