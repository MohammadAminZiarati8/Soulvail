# Soulvail — Progress

[OWED](OWED.md).

_2026-11-25._

## State

| | |
|---|---|
| **Milestone** | M0–M6 tagged. |
| **Last built** | UI-14c Places tab polish and compact cards. |
| **Next task** | None (Menu UI polish complete; check SS-22b / next milestone). |
| **Verified** | EditMode suite not run (Unity Editor unreachable); `dotnet format` clean. |

## What works

Jungle clear unlocks Sunscar. DT-01 starts any place.
Ranger, Oathbound, Beastmaster. Veilrot/Sanctum/disc off.
Cyan portals. Jungle: Warden/Croaker, Mother 10/Warlord 15/Thornheart 20.
Scripted 1–29. Boss adds die with boss, 0 XP.
Sunscar: 24 scripts. Cousins 21/23/24. DT-01 L30. King clears 30. Spin 66%.
Thornheart: spokes/pods/slam/heart ×2. Mother: shields/lobs/spray/pod.
Stalker 22+ lurks. Thornweaver 24+: 10 m, ≤2 walls past you; die with it.
Gravemaw 25: burrow past cover/rise open; ring, bite/throw, tremor/rocks. 50%: 2 rings/crack Frogs. 986 HP/4 pillars.
Apex 30: eye/feint, streak, +15% window, 1580 HP, 4 stones, panthers 66–33%.
Stones stop dash/rake. Hunt: +30% speed, 3 lanes, 2 pounces.
Warlord: guard, sweep/charge, stone daze, adds, shatter/combo in P2.
Shaman 17–19: guard ≤12 m/hold 11/flee <4. Heal 10%/haste 25% in 8 m. XP 32/priority 8.
+3% HP (heals)/+2% dmg per level. Campaign MAX after stage 24. Banked points, paused free tree/pips/Learn. Marksman 20 ranks. Death: Shards.
Save v8. Clash UI/LocKeys. Six-circle mirrored arc: tap Auto fire/hold toggle.
Icons, pooled CC, immune bosses. Marksman trim/Quiver/lit arrows/Volley/roll/flinch/silent resume.
Killshot: 3 m/4x arrow; pierces guards, not phases.
Wind-up blocks hits/debuffs.
Cobra fan. Callers: 2 s channel. Vultures circle/dive/land exposed 2 s.
Hero Poison: violet drop/stacks/timer/quiet HP ticks; Space/death clears.
Duneclaw 5: 1000 HP, DT-01 L8 81.60 s. 3 scorplings 66–33%, portal 6. Slabs pin 3 s.
Duneclaw turns 360°/s. Tells stay locked.
Shardback 10: 1025 HP, DT-01 L16 92.37 s. 5.5 m burst, smooth turns, 3 pillars, 2 beetles 66–33%, portal 11.
Hierophant 15: 2100 HP, 2.2×. 7 m fire, double Seals below 33%. Jackals recur 18 s. Ward halves hits, breaks 5 s. Priest heal 105 HP once. DT-01 414.85 s, Quick Draw 411.99 s.
Colossus: TRELLIS, 2800 HP, Ray, 120 HP plates, 22% guard. 3 s repairs at 66/33%. Seed 12 L29: 192.93 s.
Skirmisher runs/fires: Ricochet 11/Second Wind 14 (roll guard/pips)/Whirlwind 17/Storm Run 20.

Beastmaster: axes/1.2 s, stationary, cover blocks; Swift Hands.
Pets hunt mark/idle slot; Auto Pounce/Quick Swap. Packleader: Hounds/Howl 11, Boar/Pelts 14, Hawk 17, Frenzy 20.
Frenzy: +30% bite/speed/dmg 8 s; 10 s, +40%/24 s.
Boar holds 5 m. Globs stop on cover, +30% dmg, 25% slow.
Bond Barrier: swap shield 15% HP/landing+3 s. Quick Swap: 25%/2 m shove/0 dmg swap.
Pet guard hits: back/side; hawk always.

## Missing

1. Gravecaller over, Emberwright under. Warden >120 s near 33; no run >19.
2. Sanctum plays as zero; Pact ~1 in 62.
3. Audio/Elites/feel pass/2nd language missing.

## Known issues

1. ArenaView: zero-spawn warning; TimeManager rewrites.
2. ContactDamage pending; bad tree saves strand Continue.
3. Boundary bolts leave bodies. Pooled Bind/Move snap without autoSyncTransforms.
4. Sanctum 1 frame late; Wight undamageable; Knight Charge root snaps 0.22 m.
5. HUD ~15 draws; no PlayMode Continue test; low disk; bosses unprofiled.
6. Pod Frogs survive phases (JG-12h), unload restores cover (MK-02b).
7. RangerSandbox: no IRunSession/EnemyViews.
8. Warlord dissolve shows unpainted atlas.
9. Apex animator warns during PlayMode prewarm.
