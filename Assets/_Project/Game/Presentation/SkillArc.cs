using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using UnityEngine;
using VContainer;

namespace Soulvail.Game.Presentation
{
    /// <summary>Minimal skill HUD: ordered actives beside the roll and untappable corner passives.</summary>
    public sealed class SkillArc : MonoBehaviour
    {
        [SerializeField] private SkillArcButton _template;
        [SerializeField] private RectTransform _roll;
        [SerializeField] private bool _leftHanded;
        private readonly List<SkillArcButton> _actives = new List<SkillArcButton>();
        private readonly List<SkillArcButton> _passives = new List<SkillArcButton>();
        private readonly List<SkillArcButton> _pool = new();
        private readonly Dictionary<ContentId, string> _levels = new Dictionary<ContentId, string>();
        private IRunSession _session;
        private ContentCatalog _catalog;
        private SkillIconBook _icons;
        private CharacterLookBook _looks;
        private SkillArcInput _input;
        private ILocalizer _localizer;
        private RunState _run;
        private ContentId _path;
        private ContentId _volley;
        private Canvas _canvas;
        private RectTransform _area;
        private RectTransform _stick;
        private Vector2 _size;
        private float _unitsPerDp;
        private bool _mirrored;
        private int _takenCount;
        private int _level;
        private RideControl _ride;
        private ContentId _pounce;
        private bool _showRide;

        internal ArenaHudAtlas Atlas { get; set; }
        public IReadOnlyList<SkillArcButton> Actives => _actives;
        public IReadOnlyList<SkillArcButton> Passives => _passives;

        [Inject]
        public void Construct(IRunSession session, ContentCatalog catalog, SkillIconBook icons,
            CharacterLookBook looks, SkillArcInput input, ILocalizer localizer)
        {
            _session = session;
            _catalog = catalog;
            _icons = icons;
            _looks = looks;
            _input = input;
            _localizer = localizer;
            _area = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            _stick = _canvas?.GetComponentInChildren<FloatingStick>(true)?.transform as RectTransform;
            _run = null;
            Refresh();
        }

        // SkillButton also places itself in Start. Reconcile its initial position on the first frame.
        private void Start() => _unitsPerDp = 0f;
        private void Update() => Refresh();
        private void OnDisable() => CancelGestures();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                CancelGestures();
        }

        private void CancelGestures()
        {
            _ride?.CancelPress();
            _input?.Clear();
            foreach (var button in _actives)
                button.CancelPress();
        }

        public void Refresh()
        {
            RunState state = _session?.State;
            if (state is null || _template == null || !_session.IsRunning || !isActiveAndEnabled)
            {
                CancelGestures();
                if (_ride != null)
                    _ride.gameObject.SetActive(false);
                return;
            }

            if (!_input.CanInteract)
                CancelGestures();

            if (_run != state || _path != state.PathId)
            {
                Rebuild(state);
            }

            if (state.ApexRemaining > 0f && _ride == null)
                _ride = RideControl.Create(transform, _template, _input, _localizer);
            if (_ride != null)
            {
                bool show = state.ApexRemaining > 0f;
                if (_showRide != show)
                    _unitsPerDp = 0f;
                _showRide = show;
                _ride.gameObject.SetActive(show);
                if (show)
                    _ride.Draw(state);
            }

            float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            Vector2 size = _area.rect.size;
            float units = HudLayout.SkillPixelsPerDp(Screen.dpi, size * scale) / scale;
            if (size != _size || units != _unitsPerDp || _mirrored != _leftHanded)
                Layout(size, units);

            for (int i = 0; i < _actives.Count; i++)
            {
                Draw(_actives[i], state);
                _actives[i].StepHold(Time.unscaledTime);
            }

            if (_takenCount != state.TakenNodeCount || _level != state.Level)
            {
                _takenCount = state.TakenNodeCount;
                _level = state.Level;
                foreach (var button in _passives)
                    Draw(button, state);
            }
        }

        private void Rebuild(RunState state)
        {
            _unitsPerDp = 0f;
            _takenCount = -1;
            if (_run != state)
            {
                CancelGestures();
                _run = state;
                BindBase(state);
            }

            // A path is chosen once per run. Append its roots without replacing base buttons.
            _path = state.PathId;
            if (_path != default && _catalog.TryGetPath(_path, out PathSpec path))
            {
                foreach (PathSkillSpec skill in path.Skills)
                    AddRoot(_catalog.Skill(skill.Ranks.Tier(1)[0]), skill.UnlockLevel);
            }
        }

        private void BindBase(RunState state)
        {
            foreach (var button in _pool)
                button.gameObject.SetActive(false);
            _actives.Clear();
            _passives.Clear();
            _levels.Clear();
            _pounce = default;
            _volley = _looks.For(state.CharacterId).VolleyNode;
            if (_catalog.TryGetTreeFor(state.CharacterId, out SkillTreeSpec tree))
            {
                // Reserve the inactive path templates at run start, before a mid-wave choice.
                int roots = tree.HasRankedRoots() ? tree.Branches.Count : tree.NodeCount;
                while (_pool.Count < roots + PathSpec.MaxSkills)
                    _pool.Add(Instantiate(_template, transform));

                // Volley is authored as a shot-driven passive, but occupies the first active circle.
                if (_volley != default)
                {
                    Add(_catalog.Skill(_volley), 1, true);
                }

                foreach (SkillBranchSpec branch in tree.Branches)
                {
                    int tiers = tree.HasRankedRoots() ? 1 : branch.TierCount;
                    for (int tier = 1; tier <= tiers; tier++)
                    {
                        foreach (ContentId id in branch.Tier(tier))
                        {
                            AddRoot(_catalog.Skill(id), 1);
                        }
                    }
                }
            }
        }

        private void AddRoot(SkillSpec spec, int level)
        {
            if (spec.Id != _volley && (spec.Kind == SkillKind.Active || spec.Kind == SkillKind.Passive))
            {
                Add(spec, level, spec.Kind == SkillKind.Active);
            }
        }

        private void Add(SkillSpec spec, int level, bool active)
        {
            if (_levels.ContainsKey(spec.Id) || (active && _actives.Count == HudLayout.MaxArcSkills))
            {
                return;
            }

            if (spec.Active != null)
                foreach (var effect in spec.Active.OnCast)
                    if (effect is Core.Effects.Pounce)
                        _pounce = spec.Id;

            SkillArcButton button = _pool[_levels.Count];
            button.name = spec.Id.Value;
            button.Bind(spec.Id, _input, active, _icons.For(spec.Id), _icons.TintFor(spec.Id));
            if (Atlas)
                Atlas.Apply(button.transform);
            button.gameObject.SetActive(true);
            (active ? _actives : _passives).Add(button);
            _levels[spec.Id] = _localizer.Format(new LocKey("ui.tree.unlocks-at"), level);
        }

        private void Draw(SkillArcButton button, RunState state)
        {
            bool taken = false;
            for (int i = 0; i < state.TakenNodeIds.Count; i++)
            {
                if (state.TakenNodeIds[i] == button.Id)
                {
                    taken = true;
                    break;
                }
            }

            int index = -1;
            for (int i = 0; i < state.OwnedActiveCount; i++)
            {
                if (state.SkillIdAt(i) == button.Id)
                {
                    index = i;
                    break;
                }
            }

            bool volley = button.Id == _volley;
            float fraction = index >= 0 ? state.SkillCooldownFraction(index) : 0f;
            float seconds = index >= 0 ? state.SkillCooldownSeconds(index) * fraction : 0f;
            bool ready = volley ? state.IsVolleyReady : index >= 0 && state.IsSkillReady(index);
            bool blocked = button.Id == _pounce && state.RidePhase == Core.Ai.RidePhase.Mounted;
            bool auto = taken && (volley || index >= 0) && state.IsAutoCast(button.Id);
            button.Draw(taken, state.UnlockLevelOf(button.Id), state.Level, fraction, seconds,
                ready && !blocked, auto, _levels[button.Id], _icons.TintFor(button.Id),
                volley ? state.VolleyShotsTowardNext : 0, volley ? state.VolleyEvery : 0, state.Time, blocked);
        }

        private void Layout(Vector2 size, float units)
        {
            _size = size;
            _unitsPerDp = units;
            _mirrored = _leftHanded;
            var corner = new HudLayout.SkillCorner(size / units, _actives.Count, _showRide);
            if (_showRide)
            {
                var rect = (RectTransform)_ride.transform;
                Place(rect, corner.Ride);
                rect.localScale = Vector3.one * (corner.ActiveSize * units / rect.sizeDelta.x);
            }
            for (int i = 0; i < _actives.Count; i++)
                PlaceCircle(_actives[i].Rect, corner.ArcCentreDp(i), corner.ActiveSize);
            for (int i = 0; i < _passives.Count; i++)
                PlaceCircle(_passives[i].Rect, corner.PassiveCentreDp(i), corner.PassiveSize);

            if (_roll != null)
            {
                Place(_roll, corner.Roll);
                _roll.sizeDelta = Vector2.one * (corner.RollSize * units);
            }
            if (_stick != null && size.x > size.y)
            {
                _stick.anchorMin = new Vector2(_mirrored ? 1f - HudLayout.StickWidthFraction : 0f, 0f);
                _stick.anchorMax = new Vector2(_mirrored ? 1f : HudLayout.StickWidthFraction, 1f);
            }
        }

        private void PlaceCircle(RectTransform rect, Vector2 positionDp, float sizeDp)
        {
            Place(rect, positionDp);
            // Scale the entire authored circle, including the backing, sweep and TMP children.
            rect.localScale = Vector3.one * (sizeDp * _unitsPerDp / rect.sizeDelta.x);
        }

        private void Place(RectTransform rect, Vector2 positionDp)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(_mirrored ? 0f : 1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(_mirrored ? -positionDp.x : positionDp.x, positionDp.y) * _unitsPerDp;
        }
    }
}
