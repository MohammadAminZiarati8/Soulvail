# Soulvail

A fast, top-down, auto-aim action roguelite for Android. Pick a Vailkeeper, descend through endless stages of a collapsing afterlife, build a skill tree as you level, and see how deep you get before the Veil claims you.

**Engine:** Unity 6.3 (`6000.3.23f1`) · URP · Input System · Android, landscape

## Review Axe Master locally

Open this project in Unity Editor **6000.3.23f1**, open `Assets/_Project/Scenes/Boot.unity`, set the Game view to landscape and press Play. This is a local, offline development review.

For ordinary progression, use **Heroes** to select Beastmaster (unlock him by defeating the Jungle Apex or buying him for 5,000 Soul Shards), then **Places** to select an eligible place and **Play**. Fight through stages and bank points as you level; open the tree using the level star or Pause > View Tree. At level 10 preview the locked paths; at level 11 choose Axe Master for free, even with no base purchases. Spend points on **Hurl** (active) and **Long Arc** (passive). The original Hound stays with you. Move with the pointer stick or WASD; Space uses Wild Swap.

For a complete build, select Beastmaster and use the upper-left **Test start (dev)** panel: use the place arrows to select Jungle or Sunscar, the stage buttons to select **25**, then Start. The run starts at level 30 with **29 unspent points**. Choose Axe Master and spend nine points on the base tree and twenty on its six skills: Long Arc 4, Hurl 4, Splitter 3, Battle Rhythm 3, Whirling Axes 3 and Axe Storm 3. Inspect each skill in the tree for current and next rank details. Pounce, Hurl, Whirling Axes and Axe Storm are active; the other three path skills are passive.

In battle, tap an active on the arc to cast it when ready; hold it to toggle Auto/Manual. Pause > **Skills** also sets each active's mode and shows its trigger and cooldown. Wild Swap has its own movement button. Watch the Hound's health and the Battle Rhythm stack/timer and Axe Storm timer by the player HUD. Auto skills fire when their conditions are met.

To inspect continuation, clear the non-final stage 25, enter the north gate and arrive at stage 26. Pause > Quit, then choose **Continue** on Play. The checkpoint retains purchased ranks and skill modes; a saved purchased path rank identifies Axe Master. Temporary attacks and buffs do not return. Test Start uses the ordinary local profile, rewards and checkpoints, so it affects them. Defeat or final victory ends the attempt; after Home a fresh run offers a fresh path choice.

See the [character reference](Docs/Characters.md#37-beastmaster-paths--levels-11-to-30) and [Editor review](Docs/plan/AxeMasterReview.md) for observed results, focused local checks and limitations. The review used assisted clears and automated checkpoint checks; physical Android touch and audible output were not verified. An intermittent Sunscar Test Start stall was observed; restart from Boot if it occurs.

## Docs

| | |
|---|---|
| [Docs/GameDesign.md](Docs/GameDesign.md) | What the game is. Pillars, loops, enemies, bosses, difficulty math, Veilrot. |
| [Docs/Characters.md](Docs/Characters.md) | Classes, skills, the in-run skill tree, levelling. |
| [Docs/CoreCombat.md](Docs/CoreCombat.md) | Spec for movement, targeting, basic attack, and skill casting. |
| [Docs/Architecture.md](Docs/Architecture.md) | Hexagonal architecture: pure-C# core, Unity as body and senses, VContainer, data flow, scalability foundations. |
| [Docs/adr/](Docs/adr/) | Architecture Decision Records — why each decision was made. |

## Working on it

- Branches: `main` (tagged milestones) ← `dev` (integration) ← `feature/<slug>` (one task each, PR into `dev`).
- Binary assets are tracked with Git LFS — run `git lfs install` once after cloning.
- Enable the git hooks once per clone: `git config core.hooksPath .githooks` (what they check: [.githooks/README.md](.githooks/README.md)).
- Set up Unity's YAML merge driver once per clone (see `CLAUDE.md`).
