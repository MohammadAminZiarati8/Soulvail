using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;

namespace Soulvail.Core.Ai;

/// <summary>One wave's logical lives. Only the admission queue can authorize a rental.</summary>
public sealed class ArenaEnemyRuntime
{
    public record struct Binding(int Wave, int Ordinal, int Id, ArenaRole Role,
        ArenaPlan.Modifier? Modifier, double ActiveSeconds)
    {
        public float BerserkThreshold { get; internal set; } = 0;
        public double? BerserkAt { get; internal set; } = null;
        public DamageOwner? LethalOwner { get; internal set; } = null;
        // Sum eligible time in double, compare at the precision of the authored duration and Dt.
        public float BerserkAge => BerserkAt is double start ? (float)(ActiveSeconds - start) : 0;
        public float ProtectionLeft => BerserkAt.HasValue && Modifier?.Effect is ArenaPlan.Berserker b
            ? Math.Max(0, b.ProtectionSeconds - BerserkAge) : 0;
        internal float LethalFloor => Modifier?.Effect is ArenaPlan.Berserker b && (!BerserkAt.HasValue || ProtectionLeft > 0)
            ? b.LethalFloorHp : 0;
        public bool ArmorBroken { get; internal set; } = false;
        public int ArmorSequence { get; internal set; } = 0;
        public float ShieldCapacity { get; internal set; } = 0;
        public float ShieldRemaining { get; internal set; } = 0;
        public float HealRate { get; internal set; } = 0;
        public float HealLimit { get; internal set; } = 0;
        public double Healed { get; internal set; } = 0;
        public double HealDelay { get; internal set; } = 0;
        public bool Exhausted { get; internal set; } = false;
        public bool Healing { get; internal set; } = false;
        public int Stacks { get; internal set; } = 0;
        public double? LastGain { get; internal set; } = null;
    }

    public record struct ArmorHit(int Wave, int Ordinal, int Id, int Sequence, bool Broken);
    public record struct ShieldBroken(int Wave, int Ordinal, int Id);

    public record struct Hit(Binding Target, DamageOwner Source, float Now, float Requested,
        bool Execute, bool Pierce, float MaxHp, float Before, float After, float GrantedAbsorbed,
        DamageResult Result, bool LethalPrevented = false);

    public record struct Attack(Binding Source, float Authored, float Scaled, bool Reflection);

    private struct Life
    {
        public Binding Binding;
        public ContentId Body;
        public int Parent;
        public bool Elite;
        public bool Admitting;
        public float Remaining;
        public GrantedShieldPool Grants;
        public Health Patient;
        public double HealRemainder;
        public Action<float> OnLethalKill;
    }

    private readonly Life[] _lives = new Life[ArenaPlan.MaxArrivals];
    internal int Wave { get; private set; }
    internal ArenaExits Exits { get; }

    private readonly IDomainEvents _events;

    private readonly EnemyRegistry _registry;
    private int _commanders;
    internal int LiveExplosives { get; private set; }

    internal ArenaEnemyRuntime(IDomainEvents events, EnemyRegistry registry)
    {
        _events = events;
        Exits = new ArenaExits(events);
        _registry = registry;
        for (int i = 0; i < _lives.Length; i++)
            _lives[i].Grants = new GrantedShieldPool();
    }

    // Synchronous seams. No subscriptions on agents and no retained combat log.
    internal Action<Hit> AcceptedHit { get; set; }
    internal Func<Attack, float> Committing { get; set; }
    internal Action<EnemyDeath> Died { get; set; }

    internal void Begin(int wave)
    {
        foreach (ref readonly var life in _lives.AsSpan())
            if (life.Binding.Wave != 0)
                throw new InvalidOperationException("Retire the current Arena wave before restarting admission.");
        Retire();
        Wave = wave;
    }

    internal void Admit(int wave, int ordinal, ContentId body, ArenaRole role, int parent,
        bool elite, ArenaPlan.Modifier? modifier)
    {
        if (wave != Wave || wave <= 0 || ordinal < 1 || ordinal > _lives.Length ||
            modifier is { } m && (m.Ordinal != ordinal || role != ArenaRole.Required || parent != 0 || elite))
            throw new InvalidOperationException("Invalid Arena admission.");

        ref var life = ref _lives[ordinal - 1];
        if (life.Binding.Wave == 0)
        {
            life.Binding = new Binding(wave, ordinal, 0, role, modifier, 0);
            life.Body = body;
            life.Parent = parent;
            life.Elite = elite;
        }
        else if (life.Admitting || !(life.Remaining > 0) || life.Body != body || life.Parent != parent ||
            life.Elite != elite || life.Binding.Role != role ||
            life.Binding.Modifier?.Id != modifier?.Id)
            throw new InvalidOperationException("Duplicate or mismatched Arena rental.");
        life.Admitting = true;
    }

    internal bool CheckRental(int ordinal, ContentId body, int parent, bool elite)
    {
        if (ordinal <= 0 || ordinal > _lives.Length)
            throw new ArgumentOutOfRangeException(nameof(ordinal));
        ref readonly var life = ref _lives[ordinal - 1];
        if (life.Binding.Wave == 0)
            return false; // Unappointed bodies have no access to a logical life.
        if (!life.Admitting || life.Body != body || life.Parent != parent || life.Elite != elite)
            throw new InvalidOperationException("Arena rental does not match admission.");
        return true;
    }

    internal void Bind(EnemyAgent agent)
    {
        ref var life = ref _lives[agent.ArenaOrdinal - 1];
        if (!life.Admitting || agent.Arena != null)
            throw new InvalidOperationException("Expected one pending Arena admission.");
        life.Admitting = false;
        if (life.Remaining > 0)
        {
            agent.Health.Restore(life.Remaining, 0);
            agent.Health.ExchangeGrants(ref life.Grants);
            life.Remaining = 0;
        }
        else if (life.Binding.Modifier is { Effect: ArenaPlan.Shielded shield } assignment)
        {
            // Growth is installed. The frozen interface reference is already boxed and
            // stays with this life across repairs. Refreshing a grant would refill it.
            life.Binding.ShieldCapacity = agent.Health.MaxHp.Value * shield.Hp;
            agent.Health.GrantShield(life.Binding.ShieldCapacity, assignment.Effect);
        }
        else if (life.Binding.Modifier?.Effect is ArenaPlan.Berserker rule)
        {
            // Store the resolved line at HP precision, including on Mono with wider intermediates.
            life.Binding.BerserkThreshold = agent.Health.MaxHp.Value * rule.TriggerHp;
        }
        else if (life.Binding.Modifier?.Effect is ArenaPlan.Regeneration regen)
        {
            float max = agent.Health.MaxHp.Value;
            life.Binding.HealRate = max * regen.HpPerSecond;
            life.Binding.HealLimit = max * regen.LifetimeHp;
        }
        if (life.Binding.HealLimit > 0)
            life.Patient = agent.Health;
        life.Binding = life.Binding with { Id = agent.Id };
        if (life.Binding.Modifier?.Effect is ArenaPlan.Explosive)
            LiveExplosives++;
        agent.Arena = this;
        // Wave movement is already installed. A replacement reads the same frozen
        // contribution, independently of native status timers on the old rental.
        if (life.Binding.Modifier?.Effect is ArenaPlan.Haste haste)
            agent.CrowdControl.SetDirectMovementBonus(haste.Move);
        else if (life.Binding.BerserkAt.HasValue && life.Binding.Modifier?.Effect is ArenaPlan.Berserker berserker)
            agent.CrowdControl.SetDirectMovementBonus(berserker.Move);
        else if (life.Binding.Modifier?.Effect is ArenaPlan.Enraged rage)
            agent.CrowdControl.SetDirectMovementBonus(life.Binding.Stacks * rage.MovePerStack);

        if (life.Binding.Modifier?.Effect is ArenaPlan.Commander)
        {
            _commanders++;
            RefreshCoverage();
        }
        else
            CheckCoverage(agent);
    }

    // One coherent position sample. Also run before announcing a new source or losing one.
    internal void RefreshCoverage()
    {
        if (_commanders != 0)
            Reconcile();
    }

    private void Reconcile()
    {
        // Registry.Clear returns bodies in place, leaving a null prefix during release.
        foreach (var ally in _registry.Alive)
            if (ally != null && (ally.Arena == this || ally.IsSummon))
                CheckCoverage(ally);
    }

    internal void CheckCoverage(EnemyAgent ally)
    {
        if ((_commanders == 0 && ally.CommanderId == 0) || !ally.IsAlive ||
            ally.Spec.Behaviour == EnemyBehaviourKind.Boss)
            return;

        // Lowest accepted ordinal wins the whole payload, regardless of rental order.
        foreach (ref readonly var life in _lives.AsSpan())
        {
            ref readonly var source = ref life.Binding;
            if (source.Id == 0 || source.Id == ally.Id || source.Modifier?.Effect is not ArenaPlan.Commander aura ||
                !_registry.TryGet(source.Id, out var body) || !body.IsAlive ||
                !(Director.SpawnDirector.DistanceSquaredXZ(body.Position, ally.Position) <= aura.RadiusMetres * aura.RadiusMetres))
                continue;
            if (ally.CommanderId != source.Id)
            {
                if (ally.IsSummon)
                {
                    // Native summons have no ordinal, wave growth or entitlement.
                    ally.Arena = this;
                    ally.CrowdControl.SetWaveMovement(1, body.CrowdControl.PositiveCap);
                }
                ally.CommanderId = source.Id;
                ally.CommanderDamage = aura.Damage;
                ally.CrowdControl.SetCommanderMovementBonus(aura.Move);
            }
            return;
        }
        RemoveCoverage(ally);
    }

    private static void RemoveCoverage(EnemyAgent ally)
    {
        if (ally.CommanderId == 0)
            return;
        ally.CommanderId = 0;
        ally.CommanderDamage = 0;
        ally.CrowdControl.SetCommanderMovementBonus(0);
        if (ally.IsSummon)
        {
            ally.CrowdControl.SetWaveMovement(1, 0);
            ally.Arena = null;
        }
    }

    internal Binding? Current(EnemyAgent agent)
    {
        if (agent.Arena != this || agent.ArenaOrdinal == 0)
            return null;
        var binding = _lives[agent.ArenaOrdinal - 1].Binding;
        if (binding.Id != agent.Id)
            return null;
        // Only the returned snapshot carries a balance. Health owns every spend.
        if (binding.ShieldCapacity > 0)
            binding.ShieldRemaining = agent.Health.GrantedShieldOf(binding.Modifier.Value.Effect);
        // A later native heal in this same frame can have filled the bar.
        if (binding.Healing && (agent.Health.IsDead || agent.Health.Current >= agent.Health.MaxHp.Value))
            binding.Healing = false;
        return binding;
    }

    internal void Release(EnemyAgent agent)
    {
        RemoveCoverage(agent);
        if (Current(agent) is not { } binding)
            return;
        ref var life = ref _lives[binding.Ordinal - 1];
        if (agent.IsAlive)
        {
            // Return is the last common edge for Despawn, direct loss and registry Clear.
            // Sample here so heals since the last damaging hit are included.
            life.Remaining = agent.Health.Current;
            agent.Health.ExchangeGrants(ref life.Grants);
        }
        life.Patient = null;
        life.Binding.Id = 0;
        if (binding.Modifier?.Effect is ArenaPlan.Explosive)
            LiveExplosives--;
        agent.Arena = null;
        if (binding.Modifier?.Effect is ArenaPlan.Commander)
        {
            _commanders--;
            Reconcile();
        }
        if (binding.BerserkAt.HasValue || binding.Stacks > 0 || binding.Modifier?.Effect is ArenaPlan.Haste)
            agent.CrowdControl.SetDirectMovementBonus(0);
    }

    internal bool AwaitingRepair(int ordinal) => _lives[ordinal - 1].Remaining > 0;

    internal void AfterDamage(EnemyAgent agent, DamageOwner owner, bool lethal, Action<float> onKill)
    {
        ref var life = ref _lives[agent.ArenaOrdinal - 1];
        ref var state = ref life.Binding;
        if (state.Modifier?.Effect is not ArenaPlan.Berserker b)
            return;
        if (!state.BerserkAt.HasValue && (lethal || agent.Health.Current <= state.BerserkThreshold))
        {
            state.BerserkAt = state.ActiveSeconds;
            agent.CrowdControl.SetDirectMovementBonus(b.Move);
        }
        if (lethal && !state.LethalOwner.HasValue)
        {
            state.LethalOwner = owner;
            life.OnLethalKill = onKill;
        }
    }

    internal void Advance(float dt, float now, EnemySystem enemies, PlayerCombat player)
    {
        if (Wave == 0 || !(dt > 0) || !float.IsFinite(dt))
            return;
        // Expire before any ordinal can resolve a delayed death. A lost body cannot
        // earn stacks, but re-warning it must not extend an existing deadline.
        foreach (ref var life in _lives.AsSpan())
        {
            ref var state = ref life.Binding;
            if (state.Id != 0 || state.LastGain.HasValue)
                state.ActiveSeconds += dt;
            if (state.LastGain is double start && state.Modifier?.Effect is ArenaPlan.Enraged rage &&
                (float)(state.ActiveSeconds - start) >= rage.StackSeconds)
            {
                state.Stacks = 0;
                state.LastGain = null;
                if (state.Id != 0 && _registry.TryGet(state.Id, out var body))
                    body.CrowdControl.SetDirectMovementBonus(0);
            }
        }
        for (int i = 0; i < _lives.Length; i++)
        {
            ref var life = ref _lives[i];
            if (life.Binding.Id == 0)
                continue;
            if (life.Patient != null)
                Regenerate(ref life, dt);
            if (life.Binding.LethalOwner is DamageOwner owner && life.Binding.ProtectionLeft == 0)
                enemies.ResolvePendingDeath(life.Binding.Id, now, player, owner, life.OnLethalKill);
        }
    }

    internal void Interrupt(in Binding owner, float delay)
    {
        ref var life = ref _lives[owner.Ordinal - 1];
        life.Binding.Healing = false;
        life.Binding.HealDelay = delay;
        life.HealRemainder = 0;
    }

    private void Regenerate(ref Life life, double dt)
    {
        ref var state = ref life.Binding;
        var health = life.Patient;
        double waiting = Math.Min(dt, state.HealDelay);
        state.HealDelay -= waiting;
        if (dt <= waiting || state.Exhausted || health.IsDead)
            return;

        float before = health.Current;
        float max = health.MaxHp.Value;
        if (before >= max)
        {
            state.Healing = false;
            life.HealRemainder = 0;
            return;
        }

        // Carry only rounding error within this uninterrupted period. Aim at a representable
        // HP value, so many tiny steps count the same restoration as one long step.
        double due = (dt - waiting) * state.HealRate + life.HealRemainder;
        double left = state.HealLimit - state.Healed;
        float target = (float)Math.Min(max, before + Math.Min(due, left));
        if ((double)target - before > left)
            target = Previous(target);
        float request = target - before;
        if (request > left || (double)(before + request) - before > left)
            request = Previous(request);
        float applied = health.Heal(request);
        double restored = (double)health.Current - before;
        state.Healed += restored;
        state.Exhausted = state.HealLimit - state.Healed < NextStep(health.Current);
        life.HealRemainder = health.Current < max ? due - restored : 0;
        state.Healing = !state.Exhausted && health.Current < max && (restored > 0 || state.Healing);
        if (applied > 0)
            _events.Publish(new EnemyHealed(state.Id, applied, health.Fraction));

        // Positive, finite HP. A residue smaller than one representable increase cannot
        // be spent without exceeding the allowance. Never rearm it on a later hit.
        static float Previous(float value) => BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) - 1);
        static double NextStep(float value) =>
            (double)BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) + 1) - value;
    }

    internal float Commit(EnemyAgent agent, float authored, float scaled, bool reflection)
    {
        if (Current(agent) is { } binding)
        {
            float direct = binding.BerserkAt.HasValue && binding.Modifier?.Effect is ArenaPlan.Berserker b ? b.Damage : 0;
            if (binding.Stacks > 0 && binding.Modifier?.Effect is ArenaPlan.Enraged rage)
                direct = binding.Stacks * rage.DamagePerStack;
            scaled *= 1 + direct + agent.CommanderDamage;
            if (Committing != null)
                return Committing(new Attack(binding, authored, scaled, reflection));
        }
        else if (agent.IsSummon)
            scaled *= 1 + agent.CommanderDamage;
        return scaled;
    }

    // Only the resolver writes this latch, after actual HP loss. Release parks the entire binding.
    internal ArmorHit RecordArmorHit(in Binding owner, bool broken)
    {
        ref var current = ref _lives[owner.Ordinal - 1].Binding;
        current.ArmorBroken = broken;
        current.ArmorSequence++;
        return new ArmorHit(current.Wave, current.Ordinal, current.Id, current.ArmorSequence, broken);
    }

    internal void Death(EnemyAgent agent, in EnemyDeath death)
    {
        // Bank is synchronous. Releasing this exact binding consumes the opportunity,
        // independently of the later objective drain or any reuse of the body.
        if (death.Binding.HasValue && (death.Wave != Wave || death.Id != agent.Id || agent.IsAlive ||
            Current(agent) is not { } victim || victim.Ordinal != death.Ordinal))
            return;
        if (agent.IsSummon)
            RemoveCoverage(agent);
        else if (death.Binding.HasValue && death.Source != DamageOwner.Cleanup)
        {
            // Same latch as Rally. A cone can land after the motor pass or just
            // before a pause. Never date a death from the next director tick.
            if (death.Source is DamageOwner.Friendly or DamageOwner.Pet &&
                death.Binding.Value.Modifier?.Effect is ArenaPlan.Explosive effect)
                Exits.Promise(death, effect);
            Rally(death);
        }
        Died?.Invoke(death);
        if (!death.Binding.HasValue)
            return;
        Release(agent);
        ref var life = ref _lives[death.Ordinal - 1];
        life.OnLethalKill = null;
        life.Binding.LethalOwner = null;
        life.Binding.Stacks = 0;
        life.Binding.LastGain = null;
    }

    private void Rally(in EnemyDeath death)
    {
        foreach (ref var life in _lives.AsSpan())
        {
            ref var state = ref life.Binding;
            if (state.Id == 0 || state.Id == death.Id || state.Modifier?.Effect is not ArenaPlan.Enraged rage ||
                !_registry.TryGet(state.Id, out var body) || !body.IsAlive ||
                !(Director.SpawnDirector.DistanceSquaredXZ(body.Position, death.Position) <= rage.RadiusMetres * rage.RadiusMetres))
                continue;
            state.LastGain = state.ActiveSeconds;
            if (state.Stacks < rage.StackLimit)
            {
                state.Stacks++;
                body.CrowdControl.SetDirectMovementBonus(state.Stacks * rage.MovePerStack);
            }
        }
    }

    internal void Retire()
    {
        Exits.Clear();
        if (Wave == 0)
            return;
        Wave = 0;
        _commanders = 0;
        LiveExplosives = 0;
        AcceptedHit = null;
        Committing = null;
        Died = null;
        for (int i = 0; i < _lives.Length; i++)
        {
            ref var life = ref _lives[i];
            life.Grants.Clear();
            life = new Life { Grants = life.Grants };
        }
    }
}
