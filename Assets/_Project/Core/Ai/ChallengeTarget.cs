using System.Numerics;
using Soulvail.Core.Combat;

namespace Soulvail.Core.Ai;

/// <summary>A committed attack owns one receiver even when perception changes in mid-flight.</summary>
internal readonly struct ChallengeTarget
{
    internal readonly int PetId;
    internal readonly bool Decoy;

    internal ChallengeTarget(EnemyBlackboard board)
    {
        PetId = board.QuarryPetId;
        Decoy = board.QuarryIsADecoy;
    }

    internal bool IsPet => PetId != 0;

    internal bool TryPet(PetSystem pets, out Vector3 position)
    {
        if (pets != null)
        {
            foreach (PetAgent pet in pets.Pets)
            {
                if (pet.Id == PetId && pet.State != PetState.Fallen)
                {
                    position = pet.Position;
                    return true;
                }
            }
        }

        position = default;
        return false;
    }

    internal bool TryPosition(EnemyBlackboard board, PetSystem pets, out Vector3 position)
    {
        if (IsPet)
        {
            return TryPet(pets, out position);
        }
        position = board.QuarryIsAPet ? board.HeroPosition : board.PlayerPosition;
        return !Decoy && !board.QuarryIsADecoy;
    }

    internal bool HitPetLane(PetSystem pets, Vector3 origin, Vector2 direction, float length, float halfWidth,
        float damage, float now, int enemyId)
    {
        if (!TryPet(pets, out Vector3 position) || !LaneSystem.Contains(origin, direction, length, halfWidth, position))
        {
            return false;
        }
        pets.ApplyDamage(PetId, damage, now, enemyId);
        return true;
    }
}
