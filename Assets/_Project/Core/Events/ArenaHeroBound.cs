using System.Numerics;

namespace Soulvail.Core.Events;

/// <summary>Presentation only, after stage cleanup and before admission. No cast or damage events.</summary>
public readonly struct ArenaHeroBound
{
    public readonly float BondBarrier, WindSeconds, WindAge;
    public readonly bool Hawk, Volley, StormRun;
    public readonly WhirlingAxesChanged Whirl;
    public readonly float ChargePhase;
    public readonly Vector2 Direction;

    internal ArenaHeroBound(float bondBarrier, float windSeconds, float windAge, bool hawk, Vector2 direction,
        float chargePhase, bool volley, bool stormRun, WhirlingAxesChanged whirl)
    {
        BondBarrier = bondBarrier;
        WindSeconds = windSeconds;
        WindAge = windAge;
        Hawk = hawk;
        Volley = volley;
        StormRun = stormRun;
        ChargePhase = chargePhase;
        Whirl = whirl;
        Direction = direction;
    }
}

/// <summary>Bind the standing body and optional lure without publishing a new spawn.</summary>
public readonly struct ArenaShadeBound
{
    public readonly ShadeAppeared Body;
    public readonly DecoySpawned? Lure;

    internal ArenaShadeBound(ShadeAppeared body, DecoySpawned? lure) => (Body, Lure) = (body, lure);
}

public readonly struct ArenaPetBound
{
    public readonly PetSpawned Body;
    public int Id => Body.Id;
    public Vector3 Position => Body.Position;
    public readonly Vector3 Landing, From;
    public readonly bool Fallen, Healing;
    public readonly bool Mounted;
    public readonly float Stand;
    public readonly float Rescue, Frenzy, Leap, Elapsed;

    internal ArenaPetBound(PetSpawned body, bool fallen, float rescue, bool healing,
        float frenzy, float leap, Vector3 landing, Vector3 from, float elapsed, bool mounted, float stand)
    {
        Body = body;
        Fallen = fallen;
        Rescue = rescue;
        Healing = healing;
        Frenzy = frenzy;
        Leap = leap;
        Landing = landing;
        From = from;
        Elapsed = elapsed;
        Mounted = mounted;
        Stand = stand;
    }
}
