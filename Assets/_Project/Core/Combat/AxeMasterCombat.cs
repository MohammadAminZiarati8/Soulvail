using Soulvail.Core.Save;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Combat;

/// <summary>One returning pair, one independent great axe and the temporary effects of this run.</summary>
internal sealed class AxeMasterCombat
{
    private readonly PlayerCombat _player;
    private readonly EnemySystem _enemies;
    private readonly SimulatedClock _clock;
    private readonly BattleRhythm _rhythm;
    private readonly HurlSystem _hurl;
    private readonly WhirlingAxesHandler _whirl;
    private readonly AxeStormHandler _storm;
    private bool _pairWasAirborne;

    internal AxeMasterCombat(CharacterSpec character, PlayerCombat player, PlayerStats stats, EnemySystem enemies,
        EffectRegistry effects, SimulatedClock clock, TimedEffects timed, StatusBoard status,
        IDomainEvents events, IIntentSink intents)
    {
        _player = player;
        _enemies = enemies;
        _clock = clock;
        _rhythm = new BattleRhythm(stats, status);
        player.Axes = new AxeSystem(events, stats, character.Weapon, _rhythm.OnAxeKill, intents);
        _hurl = new HurlSystem(player, enemies, stats, character, clock, events);
        _whirl = new WhirlingAxesHandler(player, enemies, stats, clock, intents, events);
        _storm = new AxeStormHandler(player, stats, timed, clock, events);
        _storm.AttachStatus(status);

        effects.Register<Hurl>(new DuringCombat<Hurl, HurlHandler>(this, new HurlHandler(_hurl)));
        effects.Register<WhirlingAxes>(new DuringCombat<WhirlingAxes, WhirlingAxesHandler>(this, _whirl));
        effects.Register<AxeStorm>(new DuringCombat<AxeStorm, AxeStormHandler>(this, _storm));
    }

    internal bool InPassage { get; set; }
    internal HurlFlight Flight => _hurl.Flight;
    internal WhirlingAxesChanged Spin => _whirl.State;
    internal AxeStormChanged Storm => _storm.State;
    internal float DamageMultiplierAt(float now) => _storm.DamageMultiplierAt(now);

    internal void BeginStep()
    {
        _rhythm.Tick(_clock.Now);
        _storm.ExpireBeforeCombat();
        _pairWasAirborne = !_player.Axes.InFlight.IsEmpty;
    }

    internal void Tick(WorldSnapshot snapshot)
    {
        if (InPassage || _player.IsDead)
        {
            return;
        }

        // PlayerCombat can launch at the new clock instant. Only earlier launches own this step.
        if (_pairWasAirborne)
        {
            _player.Axes.Tick(snapshot.Dt, _clock.Now, snapshot.PlayerPosition, _player, _enemies, snapshot.TraceCover);
        }

        _hurl.Tick(snapshot.Dt, snapshot.PlayerPosition, snapshot.TraceCover);
        _whirl.Tick(snapshot.Dt);
    }

    internal void RetireFlights()
    {
        _pairWasAirborne = false;
        _player.Axes.Recall();
        _hurl.Clear();
    }

    internal void Clear()
    {
        InPassage = true;
        _pairWasAirborne = false;
        _player.ClearAxes();
        _hurl.Clear();
        _storm.Clear();
        _rhythm.Reset();
    }

    // Both command routes and Auto go through the runner's CanCastEffects. Gate only these
    // three effects, leaving the Hound, other paths and cooldown clocks alone during passage.
    private sealed class DuringCombat<T, THandler> : IEffectHandler<T>, IEffectCastGuard<T>
        where T : IEffect
        where THandler : IEffectHandler<T>, IEffectCastGuard<T>
    {
        private readonly AxeMasterCombat _owner;
        private readonly THandler _handler;

        internal DuringCombat(AxeMasterCombat owner, THandler handler)
        {
            _owner = owner;
            _handler = handler;
        }

        public bool CanCast(T effect) => !_owner.InPassage && _handler.CanCast(effect);
        public void Apply(T effect, object source) => _handler.Apply(effect, source);
        public void Remove(T effect, object source) => _handler.Remove(effect, source);
    }

    internal void Carry(HeroCarry c)
    {
        _player.Axes.Carry(c);
        _rhythm.Carry(c);
        _storm.Carry(c);
        _whirl.Carry(c);
    }
}
