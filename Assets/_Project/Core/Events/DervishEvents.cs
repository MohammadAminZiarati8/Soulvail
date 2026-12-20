using System.Numerics;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Events;

public readonly struct WindGlideStarted
{
    public readonly Vector2 Direction;
    public WindGlideStarted(Vector2 direction) => Direction = direction;
}

public readonly struct WindGlideProtectionEnded { }

public readonly struct WindGlideLanded { }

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
    public readonly int EnemyId;
    public readonly Vector3 Position;
    public readonly DamageResult Damage;
    public readonly bool FirstHit;

    public CrescentHit(int releaseId, int enemyId, Vector3 position, DamageResult damage, bool firstHit)
    {
        ReleaseId = releaseId;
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
