using System;

namespace Soulvail.Core.Content;

/// <summary>Fixed Arena build and encounter rules. The mode supplies the curve and floor.</summary>
public sealed class ArenaRules
{
    public const float OpeningInterval = 2.5f;
    public const float OrdinaryRestSeconds = 2.5f;
    public const int PathOpensAtLevel = 11;
    public const int MaxLevel = 30;
    public const int MaxSkillPoints = MaxLevel - 1;

    public const int BodyLimit = 18;
    public const int BlastLimit = 2;
    public const int TrialLimit = 8;
    public const int EliteLimit = 2;
    public const int RangedLimit = 3;
    public const int AreaLimit = 2;
    public const int SupportLimit = 1;

    public static int Band(int wave) => wave > 0 ? Math.Min(5, (wave - 1) / 5)
        : throw new ArgumentOutOfRangeException(nameof(wave));

    public static int SurvivalSeconds(int wave) => Band(wave) switch { 1 => 25, 2 or 3 => 30, _ => 35 };
    public static int SurvivalGroups(int wave) => Band(wave) >= 3 ? 4 : 3;
    public static int HuntTargets(int wave) => Band(wave) >= 2 ? 2 : 1;

    // Only vetted primaries. Keep reflective Glassbacks and split families as escorts.
    public static bool CanMark(EnemySpec spec) => spec.Brood == null && !spec.IsElite &&
        spec.Behaviour != EnemyBehaviourKind.Boss && spec.Id.Value is
            "enemy.frog" or "enemy.scorpion" or "enemy.pitcher" or "enemy.bullfrog" or
            "enemy.beetle" or "enemy.jackal" or "enemy.panther" or "enemy.thorn_pitcher" or
            "enemy.mossguard" or "enemy.shaman" or "enemy.jackal-priest" or "enemy.hooktail-scorpion" or
            "enemy.viper" or "enemy.crosswind-viper" or "enemy.twinshot-bombardier";

    public static int Budget(int wave) => Band(wave) switch
    {
        0 => wave switch { 1 => 20, 2 => 27, 3 => 35, _ => 44 },
        1 or 2 or 3 => 52 + 32 * (Band(wave) - 1) + 8 * ((wave - 1) % 5),
        4 => 148 + 6 * ((wave - 1) % 5),
        _ => 172 + 6 * Math.Min(5, (wave - 26) / 5)
    };

    public static int Capacity(int wave) => Band(wave) switch
    {
        0 => Math.Max(6, wave + 4),
        1 => Math.Max(9, wave + 2),
        2 => 12,
        3 => 14,
        4 => 16,
        _ => BodyLimit
    };

    public static float Hp(int wave, bool elite)
    {
        float hp = Band(wave) switch { 4 => 1.3f, 5 => 1.35f, var band => 1 + .08f * band };
        return elite ? Math.Min(1.5f, hp * 1.2f) : hp;
    }

    public static float Damage(int wave) => 1 + .04f * Band(wave);

    public static bool CanPromote(EnemySpec spec) => !spec.IsLight && !spec.IsElite && spec.Brood == null &&
        spec.Behaviour != EnemyBehaviourKind.Boss && spec.Id.Value is "enemy.bullfrog" or "enemy.mossguard";

    public static int Price(EnemySpec spec, bool elite) => elite
        ? CanPromote(spec) ? checked((int)((8L * spec.ThreatCost + 4) / 5))
            : throw new ArgumentException("Ineligible Arena Elite.")
        : spec.ThreatCost;

    public static bool Ranged(EnemySpec spec) => spec.Behaviour == EnemyBehaviourKind.Spitter;
    public static bool Area(EnemySpec spec) => spec.Id.Value is "enemy.thorn_pitcher" or "enemy.twinshot-bombardier";
    public static bool Support(EnemySpec spec) => spec.Behaviour == EnemyBehaviourKind.Shaman;

    public ArenaRules(int bossEveryNWaves, ContentId[] solos = null, bool slabs = false)
    {
        if (bossEveryNWaves != 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bossEveryNWaves), bossEveryNWaves, "Arena requires a boss every 5 waves.");
        }

        BossEveryNWaves = bossEveryNWaves;
        // Croaker remains the safe fallback for old definitions without a pool.
        if (solos is { Length: > 0 } && Array.FindIndex(solos, id => id.Value == "boss.croaker") < 0)
            throw new ArgumentException("Arena requires its bare-floor fallback.");
        HasDuneclaw = slabs && solos != null && Array.Exists(solos, id => id.Value == "boss.duneclaw");
    }

    public bool HasDuneclaw { get; }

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
