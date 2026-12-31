using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Vector2 = System.Numerics.Vector2;

namespace Soulvail.Game.Adapters;

/// <summary>Arena alone upgrades on the next durable write. Read strictly so an omitted zero never becomes progress.</summary>
internal sealed class ArenaJson
{
    private readonly ContentCatalog _catalog;

    public ArenaJson(ContentCatalog catalog) => _catalog = catalog;

    public string Encode(ArenaSnapshot snapshot)
    {
        snapshot.ValidateContent(_catalog);
        if (snapshot.Version != ArenaSnapshot.CurrentVersion || !ArenaRewards.Valid(snapshot))
            throw new ArgumentException("Invalid Arena prices or credits.");
        var t = snapshot.Totals;
        var stamp = snapshot.Stamp;
        var doc = new JObject
        {
            ["version"] = snapshot.Version,
            ["rulesRevision"] = snapshot.RulesRevision,
            ["modeId"] = snapshot.ModeId.Value,
            ["heroId"] = snapshot.HeroId.Value,
            ["lineage"] = stamp.Lineage.ToString("N"),
            ["attemptId"] = stamp.AttemptId.ToString("N"),
            ["phase"] = snapshot.Phase.ToString(),
            ["outcome"] = snapshot.Outcome.ToString(),
            ["sequence"] = stamp.Sequence,
            ["revision"] = stamp.Revision,
            ["seed"] = snapshot.Seed,
            ["restSeconds"] = snapshot.RestSeconds,
            ["reached"] = t.Reached,
            ["cleared"] = t.Cleared,
            ["previousBest"] = t.PreviousBest,
            ["bosses"] = t.Bosses,
            ["waveBossCredits"] = t.WaveBossCredits,
            ["kills"] = t.Kills,
            ["clearShards"] = t.ClearShards,
            ["bossShards"] = t.BossShards,
            ["baseDue"] = t.BaseDue,
            ["elapsed"] = t.Elapsed,
            ["damage"] = t.Damage
        };
        if (snapshot.Phase == ArenaPhase.Rest)
        {
            if (snapshot.Applied is not { } applied)
                throw new ArgumentException("Missing Arena recovery facts.");
            doc["recovered"] = snapshot.Recovered.Value;
            doc["healFraction"] = applied.HealFraction;
        }
        if (snapshot.Plan != null)
            doc["boundary"] = Boundary(snapshot.Plan, snapshot.Build);
        return doc.ToString(Newtonsoft.Json.Formatting.None);
    }

    private static JObject Boundary(ArenaPlan p, ArenaBuild b) => new()
    {
        ["wave"] = p.Wave,
        ["requiredBefore"] = p.RequiredBefore,
        ["objective"] = p.Objective.ToString(),
        ["floorId"] = p.FloorId.Value,
        ["terrain"] = p.Terrain.ToString(),
        ["duration"] = p.Duration,
        ["randomSpawn"] = p.Random.Spawn,
        ["randomOffers"] = p.Random.Offers,
        ["randomAffixes"] = p.Random.Affixes,
        ["randomDrops"] = p.Random.Drops,
        ["randomMisc"] = p.Random.Misc,
        ["arrivals"] = new JArray(p.Arrivals.Select(a => new JObject
        {
            ["ordinal"] = a.Ordinal,
            ["group"] = a.Group,
            ["price"] = a.Price,
            ["xp"] = a.Xp,
            ["id"] = a.Id.Value,
            ["role"] = a.Role.ToString(),
            ["sector"] = a.Sector.ToString(),
            ["elite"] = a.Elite,
            ["delay"] = a.Delay
        })),
        ["bag"] = new JArray(p.Bag.Select(card => new JObject { ["card"] = card.ToString() })),
        ["signatures"] = new JArray(p.Signatures.Select(x => new JObject { ["signature"] = x })),
        ["recentBosses"] = new JArray(p.RecentBosses.Select(id => id.Value)),
        ["resolved"] = Settings(p),
        ["x"] = b.Position.X,
        ["z"] = b.Position.Y,
        ["facingX"] = b.Facing.X,
        ["facingZ"] = b.Facing.Y,
        ["velocityX"] = b.Velocity.X,
        ["velocityZ"] = b.Velocity.Y,
        ["hp"] = b.Hp,
        ["shield"] = b.Shield,
        ["xp"] = b.Xp,
        ["clocks"] = b.SimulatedTime.HasValue,
        ["simulatedTime"] = b.SimulatedTime ?? 0,
        ["elapsedSeconds"] = b.ElapsedSeconds ?? 0,
        ["combatSeconds"] = b.CombatSeconds ?? 0,
        ["level"] = b.Level,
        ["pending"] = b.Pending,
        ["pathId"] = b.PathId.Value ?? string.Empty,
        ["taken"] = new JArray(b.Taken.Select(id => id.Value)),
        ["manual"] = new JArray(b.Manual.Select(id => id.Value ?? string.Empty)),
        ["equipped"] = new JArray(b.Equipped.Select(id => id.Value)),
        ["loadout"] = new JArray(b.Loadout.Select(id => id.Value)),
        ["carry"] = new JArray(b.Carry.Select(f => new JObject { ["name"] = f.Name, ["value"] = f.Value }))
    };

    private static JObject Settings(ArenaPlan p)
    {
        var doc = new JObject
        {
            ["runtime"] = p.Runtime.Value,
            ["layoutId"] = p.LayoutId.Value,
            ["cap"] = p.Cap,
            ["budget"] = p.Budget,
            ["reservedThreat"] = p.ReservedThreat,
            ["bossWarningSeconds"] = p.BossWarningSeconds,
            ["restSeconds"] = p.Terms.RestSeconds,
            ["healFraction"] = p.Terms.HealFraction,
            ["spentSolos"] = new JArray(p.SpentSolos.Select(id => id.Value)),
            ["spentPairs"] = new JArray(p.SpentPairs.Select(key => new JObject
            {
                ["first"] = key.First.Value,
                ["second"] = key.Second.Value
            })),
            ["appointments"] = new JArray(p.Appointments.Select(a => new JObject
            {
                ["ordinal"] = a.Ordinal,
                ["id"] = a.Id.Value,
                ["hp"] = a.Bonuses.Hp,
                ["damage"] = a.Bonuses.Damage,
                ["cooldownCut"] = a.Bonuses.MoveOrCut
            })),
            ["repeatAttacks"] = new JArray(p.RepeatAttacks.Select(id => id.Value)),
            ["modifiers"] = new JArray(p.Modifiers.Select(m => new JObject
            {
                ["ordinal"] = m.Ordinal,
                ["id"] = m.Id.Value,
                ["effect"] = Effect(m.Effect)
            }))
        };
        if (p.Regular is { } r)
            doc["regular"] = new JObject
            {
                ["hpFactor"] = r.HpFactor,
                ["damageFactor"] = r.DamageFactor,
                ["moveFactor"] = r.MoveFactor,
                ["combinedMoveCap"] = r.CombinedMoveCap,
                ["eliteFactor"] = r.EliteFactor,
                ["eliteCeiling"] = r.EliteCeiling,
                ["warningSeconds"] = r.WarningSeconds
            };
        if (p.Pair is { } pair)
            doc["pair"] = new JObject
            {
                ["hpFraction"] = pair.HpFraction,
                ["handoffSeconds"] = pair.HandoffSeconds,
                ["gatherSeconds"] = pair.GatherSeconds,
                ["travelSeconds"] = pair.TravelSeconds,
                ["ringRadiusMetres"] = pair.RingRadiusMetres,
                ["walkMetresPerSecond"] = pair.WalkMetresPerSecond
            };
        return doc;
    }

    private static JObject Effect(ArenaPlan.IEffect value) => value switch
    {
        ArenaPlan.Armored e => new JObject
        {
            ["reduction"] = e.Reduction,
            ["breakHp"] = e.BreakHp
        },
        ArenaPlan.Haste e => new JObject
        {
            ["move"] = e.Move
        },
        ArenaPlan.Shielded e => new JObject
        {
            ["hp"] = e.Hp
        },
        ArenaPlan.Regeneration e => new JObject
        {
            ["delaySeconds"] = e.DelaySeconds,
            ["hpPerSecond"] = e.HpPerSecond,
            ["lifetimeHp"] = e.LifetimeHp
        },
        ArenaPlan.Berserker e => new JObject
        {
            ["triggerHp"] = e.TriggerHp,
            ["damage"] = e.Damage,
            ["move"] = e.Move,
            ["protectionSeconds"] = e.ProtectionSeconds,
            ["lethalFloorHp"] = e.LethalFloorHp
        },
        ArenaPlan.Commander e => new JObject
        {
            ["radiusMetres"] = e.RadiusMetres,
            ["damage"] = e.Damage,
            ["move"] = e.Move
        },
        ArenaPlan.Enraged e => new JObject
        {
            ["radiusMetres"] = e.RadiusMetres,
            ["damagePerStack"] = e.DamagePerStack,
            ["movePerStack"] = e.MovePerStack,
            ["stackLimit"] = e.StackLimit,
            ["stackSeconds"] = e.StackSeconds
        },
        ArenaPlan.Explosive e => new JObject
        {
            ["warningSeconds"] = e.WarningSeconds,
            ["radiusMetres"] = e.RadiusMetres,
            ["baseDamage"] = e.BaseDamage
        },
        _ => throw new ArgumentException("Unknown Arena effect.")
    };

    private static ArenaPlan.IEffect DecodeEffect(ContentId id, SaveDocument e) => id.Value switch
    {
        "modifier.armored" => new ArenaPlan.Armored(e.Number("reduction"), e.Number("breakHp")),
        "modifier.haste" => new ArenaPlan.Haste(e.Number("move")),
        "modifier.shielded" => new ArenaPlan.Shielded(e.Number("hp")),
        "modifier.regeneration" => new ArenaPlan.Regeneration(e.Number("delaySeconds"), e.Number("hpPerSecond"),
            e.Number("lifetimeHp")),
        "modifier.berserker" => new ArenaPlan.Berserker(e.Number("triggerHp"), e.Number("damage"),
            e.Number("move"), e.Number("protectionSeconds"),
            e.Number("lethalFloorHp")),
        "modifier.commander" => new ArenaPlan.Commander(e.Number("radiusMetres"), e.Number("damage"),
            e.Number("move")),
        "modifier.enraged" => new ArenaPlan.Enraged(e.Number("radiusMetres"), e.Number("damagePerStack"),
            e.Number("movePerStack"), e.Integer("stackLimit"),
            e.Number("stackSeconds")),
        "modifier.explosive" => new ArenaPlan.Explosive(e.Number("warningSeconds"), e.Number("radiusMetres"),
            e.Number("baseDamage")),
        _ => throw new ArgumentException("Unknown Arena effect.")
    };

    public ArenaSnapshot Decode(string json)
    {
        var doc = new SaveDocument(json, ArenaSnapshot.CurrentVersion);
        if (doc.Id("modeId") != ArenaSnapshot.Mode || doc.Has("stageIndex") || doc.Has("hapticsEnabled"))
            throw new FormatException("Wrong save slot.");
        bool legacy = doc.Version == 1;
        if (doc.Integer("rulesRevision") != (legacy ? 1 : ArenaSnapshot.CurrentRules))
            throw new NotSupportedException("Unsupported Arena rules.");

        var stamp = new ArenaStamp(Guid.ParseExact(doc.Text("lineage"), "N"), doc.Long("sequence"),
            Guid.ParseExact(doc.Text("attemptId"), "N"), doc.Long("revision"));
        var totals = new ArenaTotals(doc.Integer("reached"), doc.Integer("cleared"), doc.Integer("previousBest"),
            doc.Long("kills"), doc.Integer("bosses"), doc.Integer("waveBossCredits"), doc.Number("elapsed"),
            doc.Double("damage"), doc.Long("clearShards"), doc.Long("bossShards"));
        var phase = doc.Choice<ArenaPhase>("phase");
        float rest = doc.Number("restSeconds");
        bool transition = phase == ArenaPhase.Rest;
        if (totals.BaseDue != doc.Long("baseDue") || doc.Has("recovered") != transition ||
            doc.Has("healFraction") != (!legacy && transition) || doc.Has("boundary") == (phase == ArenaPhase.Terminal))
            throw new FormatException("Inconsistent Arena boundary.");

        ArenaPlan plan = null;
        ArenaBuild build = null;
        if (doc.Has("boundary"))
        {
            var boundary = doc.Child("boundary");
            if (boundary.Has("resolved") == legacy || !legacy && (!boundary.Has("clocks") || !boundary.Has("carry")))
                throw new FormatException("Inconsistent Arena schema.");
            plan = DecodePlan(boundary, legacy ? null : DecodeSettings(boundary.Child("resolved")));
            if (!legacy)
            {
                var settings = boundary.Child("resolved");
                if (settings.Id("layoutId") != plan.LayoutId || settings.Integer("cap") != plan.Cap ||
                    settings.Integer("budget") != plan.Budget || settings.Integer("reservedThreat") != plan.ReservedThreat)
                    throw new FormatException("Inconsistent Arena layout or capacity.");
            }
            build = DecodeBuild(boundary);
        }

        var snapshot = new ArenaSnapshot(stamp, doc.Id("heroId"), doc.Integer("seed"), phase, totals, plan, build,
            rest, doc.Choice<ArenaOutcome>("outcome"), transition ? doc.Number("recovered") : null,
            !legacy && transition ? doc.Number("healFraction") : null, doc.Version);
        snapshot.ValidateContent(_catalog);
        if (!ArenaRewards.Valid(snapshot))
            throw new FormatException("Invalid Arena prices or credits.");
        if (legacy)
            return UpgradeLegacy(snapshot);

        if (plan != null)
        {
            using var events = new DomainEventHub();
            new ArenaComposer(_catalog, new SeededRandom(snapshot.Seed), events).Restore(plan, new ArenaWavePlan());
        }
        return snapshot;
    }

    private ArenaSnapshot UpgradeLegacy(ArenaSnapshot source)
    {
        // Use the same private session preflight as Resume. Prepared runs have no
        // live phase yet, so probe the exact opening that binding would admit.
        if (source.Plan != null)
            Composition.RunInstaller.ValidateOpening(_catalog, source.Phase == ArenaPhase.Prepared
                ? new ArenaScore(source).Open(source.Build) : source);

        // Only the envelope advances. The immutable G2 recipe and post-draw
        // cursors survive until the wave clears. No storage operation here.
        return new ArenaSnapshot(source.Stamp, source.HeroId, source.Seed, source.Phase, source.Totals,
            source.Plan, source.Build, source.RestSeconds, source.Outcome, source.Recovered, source.Applied?.HealFraction);
    }

    private static ArenaPlan.Resolved DecodeSettings(SaveDocument doc)
    {
        ArenaPlan.RegularRules? regular = null;
        if (doc.Has("regular"))
        {
            var r = doc.Child("regular");
            regular = new ArenaPlan.RegularRules(r.Number("hpFactor"), r.Number("damageFactor"), r.Number("moveFactor"),
                r.Number("combinedMoveCap"), r.Number("eliteFactor"), r.Number("eliteCeiling"), r.Number("warningSeconds"));
        }
        ArenaPlan.PairRules? pair = null;
        if (doc.Has("pair"))
        {
            var p = doc.Child("pair");
            pair = new ArenaPlan.PairRules(p.Number("hpFraction"), p.Number("handoffSeconds"), p.Number("gatherSeconds"),
                p.Number("travelSeconds"), p.Number("ringRadiusMetres"), p.Number("walkMetresPerSecond"));
        }
        return new ArenaPlan.Resolved(doc.Id("runtime"), regular, doc.Number("bossWarningSeconds"),
            doc.ArrayOf("appointments", 2, a => new ArenaPlan.Appointment(a.Integer("ordinal"), a.Id("id"),
                new ArenaBalance.Bonuses(a.Number("hp"), a.Number("damage"), a.Number("cooldownCut")))),
            doc.Ids("repeatAttacks", 2, maximum: 7), pair,
            new ArenaPlan.ClearTerms(doc.Number("restSeconds"), doc.Number("healFraction")),
            doc.Ids("spentSolos", 2, maximum: 10),
            doc.ArrayOf("spentPairs", 12, row =>
            {
                var first = row.Id("first");
                var key = new ArenaPlan.PairKey(first, row.Id("second"));
                return first == key.First ? key : throw new FormatException("Noncanonical Arena pair.");
            }),
            doc.ArrayOf("modifiers", ArenaRules.BodyLimit, row =>
            {
                var id = row.Id("id");
                return new ArenaPlan.Modifier(row.Integer("ordinal"), id, DecodeEffect(id, row.Child("effect")));
            }));
    }

    private static ArenaPlan DecodePlan(SaveDocument doc, ArenaPlan.Resolved? resolved) => new(
        doc.Integer("wave"), doc.Choice<ArenaObjective>("objective"), doc.Id("floorId"),
        doc.Choice<ArenaTerrain>("terrain"), doc.Number("duration"),
        new RandomState(doc.Stream("randomSpawn"), doc.Stream("randomOffers"), doc.Stream("randomAffixes"),
            doc.Stream("randomDrops"), doc.Stream("randomMisc")),
        doc.ArrayOf("arrivals", ArenaPlan.MaxArrivals, row => new ArenaArrival(
            row.Integer("ordinal"), row.Integer("group"), row.Id("id"), row.Choice<ArenaRole>("role"),
            row.Choice<ArenaSector>("sector"), row.Flag("elite"), row.Number("delay"),
            row.Integer("price"), row.Integer("xp"))),
        doc.ArrayOf("bag", ArenaPlan.MaxBag, row => row.Choice<ArenaObjective>("card")),
        doc.ArrayOf("signatures", 2, row => row.Stream("signature")),
        doc.Ids("recentBosses", 1, maximum: 3), doc.Version == 1 && !doc.Has("requiredBefore") ? 0 : doc.Long("requiredBefore"),
        resolved: resolved);

    private static ArenaBuild DecodeBuild(SaveDocument doc)
    {
        // Original v1 has none of these keys. Unity serializes a disabled
        // tuple as false and three zeros when round-tripping old fixtures.
        bool present = doc.Has("clocks");
        bool enabled = present && doc.Flag("clocks");
        float time = present ? doc.Number("simulatedTime") : 0;
        double elapsed = present ? doc.Double("elapsedSeconds") : 0;
        double combat = present ? doc.Double("combatSeconds") : 0;
        if (!present && (doc.Has("simulatedTime") || doc.Has("elapsedSeconds") || doc.Has("combatSeconds")) ||
            !enabled && (time != 0 || elapsed != 0 || combat != 0))
            throw new ArgumentException("Inconsistent Arena clock fields.");

        return new ArenaBuild(
            new Vector2(doc.Number("x"), doc.Number("z")),
            new Vector2(doc.Number("facingX"), doc.Number("facingZ")),
            new Vector2(doc.Number("velocityX"), doc.Number("velocityZ")),
            doc.Number("hp"), doc.Number("shield"), doc.Integer("level"), doc.Number("xp"), doc.Integer("pending"),
            doc.Text("pathId") is { Length: > 0 } path ? new ContentId(path) : default,
            doc.Ids("taken", 1, maximum: ArenaRules.MaxSkillPoints),
            doc.Ids("manual", 1, slots: true, maximum: SkillRunner.MaxManualSlots),
            doc.Ids("equipped", 1, maximum: SkillRunner.MaxActives),
            doc.Ids("loadout", 1, maximum: SkillRunner.MaxActives),
            enabled ? time : null, enabled ? elapsed : null, enabled ? combat : null,
            doc.Has("carry") ? doc.ArrayOf("carry", ArenaBuild.MaxCarryFields,
                row => new HeroField(row.Text("name"), row.Double("value"))) : null);
    }
}
