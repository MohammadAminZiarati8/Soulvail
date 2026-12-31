using System;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;

namespace Soulvail.Game.Views;

/// <summary>One presentation slot per living rental. Only the event watermark survives repair.</summary>
public sealed class ArenaCues
{
    public enum Glyph { None, Bolt, Crest, Pennant }
    public enum Pulse { None, Activate, Break }
    public record struct Style(Glyph Icon, bool Accent = false, float Range = 0, int Stacks = 0);
    public record struct Frame(int Id, Style Style, bool Recipient, Pulse Pulse, float Progress);

    private struct Slot
    {
        public int Id;
        public Style Style;
        public bool Recipient;
        public Pulse Pulse;
        public double Start;
    }

    private const float PulseSeconds = .32f;
    private readonly Slot[] _slots = new Slot[ArenaRules.BodyLimit];
    private readonly int[] _consumed = new int[ArenaPlan.MaxArrivals];
    private readonly RunSession _session;
    private int _wave;

    public ArenaCues(RunSession session) => _session = session;

    public int Count { get; private set; }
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
            _slots[i] = new Slot { Id = id };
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
        Array.Clear(_consumed, 0, _consumed.Length);
        Count = _wave = 0;
        HasPresentation = false;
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
            slot.Start = owner.ActiveSeconds;
        }
        return true;
    }

    public bool Read(int index, out Frame frame)
    {
        ref var slot = ref _slots[index];
        frame = default;
        if (slot.Id == 0 || !Live(slot.Id))
            return false;
        float progress = 0;
        if (slot.Pulse != Pulse.None)
        {
            if (_session.State.ArenaBinding(slot.Id) is not { } owner)
                return false;
            progress = (float)(owner.ActiveSeconds - slot.Start) / PulseSeconds;
            if (progress >= 1)
            {
                slot.Pulse = Pulse.None;
                progress = 0;
            }
        }
        frame = new Frame(slot.Id, slot.Style, slot.Recipient, slot.Pulse, progress);
        return true;
    }
}
