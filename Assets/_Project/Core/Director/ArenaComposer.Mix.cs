using System;
using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

public sealed partial class ArenaComposer
{
    private readonly EnemySpec[] _pool = new EnemySpec[17];
    private readonly int[] _choices = new int[17];
    private readonly ArenaObjective[] _cards =
        { ArenaObjective.Normal, ArenaObjective.Horde, ArenaObjective.Ambush, ArenaObjective.Elite,
            ArenaObjective.Survival, ArenaObjective.Hunt, ArenaObjective.Hazard };
    private const int LegacyBag = 1 << (int)ArenaObjective.Normal | 1 << (int)ArenaObjective.Horde |
        1 << (int)ArenaObjective.Ambush | 1 << (int)ArenaObjective.Elite;
    private const int SixCards = LegacyBag | 1 << (int)ArenaObjective.Survival | 1 << (int)ArenaObjective.Hunt;
    private int _bag;

    private const int ChanceSalt = 0x4D4F4443; // MODC
    private const int ChoiceSalt = 0x4D4F4457; // MODW
    private readonly (ArenaBalance.ModifierRule Rule, ArenaPlan.IEffect Effect)[] _modifiers;

    private static (ArenaBalance.ModifierRule Rule, ArenaPlan.IEffect Effect)[] EnabledModifiers(ArenaBalance balance)
    {
        var enabled = new List<(ArenaBalance.ModifierRule Rule, ArenaPlan.IEffect Effect)>();
        foreach (var rule in balance.Modifiers)
            if (rule.Gate.Enabled)
                enabled.Add((rule, ArenaPlan.ResolveEffect(rule.Id, balance.Effects)));
        enabled.Sort((a, b) => string.CompareOrdinal(a.Rule.Id.Value, b.Rule.Id.Value));
        return enabled.ToArray();
    }

    // RecordDraw runs once, after the last trial, fingerprint, bag and stream capture.
    // The enemy-choice scratch is idle here. At most eight modifier weights fit in its 17 slots.
    private void AssignModifiers(ArenaWavePlan plan)
    {
        plan.AssignmentCount = 0;
        if (_modifiers.Length == 0 || plan.BossCount != 0)
            return;
        var band = _balance.RollAt(plan.Wave);
        if (band.Limit == 0)
            return;

        // Compare a uint against the fraction of the full 2^32 range, including 100%.
        double threshold = band.Chance * (uint.MaxValue + 1d);
        var pressure = new ArenaPlan.ModifierPressure();
        foreach (var row in plan.Arrivals)
            pressure.Observe(row.Id);
        int key = unchecked((int)ModeSpec.Mix(plan.Wave, _random.Seed));
        foreach (var row in plan.Arrivals)
        {
            if (plan.AssignmentCount == band.Limit)
                break;
            if (row.Elite || row.Role != ArenaRole.Required)
                continue;
            int total = 0;
            for (int i = 0; i < _modifiers.Length; i++)
            {
                var rule = _modifiers[i].Rule;
                if (plan.Wave >= rule.Gate.FirstWave &&
                    pressure.Allows(rule.Id, rule.Group, plan.Objective, _balance.Limits, rule.Limit))
                    total += rule.WeightFor(row.Id);
                _choices[i] = total;
            }
            if (total == 0 || ModeSpec.Mix(row.Ordinal, key ^ ChanceSalt) >= threshold)
                continue;
            uint ticket = ModeSpec.Mix(row.Ordinal, key ^ ChoiceSalt) % (uint)total;
            int chosen = 0;
            while (ticket >= _choices[chosen])
                chosen++;
            var (winner, effect) = _modifiers[chosen];
            plan.Assignments[plan.AssignmentCount++] = new ArenaPlan.Assignment(row.Ordinal, winner.Id, effect);
            pressure.Take(winner.Group);
        }
    }

    private static bool Eligible(ArenaObjective card, int wave) => card switch
    {
        ArenaObjective.Survival => wave >= 7,
        ArenaObjective.Hunt => wave >= 8,
        ArenaObjective.Hazard => wave >= 11,
        ArenaObjective.Elite => wave >= 6,
        ArenaObjective.Ambush => wave >= 3,
        ArenaObjective.Horde => wave >= 2,
        _ => card == ArenaObjective.Normal
    };

    private static int Bit(ArenaObjective card) => 1 << (int)card;
    private static int Weight(ArenaObjective card) => card switch
    {
        ArenaObjective.Normal => 4,
        ArenaObjective.Horde => 3,
        ArenaObjective.Ambush or ArenaObjective.Elite or ArenaObjective.Survival or ArenaObjective.Hunt or ArenaObjective.Hazard => 2,
        _ => 0
    };

    private void PrepareRoster(ContentCatalog catalog, ModeSpec mode, ModeSpec jungle, ModeSpec sunscar, ArenaWavePlan probe)
    {
        // Canonical order is independent of the order of asset registration.
        _pool[0] = _frog;
        _pool[1] = _scorpion;
        _pool[2] = _pitcher;
        Add(3, jungle, "bullfrog", 6, EnemyBehaviourKind.Chaser);
        Add(4, sunscar, "beetle", 7, EnemyBehaviourKind.Spitter);
        Add(5, sunscar, "jackal", 7, EnemyBehaviourKind.Spitter);
        Add(6, jungle, "panther", 9, EnemyBehaviourKind.Lunger);
        Add(7, jungle, "thorn_pitcher", 10, EnemyBehaviourKind.Spitter);
        Add(8, jungle, "mossguard", 14, EnemyBehaviourKind.Bulwark);
        Add(9, jungle, "shaman", 16, EnemyBehaviourKind.Shaman);
        Add(10, sunscar, "jackal-priest", 16, EnemyBehaviourKind.Shaman);
        Add(11, sunscar, "brood", 12, EnemyBehaviourKind.Chaser);
        Add(12, sunscar, "hooktail-scorpion", 4, EnemyBehaviourKind.Chaser);
        Add(13, sunscar, "glassback", 8, EnemyBehaviourKind.Chaser);
        Add(14, sunscar, "viper", 9, EnemyBehaviourKind.Lunger);
        Add(15, sunscar, "crosswind-viper", 9, EnemyBehaviourKind.Lunger);
        Add(16, sunscar, "twinshot-bombardier", 7, EnemyBehaviourKind.Spitter);

        if (!ArenaRules.CanPromote(_pool[3]) || !ArenaRules.CanPromote(_pool[8]) || !_pool[6].IsLight ||
            _pool[11].Brood is not { Count: 3 } brood || brood.Child.Value != "enemy.scorpling" ||
            catalog.Enemy(brood.Child).ThreatCost != 3 || catalog.Enemy(brood.Child).XpValue != 3)
            throw new ArgumentException("Incompatible Elite, light or split roster.");

        // Test every budget, including the plateau, using the exact deterministic rescue path.
        for (int wave = 6; wave <= 51; wave++)
        {
            if (wave % 5 == 0)
                continue;
            foreach (var card in _cards)
            {
                if (!Eligible(card, wave))
                    continue;
                Build(probe, wave, card, 0, true);
                if (!Legal(probe, out _))
                    throw new ArgumentException($"No safe Arena fallback for {wave} {card}.");
            }
        }

        void Add(int index, ModeSpec place, string name, int cost, EnemyBehaviourKind kind)
        {
            var id = new ContentId("enemy." + name);
            int intro = index < 12 ? 6 : 11;
            if (!catalog.TryGetEnemy(id, out var spec) || spec.IsElite || spec.Behaviour != kind ||
                spec.ThreatCost != cost || spec.XpValue <= 0 || (int)spec.XpValue != spec.XpValue ||
                spec.BodyRadius * 1.1f > 1 || (spec.Brood != null) != (index == 11) || !Contains(place, id))
                throw new ArgumentException($"Incompatible Arena roster member {id}.");
            foreach (var row in mode.Roster)
                if (row.SpecId == id && row.IntroducedAtStage == intro && row.IsEligibleAt(int.MaxValue))
                {
                    _pool[index] = spec;
                    return;
                }
            throw new ArgumentException($"Missing Arena roster member {id}.");
        }
    }

    private ArenaObjective Pick(int wave)
    {
        if (wave % 5 == 1)
            _bag = wave >= 11 ? SixCards | Bit(ArenaObjective.Hazard) : SixCards;
        // The persisted remainder includes locked cards. Eligibility changes at the draw,
        // never by refilling the bag halfway through a block.
        int available = _bag & ~Bit(CardOf(_last));
        foreach (var card in _cards)
            if (!Eligible(card, wave))
                available &= ~Bit(card);
        int sum = 0;
        foreach (var card in _cards)
            if ((available & Bit(card)) != 0)
                sum += Weight(card);
        int roll = Draw(sum);
        foreach (var card in _cards)
        {
            if ((available & Bit(card)) == 0)
                continue;
            roll -= Weight(card);
            if (roll < 0)
            {
                _bag &= ~Bit(card);
                return card;
            }
        }
        throw new InvalidOperationException("Empty Arena draw.");
    }

    private void Compose(ArenaWavePlan plan, int wave)
    {
        if (wave == 6 && CardOf(_last) == ArenaObjective.Boss)
        {
            // The original five-wave prefix stored the appointment as the newest signature.
            _last = _older;
            _older = 0;
        }
        if (ArenaBossRules.IsBossWave(wave))
        {
            uint roll = ModeSpec.Mix(wave, _random.Seed);
            bool eligible = wave >= 20 && _pairFirst.Value == null;
            if (eligible && roll % 5 < 2 && Bosses.CanPair(Bosses.Solo.Id, Bosses.Duneclaw?.Id ?? default,
                wave, ArenaRules.Capacity(wave), ArenaBossRules.PairBudget))
            {
                // Both candidates overlap the previous solo by necessity. Preserve that
                // solo across the pair so the next solo rotates away from it.
                bool reverse = (roll & 1) != 0;
                _pairFirst = reverse ? Bosses.Duneclaw.Id : Bosses.Solo.Id;
                _pairSecond = reverse ? Bosses.Solo.Id : Bosses.Duneclaw.Id;
                plan.Floor = _floor;
                Bosses.Pair(plan, wave, _pairFirst, _pairSecond);
                _required = 2;
                _events.Publish(new ArenaPairSelected(_random.Seed, wave, _lastBoss, _pairFirst));
            }
            else
            {
                _pairFirst = _pairSecond = default;
                var solo = Bosses.Select(wave, _random.Seed, _lastBoss);
                _lastBoss = solo.Id;
                BuildBoss(plan, wave, solo, (ArenaSector)(roll & 3), true);
                if (Bosses.Duneclaw == null || eligible && roll % 5 < 2)
                    _events.Publish(new ArenaDrawRetry(_random.Seed, wave, 0, 0, true,
                        ArenaObjective.Boss, 1, plan.Cost, plan.Budget, 0, 1));
                _required = 1;
            }
        }
        else
        {
            var card = Pick(wave);
            int attempt = 0;
            uint candidates = 0;
            int invalid = 0;
            int orientation = 0;
            for (; attempt < TrialLimit; attempt++)
            {
                orientation = Draw(8);
                candidates |= (uint)orientation << (attempt * 4);
                if (!FreshLead(orientation, wave))
                {
                    if (wave != 6 || attempt < 6)
                        continue;
                    // Three edges can be excluded immediately after the teaching block.
                    // Keep the drawn handedness and rotate to the next legal lead.
                    for (int turn = 0; turn < 3 && !FreshLead(orientation, wave); turn++)
                        orientation = (orientation & 4) | ((orientation + 1) & 3);
                }
                Build(plan, wave, card, orientation, false);
                if (Legal(plan, out _required))
                    break;
                invalid |= 1 << attempt;
            }
            if (attempt == TrialLimit)
            {
                for (orientation = 0; orientation < 4; orientation++)
                    if (FreshLead(orientation, wave))
                        break;
                Build(plan, wave, card, orientation, true);
                if (orientation == 4 || !Legal(plan, out _required))
                    throw new InvalidOperationException("No safe Arena fallback.");
            }
            if (attempt != 0)
                _events.Publish(new ArenaDrawRetry(_random.Seed, wave, Draws, orientation, attempt == TrialLimit,
                    card, attempt, plan.Cost, plan.Budget, candidates, invalid));
            _older = _last;
            _last = Fingerprint(plan, _bag, _before);
        }
        plan.Previous = _older;
        plan.Signature = _last;
        plan.RequiredBefore = _before;
        plan.LastBoss = _lastBoss;
        plan.PairFirst = _pairFirst;
        plan.PairSecond = _pairSecond;
        plan.Streams = _random.Capture();
        SetBag(plan, _bag);
    }

    private void BuildBoss(ArenaWavePlan plan, int wave, ArenaArrival solo, ArenaSector sector, bool support)
    {
        plan.Wave = wave;
        plan.Floor = _floor;
        plan.Objective = ArenaObjective.Boss;
        plan.Entries[0] = solo;
        plan.Count = 1;
        plan.Cap = solo.Id == Bosses.Solo.Id ? 1 : 4;
        plan.Budget = plan.Cost = solo.Price;
        int budget = ArenaBossRules.SupportBudget(wave);
        if (!support || budget == 0)
            return;
        if (sector is < ArenaSector.North or > ArenaSector.West)
            throw new ArgumentException("Invalid Arena support sector.");
        // One flank, walking melee only. Leave room for all three native summons.
        plan.Budget += budget;
        Add(_frog);
        Add(_pool[3]);
        if (wave > 20)
        {
            Add(_scorpion);
            Add(_frog);
        }

        void Add(EnemySpec spec)
        {
            plan.Entries[plan.Count] = new ArenaArrival(plan.Count + 1, 2, spec.Id, ArenaRole.Support,
                sector, false, 0, spec.ThreatCost, 0);
            plan.Count++;
            plan.Cap++;
            plan.Cost += spec.ThreatCost;
        }
    }

    private bool FreshLead(int orientation, int wave)
    {
        int edge = orientation & 3;
        return edge != (int)(_last & 3) && (_older == 0 || edge != (int)(_older & 3)) &&
            (wave != 6 || edge != (int)Adjacent((int)(_last & 7)));
    }

    private void SetBag(ArenaWavePlan plan, int mask)
    {
        plan.BagCount = 0;
        foreach (var card in _cards)
            if ((mask & Bit(card)) != 0)
                plan.Bag[plan.BagCount++] = card;
    }

    private struct Pressure
    {
        public int Ranged, Area, Support, Lunge, Children, Elites, Cheap;

        public bool Accept(EnemySpec spec, bool elite)
        {
            if (ArenaRules.Ranged(spec) && ++Ranged > ArenaRules.RangedLimit ||
                ArenaRules.Area(spec) && ++Area > ArenaRules.AreaLimit ||
                ArenaRules.Support(spec) && ++Support > ArenaRules.SupportLimit ||
                spec.Behaviour == EnemyBehaviourKind.Lunger && ++Lunge > 1 ||
                elite && ++Elites > ArenaRules.EliteLimit)
                return false;
            if (spec.ThreatCost <= 6 && !elite && spec.Behaviour == EnemyBehaviourKind.Chaser)
                Cheap++;
            Children += spec.Brood?.Count ?? 0;
            return Children <= 6;
        }
    }

    private void Build(ArenaWavePlan plan, int wave, ArenaObjective card, int orientation, bool fallback)
    {
        int band = ArenaRules.Band(wave);
        bool horde = card == ArenaObjective.Horde;
        bool formation = card == ArenaObjective.Elite;
        bool survival = card == ArenaObjective.Survival;
        bool teaching = band == 1 && (survival || card == ArenaObjective.Hunt);
        plan.Wave = wave;
        plan.Floor = _floor;
        plan.Cap = ArenaRules.Capacity(wave);
        plan.Budget = ArenaRules.Budget(wave);
        plan.Objective = card;
        plan.Count = 0;
        plan.Cost = plan.ReservedThreat;
        var pressure = new Pressure();
        bool hasGuard = false;
        int eliteCount = teaching ? 0 : formation ? (band == 1 ? 1 : 2) :
            band == 1 ? (wave >= 7 && !horde ? 1 : 0) : band == 2 ? 1 : 2;
        if (eliteCount > 0)
            Add(fallback || horde && band >= 4 || Draw(2) == 1 ? 8 : 3, true);
        else
            Add(fallback || Draw(2) == 0 ? 3 : 0, false);
        Add(1, false);
        // Keep the shield counterplay, without repeating a frontal lock in
        // the same wave. Old accepted recipes still load through Legal.
        if (eliteCount == 2)
            Add(!hasGuard && (fallback || horde || Draw(2) == 0) ? 8 : 3, true);
        if (!horde)
            Add(fallback ? 2 : 4 + Draw(2), false);
        if (!formation && eliteCount > 0)
        {
            // Reserve the first slot and close escort arrangement for the Elite card.
            var lead = plan.Entries[0];
            plan.Entries[0] = plan.Entries[1];
            plan.Entries[1] = lead;
        }

        int maxGroups = survival ? ArenaRules.SurvivalGroups(wave) : band <= 2 ? 3 : band == 5 && !horde ? 5 : 4;
        int left;
        while ((left = plan.Budget - plan.Cost) >= 4 && plan.Count < maxGroups * 8)
        {
            if (fallback)
            {
                // Both fillers are ordinary melee with no children or role claims.
                // The complete rescue recipe still passes Legal at every budget.
                Add(left >= 6 ? 3 : 0, false);
                continue;
            }
            int choices = 0;
            for (int i = 0; i < (band == 1 ? 12 : _pool.Length); i++)
            {
                var spec = _pool[i];
                if (hasGuard && spec.Behaviour == EnemyBehaviourKind.Bulwark ||
                    spec.ThreatCost > left || horde && spec.ThreatCost > 6 ||
                    horde && left > 6 * (maxGroups * 8 - plan.Count - 1) + 4 + 3 && spec.ThreatCost < 6)
                    continue;
                var next = pressure;
                if (next.Accept(spec, false) && plan.Count + 1 + next.Children <= ArenaPlan.MaxArrivals)
                    _choices[choices++] = i;
            }
            if (choices == 0)
                break;
            Add(_choices[Draw(choices)], false);
        }
        int min = Math.Max((plan.Count + 7) / 8, band <= 2 ? 2 : 3);
        int groups = survival ? maxGroups : min;
        if (!survival && !fallback && min < maxGroups && plan.Count >= (min + 1) * 2)
            groups += Draw(Math.Min(maxGroups, plan.Count / 2) - min + 1);
        int flanks = (card == ArenaObjective.Ambush && band >= 2) || (horde && wave > 30) ? 3 : 2;
        int minimumGap = band == 1 ? 9 : 7;
        int delay = 0;
        int previous = 0;
        for (int i = 0; i < plan.Count; i++)
        {
            int group = 1 + i * groups / plan.Count;
            if (group != previous && previous != 0)
                delay += survival ? 8 : minimumGap + (fallback || horde ? 0 : Draw(11 - minimumGap));
            previous = group;
            int turn = (group - 1) % flanks;
            var sector = (ArenaSector)((orientation + (orientation < 4 ? turn : -turn)) & 3);
            var row = plan.Entries[i];
            plan.Entries[i] = new ArenaArrival(i + 1, group, row.Id, ArenaRole.Required, sector, row.Elite,
                delay, row.Price, row.Xp);
        }

        if (card == ArenaObjective.Hunt)
        {
            // Reserve target access before a later escort, split or summon can consume
            // capacity. The opening pulse always contains two eligible primaries.
            int candidates = 0;
            for (int i = 0; i < plan.Count && plan.Entries[i].Group == 1; i++)
                if (ArenaRules.CanMark(Find(plan.Entries[i].Id, band)))
                    _choices[candidates++] = i;
            for (int n = 0; n < ArenaRules.HuntTargets(wave); n++)
            {
                int pick = fallback ? 0 : Draw(candidates);
                int i = _choices[pick];
                _choices[pick] = _choices[--candidates];
                var row = plan.Entries[i];
                plan.Entries[i] = new ArenaArrival(row.Ordinal, row.Group, row.Id, ArenaRole.Marked,
                    row.Sector, row.Elite, row.Delay, row.Price, row.Xp);
            }
        }

        void Add(int index, bool elite)
        {
            var spec = _pool[index];
            hasGuard |= spec.Behaviour == EnemyBehaviourKind.Bulwark;
            pressure.Accept(spec, elite);
            int price = ArenaRules.Price(spec, elite);
            plan.Cost += price;
            plan.Entries[plan.Count] = new ArenaArrival(plan.Count + 1, 1, spec.Id, ArenaRole.Required,
                ArenaSector.North, elite, 0, price, (int)spec.XpValue);
            plan.Count++;
        }
    }

    private EnemySpec Find(ContentId id, int band)
    {
        for (int i = 0; i < (band == 1 ? 12 : _pool.Length); i++)
            if (_pool[i].Id == id)
                return _pool[i];
        return null;
    }

    private bool Legal(ArenaWavePlan plan, out int required)
    {
        required = 0;
        int wave = plan.Wave;
        int band = ArenaRules.Band(wave);
        int cost = plan.ReservedThreat, group = 0, size = 0, edges = 0;
        float delay = 0;
        var sector = ArenaSector.Centre;
        var pressure = new Pressure();
        bool hunt = plan.Objective == ArenaObjective.Hunt;
        bool survival = plan.Objective == ArenaObjective.Survival;
        int targets = 0;
        if (!Eligible(plan.Objective, wave) || plan.Count < 2 || plan.Entries[1].Id != _scorpion.Id && plan.Entries[0].Id != _scorpion.Id ||
            plan.Objective == ArenaObjective.Elite && !plan.Entries[0].Elite)
            return false;
        foreach (var row in plan.Arrivals)
        {
            var spec = Find(row.Id, band);
            if (spec == null || row.Sector == ArenaSector.Centre ||
                row.Price != ArenaRules.Price(spec, row.Elite) || row.Xp != spec.XpValue ||
                !pressure.Accept(spec, row.Elite))
                return false;
            if (row.Role == ArenaRole.Marked && hunt && row.Group == 1 && ArenaRules.CanMark(spec))
                targets++;
            else if (row.Role != ArenaRole.Required)
                return false;
            if (survival && row.Delay != (row.Group - 1) * 8)
                return false;
            if (row.Group != group)
            {
                if (row.Group != group + 1 || row.Sector == sector ||
                    (group == 0 ? row.Delay != 0 : row.Delay - delay is < 7 or > 10))
                    return false;
                group++;
                size = 0;
                sector = row.Sector;
                delay = row.Delay;
                edges |= 1 << (int)sector;
            }
            if (delay != row.Delay || row.Sector != sector || ++size > 8)
                return false;
            cost += row.Price;
        }
        required = plan.Count + pressure.Children;
        return (!survival || group == ArenaRules.SurvivalGroups(wave)) &&
            (!hunt || targets == ArenaRules.HuntTargets(wave) && targets < plan.Count) &&
            (!(hunt || survival) || band > 1 || pressure.Elites == 0) &&
            required <= ArenaPlan.MaxArrivals && edges != 15 && plan.Budget - cost is >= 0 and < 4 &&
            group >= (band <= 2 ? 2 : 3) && group <= (band <= 2 ? 3 : band < 5 ? 4 : 5) &&
            (plan.Objective != ArenaObjective.Horde || group <= 4 && pressure.Cheap * 4 >= 3 * plan.Count) &&
            (band > 1 || pressure.Elites <= 1) && pressure.Elites < plan.Count;
    }

    // Stable ordered digest, with the low bits reserved for the previous lead and card.
    // The fingerprint detects inconsistent history. It is not a security boundary.
    private static ulong Fingerprint(ArenaWavePlan plan, int mask, long requiredBefore)
    {
        ulong hash = (ulong)requiredBefore;
        Mix(plan.Wave);
        Mix(mask);
        foreach (var entry in plan.Arrivals)
        {
            foreach (char c in entry.Id.Value)
                Mix(c);
            Mix(entry.Group);
            Mix((int)entry.Delay);
            Mix((int)entry.Sector);
            Mix(entry.Price);
            if (entry.Role == ArenaRole.Marked)
                Mix(entry.Ordinal);
        }
        return (hash << 8) | ((ulong)plan.Objective << 3) | (ulong)plan.Entries[0].Sector;

        void Mix(int value) => hash = unchecked((hash ^ (uint)value) * 1099511628211UL);
    }

    private void LoadExpanded(ArenaPlan saved, ArenaWavePlan plan)
    {
        bool boss = ArenaBossRules.IsBossWave(saved.Wave);
        int bag = 0;
        foreach (var card in saved.Bag)
            bag |= Bit(card);
        var probe = new ArenaWavePlan();
        SetBag(probe, bag);
        ulong older = saved.Signatures[0], last = saved.Signatures[1];
        long before = saved.RequiredBefore;
        int slot = saved.Wave % 5;
        int oldSize = boss ? 0 : 4 - slot;
        bool legacy = saved.Bag.Count == oldSize;
        // Each generation leaves a different remainder, including at the boss.
        // Consume an accepted four- or six-card block verbatim until refill.
        bool six = saved.Bag.Count == oldSize + 2;
        bool seven = saved.Wave >= 11 && saved.Bag.Count == oldSize + 3;
        int lastRegular = boss ? saved.Wave - 1 : saved.Wave;
        var recent = CardOf(last);
        var prior = CardOf(older);
        // Each full post-teaching block has at least two full clears, one Hunt
        // kill (or another clear), and one boss. Survival alone can earn zero.
        long completed = saved.Wave - 6L;
        long minimum = legacy ? completed : Math.Max(completed, completed / 5 * 6 + Math.Max(0, completed % 5 - 1));
        bool paired = saved.RecentBosses.Count == 3;
        if (paired)
        {
            probe.PairFirst = saved.RecentBosses[1];
            probe.PairSecond = saved.RecentBosses[2];
            // A legacy regular opening can reach a newly drawn pair before
            // the next refill. Only the boss still carries that older bag.
            if (!boss && !seven || !Bosses.CanPair(probe.PairFirst, probe.PairSecond, saved.Wave - slot,
                    ArenaRules.BodyLimit, ArenaBossRules.PairBudget))
                throw new ArgumentException("Invalid pair history.");
        }
        if (!paired && saved.RecentBosses.Count != 1 || !Bosses.Compatible(saved.RecentBosses[0]) ||
            saved.Bag.Count != probe.BagCount || !legacy && (saved.Wave == 5 || !six && !seven) ||
            six && ((bag | Bit(recent) | Bit(prior)) & ~SixCards) != 0 ||
            legacy && ((bag | Bit(recent) | Bit(prior)) & ~LegacyBag) != 0 ||
            !Eligible(recent, lastRegular) || !Eligible(prior, lastRegular - (slot == 1 ? 2 : 1)) ||
            !legacy && (saved.Wave < 7 && (bag & Bit(ArenaObjective.Survival)) == 0 ||
                saved.Wave < 8 && (bag & Bit(ArenaObjective.Hunt)) == 0) ||
            (bag & Bit(recent)) != 0 || slot != 1 && (bag & Bit(prior)) != 0 ||
            (saved.Wave == 5 ? before != 28 || !Valid(older, 3) || !Valid(last, 4) :
                before < 29L + minimum || before > 29L + completed * ArenaPlan.MaxArrivals) ||
            (saved.Wave > 6 || !legacy) && prior == recent)
            throw new ArgumentException("Incompatible Arena history.");
        int required;
        if (boss && paired)
        {
            probe.Floor = _floor;
            Bosses.Pair(probe, saved.Wave, probe.PairFirst, probe.PairSecond);
            required = 2;
        }
        else if (boss)
        {
            // Pre-AR26 openings can have a lone Croaker even in late bands.
            bool support = saved.Arrivals.Count > 1;
            var solo = Bosses.Require(saved.RecentBosses[0]);
            BuildBoss(probe, saved.Wave, solo, support ? saved.Arrivals[1].Sector : ArenaSector.North,
                support || solo.Id != Bosses.Solo.Id);
            required = 1;
        }
        else
        {
            probe.Wave = saved.Wave;
            probe.Objective = saved.Objective;
            probe.Cap = ArenaRules.Capacity(saved.Wave);
            probe.Budget = ArenaRules.Budget(saved.Wave);
            probe.Cost = probe.ReservedThreat;
            probe.Floor = _floor;
            foreach (var row in saved.Arrivals)
            {
                probe.Entries[probe.Count++] = row;
                probe.Cost += row.Price;
            }
            if (!Legal(probe, out required) || (bag & Bit(probe.Objective)) != 0 ||
                Fingerprint(probe, bag, before) != last || (older & 3) == (last & 3))
                throw new ArgumentException("Incompatible Arena recipe.");
        }
        probe.Previous = older;
        probe.Signature = last;
        probe.RequiredBefore = before;
        probe.LastBoss = saved.RecentBosses[0];
        probe.Streams = saved.Random;
        if (!probe.Freeze().SameRecipe(saved))
            throw new ArgumentException("Incompatible Arena plan.");

        plan.Previous = _older = older;
        plan.Signature = _last = last;
        plan.RequiredBefore = _before = before;
        _required = required;
        SetBag(plan, _bag = bag);
        plan.LastBoss = _lastBoss = probe.LastBoss;
        plan.PairFirst = _pairFirst = probe.PairFirst;
        plan.PairSecond = _pairSecond = probe.PairSecond;
        plan.Streams = probe.Streams;
        plan.Wave = Wave = probe.Wave;
        plan.Cap = probe.Cap;
        plan.Budget = probe.Budget;
        plan.Cost = probe.Cost;
        plan.Floor = probe.Floor;
        plan.Objective = probe.Objective;
        plan.Count = probe.Count;
        probe.Arrivals.CopyTo(plan.Entries);
        Draws = 0;
    }
}
