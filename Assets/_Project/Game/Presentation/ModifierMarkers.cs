using System;
using Soulvail.Core.Content;
using Soulvail.Game.Controls;
using Soulvail.Game.Views;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Presentation;

/// <summary>Lay out direct marks first, then recipients. Hunt pins and the thumb zones keep priority.</summary>
internal sealed class ModifierMarkers : IDisposable
{
    private readonly ModifierMarker[] _pins = new ModifierMarker[ArenaRules.BodyLimit];
    private readonly Rect[] _taken = new Rect[ArenaRules.BodyLimit * 3 + 3];
    private readonly EnemyViews _views;
    private readonly RectTransform _parent, _canvas, _safe;
    private readonly Camera _camera;
    private int _count;
    private float _scale;

    internal ModifierMarkers(EnemyViews views, RectTransform parent, RectTransform canvas, Camera camera)
    {
        (_views, _parent, _canvas, _camera) = (views, parent, canvas, camera);
        var fitter = parent.GetComponentInParent<SafeAreaFitter>(true);
        _safe = fitter ? (RectTransform)fitter.transform : parent;
        for (int i = 0; i < _pins.Length; i++)
            _pins[i] = ModifierMarker.Create(parent);
    }

    private Vector2 Project(Vector3 point)
    {
        Vector2 local = _canvas.rect.min + Vector2.Scale(_canvas.rect.size, _camera.WorldToViewportPoint(point));
        return _parent.InverseTransformPoint(_canvas.TransformPoint(local));
    }

    private void Reserve(Vector2 point, float width, float height)
    {
        Vector2 size = new Vector2(width, height) * _scale;
        _taken[_count++] = new Rect(point - size * .5f, size);
    }

    internal void Draw(HuntMarker[] hunt, Vector3 player)
    {
        if (!_views.Cues.HasPresentation)
        {
            if (_count != 0)
                foreach (var pin in _pins)
                    pin.Hide();
            _count = 0;
            return;
        }
        _count = 0;
        _scale = Mathf.Clamp(_canvas.rect.height / 720f, .65f, 2f);
        Reserve(Project(player + Vector3.up), 82, 96);
        foreach (var pin in hunt)
            if (pin && pin.EnemyId > 0)
                Reserve(pin.rectTransform.localPosition, 66, 66);
        for (int i = 0; i < _pins.Length; i++)
        {
            if (!_views.TryCue(i, out var frame, out var body))
            {
                _pins[i].Hide();
                continue;
            }
            if (frame.Style.Icon == ArenaCues.Glyph.None && frame.Style.Stacks == 0 && !frame.Recipient)
                _pins[i].Hide();
            Reserve(Project(body.Position + Vector3.up * .8f), 62, 62);
            if (body.HealthBar && body.HealthBar.SharedBar)
                Reserve(Project(body.HealthBar.BarPosition), body.HealthBar.EliteVisible ? 156 : 84, body.HealthBar.EliteVisible ? 50 : 30);
        }
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < _pins.Length; i++)
            {
                if (!_views.TryCue(i, out var frame, out var body))
                    continue;
                bool swords = frame.Style.Icon == ArenaCues.Glyph.Swords;
                bool flag = frame.Style.Icon is ArenaCues.Glyph.Pennant or ArenaCues.Glyph.Bomb;
                bool ember = frame.Style.Icon == ArenaCues.Glyph.Ember;
                int width = (frame.Style.Icon == ArenaCues.Glyph.None ? 0 : swords ? 46 : flag ? 44 : ember ? 40 : 34) +
                    (frame.Style.Stacks > 0 ? ember ? 32 : 24 : 0);
                if ((width == 0 ? 1 : 0) != pass || width == 0 && !frame.Recipient)
                    continue;
                var v = _camera.WorldToViewportPoint(body.Position);
                if (v.z <= 0 || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1)
                {
                    _pins[i].Hide();
                    continue;
                }
                var anchor = body.HealthBar ? body.HealthBar.CueAnchor : body.Position + Vector3.up * 2.1f;
                var point = Project(anchor) + Vector2.up * (39 * _scale);
                // The Bullfrog's rig rises above its ground-level bar during a leap.
                if (swords || ember || flag || frame.Recipient || frame.Style.Icon is ArenaCues.Glyph.Plus or ArenaCues.Glyph.Healing)
                    point.y = Mathf.Max(point.y, Project(body.BubbleCenter).y + (swords ? 75 : 60) * _scale);
                var size = new Vector2(width + (frame.Recipient ? 26 : 0), width == 0 ? 24 : swords ? 46 : flag ? 44 : ember ? 40 : 36) * _scale;
                Rect rect = Place(point, size);
                _pins[i].Show(frame, rect, _scale);
                rect.min -= Vector2.one * (3 * _scale);
                rect.max += Vector2.one * (3 * _scale);
                _taken[_count++] = rect;
            }
        }
    }

    private Rect Place(Vector2 point, Vector2 size)
    {
        Rect safe = _parent.rect;
        float margin = 40 * _scale;
        // Direct assignments are regular-wave only. Use the vacant boss strip below the objective.
        float top = _parent.InverseTransformPoint(_safe.TransformPoint(_safe.rect.max)).y - size.y - 84 * _scale;
        Rect best = default;
        float least = float.MaxValue;
        for (int row = 0; row <= 4; row++)
            for (int col = 0; col <= 8; col++)
            {
                int dx = (col + 1) / 2 * (col % 2 == 0 ? -1 : 1);
                int dy = (row + 1) / 2 * (row % 2 == 0 ? -1 : 1);
                float x = Mathf.Clamp(point.x + dx * (size.x * .5f + 6 * _scale) - size.x / 2,
                    safe.xMin + margin, safe.xMax - size.x - margin);
                float floor = x + size.x > safe.xMax - 345 * _scale ? 335 :
                    x < safe.xMin + 240 * _scale ? 240 : 40;
                float y = Mathf.Clamp(point.y + dy * (size.y + 5 * _scale) - size.y / 2,
                    Mathf.Min(top, safe.yMin + floor * _scale), top);
                Rect candidate = new(x, y, size.x, size.y);
                Vector2 distance = candidate.center - point;
                float cost = distance.sqrMagnitude + (distance.y < 0 ? distance.y * distance.y : 0);
                for (int j = 0; j < _count; j++)
                    if (candidate.Overlaps(_taken[j]))
                        cost += j == 0 ? 1e8f : 1e6f;
                if (cost >= least)
                    continue;
                best = candidate;
                least = cost;
                if (cost < 1)
                    return best;
            }
        return best;
    }

    internal void Retire(int id)
    {
        foreach (var pin in _pins)
            if (pin.EnemyId == id)
                pin.Hide();
    }

    public void Dispose()
    {
        foreach (var pin in _pins)
            if (pin)
                Object.Destroy(pin.gameObject);
    }
}
