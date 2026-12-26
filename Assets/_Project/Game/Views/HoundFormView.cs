using System;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Views;

/// <summary>One set of skins per run. Only the visible skin joins the lead's hierarchy.</summary>
internal sealed class HoundFormView : IDisposable
{
    private readonly Transform _storage;
    private readonly Animator[] _models = new Animator[3];
    private readonly HoundFormDefinition.Form[] _forms;
    private readonly IDisposable _changed;
    private readonly IDisposable _entry;
    private PetView _lead;
    private Animator _original;
    private int _visible;
    private int _target;
    private string _clip;
    private float _elapsed;
    private float? _landAt;
    private bool _bond;
    private readonly BondFeedback _feedback;
    internal BeastRideView Ride { get; }

    internal void BindRider(BeastmasterAnimatorView owner) => Ride?.Bind(owner);

    internal static HoundFormView Prewarm(HoundFormDefinition definition, Transform parent, DomainEventHub hub,
        PlayerView player, LineRenderer stroke = null)
    {
        if (!definition.TryResolve(new ContentId("hound.wild"), out var wild)
            || !definition.TryResolve(new ContentId("hound.dire"), out var dire)
            || !definition.TryResolve(new ContentId("hound.fenrir"), out var fenrir))
            return null;

        var forms = new[] { wild, dire, fenrir };
        foreach (var form in forms)
        {
            if (form.Prefab == null || form.Prefab.runtimeAnimatorController == null || form.Prefab.avatar == null
                || form.WalkSpeed <= 0f || form.TrotSpeed <= 0f || form.RunSpeed <= 0f)
                return null;
        }
        return new HoundFormView(forms, parent, hub, player, definition.RiderPrefab, stroke);
    }

    private HoundFormView(HoundFormDefinition.Form[] forms, Transform parent, DomainEventHub hub,
        PlayerView player, Animator rider, LineRenderer stroke)
    {
        _forms = forms;
        if (stroke != null)
            _feedback = new BondFeedback(hub, stroke, parent, player);
        _storage = parent;
        for (int i = 0; i < forms.Length; ++i)
        {
            _models[i] = Object.Instantiate(forms[i].Prefab, parent, false);
            _models[i].gameObject.SetActive(false);
        }
        if (player != null && rider != null && rider.runtimeAnimatorController != null)
        {
            Transform tack = _models[2].transform.Find(forms[2].Saddle + "/Tack");
            if (tack != null)
                Ride = new BeastRideView(player, rider, _models[2], tack.gameObject, parent, hub);
        }
        _changed = hub.Subscribe<HoundFormChanged>(Change);
        _entry = hub.Subscribe<ApexEntry>(e =>
        {
            if (_lead != null && _lead.Id == e.PetId)
                _landAt = e.LandAt;
        });
    }

    internal void Bind(PetView lead)
    {
        Release();
        _lead = lead;
        _original = lead.Model;
        lead.Forms = this;
        Ride?.SetLead(lead);
        _feedback?.Bind(lead);
    }

    private static int Index(ContentId id) => id.Value switch
    {
        "hound.wild" => 0,
        "hound.dire" => 1,
        "hound.fenrir" => 2,
        _ => -1
    };

    private void Change(HoundFormChanged change)
    {
        if (_lead == null || change.PetId != _lead.Id)
            return;

        int next = Index(change.FormId);
        if (next < 0 || _bond && next == _target)
            return;

        if (change.ExitReason is ApexExitReason.Fallen or ApexExitReason.RunEnded or ApexExitReason.Stage)
            _feedback?.Clear();
        else if (next != _target)
            _feedback?.Transforming();
        _bond = true;
        _target = next;
        _elapsed = 0f;
        _clip = (_visible, next) switch
        {
            (0, 1) => "WildToDire",
            (0, 2) => "WildToFenrir",
            (1, 2) => "DireToFenrir",
            (2, 0) => "FenrirToWild",
            (2, 1) => "FenrirToDire",
            _ => null
        };
        if (change.ExitReason is ApexExitReason.Fallen or ApexExitReason.RunEnded or ApexExitReason.Stage)
            Interrupt();
    }

    internal float? LeapRemaining(RunState state) => _landAt - state?.Time;

    internal bool Step(float dt, RunState state, float? remaining)
    {
        if (state != null)
        {
            int read = Index(state.ReadPetPose(_lead.Id).Bond.FormId);
            // Restore and late binding do not replay an old transformation.
            if (read >= 0 && (read != _target || !_bond && state.PathId.Value == "path.soul-bond"))
            {
                _bond = true;
                _target = read;
                Interrupt();
            }
        }

        if (!_bond)
            return false;
        if (Ride != null && _target == 2 && !_lead.FallenOrLeaping && Ride.IsMounted(state))
        {
            Interrupt();
            Ride.Step(dt, state?.IsRideDashing == true);
            return true;
        }
        Ride?.Detach();
        if (_clip == null)
        {
            Show(_target);
            return false;
        }
        bool leap = remaining.HasValue;
        if (leap)
        {
            if (remaining <= 0f)
            {
                Interrupt();
                return false;
            }
            _elapsed = Mathf.Max(0f, 0.35f - remaining.Value);
        }
        else
            _elapsed += dt;

        // Transform.json uses one-based frame numbers. Both halves sample the same clip time.
        float frame = _elapsed * 60f;
        Show(frame >= (leap ? 10f : 14f) ? _target : _visible);
        if (!leap && frame >= 28f)
        {
            _clip = null;
            _lead.Model.SetFloat("Rate", 1f);
            _lead.Model.Play("Idle", 0, 0f);
            return false;
        }
        string pose = leap ? (_clip == "WildToFenrir" ? "WildToFenrirLeap" : "DireToFenrirLeap") : _clip;
        Animator model = _lead.Model;
        model.SetFloat("Rate", 0f);
        model.Play(pose, 0, frame / (leap ? 43f : 28f));
        return true;
    }

    internal void RestoreFeedback(ArenaPetBound opening) => _feedback?.Restore(opening);

    internal void StepFeedback(float dt, RunState state) =>
        _feedback?.Step(dt, _bond, state?.IsRideDashing == true);

    internal void Interrupt()
    {
        _clip = null;
        _landAt = null;
        if (_bond)
            Show(_target);
    }

    private void Show(int index)
    {
        // RunEnded may interrupt a transition inside RunScope.OnDestroy. Unity
        // has already disabled the hierarchy and rejects reparenting there.
        if (_storage == null || !_storage.gameObject.activeInHierarchy || !_lead.gameObject.activeInHierarchy)
            return;

        Animator model = _models[index];
        if (_lead.Model == model)
            return;

        Animator previous = _lead.Model;
        model.transform.SetParent(_lead.transform, false);
        _lead.SwitchModel(model, _forms[index], index == 2 ? 0.82f : index == 1 ? 0.45f : 0f);
        if (previous != _original)
            previous.transform.SetParent(_storage, false);
        _visible = index;
    }

    internal void Release()
    {
        _feedback?.Bind(null);
        Ride?.SetLead(null);
        if (_lead != null)
        {
            _lead.Forms = null;
            // A scene unload can publish RunEnded from the scope's OnDestroy. Unity has
            // already disabled the hierarchy and rejects parenting to that dying scope.
            if (_lead.Model != _original && _original != null && _lead.gameObject.activeInHierarchy)
            {
                Animator previous = _lead.Model;
                _lead.SwitchModel(_original, default, 0f);
                previous.transform.SetParent(_storage, false);
            }
        }
        _lead = null;
        _original = null;
        _visible = _target = 0;
        _landAt = null;
        _clip = null;
        _bond = false;
    }

    public void Dispose()
    {
        _changed.Dispose();
        _entry.Dispose();
        Release();
        Ride?.Dispose();
        _feedback?.Dispose();
        foreach (Animator model in _models)
        {
            if (model == null)
                continue;
            if (Application.isPlaying)
                Object.Destroy(model.gameObject);
            else
                Object.DestroyImmediate(model.gameObject);
        }
    }
}
