using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>Rules 1 opening cards. All selection ends before the first placement request.</summary>
public sealed class ArenaComposer
{
    internal ArenaBossRules Bosses { get; }
    private const int TrialLimit = 8;
    private readonly EnemySpec _frog;
    private readonly EnemySpec _pitcher;
    private readonly EnemySpec _scorpion;
    private readonly ContentId _floor;
    private readonly IRandom _random;
    private readonly IDomainEvents _events;
    private readonly int[] _requiredBefore = new int[LastWave + 1];
    private ulong _last;
    private ulong _older;

    public ArenaComposer(ContentCatalog catalog, IRandom random, IDomainEvents events)
    {
        if (catalog == null)
            throw new ArgumentNullException(nameof(catalog));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        ModeSpec mode = catalog.Mode(ArenaSnapshot.Mode);
        if (mode.Arena?.BossEveryNWaves != 5 || mode.Roster.Count != 3)
            throw new ArgumentException("Expected the three opening enemies and the fifth-wave boss reserve.");
        Bosses = new ArenaBossRules(catalog);
        _floor = mode.Arenas[0].ArenaId;
        var scaling = new ThreatBudget(mode.Scaling, 18);
        if (scaling.HpMultiplier(1) != 1 || scaling.DamageMultiplier(1) != 1 || scaling.SpeedMultiplier(1) != 1)
            throw new ArgumentException("Arena openings require unmodified base stats.");
        var jungle = catalog.Mode(ArenaAccess.Jungle);
        var sunscar = catalog.Mode(new ContentId("mode.sunscar"));
        _frog = Check(jungle, new ContentId("enemy.frog"), 4, EnemyBehaviourKind.Chaser, 1);
        _pitcher = Check(jungle, new ContentId("enemy.pitcher"), 7, EnemyBehaviourKind.Spitter, 2);
        _scorpion = Check(sunscar, new ContentId("enemy.scorpion"), 4, EnemyBehaviourKind.Chaser, 3);

        // All rotations and reflections share these costs, targets and pressure limits.
        // Validate every fallback even if the first seed never visits that card.
        var probe = new ArenaWavePlan();
        // Every supported variant at a given depth has the same number
        // of mandatory bodies. No repeats, splits or optional kills yet.
        for (int wave = 1; wave <= 4; wave++)
        {
            Validate(wave, ArenaObjective.Normal);
            _requiredBefore[wave + 1] = _requiredBefore[wave] + probe.Count;
        }
        _requiredBefore[6] = _requiredBefore[5] + 1;
        Validate(2, ArenaObjective.Horde);
        Validate(3, ArenaObjective.Ambush);
        Validate(6, ArenaObjective.Normal);

        void Validate(int wave, ArenaObjective card)
        {
            Resolve(probe, wave, card, 0, 0, default);
            if (probe.Cost > probe.Budget || probe.Budget - probe.Cost >= _frog.ThreatCost ||
                probe.Cost * 10 < probe.Budget * 9 || probe.Count == 0 || probe.Cap > 9)
                throw new ArgumentException($"No valid fallback for opening {wave} {card}.");
        }

        EnemySpec Check(ModeSpec place, ContentId id, int price, EnemyBehaviourKind kind, int introduction)
        {
            if (!catalog.TryGetEnemy(id, out EnemySpec spec) || spec.ThreatCost != price ||
                spec.Behaviour != kind || spec.IsElite || spec.Brood != null || spec.BodyRadius * 1.1f > 1f ||
                (spec.Skitter != null) != (introduction == 3) ||
                !Contains(mode, id, introduction) || !Contains(place, id) || spec.XpValue != (int)spec.XpValue)
                throw new ArgumentException($"Missing or incompatible Arena opening enemy {id}.");
            return spec;
        }
    }

    private static bool Contains(ModeSpec mode, ContentId id, int introduction = 0)
    {
        foreach (RosterEntry entry in mode.Roster)
            if (entry.SpecId == id && (mode.UsesStages || entry.IntroducedAtStage == introduction && entry.IsEligibleAt(4)))
                return true;
        return false;
    }

    public int Wave { get; private set; }
    public int Draws { get; private set; }
    public const int LastWave = 6;

    /// <summary>Begin another block from the caller's current streams, without reseeding.</summary>
    public void Reset()
    {
        Wave = Draws = 0;
        _older = _last = 0;
    }

    public bool TryNext(ArenaWavePlan plan)
    {
        if (plan == null)
            throw new ArgumentNullException(nameof(plan));
        if (Wave >= LastWave)
            return false;

        int wave = Wave + 1;
        Draws = 0;
        if (ArenaBossRules.IsBossWave(wave))
        {
            Resolve(plan, wave, ArenaObjective.Boss, 0, _last, _random.Capture());
            // A fixed centre appointment has neither an edge nor a random draw.
            _older = _last;
            _last = plan.Signature;
            Wave = wave;
            return true;
        }
        ArenaObjective card = wave switch
        {
            2 when Draw(2) == 1 => ArenaObjective.Horde,
            3 when Draw(2) == 1 => ArenaObjective.Ambush,
            _ => ArenaObjective.Normal
        };

        // Eight rotations/reflections of the same vetted recipe. Avoid both recent leads.
        int orientation = 0;
        bool fallback = false;
        for (int attempt = 0; attempt < TrialLimit; attempt++)
        {
            orientation = Draw(8);
            if (Fresh(orientation, wave))
                break;
            if (attempt == TrialLimit - 1)
            {
                // Stable scan. Two recent leads can exclude at most two of four edges.
                fallback = true;
                orientation = 0;
                while (orientation < 8 && !Fresh(orientation, wave))
                    orientation++;
                if (orientation == 8)
                    throw new InvalidOperationException("No safe Arena opening orientation.");
            }
        }
        Resolve(plan, wave, card, orientation, _last, _random.Capture());
        _older = _last;
        _last = plan.Signature;
        Wave = wave;
        if (Draws > (wave is 2 or 3 ? 2 : 1))
            _events.Publish(new ArenaDrawRetry(_random.Seed, wave, Draws, orientation, fallback));
        return true;
    }

    private int Draw(int bound)
    {
        Draws++;
        return _random.Spawn.NextInt(0, bound);
    }

    private bool Fresh(int orientation, int wave)
    {
        int edge = orientation & 3;
        if (wave == 1)
            return true;
        if (wave == 6)
            return edge != (int)(_older & 3) && edge != (int)Adjacent((int)(_older & 7));
        if (wave == 2)
            return (edge & 1) != (int)(_last & 1);
        // A fourth-wave lead also avoids the Ambush's actual second approach.
        int avoid = wave == 4 && CardOf(_last) == ArenaObjective.Ambush
            ? (int)Adjacent((int)(_last & 7)) : (int)(_older & 3);
        return edge != (int)(_last & 3) && edge != avoid;
    }

    // Low bits retain direction and handedness. Wave and card identify the entire fixed template.
    private void Resolve(ArenaWavePlan plan, int wave, ArenaObjective card, int orientation,
        ulong previous, RandomState streams)
    {
        plan.Wave = wave;
        plan.Objective = card;
        plan.Floor = _floor;
        plan.Previous = previous;
        plan.Signature = (ulong)(wave * 256 + (int)card * 8 + orientation);
        plan.Streams = streams;
        if (card == ArenaObjective.Boss)
        {
            plan.Entries[0] = Bosses.Appointment;
            plan.Budget = plan.Cost = Bosses.Appointment.Price;
            plan.Cap = plan.Count = 1;
            return;
        }
        plan.Budget = wave switch { 1 => 20, 2 => 27, 3 => 35, 6 => 52, _ => 44 };
        plan.Cap = wave switch { 1 or 2 => 6, 3 => 7, 6 => 9, _ => 8 };
        int shooters = wave switch { 2 => 1, 4 or 6 => 2, _ => 0 };
        int melee = (plan.Budget - shooters * _pitcher.ThreatCost) / _frog.ThreatCost;
        plan.Count = melee + shooters;
        int split = wave switch { 1 => melee, 2 => card == ArenaObjective.Horde ? 4 : 3, 3 => 4, _ => 5 };
        var first = (ArenaSector)(orientation & 3);
        var adjacent = Adjacent(orientation);
        plan.Cost = 0;
        for (int i = 0; i < plan.Count; i++)
        {
            bool second = i >= split;
            bool shooter = wave == 2 && i == (card == ArenaObjective.Horde ? 5 : 3)
                || wave is 4 or 6 && (i == split - 1 || i == plan.Count - 1);
            EnemySpec spec = shooter ? _pitcher :
                wave == 3 || wave >= 4 && (i & 1) != 0 ? _scorpion : _frog;
            bool flank = wave == 2 ? shooter : second && (card == ArenaObjective.Ambush || wave >= 4);
            plan.Entries[i] = new ArenaArrival(i + 1, second ? 2 : 1, spec.Id, ArenaRole.Required,
                flank ? adjacent : first, false, second ? 8f : 0f, spec.ThreatCost, (int)spec.XpValue);
            plan.Cost += spec.ThreatCost;
        }
    }

    /// <summary>Accept only this block's templates. Never consume a draw or substitute a new recipe on load.</summary>
    public void Restore(ArenaPlan saved, ArenaWavePlan plan)
    {
        Load(saved, plan);
        _random.Restore(saved.Random);
    }

    // Scoped runs already have their five cursors installed by the composition root.
    internal void Load(ArenaPlan saved, ArenaWavePlan plan)
    {
        if (plan == null)
            throw new ArgumentNullException(nameof(plan));
        if (saved == null || saved.Wave > LastWave || saved.FloorId != _floor || saved.Terrain != ArenaTerrain.Bare ||
            saved.Bag.Count != 0 || saved.RecentBosses.Count != 0 || saved.Signatures.Count != Math.Min(saved.Wave, 2))
            throw new ArgumentException("Not a rules 1 opening.");
        ulong signature = saved.Signatures[^1];
        ulong previous = saved.Wave == 1 ? 0 : saved.Signatures[0];
        if (!Valid(signature, saved.Wave) || saved.Wave > 1 && (!Valid(previous, saved.Wave - 1) ||
            saved.Wave <= 4 && (signature & 3) == (previous & 3)) ||
            saved.Wave == 2 && (previous & 1) == (signature & 1) ||
            saved.Wave == 4 && CardOf(previous) == ArenaObjective.Ambush &&
                (signature & 3) == (ulong)Adjacent((int)(previous & 7)))
            throw new ArgumentException("Invalid opening history.");
        var expected = new ArenaWavePlan();
        Resolve(expected, saved.Wave, saved.Objective, (int)(signature & 7), previous, saved.Random);
        if (!expected.Freeze().Matches(saved))
            throw new ArgumentException("Incompatible opening arrivals.");
        for (int i = 0; i < saved.Arrivals.Count; i++)
            plan.Entries[i] = saved.Arrivals[i];
        plan.Count = saved.Arrivals.Count;
        plan.Wave = Wave = saved.Wave;
        plan.Objective = saved.Objective;
        plan.Cost = expected.Cost;
        plan.Cap = expected.Cap;
        plan.Budget = expected.Budget;
        plan.Floor = _floor;
        plan.Previous = _older = previous;
        plan.Signature = _last = signature;
        plan.Streams = saved.Random;
        Draws = 0;
    }

    internal bool AcceptsKills(long kills) => kills == _requiredBefore[Wave];

    private static ArenaSector Adjacent(int orientation) =>
        (ArenaSector)((orientation + (orientation < 4 ? 1 : 3)) & 3);

    private static ArenaObjective CardOf(ulong signature) => (ArenaObjective)((signature >> 3) & 31);

    private static bool Valid(ulong signature, int wave)
    {
        var card = CardOf(signature);
        if (wave == 5)
            return signature == (ulong)(5 * 256 + (int)ArenaObjective.Boss * 8);
        return signature >> 8 == (ulong)wave && (card == ArenaObjective.Normal ||
            wave == 2 && card == ArenaObjective.Horde || wave == 3 && card == ArenaObjective.Ambush);
    }
}
