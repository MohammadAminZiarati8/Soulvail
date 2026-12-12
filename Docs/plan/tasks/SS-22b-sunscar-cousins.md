# SS-22b — Sunscar cousins in stages 21–29

**Size:** M · **Depends on:** SS-22a · **Branch:** `ss-22b-sunscar-cousins`

**Design refs:** [GD §8.2](../../GameDesign.md#82-introduction-schedule), [Sunscar roadmap](../ROADMAP.md#sunscar)

## Goal

After the Sundial Colossus, replace three early enemies in regular waves with harder variants that reuse their bodies and tells.

## Files

| Path under `Assets/_Project/` | Purpose |
|---|---|
| `Data/Enemies/HooktailScorpion.asset` and `.meta` | Sand Scorpion variant |
| `Data/Enemies/TwinshotBombardier.asset` and `.meta` | Bombardier Beetle variant |
| `Data/Enemies/CrosswindViper.asset` and `.meta` | Sidewinder Viper variant |
| `Data/Modes/Sunscar.asset` | Roster and regular wave substitutions |
| `Tests/Game/Content/SunscarTests.cs` | Content, wave and stage flow coverage |
| `Prefabs/Composition/BootScope.prefab` | Register three definitions |
| `Data/Localisation/English.asset`, `Data/Localisation/Pseudo.asset` | Three name keys |

## Public API

Use `EnemyDefinition.ToSpec`, `EnemyDefinition.ToLook` and `ModeSpec.RosterFor`. Content IDs are listed below. Name keys append `.name` to each ID.

## Behaviour

1. Copy each base definition with the changes below. Keep its body, projectile assets, HP, damage, XP, threat, targeting and ordinary scaling. Set the English name and a pseudo-localized name for each. Use a non-cyan, non-warning body tint distinct from its base.

   | Debut | Replacement | Changes from base |
   |---|---|---|
   | 21 | Sand Scorpion → **Hooktail Scorpion** (`enemy.hooktail-scorpion`) | Locked tail strip grows from 1.8 × 1.0 m to 2.4 × 1.4 m. Reach 1.8 m, recovery 0.65 s, body scale 1.15, dark umber tint. |
   | 23 | Bombardier Beetle → **Twinshot Bombardier** (`enemy.twinshot-bombardier`) | Two 1.35 m-radius impacts, 3.6 m apart, with a 0.9 s gap. Wind-up 0.9 s, recovery 2.8 s, body scale 1.1, slate tint. Both landings use the existing rings. |
   | 24 | Sidewinder Viper → **Crosswind Viper** (`enemy.crosswind-viper`) | Alternating orbit goal 70°, speed 3.3 m/s, timeout 3.4 s. Lane 1.6 m wide. Keep 0.9 s coil and 2 s miss recovery. Body scale 1.1, pale bone tint. |

2. Retire the corresponding base roster entry at each debut. Replace every occurrence of that base ID from its debut onward in stages 21–24 and 26–29, in the same wave and count. The Vulture still debuts in wave one of 22. Preserve stage 1–19 scripts, per-wave caps, full-clear XP, all six boss slots and their explicit add IDs.
3. The new waves clear on normal progression. The stage-24 portal leads to the Matriarch and the stage-29 portal still leads to the King and the campaign clear.

## Tests

| Test | Given / When / Then |
|---|---|
| `Sunscar_CousinDefinitions_MatchAuthoredVariants` | Load Boot definitions / resolve the three IDs / assert rule 1 including registered names, shared assets and unchanged stats |
| `Sunscar_Cousins_ReplaceBaseOnDebut` | Inspect roster and scripted spawns / walk all stages / assert inclusive starts, exclusive base retirements, exact substitutions and Vulture debut |
| `Sunscar_ScriptedStage_MatchesWaveAndXpBudget` | Existing per-stage cases / resolve spawns / assert eligibility through retirement and identical wave counts, caps and XP |
| `Sunscar_Stage22_WavesClear` and stage 24 portal case | Enter revised waves / clear and take gate / Vulture still spawns on 22 and the stage-24 gate starts the Matriarch encounter |
| `Stage30_EitherEntrySpawnsOnlyTheBuriedKingAndFinishesSunscarOnce` | Existing direct/29 gate cases / clear King / one finish event |

## Manual verification

1. **[Editor]** DT-01 stages 21, 23, 24. Read the wider tail tell, dodge between paired rings, and punish the viper's miss.
2. **[device]** Check all three bodies and tells at portrait scale, including simultaneous ground markers.

## As built

_Write the commit body at merge (≤1,500 bytes), remove this spec and tick the roadmap row._
