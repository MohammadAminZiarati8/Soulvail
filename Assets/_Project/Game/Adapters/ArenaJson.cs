using System;
using System.Linq;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;

namespace Soulvail.Game.Adapters;

/// <summary>JsonUtility writes explicit names. Read strictly so an omitted zero never becomes progress.</summary>
internal sealed class ArenaJson
{
    private readonly ContentCatalog _catalog;

    public ArenaJson(ContentCatalog catalog) => _catalog = catalog;

    public string Encode(ArenaSnapshot snapshot)
    {
        snapshot.ValidateContent(_catalog);
        Header header = snapshot.Phase == ArenaPhase.Terminal
            ? new Header()
            : snapshot.Recovered is float heal
                ? new Transition { recovered = heal, boundary = new Boundary(snapshot.Plan, snapshot.Build) }
                : new Checkpoint { boundary = new Boundary(snapshot.Plan, snapshot.Build) };
        header.version = snapshot.Version;
        header.rulesRevision = snapshot.RulesRevision;
        header.modeId = snapshot.ModeId.Value;
        header.heroId = snapshot.HeroId.Value;
        header.lineage = snapshot.Stamp.Lineage.ToString("N");
        header.sequence = snapshot.Stamp.Sequence;
        header.attemptId = snapshot.Stamp.AttemptId.ToString("N");
        header.revision = snapshot.Stamp.Revision;
        header.seed = snapshot.Seed;
        header.phase = snapshot.Phase.ToString();
        header.outcome = snapshot.Outcome.ToString();
        header.restSeconds = snapshot.RestSeconds;
        ArenaTotals totals = snapshot.Totals;
        header.reached = totals.Reached;
        header.cleared = totals.Cleared;
        header.previousBest = totals.PreviousBest;
        header.kills = totals.Kills;
        header.bosses = totals.Bosses;
        header.waveBossCredits = totals.WaveBossCredits;
        header.elapsed = totals.Elapsed;
        header.damage = totals.Damage;
        header.clearShards = totals.ClearShards;
        header.bossShards = totals.BossShards;
        header.baseDue = totals.BaseDue;
        return JsonUtility.ToJson(header);
    }

    public ArenaSnapshot Decode(string json)
    {
        var doc = new SaveDocument(json, ArenaSnapshot.CurrentVersion);
        if (doc.Id("modeId") != ArenaSnapshot.Mode || doc.Has("stageIndex") || doc.Has("hapticsEnabled"))
            throw new FormatException("Wrong save slot.");
        if (doc.Integer("rulesRevision") != ArenaSnapshot.CurrentRules)
            throw new NotSupportedException("Unsupported Arena rules.");

        var stamp = new ArenaStamp(Guid.ParseExact(doc.Text("lineage"), "N"), doc.Long("sequence"),
            Guid.ParseExact(doc.Text("attemptId"), "N"), doc.Long("revision"));
        var totals = new ArenaTotals(doc.Integer("reached"), doc.Integer("cleared"), doc.Integer("previousBest"),
            doc.Long("kills"), doc.Integer("bosses"), doc.Integer("waveBossCredits"), doc.Number("elapsed"),
            doc.Double("damage"), doc.Long("clearShards"), doc.Long("bossShards"));
        if (totals.BaseDue != doc.Long("baseDue"))
            throw new FormatException("Inconsistent Arena amount.");

        ArenaPlan plan = null;
        ArenaBuild build = null;
        if (doc.Has("boundary"))
        {
            SaveDocument boundary = doc.Child("boundary");
            plan = DecodePlan(boundary);
            build = DecodeBuild(boundary);
        }

        var snapshot = new ArenaSnapshot(stamp, doc.Id("heroId"), doc.Integer("seed"),
            doc.Choice<ArenaPhase>("phase"), totals, plan, build,
            doc.Number("restSeconds"), doc.Choice<ArenaOutcome>("outcome"), doc.Has("recovered") ? doc.Number("recovered") : null);
        snapshot.ValidateContent(_catalog);
        return snapshot;
    }

    private static ArenaPlan DecodePlan(SaveDocument doc) => new(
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
        doc.Ids("recentBosses", 1, maximum: 3), doc.Has("requiredBefore") ? doc.Long("requiredBefore") : 0);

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

    [Serializable]
    private class Header
    {
        public int version, rulesRevision;
        public string modeId, heroId, lineage, attemptId, phase, outcome;
        public long sequence, revision;
        public int seed;
        public float restSeconds;
        public int reached, cleared, previousBest, bosses, waveBossCredits;
        public long kills, clearShards, bossShards, baseDue;
        public float elapsed;
        public double damage;
    }

    [Serializable]
    private sealed class Transition : Checkpoint
    {
        public float recovered;
    }

    [Serializable]
    private class Checkpoint : Header
    {
        public Boundary boundary;
    }

    [Serializable]
    private sealed class Boundary
    {
        public int wave;
        public long requiredBefore;
        public string objective, floorId, terrain;
        public float duration;
        public ulong randomSpawn, randomOffers, randomAffixes, randomDrops, randomMisc;
        public Arrival[] arrivals;
        public Card[] bag;
        public History[] signatures;
        public string[] recentBosses;
        public float x, z, facingX, facingZ, velocityX, velocityZ, hp, shield, xp;
        public bool clocks;
        public float simulatedTime;
        public double elapsedSeconds, combatSeconds;
        public int level, pending;
        public string pathId;
        public string[] taken, manual, equipped, loadout;
        public Field[] carry;

        public Boundary(ArenaPlan plan, ArenaBuild build)
        {
            wave = plan.Wave;
            requiredBefore = plan.RequiredBefore;
            objective = plan.Objective.ToString();
            floorId = plan.FloorId.Value;
            terrain = plan.Terrain.ToString();
            duration = plan.Duration;
            randomSpawn = plan.Random.Spawn;
            randomOffers = plan.Random.Offers;
            randomAffixes = plan.Random.Affixes;
            randomDrops = plan.Random.Drops;
            randomMisc = plan.Random.Misc;
            arrivals = plan.Arrivals.Select(entry => new Arrival
            {
                ordinal = entry.Ordinal,
                group = entry.Group,
                id = entry.Id.Value,
                role = entry.Role.ToString(),
                sector = entry.Sector.ToString(),
                elite = entry.Elite,
                delay = entry.Delay,
                price = entry.Price,
                xp = entry.Xp
            }).ToArray();
            bag = plan.Bag.Select(value => new Card { card = value.ToString() }).ToArray();
            signatures = plan.Signatures.Select(value => new History { signature = value }).ToArray();
            recentBosses = plan.RecentBosses.Select(id => id.Value).ToArray();
            carry = build.Carry.Select(field => new Field { name = field.Name, value = field.Value }).ToArray();
            clocks = build.SimulatedTime.HasValue;
            simulatedTime = build.SimulatedTime ?? 0;
            elapsedSeconds = build.ElapsedSeconds ?? 0;
            combatSeconds = build.CombatSeconds ?? 0;
            x = build.Position.X;
            z = build.Position.Y;
            facingX = build.Facing.X;
            facingZ = build.Facing.Y;
            velocityX = build.Velocity.X;
            velocityZ = build.Velocity.Y;
            hp = build.Hp;
            shield = build.Shield;
            level = build.Level;
            xp = build.Xp;
            pending = build.Pending;
            pathId = build.PathId.Value ?? string.Empty;
            taken = build.Taken.Select(id => id.Value).ToArray();
            manual = build.Manual.Select(id => id.Value ?? string.Empty).ToArray();
            equipped = build.Equipped.Select(id => id.Value).ToArray();
            loadout = build.Loadout.Select(id => id.Value).ToArray();
        }
    }

    [Serializable]
    private struct Arrival
    {
        public int ordinal, group, price, xp;
        public string id, role, sector;
        public bool elite;
        public float delay;
    }

    [Serializable]
    private struct Field { public string name; public double value; }
    [Serializable]
    private struct Card { public string card; }

    [Serializable]
    private struct History { public ulong signature; }
}
