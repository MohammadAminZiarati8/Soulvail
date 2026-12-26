using System;

namespace Soulvail.Core.Content;

/// <summary>Fixed Arena build and encounter rules. The mode supplies the curve and floor.</summary>
public sealed class ArenaRules
{
    public const float OrdinaryRestSeconds = 2.5f;
    public const int PathOpensAtLevel = 11;
    public const int MaxLevel = 30;
    public const int MaxSkillPoints = MaxLevel - 1;

    public ArenaRules(int bossEveryNWaves)
    {
        if (bossEveryNWaves != 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bossEveryNWaves), bossEveryNWaves, "Arena requires a boss every 5 waves.");
        }

        BossEveryNWaves = bossEveryNWaves;
    }

    public int BossEveryNWaves { get; }

    internal void Validate(ModeSpec mode, bool hasScriptedStages)
    {
        if (mode.CampaignXp != null || !mode.IsEndless || mode.StartingStage != 1)
        {
            throw new ArgumentException(
                $"'{mode.Id}' requires endless Arena from 1 with Campaign XP disabled.");
        }

        if (!mode.HasFreePick || mode.Xp.MaxLevel != MaxLevel || !float.IsFinite(mode.Xp.ToReach(MaxLevel)))
        {
            throw new ArgumentException(
                $"'{mode.Id}' requires free pick and a finite XP curve capped at level {MaxLevel} " +
                $"({MaxSkillPoints} points).");
        }

        if (mode.IsListed || mode.UnlockedBy.Value != null)
        {
            throw new ArgumentException(
                $"'{mode.Id}' must be unlisted with no Campaign place prerequisite (UnlockedBy).");
        }

        if (mode.Arenas.Count != 1)
        {
            throw new ArgumentException($"'{mode.Id}' requires exactly one fixed Arena floor.");
        }

        if (mode.BossRoster.Count != 0 || hasScriptedStages)
        {
            throw new ArgumentException(
                $"'{mode.Id}' cannot schedule stage bosses or scripted stages. Use Arena wave rules.");
        }

        if (mode.HasVeilrot || mode.HasSanctum || mode.OrdealSchedule.IsAuthored || mode.Ordeals.Count != 0)
        {
            throw new ArgumentException(
                $"'{mode.Id}' must disable Veilrot and Sanctum and clear the Ordeal schedule and pool.");
        }
    }
}
