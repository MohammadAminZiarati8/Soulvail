using System;
using System.Numerics;
using Soulvail.Core.Content;
using Soulvail.Core.Save;

namespace Soulvail.Core.Director;

/// <summary>The G1 appointment. Cadence is independent of the playable horizon.</summary>
public sealed class ArenaBossRules
{
    public const float WarningSeconds = 1.4f;
    public const float RestSeconds = 6f;
    public const float RecoveryFraction = .15f;
    public const int PadCount = 3;

    public static bool IsBossWave(int wave) => wave > 0 && wave % 5 == 0;

    internal static Vector3 Pad(int index) => index switch
    {
        0 => Vector3.Zero,
        1 => -6 * Vector3.UnitX,
        2 => 6 * Vector3.UnitX,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    // The greybox is convex. Inset the lock point by the same expanded body
    // radius used at admission, including on diagonal hops towards a corner.
    internal static Vector3 Landing(Vector3 target, float radius)
    {
        float limit = 18f - radius * 1.1f;
        return new Vector3(Math.Clamp(target.X, -limit, limit), 0, Math.Clamp(target.Z, -limit, limit));
    }

    internal ArenaBossRules(ContentCatalog catalog)
    {
        var native = catalog.Boss(new ContentId("boss.croaker"));
        var body = catalog.Enemy(native.EnemySpecId);
        if (body.Id != ArenaAccess.CroakerBody || body.Behaviour != EnemyBehaviourKind.Boss ||
            native.MaxSummonedBodies != 0 || body.Brood != null)
            throw new ArgumentException("Expected solo Old Croaker.");
        // Jungle authors only the opening. Enable the existing chained-hop phases
        // locally, retaining the native identity, body, beat and scaling policy.
        Solo = new BossSpec(native.Id, body.Id,
            new[] { native.Phases[0], new BossPhaseSpec(.66f), new BossPhaseSpec(.33f) },
            native.BeatSeconds, native.SpawnsCentral, native.UsesAuthoredMaxHp);
        Appointment = new ArenaArrival(1, 1, Solo.Id, ArenaRole.Boss, ArenaSector.Centre,
            false, 0, body.ThreatCost, 1);
    }

    internal BossSpec Solo { get; }
    internal ArenaArrival Appointment { get; }
}
