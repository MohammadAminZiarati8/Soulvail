namespace Soulvail.Core.Events;

/// <summary>One resolved contact. Ordinal starts at one, even when a frame drains several contacts.</summary>
public readonly struct MaulHit
{
    public readonly int PetId;
    public readonly int EnemyId;
    public readonly int Ordinal;
    public readonly int Count;
    public readonly float DueAt;
    public readonly float Damage;
    public readonly float Applied;

    public MaulHit(int petId, int enemyId, int ordinal, int count, float dueAt, float damage, float applied)
    {
        PetId = petId;
        EnemyId = enemyId;
        Ordinal = ordinal;
        Count = count;
        DueAt = dueAt;
        Damage = damage;
        Applied = applied;
    }
}
