# Soulvail

Soulvail is a top-down action roguelite for Android. Move to dodge, stop to attack, then spend skill points to shape your hero's build. The game supports both landscape orientations.

## Play the current build

1. Install Git LFS and fetch the tracked assets with `git lfs pull`. Open the project in Unity **6000.3.23f1**.
2. Open [Boot.unity](Assets/_Project/Scenes/Boot.unity), set the Game view to landscape and press Play.
3. Choose a hero under **Heroes** and a campaign under **Places**. Start in Jungle. Defeat the Apex at stage 30 to open The Sunscar.
4. Use the touch stick or WASD to move. Attacks aim automatically. Use the movement button or Space for the hero's movement skill. Tap an active skill to cast it or hold to toggle Auto/Manual.
5. Level-ups bank points. Open the tree with the level star or **Pause → View Tree**. Choose a specialization at level 11. After entering a new stage, **Pause → Quit** and **Continue** let you check the checkpoint.

**Test start (dev)** uses the ordinary local profile, checkpoints and rewards. For a full skill tree, select stage 25 in either campaign. This starts at level 30 with 29 unspent points. See the [review checklist](Docs/plan/ROADMAP.md) before testing saves.

## Current build and Google Play 1.0

| Area | Local build | Launch design |
|---|---|---|
| Heroes | Ranger, Beastmaster and the Oathbound melee test. Beastmaster also has a 5,000-Shard shortcut. | Ranger starts free. Jungle awards Beastmaster and The Sunscar awards [Dervish](Docs/Characters.md#38-dervish) (working name). Campaign heroes have no purchase shortcut. |
| Modes | Jungle and The Sunscar are playable. Descent is unlisted. | Campaign plus endless Arena, unlocked after Jungle stage 5. |
| Progression | Local profile, stage checkpoints, skill trees and Soul Shards. | Add Relics, achievements and a Relic shop. Tune payouts after the third hero, Arena and Relics are playable. |
| Release | Local development and Editor playtesting. | Rework the UI, add optional rewarded ads and a Supporter Pack, then verify the Android release. |

## Documentation

- [Google Play design and pending decisions](Docs/GameDesign.md#google-play-10) · [Arena](Docs/GameDesign.md#46-arena) · [Relics](Docs/GameDesign.md#143-relics) · [Economy](Docs/GameDesign.md#15-economy-summary)
- [Heroes and specializations](Docs/Characters.md) · [Combat and controls](Docs/CoreCombat.md)
- [Architecture](Docs/Architecture.md) · [Invariants](Docs/Invariants.md) · [Decision records](Docs/adr/README.md)
- [Local workflow and verification](Docs/Workflow.md) · [Unity troubleshooting](Docs/Traps.md) · [Axe Master review evidence](Docs/plan/AxeMasterReview.md)
- [Blender tools](Tools/Blender/README.md) · [KayKit asset versions](Assets/ThirdParty/KayKit/VERSIONS.md)

## Development

Use `main` and the [project instructions](CLAUDE.md). The [harness progress report](.amh/progress.md) tracks assigned work. Enable [Git hooks](.githooks/README.md) once per clone with `git config core.hooksPath .githooks`. See [Workflow §1](Docs/Workflow.md#1-git) for the Unity YAML merge driver.
