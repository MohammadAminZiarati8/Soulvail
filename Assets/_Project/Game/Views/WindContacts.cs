using System;
using Soulvail.Core.Combat;
using Soulvail.Core.Events;
using Soulvail.Game.Adapters;
using UnityEngine;
using Kind = Soulvail.Game.Views.WindBursts.Kind;

namespace Soulvail.Game.Views;

/// <summary>Track actual diagonal travel, including flights retired between two rendered frames.</summary>
internal sealed class WindContacts
{
    private struct Pair
    {
        internal int Right;
        internal int Left;
        internal float Distance;
        internal Vector3 Target;
        internal bool RightArrived;
        internal bool LeftArrived;
    }

    private readonly Pair[] _pairs;
    private readonly CrescentWave[] _shots;
    private readonly EnemyViews _enemies;
    private readonly WindBursts _bursts;
    private readonly LayerMask _cover;
    private CrescentWave _right;
    private int _left;
    private int _count;

    internal WindContacts(int capacity, EnemyViews enemies, WindBursts bursts, LayerMask cover)
    {
        _pairs = new Pair[capacity];
        _shots = new CrescentWave[capacity];
        _enemies = enemies;
        _bursts = bursts;
        _cover = cover;
    }

    internal void Clear()
    {
        _count = _left = 0;
        Array.Clear(_shots, 0, _shots.Length);
    }

    internal void Release(CrescentReleased shot)
    {
        CrescentWave wave = shot.Wave;
        for (int i = 0; i < _shots.Length; i++)
        {
            if (_shots[i].ReleaseId != 0)
                continue;
            _shots[i] = wave;
            break;
        }
        if (wave.Source != CrescentSource.Crosswind)
            return;
        if (wave.Stroke == CrescentStroke.Right)
            _right = wave;
        else
            _left = wave.ReleaseId;
    }

    internal void Crosswind(CrosswindEnded cast)
    {
        if (cast.Released && _left != 0)
        {
            _pairs[_count++] = new Pair
            {
                Right = _right.ReleaseId,
                Left = _left,
                Distance = System.Numerics.Vector3.Distance(_right.Origin, cast.Target),
                Target = cast.Target.ToUnity() + Vector3.up * CrescentWaveViews.Height
            };
        }
        _left = 0;
    }

    internal void Hit(CrescentHit hit, float now, Vector3 eye)
    {
        Vector3 point = hit.Position.ToUnity() + Vector3.up * CrescentWaveViews.Height;
        if (_enemies.TryGet(hit.EnemyId, out var enemy) && enemy.Body != null)
        {
            // Project onto the near side. A slash inside the body disappears behind its hit flash.
            Vector3 extent = enemy.Body.bounds.extents;
            point = enemy.Position + Vector3.up * extent.y + eye * Mathf.Max(0.94f, extent.magnitude);
        }
        bool twin = false;
        foreach (ref readonly var shot in _shots.AsSpan())
        {
            if (shot.ReleaseId == hit.ReleaseId)
            {
                twin = shot.Source != CrescentSource.Razor && shot.Stroke is (CrescentStroke.Twin or CrescentStroke.TwinB);
                break;
            }
        }
        _bursts.Emit(twin ? Kind.Twin : Kind.Slash, point, now);
    }

    internal void End(CrescentEnded end, float now)
    {
        CrescentWave wave = end.Wave;
        foreach (ref var shot in _shots.AsSpan())
        {
            if (shot.ReleaseId == wave.ReleaseId)
                shot = default;
        }
        Check(wave, now, true);
        if (end.Reason != CrescentEnd.Cover)
            return;
        // Core reports the stopped front. Locate the solid along it for off-centre tip impacts.
        Vector3 point = wave.Position.ToUnity();
        Vector3 direction = wave.Direction.ToUnity();
        if (Physics.BoxCast(point + Vector3.up * LineOfSightSense.EyeHeight - direction * 0.1f,
            new Vector3(wave.HalfWidth, 0.001f, 0.001f), direction, out var hit,
            Quaternion.LookRotation(direction), 0.12f, _cover, QueryTriggerInteraction.Ignore) && hit.distance > 0f)
        {
            point.x = hit.point.x;
            point.z = hit.point.z;
        }
        _bursts.Emit(Kind.Wall, point + Vector3.up * CrescentWaveViews.Height, now);
    }

    internal void Check(in CrescentWave wave, float now, bool ended = false)
    {
        if (wave.Source != CrescentSource.Crosswind)
            return;
        for (int i = 0; i < _count; i++)
        {
            ref Pair pair = ref _pairs[i];
            if (wave.ReleaseId != pair.Right && wave.ReleaseId != pair.Left)
                continue;
            if (wave.Travelled >= pair.Distance)
            {
                if (wave.ReleaseId == pair.Right)
                    pair.RightArrived = true;
                else
                    pair.LeftArrived = true;
                if (!pair.RightArrived || !pair.LeftArrived)
                    return;
                _bursts.Emit(Kind.Crossing, pair.Target, now);
            }
            else if (!ended)
                return;
            _pairs[i] = _pairs[--_count];
            return;
        }
    }
}
