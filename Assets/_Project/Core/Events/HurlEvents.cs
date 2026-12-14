using Soulvail.Core.Combat;

namespace Soulvail.Core.Events;

/// <summary>Outbound on launch, then spin at actual contact, return, and idle on catch or interruption.</summary>
public readonly struct HurlPhaseChanged
{
    public readonly HurlFlight Flight;

    public HurlPhaseChanged(HurlFlight flight) => Flight = flight;
}

public readonly struct HurlPulsed
{
    public readonly HurlFlight Flight;
    public readonly int Number;

    public HurlPulsed(HurlFlight flight, int number)
    {
        Flight = flight;
        Number = number;
    }
}

public readonly struct HurlHit
{
    public readonly int EnemyId;
    public readonly HurlPhase Phase;
    public readonly float Amount;

    public HurlHit(int enemyId, HurlPhase phase, float amount)
    {
        EnemyId = enemyId;
        Phase = phase;
        Amount = amount;
    }
}
