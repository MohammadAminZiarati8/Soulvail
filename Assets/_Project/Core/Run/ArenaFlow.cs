using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;

namespace Soulvail.Core.Run;

/// <summary>One floor, one live plan. Only the session advances this director.</summary>
internal sealed class ArenaFlow : IDisposable
{
    private readonly ArenaComposer _composer;
    private readonly ArenaSpawns _spawns;
    private readonly EnemySystem _enemies;
    private readonly IDomainEvents _events;
    private readonly ArenaScore _score;
    private bool _begin = true;
    private bool _cleared;

    internal ArenaFlow(ContentCatalog catalog, IRandom random, IDomainEvents events, EnemySystem enemies)
    {
        if (enemies.Registry.Capacity < 8)
            throw new ArgumentException("Arena requires room for the opening population.");
        _composer = new ArenaComposer(catalog, random, events);
        _spawns = new ArenaSpawns(enemies, events);
        _events = events;
        _enemies = enemies;
        enemies.PrepareArena();
        _score = new ArenaScore(Plan);
        _composer.TryNext(Plan);
    }

    internal ArenaWavePlan Plan { get; } = new();
    internal ArenaTotals Totals => _score.Totals;
    internal int Warnings => _spawns.Pending;
    internal int Released => _spawns.Released;
    internal bool Stopped { get; private set; }
    internal int Remaining { get; private set; }
    internal bool BossReserved => _cleared && _composer.BossReserved;
    internal int EnemyId(int ordinal) => _spawns.EnemyId(ordinal);

    // One frame boundary between encounters. No preview, rest clock or durable write.
    internal void EnterFrame(WorldSnapshot world)
    {
        if (_cleared)
        {
            _composer.TryNext(Plan);
            _cleared = false;
            _begin = true;
        }
        if (_begin)
        {
            _enemies.ResetArrivals();
            _score.Admit();
            Remaining = Plan.Count;
            _events.Publish(new ArenaWaveStarted(Plan.Wave, Plan.Count, Plan.Cost));
        }
        _score.Advance(world.Dt, false);

        // A missing physical body cannot keep attacking from its last known pose.
        // Leave genuine deaths available for this frame's drain, including cone hits
        // returned by Unity after the preceding motor pass.
        for (int ordinal = 1; ordinal <= _spawns.Count; ordinal++)
        {
            int id = EnemyId(ordinal);
            if (id > 0 && _enemies.Registry.TryGet(id, out var agent) && agent.IsAlive && !Present(world, id))
                _enemies.Despawn(id);
        }
    }

    private static bool Present(WorldSnapshot world, int id)
    {
        for (int i = 0; i < world.EnemyCount; i++)
            if (world.Enemies[i].Id == id)
                return true;
        return false;
    }

    internal void Resolve(ReadOnlySpan<EnemyDeath> deaths)
    {
        _score.AddEffectiveDamage(_enemies.DrainFriendlyDamage());
        _spawns.BindBrood();
        foreach (ref readonly var death in deaths)
        {
            if (death.Id == 0 || death.Id != EnemyId(death.Ordinal) || death.IsSummon ||
                death.Source is DamageOwner.Cleanup or DamageOwner.Enemy ||
                !_score.Kill(Plan.Wave, death.Ordinal))
                continue;
            int children = _spawns.ReserveBrood(death);
            _score.RequireChildren(children);
            Remaining += children - 1;
        }
    }

    internal void Direct(WorldSnapshot world)
    {
        // Remaining starts at the whole plan, including groups not yet eligible.
        // A clear consumes this director slot. Nothing can reinforce behind it.
        if (Remaining == 0)
        {
            _score.Complete();
            _cleared = true;
            _spawns.Cancel();
            for (int i = _enemies.Registry.AliveCount - 1; i >= 0; i--)
            {
                var agent = _enemies.Registry.Alive[i];
                if (agent.IsSummon)
                    _enemies.Despawn(agent.Id);
            }
            _events.Publish(new ArenaWaveCleared(Plan.Wave));
            return;
        }

        if (_begin)
        {
            _begin = false;
            _spawns.Begin(Plan, world);
            return;
        }

        for (int ordinal = 1; ordinal <= _spawns.Count; ordinal++)
        {
            int id = EnemyId(ordinal);
            if (id != 0 && !_score.HasKill(ordinal) &&
                (!_enemies.Registry.TryGet(id, out var agent) || !agent.IsAlive))
                _spawns.Repair(ordinal);
        }
        _spawns.Tick(world);
    }

    public void Dispose()
    {
        Stopped = true;
        _spawns.Dispose();
    }
}
