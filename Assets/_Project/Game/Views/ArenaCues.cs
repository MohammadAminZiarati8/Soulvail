using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using UnityEngine;

namespace Soulvail.Game.Views;

/// <summary>One presentation slot per living rental. Only the event watermark survives repair.</summary>
public sealed class ArenaCues
{
    public enum Glyph { None, Bolt, Crest, Pennant, Plus, Healing, Swords, Ember, Bomb }
    public enum Pulse { None, Activate, Break, Spark }
    public record struct Style(Glyph Icon, bool Accent = false, float Range = 0, int Stacks = 0);
    public record struct Frame(int Id, Style Style, bool Recipient, Pulse Pulse, float Progress,
        float ShieldFraction = 0, double HealingTime = 0, float BerserkAge = 0, float Flame = 0);

    private struct Slot
    {
        public int Id;
        public Style Style;
        public bool Recipient;
        public Pulse Pulse;
        public double Start;
        public int ArmorOrdinal;
        public int ShieldOrdinal;
        public bool Berserker;
    }

    private const float PulseSeconds = .32f;
    private const float SparkSeconds = .16f;
    private record struct Fragment(Vector3 Center, float Size, double Start, bool Glass = false);
    private readonly Fragment[] _detached = new Fragment[ArenaPlan.MaxArrivals];
    private readonly Slot[] _slots = new Slot[ArenaRules.BodyLimit];
    private readonly int[] _consumed = new int[ArenaPlan.MaxArrivals];
    private readonly RunSession _session;
    private int _wave;

    public ArenaCues(RunSession session) => _session = session;

    public int Count { get; private set; }
    internal double Elapsed => _session.ArenaElapsedSeconds;
    internal Vector3 PlayerCenter
    {
        get
        {
            var p = _session.State.PlayerPosition;
            return new Vector3(p.X, p.Y + 1, p.Z);
        }
    }
    internal bool HasPresentation { get; private set; }

    private int Find(int id)
    {
        if (id > 0)
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Id == id)
                    return i;
        return -1;
    }

    public bool Bind(int id)
    {
        var state = _session.State;
        if (state?.ArenaPhase != ArenaRunPhase.Combat || !state.IsEnemyAlive(id))
            return false;
        if (_wave != state.ArenaWave)
        {
            Clear();
            _wave = state.ArenaWave;
        }
        if (Find(id) >= 0)
            return true;
        for (int i = 0; i < _slots.Length; i++)
        {
            int prior = _slots[i].Id;
            if (prior != 0 && state.IsEnemyAlive(prior))
                continue;
            if (prior == 0)
                Count++;
            ref var slot = ref _slots[i];
            slot = new Slot { Id = id };
            var binding = state.ArenaBinding(id);
            if (binding?.Modifier?.Effect is ArenaPlan.Commander commander)
            {
                slot.Style = new Style(Glyph.Pennant, Range: commander.RadiusMetres);
                HasPresentation = true;
            }
            else if (binding?.Modifier?.Effect is ArenaPlan.Explosive)
            {
                slot.Style = new Style(Glyph.Bomb);
                HasPresentation = true;
            }
            else if (binding?.Modifier?.Effect is ArenaPlan.Enraged)
            {
                slot.Style = new Style(Glyph.Ember);
                HasPresentation = true;
            }
            else if (binding?.Modifier?.Effect is ArenaPlan.Berserker)
            {
                slot.Berserker = true;
                HasPresentation = true;
            }
            else if (binding?.Modifier?.Effect is ArenaPlan.Haste)
            {
                slot.Style = new Style(Glyph.Bolt);
                HasPresentation = true;
            }
            else if (binding is { HealLimit: > 0, Exhausted: false })
            {
                slot.Style = new Style(Glyph.Plus);
                HasPresentation = true;
            }
            else if (binding is { ShieldRemaining: > 0 } shield)
            {
                slot.ShieldOrdinal = shield.Ordinal;
                HasPresentation = true;
            }
            else if (binding is { Modifier: { Effect: ArenaPlan.Armored } } owner)
            {
                slot.ArmorOrdinal = owner.Ordinal;
                if (!owner.ArmorBroken)
                {
                    slot.Style = new Style(Glyph.Crest, true);
                    HasPresentation = true;
                }
            }
            return true;
        }
        return false;
    }

    public void Release(int id)
    {
        int index = Find(id);
        if (index < 0)
            return;
        _slots[index] = default;
        Count--;
    }

    public void Clear()
    {
        Array.Clear(_slots, 0, _slots.Length);
        Array.Clear(_detached, 0, _detached.Length);
        Array.Clear(_consumed, 0, _consumed.Length);
        Count = _wave = 0;
        HasPresentation = false;
    }

    // The killing hit precedes EnemyDied but the target already has zero HP. Match the
    // current rental and ordinal here, including that final synchronous notification.
    public void OnArmorHit(ArenaEnemyRuntime.ArmorHit hit)
    {
        int index = Find(hit.Id);
        if (index < 0 || hit.Wave != _wave || hit.Ordinal <= 0 || _slots[index].ArmorOrdinal != hit.Ordinal ||
            hit.Sequence <= _consumed[hit.Ordinal - 1])
            return;
        _consumed[hit.Ordinal - 1] = hit.Sequence;
        ref var slot = ref _slots[index];
        double now = _session.ArenaElapsedSeconds;
        if (!hit.Broken && slot.Pulse == Pulse.Spark && now - slot.Start < SparkSeconds)
            return; // Finish the current spray even under a volley.
        if (hit.Broken)
            slot.Style = default;
        slot.Start = now;
        slot.Pulse = hit.Broken ? Pulse.Break : Pulse.Spark;
        HasPresentation = true;
    }

    internal void DetachBreak(EnemyView view)
    {
        int index = Find(view.Id);
        if (index < 0 || _slots[index] is not { ArmorOrdinal: > 0, Pulse: Pulse.Break } slot)
            return;
        _detached[slot.ArmorOrdinal - 1] = new Fragment(view.ArmorCenter, view.transform.lossyScale.x, slot.Start);
    }

    // Both lethal and surviving breaks stay at the impact point. The ordinal can
    // own only one direct effect, so it can never displace an armour fragment.
    internal void Shatter(ArenaEnemyRuntime.ShieldBroken hit, EnemyView view)
    {
        int index = Find(hit.Id);
        if (index < 0 || hit.Wave != _wave || hit.Ordinal <= 0 ||
            _slots[index].ShieldOrdinal != hit.Ordinal || view.Id != hit.Id)
            return;
        _slots[index].ShieldOrdinal = 0;
        _detached[hit.Ordinal - 1] = new Fragment(view.BubbleCenter, view.BubbleRadius, Elapsed, true);
    }

    internal bool Detached(int index, out Vector3 center, out float size, out float progress, out bool glass)
    {
        ref var fragment = ref _detached[index];
        center = fragment.Center;
        size = fragment.Size;
        glass = fragment.Glass;
        progress = 0;
        if (size == 0)
            return false;
        progress = (float)(_session.ArenaElapsedSeconds - fragment.Start) / PulseSeconds;
        if (progress < 1)
            return true;
        fragment = default;
        return false;
    }

    private bool Live(int id) => _session.State is { ArenaPhase: ArenaRunPhase.Combat } state &&
        state.ArenaWave == _wave && state.IsEnemyAlive(id);

    public bool SetRecipient(int id, bool recipient)
    {
        int index = Find(id);
        if (index < 0 || !Live(id))
            return false;
        _slots[index].Recipient = recipient;
        HasPresentation |= recipient;
        return true;
    }

    // Callers supply a visual sample and, optionally, a monotone event number for this logical life.
    // Never consult today's gates or try to infer a modifier from a prefab.
    public bool Present(int id, Style style, Pulse pulse = Pulse.None, int sequence = 0)
    {
        int index = Find(id);
        if (index < 0 || !Live(id) || _session.State.ArenaBinding(id) is not { Modifier: not null } owner ||
            style.Stacks is < 0 or > 5 || !(style.Range >= 0 && style.Range <= 18))
            return false;
        ref var slot = ref _slots[index];
        HasPresentation = true;
        slot.Style = style;
        if (pulse != Pulse.None && sequence > _consumed[owner.Ordinal - 1])
        {
            _consumed[owner.Ordinal - 1] = sequence;
            slot.Pulse = pulse;
            slot.Start = _session.ArenaElapsedSeconds;
        }
        return true;
    }

    internal Vector3 GroundPosition(int id)
    {
        _session.State.CommanderCoverage(id, out var position);
        return new Vector3(position.X, 0, position.Z);
    }

    public bool Read(int index, out Frame frame)
    {
        ref var slot = ref _slots[index];
        frame = default;
        if (slot.Id == 0 || !Live(slot.Id))
            return false;
        bool recipient = _session.State.CommanderCoverage(slot.Id, out _) || slot.Recipient;
        // Sample the original activation, even on a replacement. No new burst or independent clock.
        if (slot.Berserker && _session.State.ArenaBinding(slot.Id) is
            { BerserkAt: not null, Modifier: { Effect: ArenaPlan.Berserker rule } } life)
        {
            float age = life.BerserkAge;
            bool burst = age < PulseSeconds;
            float flame = life.ProtectionLeft > 0 ? 1 : .65f * Mathf.Clamp01(1 - (age - rule.ProtectionSeconds) / .18f);
            frame = new Frame(slot.Id, new Style(Glyph.Swords), recipient,
                burst ? Pulse.Activate : Pulse.None, burst ? age / PulseSeconds : 0, BerserkAge: age, Flame: flame);
            return true;
        }
        float progress = 0;
        if (slot.Pulse != Pulse.None)
        {
            float duration = slot.Pulse == Pulse.Spark ? SparkSeconds : PulseSeconds;
            progress = (float)(_session.ArenaElapsedSeconds - slot.Start) / duration;
            if (progress >= 1)
            {
                slot.Pulse = Pulse.None;
                progress = 0;
            }
        }
        float fraction = 0;
        if (slot.ShieldOrdinal != 0 && _session.State.ArenaBinding(slot.Id) is { ShieldCapacity: > 0 } shield)
            fraction = shield.ShieldRemaining / shield.ShieldCapacity;
        var style = slot.Style;
        if (style.Icon == Glyph.Ember && _session.State.ArenaBinding(slot.Id) is { } enraged)
            style.Stacks = enraged.Stacks;
        double healingTime = 0;
        if (style.Icon == Glyph.Plus && _session.State.ArenaBinding(slot.Id) is { } patient)
        {
            if (patient.Exhausted)
                style = default;
            else if (patient.Healing)
            {
                style.Icon = Glyph.Healing;
                healingTime = patient.ActiveSeconds;
            }
        }
        frame = new Frame(slot.Id, style, recipient, slot.Pulse, progress, fraction, healingTime);
        return true;
    }
}
