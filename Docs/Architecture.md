# Soulvail — Architecture

**Version:** 1.0 — decided 2026-09-06
**Companions:** [GameDesign.md](GameDesign.md) · [Characters.md](Characters.md) · [CoreCombat.md](CoreCombat.md) · [adr/](adr/) (why each decision was made)
**Status:** Decided; M0 and M1 are built against it. A *decision* changes through a superseding ADR, never by routing around it. The code sketches are the shape at decision time — for anything already built, the code and the task's *As built* footer are the truth, and a sketch is corrected when it misleads (§11.1 was, in M1-01), not kept in step.

---

## 1. Principles

Five sentences that decide most arguments before they start:

1. **Core is the brain. Unity is the body and the senses.** Senses report, the brain decides, the body acts.
2. **Unity reports facts. Core decides outcomes. Unity renders consequences.**
3. **Commands and facts in, events and intents out.** Never the other way.
4. **Nothing is static.** No singletons, no service locator, no global bus. If it's shared, it's in a container scope.
5. **Numbers are data, not code.** Every tunable is a spec record; every gameplay number is a `Stat` with a modifier stack.

---

## 2. Hexagonal shape

```
                         ┌───────────────────────────────────────────┐
     UNITY (Game)        │               CORE (pure C#)              │        UNITY (Game)
                         │                                           │
   Input adapter ───────►│  inbound ports          outbound ports    │◄─────── Clock adapter
   Physics facts ───────►│  ┌────────────┐         ┌─────────────┐   │◄─────── Random adapter
   Snapshot builder ────►│  │ IRunSession│  domain │ IDomainEvents│──┼───────► Event fan-out → views, audio, haptics
                         │  │ IPlayerCmds│ ◄─────► │ ISaveStore  │──┼───────► Local JSON now, sync later
   Views ◄───────────────┼──│ intents    │         │ ILocalizer  │   │◄─────── String tables
                         │  └────────────┘         └─────────────┘   │
                         │                                           │
                         │  modules: Run · Combat · Ai · Director ·  │
                         │           Progression · Stage · Content   │
                         └───────────────────────────────────────────┘
                                             ▲
                                   Tests (NUnit, no scene)
```

- **Core** — `Soulvail.Core`, `noEngineReferences: true`. Domain, application logic, ports. Knows nothing about Unity. Fully unit-tested.
- **Game** — `Soulvail.Game`. Every adapter (input, physics, clock, random, save, localisation), every view (player, enemies, HUD, VFX), and the composition roots (VContainer `LifetimeScope`s).
- Dependency arrow points one way: **Game → Core.** The compiler enforces it.

See [ADR-0001](adr/0001-hexagonal-pure-core.md).

---

## 3. The boundary — what is "logic"

**All game logic lives in core, including enemy and boss behaviour.** The line is not "AI vs. not AI"; it is *decision vs. execution*.

| Core decides | Unity executes / senses |
|---|---|
| Player HP, shield, i-frames, damage, death | `CharacterController.Move`, collision resolution |
| Player desired velocity (accel, speed mods, Charge state) | Applying that velocity; reporting the resulting position |
| Enemy state machines, targets, timers, attacks | Moving the enemy toward the direction core chose |
| Which enemies to spawn, when, where (director) | Instantiating the pooled view at that point |
| Target scoring, hysteresis, tap-to-focus resolution | The tap's screen→world raycast; the reticle visual |
| Cooldowns, auto-cast triggers, skill effects | The skill's VFX, audio, cone overlap query |
| XP, levels, tree, offers, Veilrot, Essence, Shards | Level-up screen presentation |
| Run flow (arrival → waves → clear → gate → sanctum) | Scene/prefab loading, barrier VFX |

**Pathfinding is a sense, not a decision.** NavMesh belongs to Unity. The snapshot carries `PathDirectionToPlayer` per enemy — Unity answers *"which way is the player, around obstacles?"*; core decides *whether* to go. Core remains the sole decider.

**Presentation is not logic.** Camera follow, hit-flash timing, dissolve animations, UI tweens, particles, audio mixing, haptic patterns — all Unity, all reacting to core events, none influencing outcomes.

---

## 4. Data flow

### 4.1 Three channels in, two out

```
  COMMANDS (immediate) ─────►┌──────────────┐
    Charge tap, tap-to-focus │              │─────► EVENTS
    pick node, toggle auto   │              │       EnemyDied, PlayerDamaged, LeveledUp,
                             │     CORE     │       SkillCast, StageCleared, RunEnded …
  FACTS (immediate) ────────►│              │
    cone hit ids, contacts   │Tick(snapshot)│─────► INTENTS (per tick)
    projectile impacts       │              │       PlayerMove(v), EnemyMove(id, dir, speed),
                             │              │       EnemyAction(id, Lunge…), Spawn(spec, pos)
  TICK (every frame) ───────►└──────────────┘
    spatial snapshot; dt rides inside it
```

| Channel | What | When | How |
|---|---|---|---|
| **Commands** | Discrete player input | The instant it happens | Method call on an inbound port. A Charge press delayed by a tick would feel broken. |
| **Facts** | Discrete physical results | The instant they happen | Method call: `ReportConeHits(ids)`, `ReportContact(enemyId)`. Core turns facts into outcomes. |
| **Tick** | Where things are, and how long since the last one | Every frame | `session.Tick(snapshot)` — `dt` is a field on the snapshot (§4.2), so there is exactly one way to say how much time passed. Core throttles its own expensive work internally. |
| **Events** | What happened | As it happens | Outbound port `IDomainEvents`. Views, audio, haptics, analytics subscribe. |
| **Intents** | What core wants the body to do | Every tick | Written into a preallocated intent buffer the views read after the tick. |

### 4.2 The snapshot

With all logic in core, core already owns HP, cooldowns, states, and targets. The snapshot is only what core cannot know: **where things are.**

```csharp
public sealed class WorldSnapshot
{
    public WorldSnapshot(int enemyCapacity);   // > 0; the device tier's concurrency cap

    public float    Dt;
    public Vector2  MoveInput;                 // stick, already deadzoned/banded by the input adapter
    public Vector3  PlayerPosition;
    public Vector3  PlayerVelocity;

    public int      EnemyCount;                // live entries are Enemies[0..EnemyCount)
    public readonly EnemySense[] Enemies;      // preallocated to the cap, never replaced
    public int      EnemyCapacity { get; }

    public ref EnemySense AddEnemy();          // claims the next slot to fill in place; throws when full
    public void Clear();                       // scalars to zero, EnemyCount = 0
}

public struct EnemySense
{
    public int      Id;
    public Vector3  Position;
    public Vector3  Velocity;
    public Vector2  PathDirectionToPlayer;     // NavMesh-derived, a sense
    public bool     HasLineOfSight;
}
```

- `System.Numerics` vectors — pure C#, no `UnityEngine`. Adapters convert at the boundary, through `Num`'s extension methods.
- **Zero allocations.** One snapshot per run, preallocated to the device-tier concurrency cap, struct entries, int IDs. Refilled in place every frame: `Clear`, then one `AddEnemy` per enemy the builder can see.
- **A class, not a struct.** `AddEnemy` hands back a reference into `Enemies` and advances `EnemyCount`; passed by value, the builder would be filling a copy the ticker never sees.
- **`Clear` leaves the `Enemies` contents alone**, which is what makes refilling O(1) rather than a capacity-sized write every frame to erase data nobody may read. **Every reader stops at `EnemyCount`** — anything past it is last frame's enemies.
- **A full snapshot throws.** Silently dropping the enemy would make core blind to it; growing the array would allocate mid-frame. Respecting the cap — by choosing which enemies matter — is the builder's job.
- Core ticks **every frame with variable `dt`**. The targeting scorer runs on its own 0.1s accumulator inside core; the director on 0.5s. Frequency is a tuning detail inside core, not an architectural boundary.

### 4.3 Frame order (Unity side)

```
1. Input adapter reads touches → commands sent immediately; move vector cached
2. SnapshotBuilder fills WorldSnapshot from transforms + NavMesh
3. RunTicker.Tick():  session.Tick(snapshot)         ← core does everything
4. Views read intents → CharacterController.Move, animation triggers
5. Physics queries requested by intents run (cone overlap, contacts) → facts reported to core
6. Event subscribers already fired during step 3 → VFX, audio, HUD updated
```

Facts reported in step 5 are consumed by core in the same call; their outcomes emit events immediately. One-frame lag on positions is irrelevant.

### 4.4 Why not a fixed timestep

Determinism would be nice, but `CharacterController` resolves collisions in Unity, so the simulation is not deterministic regardless. Variable `dt` is simpler. Core never reads wall-clock (`IClock`) or `UnityEngine.Random` (`IRandom`), so the door to replay/verification stays ajar without paying for it now. See [ADR-0003](adr/0003-commands-facts-tick-events-intents.md).

---

## 5. Core structure

Modules are folders (and namespaces) inside `Soulvail.Core`. Split into separate assemblies only if compile times demand it.

| Module | Owns | Key types |
|---|---|---|
| `Run` | Run lifecycle and orchestration | `RunSession`, `RunState`, `ShardPayout` |
| `Combat` | Health, shields, damage, i-frames, targeting, weapons, skills | `Health`, `Stat`, `Targeter`, `TargetScorer`, `Weapon`, `SkillRunner`, `CooldownRules`, `CombatBlackboard` |
| `Ai` | Enemy and boss behaviour | `EnemyAgent`, `EnemyBlackboard`, `StateMachine<T>`, per-archetype behaviours, boss phases |
| `Director` | Spawn budget and composition | `ThreatBudget`, `SpawnDirector`, `WaveComposer` |
| `Progression` | XP, levels, tree, paths, unlocks and shop | `LevelTracker`, `SkillTree`, `PathFlow`, `ClassUnlocks`, `PlaceUnlocks`, `SanctumShop` |
| `Stage` | Encounter phases, waves, gates and completion | `StageFlow`, `StageFlowTuning` |
| `Content` | Immutable spec records + lookup | `ContentCatalog`, `CharacterSpec`, `EnemySpec`, `ModeSpec`, `SkillSpec`, `ContentId`, `TagSet` |
| `Effects` | Composable effect primitives | `IEffect`, `EffectRegistry`, primitives |
| `Save` | Profile, checkpoints and migrations | `PlayerProfile`, `RunSnapshot`, `SaveMigrations` |
| `Ports` | Every interface the outside implements or calls | see §6 |
| `Events` | Domain event records | `readonly struct` per event |

[ModeSpec](../Assets/_Project/Core/Content/ModeSpec.cs) and [XpCurve](../Assets/_Project/Core/Content/XpCurve.cs) belong to Content. Progression owns live levels, banked points, specialization choices and hero and place unlocks. Stage advances encounters using the mode data.

---

## 6. Ports

| Direction | Port | Purpose | Implemented by |
|---|---|---|---|
| Inbound | [IRunSession](../Assets/_Project/Core/Ports/IRunSession.cs) | Start, tick and end a run. Report combat and movement facts. | `RunSession` |
| Inbound | [IPlayerCommands](../Assets/_Project/Core/Ports/IPlayerCommands.cs) | Focus, movement skill, riding, direct casts and Auto/Manual settings | `RunSession` |
| Inbound | [IProgressionCommands](../Assets/_Project/Core/Ports/IProgressionCommands.cs) | Banked points, free choice, specialization paths and legacy offers and shop commands | `RunSession` |
| Outbound | `IClock` | `UtcNow` (wall-clock, `DateTimeOffset`) — **and nothing else** (M2-01). Never simulated time: that is the sum of each tick's `Dt` (§18.2) | `UnityClock` |
| Outbound | `IRandom` | Named streams: `Spawn`, `Offers`, `Affixes`, `Drops`, `Misc`, plus `Capture()` / `Restore(in RandomState)` — where every stream stands, so a resumed run carries on instead of restarting each stream at draw 0 (M2-13a). On the port, never on `IRandomStream` | `SeededRandom` (xorshift/PCG, seedable) |
| Outbound | `IDomainEvents` | `Publish<T>(in T evt)` | `DomainEventHub` (scoped, typed fan-out) |
| Outbound | `ISaveStore` | Async load/save of profile and run snapshot | `LocalJsonSaveStore` |
| Outbound | `ILocalizer` | `string Get(LocKey key)` and `string Format(LocKey key, params object[] args)` — **two members, and this row has been corrected rather than obeyed twice.** M3-14a cut the `params` it carried from M0 (rule 5), because a `params object[]` allocates on every call from `HudPresenter` and `AutoCastRow`. **M6-10 brought the substitution back as `Format`, a second member rather than the overload this row promised** (rule 4): an overload of `Get` is one accidental argument away from those two callers, and `Localizer_TheFrameAdjacentCallersDoNotFormat` asserts neither reaches `Format`. `Format` writes a number in the reader's culture and returns the row whole on a placeholder its arguments cannot fill. A miss in either returns the key's own text, never empty and never a throw — `Port_HasTwoMembers` is the row | `TableLocalizer` (over every `LocalizationTable`, built at boot: one read, English behind it, two deep; the profile's locale applied once by `BootFlow`) |
| Outbound | `IIntentSink` | Where core writes per-tick intents | `IntentBuffer` (preallocated) |

Ports are the *only* things in core that mention the outside world. If a core class needs something not on this list, the answer is a new port or a new snapshot field — never a Unity reference.

---

## 7. Composition — VContainer

No statics, no service locator, no `FindObjectOfType`. Everything is constructed by a `LifetimeScope` and injected. See [ADR-0002](adr/0002-vcontainer-no-service-locator.md).

| Scope | Responsibilities |
|---|---|
| [BootScope](../Assets/_Project/Game/Composition/BootScope.cs) | Root services, catalog, profile, scene loading and boot flow. |
| [MenuScope](../Assets/_Project/Game/Composition/MenuScope.cs) | Menu navigation, hero and place selection, Play and Continue. |
| [RunScope](../Assets/_Project/Game/Composition/RunScope.cs) | Run session, scoped event hub, input, snapshots, arena, presenters, views and tick order. |

See [composition](../Assets/_Project/Game/Composition/) for the installers and exact registrations.

- **Core classes use constructor injection.** `new RunSession(catalog, random, events, intents)`. No attributes in core.
- **No `IClock` in the session.** Simulated run time is the sum of each tick's `Dt`, which rides in on the snapshot (§4.2), so a clock there would be a second answer to "how much time has passed" — and the wrong one, since wall-clock keeps running while the game is paused or backgrounded. `IClock` (M2-01) is for persistence: when a save was written, how long the app was away. Different question, different code. Same rule as §6's: **a dependency arrives when the mechanic that needs it lands, not before.**
- **Core participates in Unity's lifecycle through entry points**, never by being a MonoBehaviour: `RunTicker : ITickable` calls `session.Tick`; `IDisposable` on the scope tears the run down.
- **MonoBehaviours get `[Inject]`** on a method or fields. Pooled prefabs are instantiated through `IObjectResolver.Instantiate` once at pool creation so injection happens once.
- **Scope = lifetime.** When `RunScope` disposes, the session, events, pools, and every subscription go with it. That is the answer to "what owns run state."
- A third scope (per stage) is trivial to add if ever needed.
- **There is exactly one sanctioned static *surface* in the project — one static that other files read — and it is `Game/Presentation/Palette.cs`, GD §16.4's colour language as a `static class` of `readonly Color` (M3-13a).** The distinction is load-bearing and is not "one static field": a handful of types hold a `private static readonly` constant of their own — `EnemyLook.BoneGrey`, `TelegraphRingView.FlatRotation` and `ZoneView.FlatRotation`, `FirstActiveHint.HintKey`, `OverflowToast.ToastKey`, `SaveDtos.EmptySlots` — and those are implementation details of one type that nothing else can reach. **What this row sanctions is the shared one**, because a shared static is the one that can become a service locator by accretion. The ban above is on static **mutable** state and on service location; a `readonly Color` is neither, owns nothing a run owns, and is inert under a disabled domain reload because there is nothing to reset. It is here rather than in §18 because §18 is about rules the *code depends on*, and this is a rule about what may be *written* — which is read when someone is about to write the next one. Two alternatives were weighed and rejected: an **injected instance**, which `TreeNodeView` and `ZoneView` cannot have (they are pooled templates instantiated from a prefab field, and nothing injects them individually); and a **`ScriptableObject` per prefab**, which is a dressing step per reader and treats a design law as a tuning knob, when the thing that makes `#FF4A1F` load-bearing is precisely that nobody may retune it. The precedent was shipped rather than invented: `ThreatArrows.Danger` was a `public static readonly Color` from M2-12a and `TelegraphRings` read it. **The next static argues against this row, not against nothing** — and the argument it has to beat is *"no run owns it, no test can be ordered by it, and no domain reload can leave it stale."*

---

## 8. Domain events

`IDomainEvents` is an outbound port; `DomainEventHub` is its Run-scoped adapter — a small typed dispatcher, one subscriber list per event type, `readonly struct` payloads, no allocation on publish. See [ADR-0004](adr/0004-scoped-domain-events.md).

Rules:
- **Outbound only.** Core publishes; Unity subscribes. Unity → core is always a method call on an inbound port. Two-way buses make flow untraceable.
- **Not static.** Scoped to the run; disposed with it. No cross-scene leaks.
- **Describe what happened**, not what to do: `PlayerDamaged`, never `ShakeCamera`.
- Subscribe in `OnEnable` / unsubscribe in `OnDisable` (views), or via scope disposal (presenters).
- In tests, `RecordingEvents` collects a list: *"killing this enemy emitted exactly one `LeveledUp`."*

---

## 9. Blackboards — per-agent, typed

A blackboard is **one agent's perception plus its own working memory.** Never global, never string-keyed. See [ADR-0005](adr/0005-per-agent-typed-blackboards.md).

```csharp
public sealed class EnemyBlackboard
{
    // Perception — written by snapshot ingestion, read-only to behaviours
    public float   DistanceToPlayer;
    public Vector2 DirectionToPlayer;
    public Vector2 PathDirectionToPlayer;
    public bool    HasLineOfSight;
    public int     AlliesNearby;

    // Working memory — written by the agent's own FSM states
    public int     TargetId;
    public Vector2 LungeDirection;   // set on Telegraph.Enter, consumed by Lunge
    public float   StateTimer;
}
```

- **One per enemy, one per boss, one `CombatBlackboard` for the player** (`HpFraction`, `EnemiesWithin6m`, `EnemiesWithin8m`, `Veilrot`, `IsFocused`, `IncomingProjectiles`).
- **Auto-cast trigger conditions are pure predicates over the `CombatBlackboard`**, carried by the `SkillSpec` as data: `bb => bb.HpFraction < 0.6f`.
- Write discipline: snapshot ingestion writes perception; the agent's behaviour writes working memory; nothing else writes.
- Not a bus. Cross-agent communication is events.
- If data-driven behaviour authoring ever needs dynamic keys, upgrade to `BlackboardKey<T>` over a typed store. Not for V1.

FSM + blackboard covers the V1 roster. A behaviour tree for bosses later would read the same blackboard.

---

## 10. Data

### 10.1 Definitions (authored, static)

ScriptableObjects are `UnityEngine.Object`, so core cannot see them. They are **authoring assets** on the Unity side, converted once at boot into immutable plain records and registered as the `ContentCatalog`. See [ADR-0006](adr/0006-content-catalog-from-scriptableobjects.md).

```
CharacterDefinition.asset ──► CharacterSpec  ─┐
EnemyDefinition.asset     ──► EnemySpec      ─┼──► ContentCatalog (BootScope singleton)
SkillDefinition.asset     ──► SkillSpec      ─┤
ModeDefinition.asset      ──► ModeSpec       ─┘
```

- SO fields are `[SerializeField] private`, read through a `ToSpec()` conversion. Ten lines per type.
- Specs are immutable. Runtime state never lives in a spec.
- Because core only sees plain records, the *source* can later be server-delivered JSON (live balance) — an adapter change.

### 10.2 Run state (live)

`RunState` inside `RunScope`. **Core is the single source of truth**; views never hold gameplay state, they render events. Dies with the scope.

### 10.3 Persistent (survives app kill)

Core defines the DTOs and the port; the adapter owns the medium. See [ADR-0007](adr/0007-save-store-async-local-first-versioned.md).

```csharp
public interface ISaveStore
{
    Task<SaveRead<PlayerProfile>> LoadProfile();
    Task SaveProfile(PlayerProfile profile);
    Task<SaveRead<RunSnapshot>> LoadRun();
    Task SaveRun(RunSnapshot run);
    Task ClearRun();
}
```

- **Async from day one**, even though the local adapter is a synchronous file write — a server adapter must not change a signature.
- **Read outcomes.** [SaveRead](../Assets/_Project/Core/Save/SaveRead.cs) supplies a DTO only for Loaded. Only Missing permits initialization. Invalid, Corrupt, Unsupported, Unavailable and RecoveryRequired preserve evidence and block launch. Boot joins both reads and checks checkpoint compatibility before enabling Menu.
- **Profile writes.** [ProfileStore](../Assets/_Project/Game/Adapters/ProfileStore.cs) applies each edit to Current on the Unity thread and serializes immutable snapshots across scenes. Persisted advances only after acknowledgement. A failed edit stays in Current for retry or inclusion in the next write. See [local recovery](plan/Arena-AR03-Verification.md#6-file-replacement-and-recovery-policy).
- **No parameter is taken by `in`, deliberately, though both DTOs are structs.** An `async` method cannot have a by-ref parameter, so `SaveRun(in RunSnapshot)` would compile only while the adapter stays synchronous and would refuse the first `async` one — which is the one this ADR says is coming. `IRandom.Restore` *is* `in`: it is a core call with no async implementation imaginable (M2-13a).
- [SaveDtos.cs](../Assets/_Project/Core/Save/SaveDtos.cs) defines `PlayerProfile` v5 (including settings, Shards and unlocks) and `RunSnapshot` v8 (campaign checkpoint). Preserve existing saves through migrations.
- **A run snapshot carries the seed *and* `RandomState`** — five stream positions, one per stream in index order. The seed selects each stream's sequence and the state says how far along it is; a resume needs both, and restoring position onto a generator built from the same seed is a complete restore. `IRandom.Capture()` / `Restore(in RandomState)` are the only door to it, deliberately not a settable position on `IRandomStream` (M2-13a, §11.4).
- **Every DTO carries `int Version`.** Migrations are pure core functions with a fixture test per version. `CurrentVersion` starts at 1, so `default(T)`'s version 0 is the value no writer can produce and every reader refuses — which is how §18.3's both-ends problem is closed here without a second concept (M2-13a).
- [BootInstaller](../Assets/_Project/Game/Composition/BootInstaller.cs) currently registers [LocalJsonSaveStore](../Assets/_Project/Game/Adapters/LocalJsonSaveStore.cs) for [ISaveStore](../Assets/_Project/Core/Ports/ISaveStore.cs). This interface currently covers one run. Adding a separate Arena slot is a game save requirement independent of the choice of cloud provider.

### 10.4 Replaceable cloud sync

**Design for launch · 2026-12-23.** Apply [ADR-0007](adr/0007-save-store-async-local-first-versioned.md) to the [offline and cloud save policy](GameDesign.md#47-offline-and-cloud-saves). The current build uses local storage only.

- **Save locally first.** The planned `SyncingSaveStore` wraps the local store. Complete local writes without waiting for sign-in or a network request. Sync in the background when available. Disabling sync leaves the same local files usable.
- **Keep one contract.** A provider adapter reads and conditionally writes versioned Soulvail save data for a linked account and save slot. It reports conflicts, missing saves, unavailable service and authentication failures distinctly. Shared sync logic owns retries, conflict choices and recovery. A failed read must never trigger replacement of a remote save with a fresh profile.
- **Isolate vendor details.** Keep SDK calls, login callbacks, external account IDs, revision tokens and error mapping in the integration. Keep provider metadata separate from game saves. Bind the adapter at boot. Changing providers may require a new adapter, SDK, platform configuration and registration changes. Gameplay, progression, shared UI, sync policy and save DTOs stay unchanged.
- **Protect existing players.** Switching adapters alone cannot transfer remote accounts or data. Before switching, define how players link the new account and recover existing progress. Verify the destination copy before retiring access to the old one.

**Verification for implementation.** Build and play offline with the vendor SDK absent. Run the same save and recovery scenarios against a simulated provider and each supported adapter. Cover reconnect, conflicting revisions, account changes, independent Campaign and Arena resumes, and retry after payout without duplicate rewards.

---

## 11. Scalability foundations

Six decisions that are near-free now and near-impossible after launch. The first is non-negotiable.

### 11.1 `Stat` with a modifier stack — [ADR-0008](adr/0008-stat-modifier-system.md)

Ten sources touch *damage* alone: tree passives, Pacts, class signatures, Veilrot thresholds, affixes, Ordeals, Focus, the Claiming, difficulty modifiers, depth scaling. Ad-hoc `if`s collapse at ~50 effects.

```csharp
public sealed class Stat
{
    public float Base { get; set; }
    public float Value { get; }                     // cached; recomputed on change, reads allocate nothing
    public int ModifierCount { get; }
    public void Add(in Modifier modifier);          // Flat → PercentAdd → PercentMult, in that order
    public int  RemoveAll(object source);           // buff ended, node removed, Rot threshold crossed back
    public int  RemoveAll();                        // wipe a pooled object clean — never "the buff ended"
    public void CopyModifiersTo(List<Modifier> destination);
    public void Describe(StringBuilder sb);         // the debug panel: "28.80 = (13.00 + 2.00) × 1.60 × 1.20"
    public event Action<Stat> Changed;              // only when Value actually moved
}
```

As built in M1-01, and two members differ from the sketch this section carried before it: modifiers are handed out by **copying into a caller's list** rather than as an `IReadOnlyList` the caller could reorder or hold past a removal, and `RemoveAll` **returns the count** it removed, which is what makes "a source with nothing on this stat is not an error" observable rather than assumed.

The no-argument `RemoveAll()` arrived in M2-03 as a **second overload, never a replacement**: taking a source back when a buff ends is a different question from wiping a rental clean, and one call site must not be able to mean the other by omission. Its only caller is `EnemyAgent.Initialise` — see §18.1.

Every gameplay number — damage, fire rate, speed, max HP, cooldown, XP gain — is a `Stat` from the first line of combat code.

### 11.2 Effects as an open set — [ADR-0009](adr/0009-effect-primitives-open-set.md)

Skills, nodes, affixes, Ordeals are all "an effect that does something." No `switch (effect.Type)`. A small library of **effect primitives** (`ModifyStat`, `OnKillTrigger`, `SpawnZone`, `ApplyStatus`, `ChainDamage`, …) that data composes; new primitives are new types registered with a handler — open for extension, closed for modification. Build the first ten as they're needed, in this shape from the first one. No DSL.

### 11.3 Stable content IDs and tags — [ADR-0010](adr/0010-stable-content-ids-and-tags.md)

- Every spec has a `ContentId` — a stable string (`skill.oathbound.consecrate`). **Never** an enum ordinal or array index; inserting content would break every save. Enums are for closed sets only (FSM states, modifier kinds).
- A `TagSet` on entities and effects: `Undead`, `Minion`, `Fire`, `Projectile`, `Elite`. Future mechanics ("+20% vs Undead", "Wights count as Minions") are tag queries, not type checks. Tags are registered names backed by a bitset for speed.

### 11.4 Random streams — [ADR-0011](adr/0011-random-streams.md)

`IRandom` exposes **named streams** (`Spawn`, `Offers`, `Affixes`, `Drops`, `Misc`), each independently seeded from the run seed. Adding a mechanic that consumes randomness must not change the spawn sequence of a seeded Daily run.

### 11.5 Localisation keys from the first string — [ADR-0012](adr/0012-localization-keys-from-day-one.md)

No raw user-facing string anywhere. `ILocalizer.Get(LocKey)` from the first HUD label. Costs nothing on day one; costs thousands of edits on day 300.

### 11.6 Save versioning with migration tests — [ADR-0007](adr/0007-save-store-async-local-first-versioned.md)

Covered in §10.3. A launched game's saves are a contract that cannot be broken; each migration ships with a fixture of the old format.

---

## 12. Assemblies and folders

```
Assets/_Project/
├── Core/                          Soulvail.Core.asmdef   (noEngineReferences: true)
│   ├── Run/  Combat/  Ai/  Director/  Progression/  Stage/
│   ├── Common/  Content/  Effects/  Save/  Ports/  Events/
├── Game/                          Soulvail.Game.asmdef   (→ Core, VContainer, InputSystem, uGUI, TMP, AI.Navigation)
│   ├── Composition/               BootScope, RunScope, installers
│   ├── Adapters/                  UnityClock, SeededRandom, LocalJsonSaveStore, TableLocalizer,
│   │                              SnapshotBuilder, IntentBuffer, DomainEventHub, InputAdapter, Num
│   ├── Authoring/                 ScriptableObject definitions + ToSpec()
│   ├── Views/                     PlayerView, EnemyView, projectiles, VFX, reticles
│   ├── Presentation/              HUD, LevelUp, Sanctum, Menu presenters
│   ├── Controls/                  FloatingStick, skill buttons
│   ├── Arena/  Input/  Pooling/  Sandbox/
├── Editor/                        Soulvail.Editor.asmdef (validation, tooling)
├── Tests/Core/                    Soulvail.Tests.Core.asmdef (EditMode, NUnit, → Core only)
├── Tests/Game/                    Soulvail.Tests.Game.asmdef (EditMode; adapters, authoring, installers — no scene)
├── Tests/PlayMode/                Soulvail.Tests.PlayMode.asmdef (Boot, campaigns, checkpoints, controls and visuals)
├── Data/                          Characters, Effects, Enemies, Localisation, Modes, Ordeals, Paths, Skills, Trees
├── Prefabs/  Scenes/  Art/  Audio/  Materials/
```

- The Core assembly definition keeps the rules engine-independent. See the [verification guide](Workflow.md#2-verifying-in-the-editor) for testing this project.
- Third-party packages (VContainer) come through the Package Manager, never inside `_Project`.

---

## 13. Conventions and banned patterns

**Conventions**
- Namespaces mirror folders. Private fields `_camelCase`; `[SerializeField] private`, never public fields. File-scoped namespaces in pure C#; **block namespaces in every `MonoBehaviour` and `ScriptableObject`** ([Traps §5](Traps.md)). One class per file. `.editorconfig` enforces.
- Core: constructor injection, `readonly` where possible, `System.Numerics` for vectors, no `UnityEngine` ever.
- Game: `[Inject]` for dependencies; views are dumb — they read intents and render events.
- Every tunable is a spec field. Every gameplay number is a `Stat`.
- Every user-facing string is a `LocKey`. Every content reference is a `ContentId`.

**Banned**

| Pattern | Why | Instead |
|---|---|---|
| Statics, singletons, service locator | Hidden globals; lies about dependencies | Container scope |
| Static event bus | Leaks across scenes, unscoped | `IDomainEvents` in `RunScope` |
| `FindObjectOfType` / `FindWithTag` | Slow, hides dependencies | `[Inject]` |
| `GetComponent` in `Update` | Per-frame lookup on a phone | Cache in `Awake` |
| `Resources.Load` | Untrackable, no stripping | Direct references via authoring SOs |
| `UnityEngine.Random` / `Time` in core | Breaks purity and seeding | `IRandom` / `IClock` |
| `Dictionary<string, object>` blackboards | Untyped, boxing, unfindable writers | Typed per-agent classes |
| `switch (effect.Type)` | Every new effect edits the switch | Effect primitives + registry |
| Enum ordinals as content identity | Inserting content breaks saves | `ContentId` |
| Raw UI strings | Localisation retrofit | `LocKey` |
| Inheritance chains for enemies/skills | Rigid | Composition, data |
| LINQ / allocations in `Tick` paths | GC spikes on mobile | Structs, preallocated buffers |

---

## 14. Performance rules

- Core `Tick` budget: **< 1 ms** at the low-tier concurrency cap (18 enemies), measured on device.
- Snapshot and intent buffers preallocated; no per-frame allocations in core or in the adapters that feed it.
- Targeting scorer on a 0.1 s accumulator, director on 0.5 s — inside core.
- Views pool everything; no `Instantiate` during a wave.
- One shared material + atlas for enemies; GPU instancing; zero realtime shadows. Frame Debugger to verify batches.
- `Application.targetFrameRate` explicit; overlays drop to 30.
- Profile on the owner's phone. Editor numbers are fiction.

---

## 15. Testing

- **`Tests/Core`** — NUnit over `Soulvail.Core`. Fake `IClock`, seeded `IRandom`, `RecordingEvents`. Target: every rule has a test. *"A Lunger telegraphs 0.9 s then commits to a straight line"* is a unit test. *"A level-1 Oathbound kills a Husk in 3 swings"* is a unit test. *"Migrating a v1 profile yields a valid v2"* is a unit test with a fixture.
- **[PlayMode tests](../Assets/_Project/Tests/PlayMode/)** exercise scene integration, hero paths, checkpoints and presentation. Physical touch, thermal behaviour and phone frame time still require [device checks](plan/ROADMAP.md#physical-android-checks).
- Pair core changes with coverage of the affected rules. Use the [local verification procedure](Workflow.md#2-verifying-in-the-editor).

---

## 16. Known limits and non-goals

- **Multiplayer** — out of scope, not designed for. The intent model is closer to netcode-friendly than typical Unity code; it is not netcode.
- **Determinism / replay verification** — not available while Unity resolves collisions. `IClock` + `IRandom` keep the door ajar; server-side validation, if ever, would be statistical.
- **Physics-heavy mechanics** (bouncing projectiles, destructible terrain) push against the boundary. Each needs Unity to report more facts. Acceptable as the exception; a mechanic that is *mostly* physics may live in Unity.
- **Core growing into a monolith** — everything-in-core means core grows fastest. Modules from day one; split assemblies only when compile times demand it.

## 17. What we deliberately do not build now

A mod/plugin system · a scripting language · an effect DSL · a generic ECS · an abstraction over rendering · any netcode hook. Each is complexity paid today for a future that may not arrive. §11 is the opposite: near-zero cost now, near-infinite cost later.

---

## 18. Invariants

Moved to [Invariants.md](Invariants.md), numbering kept: **AR §18.x** refers to its sections.
