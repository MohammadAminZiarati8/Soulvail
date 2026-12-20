using System.Numerics;

namespace Soulvail.Core.Run;

/// <summary>
/// What core wants the body to do with the player this tick: move at this velocity, face this
/// way. The first of the intents AR §4.1 sends out every frame — core writes it to
/// <c>IIntentSink</c> and never touches a transform itself. See ADR-0003.
/// </summary>
/// <remarks>
/// <para>
/// Immutable, and the constructor neither normalises nor validates. Core has already decided
/// both vectors by the time it builds one; re-deriving <see cref="Facing"/> here would put the
/// same computation in two places, and the copy nobody is watching is the one that goes wrong.
/// The invariants below are core's to keep — this type only carries them.
/// </para>
/// <para>
/// A <c>readonly struct</c>, taken by <c>in</c> at the port, so crossing the boundary costs no
/// copy and no box. It crosses 60 times a second.
/// </para>
/// </remarks>
public readonly struct PlayerMoveIntent
{
    /// <summary>Desired velocity in world units per second, on the ground plane (<c>Y == 0</c>).</summary>
    public readonly Vector3 Velocity;

    /// <summary>
    /// Desired facing, a unit vector on the ground plane (<c>Y == 0</c>).
    /// </summary>
    /// <remarks>
    /// Carried separately rather than derived from <see cref="Velocity"/>, because the player
    /// keeps facing a target while strafing away from it or standing still — which is the whole
    /// point of auto-aim.
    /// </remarks>
    public readonly Vector3 Facing;

    /// <summary>Only this interval of the step can pass through enemies. Walking fills the rest.</summary>
    public readonly float GlideOffset;
    public readonly float GlideSeconds;
    public readonly Vector3 GlideVelocity;
    public readonly Vector3 WalkVelocity;

    public PlayerMoveIntent(Vector3 velocity, Vector3 facing)
        : this(velocity, facing, velocity, default, 0f, 0f) { }

    public PlayerMoveIntent(Vector3 velocity, Vector3 facing, Vector3 walkVelocity,
        Vector3 glideVelocity, float glideOffset, float glideSeconds)
    {
        Velocity = velocity;
        Facing = facing;
        WalkVelocity = walkVelocity;
        GlideVelocity = glideVelocity;
        GlideOffset = glideOffset;
        GlideSeconds = glideSeconds;
    }
}
