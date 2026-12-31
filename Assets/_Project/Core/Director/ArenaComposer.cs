using System;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>G2 opening cards. All selection ends before the first placement request.</summary>
public sealed partial class ArenaComposer
{
    public ArenaBossRules Bosses { get; }
    private const int TrialLimit = ArenaRules.TrialLimit;
    private readonly EnemySpec _frog;
    private readonly EnemySpec _pitcher;
    private readonly EnemySpec _scorpion;
    private readonly ContentId _floor;
    private readonly ArenaBalance _balance;
    private readonly ContentId[] _spentSolos = new ContentId[10];
    private readonly ArenaPlan.PairKey[] _spentPairs = new ArenaPlan.PairKey[12];
    private int _soloCount, _pairCount;
    private readonly IRandom _random;
    private readonly IDomainEvents _events;
    private long _before;
    private int _required;
    private ulong _last;
    private ulong _older;
    private ContentId _lastBoss, _pairFirst, _pairSecond;

    public ArenaComposer(ContentCatalog catalog, IRandom random, IDomainEvents events)
    {
        if (catalog == null)
            throw new ArgumentNullException(nameof(catalog));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        ModeSpec mode = catalog.Mode(ArenaSnapshot.Mode);
        if (mode.Arena?.BossEveryNWaves != 5 || mode.Roster.Count != 17)
            throw new ArgumentException("Expected the vetted Arena roster and the fifth-wave boss reserve.");
        Bosses = new ArenaBossRules(catalog, mode.Arena.HasDuneclaw && mode.Arenas[0].ArenaId.Value == "arena.greybox");
        _balance = mode.Balance;
        _modifiers = EnabledModifiers(_balance);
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

        for (int wave = 1; wave <= 4; wave++)
            Validate(wave, ArenaObjective.Normal);
        PrepareRoster(catalog, mode, jungle, sunscar, probe);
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
            if (entry.SpecId == id && (mode.UsesStages || entry.IntroducedAtStage == introduction && entry.IsEligibleAt(int.MaxValue)))
                return true;
        return false;
    }

    public int Wave { get; private set; }
    public int Draws { get; private set; }


    /// <summary>Begin another attempt from the caller's current streams, without reseeding.</summary>
    public void Reset()
    {
        Wave = Draws = _soloCount = _pairCount = 0;
        _older = _last = 0;
        _lastBoss = _pairFirst = _pairSecond = default;
        _before = _required = _bag = 0;
    }

    // Offline draws model a full harvest. Live play supplies the acknowledged combat tally,
    // including optional kills and excluding every cancelled body.
    public bool TryNext(ArenaWavePlan plan) => TryNext(plan, _before + _required);

    internal bool TryNext(ArenaWavePlan plan, long kills)
    {
        if (plan == null)
            throw new ArgumentNullException(nameof(plan));
        if (Wave == int.MaxValue)
            return false;

        int wave = Wave + 1;
        Draws = 0;
        _before = kills;
        if (wave >= 5)
        {
            Compose(plan, wave);
            RecordDraw(plan);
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
        uint candidates = 0;
        for (int attempt = 0; attempt < TrialLimit; attempt++)
        {
            orientation = Draw(8);
            candidates |= (uint)orientation << (attempt * 4);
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
        RecordDraw(plan);
        _older = _last;
        _last = plan.Signature;
        Wave = wave;
        _required = plan.Count;
        int trials = Draws - (wave is 2 or 3 ? 1 : 0);
        if (trials > 1)
            _events.Publish(new ArenaDrawRetry(_random.Seed, wave, Draws, orientation, fallback, card,
                fallback ? trials : trials - 1, plan.Cost, plan.Budget, candidates));
        return true;
    }

    // Observe the existing selections without influencing them. Each repeated
    // identity starts only its own cycle. A regular draw spends nothing.
    private void RecordDraw(ArenaWavePlan plan)
    {
        if (plan.BossCount == 1)
        {
            if (Array.IndexOf(_spentSolos, _lastBoss, 0, _soloCount) >= 0)
                _soloCount = 0;
            _spentSolos[_soloCount++] = _lastBoss;
        }
        else if (plan.BossCount == 2)
        {
            var key = new ArenaPlan.PairKey(_pairFirst, _pairSecond);
            if (Array.IndexOf(_spentPairs, key, 0, _pairCount) >= 0)
                _pairCount = 0;
            _spentPairs[_pairCount++] = key;
        }
        plan.Accepted = null;
        plan.Balance = _balance;
        AssignModifiers(plan);
        Array.Copy(_spentSolos, plan.Solos, plan.SoloCount = _soloCount);
        Array.Copy(_spentPairs, plan.Pairs, plan.PairCount = _pairCount);
    }

    private void Bind(ArenaPlan saved, ArenaWavePlan plan)
    {
        plan.Accepted = saved;
        _soloCount = saved.SpentSolos.Count;
        _pairCount = saved.SpentPairs.Count;
        for (int i = 0; i < _soloCount; i++)
            _spentSolos[i] = saved.SpentSolos[i];
        for (int i = 0; i < _pairCount; i++)
            _spentPairs[i] = saved.SpentPairs[i];
        if (_soloCount == 0 && saved.Wave >= 5)
            _spentSolos[_soloCount++] = _lastBoss; // Validated fixed Croaker prefix.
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
        plan.LastBoss = plan.PairFirst = plan.PairSecond = default;
        plan.RequiredBefore = plan.BagCount = 0;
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
        if (saved == null || saved.FloorId != _floor ||
            saved.Signatures.Count != Math.Min(saved.Wave, 2))
            throw new ArgumentException("Invalid Arena opening.");
        if (saved.Wave >= 5 && saved.RecentBosses.Count != 0)
        {
            LoadExpanded(saved, plan);
            Bind(saved, plan);
            return;
        }
        if (saved.Wave > 6 || saved.RecentBosses.Count != 0 || saved.Bag.Count != 0)
            throw new ArgumentException("Missing expanded Arena history.");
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
        if (!expected.Freeze().SameRecipe(saved))
            throw new ArgumentException("Incompatible opening arrivals.");
        plan.LastBoss = plan.PairFirst = plan.PairSecond = _pairFirst = _pairSecond = default;
        _lastBoss = saved.Wave >= 5 ? Bosses.Solo.Id : default;
        plan.RequiredBefore = plan.BagCount = 0;
        _before = saved.Wave switch { 1 => 0, 2 => 5, 3 => 11, 4 => 19, 5 => 28, _ => 29 };
        _required = saved.Arrivals.Count;
        _bag = saved.Wave == 6 ? LegacyBag & ~Bit(ArenaObjective.Normal) : 0;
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
        Bind(saved, plan);
        Draws = 0;
    }

    internal bool AcceptsKills(long kills) => kills == _before;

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
