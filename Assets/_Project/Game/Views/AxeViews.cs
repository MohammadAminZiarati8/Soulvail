using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using UnityEngine;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>Rents a visual body for each core axe and draws its latest simulated position.</summary>
public sealed class AxeViews : ILateTickable, IDisposable
{
    public delegate ReadOnlySpan<Axe> ReadFlight();

    private readonly GameObject _root;
    private readonly AxeView[] _views = new AxeView[AxeSystem.Capacity];
    private readonly ReadFlight _readFlight;
    private readonly Func<HurlFlight> _readHurl;
    private readonly HurlView _hurl;
    private readonly IDisposable[] _subscriptions;
    private bool _awaitLaunch;
    private PathLook _look;

    public AxeViews(DomainEventHub hub, AxeView prefab, Transform parent, ReadFlight readFlight,
        Func<HurlFlight> readHurl = null)
    {
        _readFlight = readFlight;
        _root = new GameObject("Axes (pooled)");
        _root.SetActive(false);
        _root.transform.SetParent(parent, false);
        for (int i = 0; i < _views.Length; i++)
        {
            AxeView view = Object.Instantiate(prefab, _root.transform);
            view.gameObject.SetActive(false);
            view.Prepare();
            _views[i] = view;
        }

        _readHurl = readHurl;
        if (readHurl != null)
        {
            var body = new GameObject("Hurl");
            body.SetActive(false);
            body.transform.SetParent(_root.transform, false);
            _hurl = body.AddComponent<HurlView>();
            _hurl.Prepare(prefab);
        }
        _root.SetActive(true);
        _subscriptions = new[]
        {
            hub.Subscribe<AxeThrown>(OnThrown),
            hub.Subscribe<AxeTurned>(evt => Find(evt.Id)?.Turn()),
            hub.Subscribe<AxeCaught>(evt => Find(evt.Id)?.Hide()),
            hub.Subscribe<StageCleared>(_ => Clear()),
            hub.Subscribe<StageTransitionStarted>(_ => Clear()),
            hub.Subscribe<ArenaWorldRetired>(_ => Clear()),
            hub.Subscribe<StageArrived>(_ => Clear()),
            hub.Subscribe<PlayerDied>(_ => Clear()),
            hub.Subscribe<RunEnded>(_ => Clear()),
            hub.Subscribe<HurlPhaseChanged>(OnHurlPhase),
            hub.Subscribe<HurlPulsed>(_ =>
            {
                if (!_awaitLaunch && _hurl != null)
                {
                    _hurl.Pulse();
                }
            }),
        };
    }

    public void LateTick() => Draw(Time.timeScale == 0f ? 0f : Time.deltaTime);

    public void Apply(PathLook look)
    {
        _look = look;
        if (_hurl != null)
        {
            _hurl.Apply(look);
        }
        foreach (AxeView view in _views)
        {
            if (view != null && view.Id != 0)
            {
                view.Apply(look);
            }
        }
    }

    public void Draw(float dt)
    {
        if (_root == null)
        {
            return;
        }
        if (_hurl != null && !_awaitLaunch)
        {
            HurlFlight hurl = _readHurl();
            // A missing session can also end a visible flight without a phase event.
            _awaitLaunch = hurl.Phase == HurlPhase.Idle && _hurl.gameObject.activeSelf;
            _hurl.Draw(hurl, dt);
        }
        ReadOnlySpan<Axe> flight = _readFlight();
        foreach (AxeView view in _views)
        {
            if (view.Id == 0)
            {
                continue;
            }

            bool found = false;
            foreach (ref readonly Axe axe in flight)
            {
                if (axe.Id == view.Id)
                {
                    view.Draw(axe.Position.ToUnity(), dt, axe.Pass == AxePass.Hover);
                    found = true;
                    break;
                }
            }

            // Core also clears flight on stage clear, which need not publish individual catches.
            if (!found)
            {
                view.Hide();
            }
        }
    }

    private void OnThrown(AxeThrown evt) => Find(0)?.Show(evt.Id, evt.From.ToUnity(), evt.IsHeavy, _look);

    private void OnHurlPhase(HurlPhaseChanged evt)
    {
        if (_hurl != null && evt.Flight.Phase is HurlPhase.Idle or HurlPhase.Outbound)
        {
            // Outbound is the only fresh launch, even if a catch and recast share one frame.
            _hurl.Hide();
            _awaitLaunch = evt.Flight.Phase == HurlPhase.Idle;
        }
    }

    private AxeView Find(int id)
    {
        foreach (AxeView view in _views)
        {
            if (view.Id == id)
            {
                return view;
            }
        }

        return null;
    }

    private void Clear()
    {
        // Stage events may arrive before the session has discarded the old flight.
        _awaitLaunch = true;
        if (_hurl != null)
        {
            _hurl.Hide();
        }
        foreach (AxeView view in _views)
        {
            if (view != null && view.Id != 0)
            {
                view.Hide();
            }
        }
    }

    public void Dispose()
    {
        foreach (IDisposable subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        if (_root != null)
        {
            Clear();
            _look = null;
            if (Application.isPlaying)
            {
                Object.Destroy(_root);
            }
            else
            {
                Object.DestroyImmediate(_root);
            }
        }
    }
}
