using Soulvail.Core.Content;
using Soulvail.Core.Run;

namespace Soulvail.Game.Presentation;

/// <summary>One button per branch when every tier upgrades the same base skill.</summary>
internal static class BaseSkillRanks
{
    private static readonly ContentId Dervish = new("tree.dervish");

    internal static bool HasRankedRoots(this SkillTreeSpec tree) => tree.Id == Dervish;

    internal static int RanksTaken(this SkillBranchSpec branch, RunState state)
    {
        int rank = 0;
        while (rank < branch.TierCount && Contains(state, branch.Tier(rank + 1)[0]))
            rank++;
        return rank;
    }

    private static bool Contains(RunState state, ContentId id)
    {
        for (int i = 0; i < state.TakenNodeIds.Count; i++)
            if (state.TakenNodeIds[i] == id)
                return true;
        return false;
    }
}
