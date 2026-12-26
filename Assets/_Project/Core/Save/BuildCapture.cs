using System.Collections.Generic;
using Soulvail.Core.Content;
using Soulvail.Core.Run;

namespace Soulvail.Core.Save;

/// <summary>Borrow only during capture. Both snapshot constructors own their copies.</summary>
internal readonly ref struct BuildCapture
{
    internal BuildCapture(RunState state)
    {
        PlayerHp = state.PlayerHp;
        PlayerShield = state.PlayerShield;
        Level = state.Level;
        Xp = state.Xp;
        PendingLevelUps = state.PendingLevelUps;
        TakenNodeIds = state.TakenNodeIds;
        ManualSkillIds = state.ManualSkillIds;
    }

    internal float PlayerHp { get; }
    internal float PlayerShield { get; }
    internal int Level { get; }
    internal float Xp { get; }
    internal int PendingLevelUps { get; }
    internal IReadOnlyList<ContentId> TakenNodeIds { get; }
    internal IReadOnlyList<ContentId> ManualSkillIds { get; }
}
