using System.Numerics;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Events;

public enum BladeGesture { Fan, Summon, Cuts }

public readonly struct BladeCut
{
    public readonly int Index;
    public readonly bool Finisher;
    public readonly int EnemyId;
    public readonly Vector3 Position;
    public readonly Vector3 Direction;
    public readonly DamageResult Damage;

    public BladeCut(int index, bool finisher, int enemyId, Vector3 position, Vector3 direction, DamageResult damage) =>
        (Index, Finisher, EnemyId, Position, Direction, Damage) = (index, finisher, enemyId, position, direction, damage);
}

public readonly struct BladeCastStarted
{
    public readonly BladeGesture Gesture;
    public readonly float Duration;
    public readonly int Count;
    public readonly Vector3 Target;
    public readonly float StepRadians;
    public readonly float Radius;

    public BladeCastStarted(BladeGesture gesture, float duration, int count, Vector3 target, float stepRadians, float radius) =>
        (Gesture, Duration, Count, Target, StepRadians, Radius) = (gesture, duration, count, target, stepRadians, radius);
}

public readonly struct BladeCastEnded
{
    public readonly BladeGesture Gesture;
    public readonly bool Released;
    public BladeCastEnded(BladeGesture gesture, bool released) => (Gesture, Released) = (gesture, released);
}

public readonly struct OrbitHit
{
    public readonly int Blade;
    public readonly int EnemyId;
    public readonly Vector3 Position;
    public readonly DamageResult Damage;
    public OrbitHit(int blade, int enemyId, Vector3 position, DamageResult damage) =>
        (Blade, EnemyId, Position, Damage) = (blade, enemyId, position, damage);
}

public readonly struct OrbitEnded { }

public readonly struct CrosswindStarted
{
    public readonly Vector3 Target;
    public readonly float Duration;
    public CrosswindStarted(Vector3 target, float duration) => (Target, Duration) = (target, duration);
}

public readonly struct CrosswindEnded
{
    public readonly bool Released;
    public readonly Vector3 Target;
    public CrosswindEnded(bool released, Vector3 target) => (Released, Target) = (released, target);
}

public readonly struct WindGlideStarted
{
    public readonly Vector2 Direction;
    public WindGlideStarted(Vector2 direction) => Direction = direction;
}

public readonly struct WindGlideProtectionEnded { }

public readonly struct WindGlideLanded { }

public readonly struct WindBarrierGranted
{
    public readonly float Amount;
    public readonly float Seconds;
    public WindBarrierGranted(float amount, float seconds) => (Amount, Seconds) = (amount, seconds);
}

public readonly struct WindBarrierHit
{
    public readonly float Absorbed;
    public readonly float Remaining;
    public readonly Vector3? TowardSource;
    public bool Broke => Remaining == 0f;
    public bool Subdued => !TowardSource.HasValue;

    public WindBarrierHit(float absorbed, float remaining, Vector3? towardSource) =>
        (Absorbed, Remaining, TowardSource) = (absorbed, remaining, towardSource);
}

public readonly struct WindBarrierExpired { }

public readonly struct GrandFinaleStarted
{
    public readonly FinaleRing Ring;
    public GrandFinaleStarted(in FinaleRing ring) => Ring = ring;
}

public readonly struct GrandFinaleHit
{
    public readonly int ReleaseId;
    public readonly int EnemyId;
    public readonly Vector3 Position;
    public readonly DamageResult Damage;
    public GrandFinaleHit(int releaseId, int enemyId, Vector3 position, DamageResult damage) =>
        (ReleaseId, EnemyId, Position, Damage) = (releaseId, enemyId, position, damage);
}

public readonly struct GrandFinaleEnded
{
    public readonly int ReleaseId;
    public GrandFinaleEnded(int releaseId) => ReleaseId = releaseId;
}

public readonly struct FlowGained
{
    public readonly int ReleaseId;
    public readonly int Points;
    public FlowGained(int releaseId, int points) => (ReleaseId, Points) = (releaseId, points);
}

public readonly struct TranceStarted
{
    public readonly int Shots;
    // Replace the current draw with Twin A at its existing playback position. No second swing starts.
    public readonly CrescentStroke? ReplacementStroke;
    public TranceStarted(int shots, CrescentStroke? replacementStroke) =>
        (Shots, ReplacementStroke) = (shots, replacementStroke);
}

public readonly struct TranceEnded
{
    public readonly int ReleaseId;
    public TranceEnded(int releaseId) => ReleaseId = releaseId;
}

public readonly struct CrescentStarted
{
    public readonly CrescentStroke Stroke;
    public readonly Vector3 Facing;
    public readonly float DrawSeconds;
    public readonly float SwingSeconds;

    public CrescentStarted(CrescentStroke stroke, Vector3 facing, float drawSeconds, float swingSeconds)
    {
        Stroke = stroke;
        Facing = facing;
        DrawSeconds = drawSeconds;
        SwingSeconds = swingSeconds;
    }
}

public readonly struct CrescentReleased
{
    public readonly CrescentWave Wave;
    public CrescentReleased(in CrescentWave wave) => Wave = wave;
}

public readonly struct CrescentHit
{
    public readonly int ReleaseId;
    public readonly CrescentSource Source;
    public readonly int EnemyId;
    public readonly Vector3 Position;
    public readonly DamageResult Damage;
    public readonly bool FirstHit;

    public CrescentHit(int releaseId, CrescentSource source, int enemyId, Vector3 position, DamageResult damage, bool firstHit)
    {
        ReleaseId = releaseId;
        Source = source;
        EnemyId = enemyId;
        Position = position;
        Damage = damage;
        FirstHit = firstHit;
    }
}

public enum CrescentEnd { Range, Cover, HitLimit }

public readonly struct CrescentEnded
{
    public readonly CrescentWave Wave;
    public readonly CrescentEnd Reason;

    public CrescentEnded(in CrescentWave wave, CrescentEnd reason)
    {
        Wave = wave;
        Reason = reason;
    }
}
