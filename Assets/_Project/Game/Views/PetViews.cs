using System;
using System.Collections.Generic;
using Soulvail.Core.Ai;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Arena;
using Soulvail.Game.Authoring;
using Soulvail.Game.Pooling;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Views;

/// <summary>Mirrors the run's pet census and applies core movement to the active bodies.</summary>
public sealed class PetViews : IDisposable
{
    private readonly Dictionary<int, PetView> _active = new(PetSystem.Capacity);
    private readonly ViewPool<PetView> _pool;
    private readonly ViewPool<PetView> _boarPool;
    private readonly HashSet<int> _boars = new(1);
    private readonly Vector3 _boarScale;
    private readonly PlayerView _player;
    private readonly ArenaPool _arenas;
    private readonly Camera _camera;
    private readonly Vector3 _bodyScale;
    private readonly IDisposable _bound;
    private readonly IDisposable _spawned;
    private readonly IDisposable _despawned;
    private readonly IDisposable _bit;
    private readonly IDisposable _spat;
    private readonly IDisposable _roared;
    private readonly IDisposable _howled;
    private readonly IDisposable _frenzied;
    private readonly IDisposable _hurt;
    private readonly IDisposable _heeled;
    private readonly IDisposable _returned;
    private readonly IDisposable _fell;
    private readonly IDisposable _rose;
    private readonly Func<int, float?> _healthFraction;
    private readonly IDisposable _arrived;
    private readonly IDisposable _ended;
    private readonly HoundFormView _forms;
    private Vector3? _arenaEntryPosition;

    /// <summary>Raised after a pet body is bound, so a run-local look can dress it on arrival.</summary>
    public event Action<PetView> Spawned;

    public IReadOnlyCollection<PetView> Active => _active.Values;

    public PetViews(IObjectResolver resolver, PetView prefab, Transform parent, DomainEventHub hub,
        PlayerView player = null, ArenaPool arenas = null, Camera camera = null,
        Func<int, float?> healthFraction = null, PetView boarPrefab = null, HoundFormDefinition forms = null,
        LineRenderer bondStroke = null, int houndPrewarm = 1)
    {
        if (prefab == null)
        {
            return;
        }

        _player = player;
        _arenas = arenas;
        _camera = camera;
        _bodyScale = prefab.transform.localScale;
        _healthFraction = healthFraction;
        _pool = new ViewPool<PetView>(resolver, prefab, parent, prewarm: houndPrewarm);
        if (forms != null && prefab.TryGetComponent<GuardianMotion>(out _))
            _forms = HoundFormView.Prewarm(forms, parent, hub, player, bondStroke);
        // BT-07b rule 3: the boar wears its own body; a class without one falls back to the hound's.
        if (boarPrefab != null)
        {
            _boarScale = boarPrefab.transform.localScale;
            _boarPool = new ViewPool<PetView>(resolver, boarPrefab, parent, prewarm: 1);
        }

        _bound = hub.Subscribe<ArenaPetBound>(e =>
        {
            OnSpawned(e.Body);
            if (!_active.TryGetValue(e.Id, out var view))
                return;
            view.Forms?.RestoreFeedback(e);
            view.SetHeeling(e.Healing);
            if (e.Fallen)
                view.Fall(OnFloor(e.Position.ToUnity()));
            if (e.Frenzy > 0)
                view.Frenzy(e.Frenzy, Time.time);
            if (e.Leap > 0)
                view.ResumeLeap(e.From.ToUnity(), OnFloor(e.Landing.ToUnity()), e.Leap, e.Elapsed);
        });
        _spawned = hub.Subscribe<PetSpawned>(OnSpawned);
        _despawned = hub.Subscribe<PetDespawned>(OnDespawned);
        _bit = hub.Subscribe<PetBit>(OnBit);
        // The boar never bites; its spit plays the same short strike (Lunge on its controller).
        _spat = hub.Subscribe<PetSpat>(evt =>
        {
            if (_active.TryGetValue(evt.PetId, out PetView view))
            {
                view.PlayBite();
            }
        });
        _roared = hub.Subscribe<PetRoared>(evt =>
        {
            if (_active.TryGetValue(evt.PetId, out PetView view))
            {
                view.Roar();
            }
        });
        _howled = hub.Subscribe<PackHowled>(evt =>
        {
            float now = Time.time;
            foreach (PetView view in _active.Values)
            {
                // BT-06a: Howl heals only, so the hounds howl without the buff's glow.
                view.Howl(0f, now);
            }
        });
        _frenzied = hub.Subscribe<PetsFrenzied>(evt =>
        {
            // Core buffs the standing pack; a fallen view refuses, as core did.
            float now = Time.time;
            foreach (PetView view in _active.Values)
            {
                view.Frenzy(evt.Seconds, now);
            }
        });
        _hurt = hub.Subscribe<PetHurt>(evt =>
        {
            if (_active.TryGetValue(evt.PetId, out PetView view))
            {
                view.PlayHit();
            }
        });
        _heeled = hub.Subscribe<PetHeeled>(evt => SetHeeling(evt.PetId, true));
        _returned = hub.Subscribe<PetReturned>(evt => SetHeeling(evt.PetId, false));
        _fell = hub.Subscribe<PetFell>(evt =>
        {
            if (_active.TryGetValue(evt.PetId, out PetView view))
            {
                view.Fall(OnFloor(evt.Position.ToUnity()));
            }
        });
        _rose = hub.Subscribe<PetRose>(evt =>
        {
            if (_active.TryGetValue(evt.PetId, out PetView view))
            {
                view.Rise();
            }
        });
        _arrived = hub.Subscribe<StageArrived>(OnArrived);
        _ended = hub.Subscribe<RunEnded>(_ => Clear());
    }

    public void BindRider(BeastmasterAnimatorView body) => _forms?.BindRider(body);

    internal void BindOpening(RunState state)
    {
        // A mounted pair shares one controller. Stage placement knows the floor, while the
        // sampled lead includes the controller's actual clearance on the last rest step.
        if (state.RidePhase == RidePhase.Mounted && _active.TryGetValue(1, out var lead))
        {
            var position = _player.Position;
            position.y = lead.transform.position.y;
            _player.Teleport(position);
        }
        foreach (var view in _active.Values)
        {
            view.Forms?.Step(0, state, null);
            view.Forms?.StepFeedback(0, state);
        }
    }

    public void CopyInto(WorldSnapshot snapshot)
    {
        foreach (PetView view in _active.Values)
        {
            snapshot.AddPet() = new EnemySense
            {
                Id = view.Id,
                Position = view.transform.position.ToNum(),
                Velocity = view.Velocity.ToNum()
            };
        }
    }

    public void ApplyLeaps(IReadOnlyList<PetLeapIntent> leaps)
    {
        for (int i = 0; i < leaps.Count; i++)
        {
            PetLeapIntent leap = leaps[i];
            if (_active.TryGetValue(leap.PetId, out PetView view))
            {
                view.Leap(OnFloor(leap.To.ToUnity()), leap.Seconds);
            }
        }
    }

    public void ApplyMoves(IReadOnlyList<EnemyMoveIntent> moves, float dt, RunState state = null)
    {
        for (int i = 0; i < moves.Count; i++)
        {
            EnemyMoveIntent move = moves[i];
            if (_active.TryGetValue(move.Id, out PetView view))
            {
                view.Apply(move, dt, _arenas?.Active);
            }
        }
        foreach (PetView view in _active.Values)
        {
            float? remaining = view.Forms?.LeapRemaining(state);
            view.StepLeap(dt, remaining);
            if (view.Forms?.Step(dt, state, remaining) != true)
                view.StepPresentation(dt, state);
            view.Forms?.StepFeedback(dt, state);
        }
    }

    public void Dispose()
    {
        _bound?.Dispose();
        _spawned?.Dispose();
        _despawned?.Dispose();
        _bit?.Dispose();
        _spat?.Dispose();
        _roared?.Dispose();
        _howled?.Dispose();
        _frenzied?.Dispose();
        _hurt?.Dispose();
        _heeled?.Dispose();
        _returned?.Dispose();
        _fell?.Dispose();
        _rose?.Dispose();
        _arrived?.Dispose();
        _ended?.Dispose();
        _forms?.Dispose();
        _active.Clear();
        _boars.Clear();
        _pool?.Dispose();
        _boarPool?.Dispose();
    }

    private void OnSpawned(PetSpawned evt)
    {
        if (_active.ContainsKey(evt.Id) || _active.Count == PetSystem.Capacity)
        {
            return;
        }

        Vector3 position = evt.Position.ToUnity();
        // Core places the pet beside its last player pose. ArenaPool has since moved that pose.
        if (_arenaEntryPosition.HasValue && evt.PlayerPosition.HasValue)
        {
            Vector3 entry = _arenaEntryPosition.Value;
            position += entry - evt.PlayerPosition.Value.ToUnity();
            if (_arenas.Active.HasEntry)
            {
                // The usual heel offset can reach through the south wall from the doorway.
                position.z = entry.z + Mathf.Abs(position.z - entry.z);
            }
        }

        bool boar = evt.Kind == PetKind.Boar && _boarPool != null;
        PetView view = boar ? _boarPool.Get() : _pool.Get();
        if (boar)
        {
            _boars.Add(evt.Id);
        }

        view.transform.localScale = boar ? _boarScale : evt.IsLead ? _bodyScale : _bodyScale * 0.8f;
        view.Bind(evt.Id, OnFloor(position), evt.HealthFraction, _camera, _healthFraction);
        if (evt.IsLead && evt.Kind == PetKind.Hound)
            _forms?.Bind(view);
        _active.Add(evt.Id, view);
        Spawned?.Invoke(view);
    }

    private Vector3 OnFloor(Vector3 position) => _arenas?.Active?.ConstrainPet(position) ?? position;

    private void OnDespawned(PetDespawned evt)
    {
        if (_active.Remove(evt.Id, out PetView view))
        {
            Release(evt.Id, view);
        }
    }

    private void Release(int id, PetView view)
    {
        if (_boars.Remove(id))
        {
            _boarPool.Release(view);
        }
        else
        {
            _pool.Release(view);
        }
    }

    private void SetHeeling(int petId, bool heeling)
    {
        if (_active.TryGetValue(petId, out PetView view))
        {
            view.SetHeeling(heeling);
        }
    }

    private void OnBit(PetBit evt)
    {
        if (!evt.IsLanding && _active.TryGetValue(evt.PetId, out PetView view))
        {
            view.PlayBite(evt.EnemyId);
        }
    }

    private void OnArrived(StageArrived evt)
    {
        Clear();
        if (_arenas?.Active != null && _arenas.Active.Id == evt.ArenaId)
        {
            _arenaEntryPosition = _player.Position;
        }
    }

    private void Clear()
    {
        foreach (KeyValuePair<int, PetView> pair in _active)
        {
            Release(pair.Key, pair.Value);
        }

        _active.Clear();
        _arenaEntryPosition = null;
    }
}
