using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;

namespace Soulvail.Core.Save;

/// <summary>Floor-space XZ pose and build at the saved boundary. A path choice costs no point.</summary>
public sealed class ArenaBuild
{
    public ArenaBuild(Vector2 position, Vector2 facing, Vector2 velocity, float hp, float shield,
        int level, float xp, int pending, ContentId pathId, IReadOnlyList<ContentId> taken,
        IReadOnlyList<ContentId> manual, IReadOnlyList<ContentId> equipped, IReadOnlyList<ContentId> loadout,
        float? simulatedTime = null, double? elapsedSeconds = null, double? combatSeconds = null,
        IReadOnlyList<HeroField> carry = null)
    {
        if (!float.IsFinite(position.LengthSquared()) || !float.IsFinite(velocity.LengthSquared()) ||
            !(Math.Abs(facing.LengthSquared() - 1f) < 0.001f) || !float.IsFinite(hp) || hp <= 0 ||
            !float.IsFinite(shield) || shield < 0 || !float.IsFinite(xp) || xp < 0 ||
            level is < 1 or > ArenaRules.MaxLevel || pending < 0 || level == ArenaRules.MaxLevel && xp != 0 ||
            pathId.Value != null && level < ArenaRules.PathOpensAtLevel)
            throw new ArgumentException("Invalid Arena pose, vitals or level.");

        // Older v1 fixtures have only the rounded score clock. New captures
        // preserve the float deadline clock and both double accumulators.
        if (simulatedTime.HasValue != elapsedSeconds.HasValue || elapsedSeconds.HasValue != combatSeconds.HasValue ||
            simulatedTime.HasValue && (!float.IsFinite(simulatedTime.Value) || simulatedTime < 0 ||
                !double.IsFinite(elapsedSeconds.Value) || elapsedSeconds < 0 ||
                !double.IsFinite(combatSeconds.Value) || combatSeconds < 0 || combatSeconds > elapsedSeconds))
            throw new ArgumentException("Invalid Arena clocks.");
        SimulatedTime = simulatedTime;
        ElapsedSeconds = elapsedSeconds;
        CombatSeconds = combatSeconds;
        Carry = ArenaSnapshot.Copy(carry ?? Array.Empty<HeroField>(), HeroCarry.Limit);
        Position = position;
        Facing = facing;
        Velocity = velocity;
        Hp = hp;
        Shield = shield;
        Level = level;
        Xp = xp;
        Pending = pending;
        PathId = pathId;
        Taken = Ids(taken, ArenaRules.MaxSkillPoints);
        Manual = Ids(manual, SkillRunner.MaxManualSlots, slots: true);
        Equipped = Ids(equipped, SkillRunner.MaxActives);
        Loadout = Ids(loadout, SkillRunner.MaxActives);

        if (pending != level - 1 - Taken.Count || Manual.Count != SkillRunner.MaxManualSlots ||
            Manual.Any(id => id.Value != null && !Equipped.Contains(id)) ||
            Equipped.Any(id => !Taken.Contains(id) && !Loadout.Contains(id)))
            throw new ArgumentException("Invalid Arena skill budget or layout.");
    }

    public const int MaxCarryFields = HeroCarry.Limit;
    public IReadOnlyList<HeroField> Carry { get; }
    public float? SimulatedTime { get; }
    public double? ElapsedSeconds { get; }
    public double? CombatSeconds { get; }
    public Vector2 Position { get; }
    public Vector2 Facing { get; }
    public Vector2 Velocity { get; }
    public float Hp { get; }
    public float Shield { get; }
    public int Level { get; }
    public float Xp { get; }
    public int Pending { get; }
    public ContentId PathId { get; }
    public IReadOnlyList<ContentId> Taken { get; }
    public IReadOnlyList<ContentId> Manual { get; }
    public IReadOnlyList<ContentId> Equipped { get; }
    public IReadOnlyList<ContentId> Loadout { get; }

    internal bool Retains(ArenaBuild previous) => Loadout.SequenceEqual(previous.Loadout) &&
        (previous.PathId.Value == null || PathId == previous.PathId) &&
        Taken.Take(previous.Taken.Count).SequenceEqual(previous.Taken);

    internal bool Matches(ArenaBuild other) =>
        SimulatedTime == other.SimulatedTime && ElapsedSeconds == other.ElapsedSeconds && CombatSeconds == other.CombatSeconds &&
        Position == other.Position && Facing == other.Facing && Velocity == other.Velocity &&
        Hp == other.Hp && Shield == other.Shield && Level == other.Level && Xp == other.Xp &&
        Pending == other.Pending && PathId == other.PathId && Taken.SequenceEqual(other.Taken) &&
        Manual.SequenceEqual(other.Manual) && Equipped.SequenceEqual(other.Equipped) &&
        Loadout.SequenceEqual(other.Loadout) && Carry.SequenceEqual(other.Carry);

    internal void ValidateContent(ContentCatalog catalog, ModeSpec mode, CharacterSpec hero)
    {
        PathSpec path = null;
        if (Level < ArenaRules.MaxLevel && Xp >= mode.Xp.ToReach(Level + 1) ||
            PathId.Value != null && (!hero.PathIds.Contains(PathId) ||
                !catalog.TryGetPath(PathId, out path) || path.CharacterId != hero.Id))
            throw new ArgumentException("Invalid Arena XP or specialization.");

        catalog.TryGetTreeFor(hero.Id, out SkillTreeSpec tree);
        foreach (ContentId id in Taken)
        {
            bool inTree = tree != null && tree.TryLocate(id, out _, out _);
            bool inPath = path != null && path.TryLocate(id, out int skillIndex, out _) &&
                Level >= path.Skills[skillIndex].UnlockLevel;
            if (!catalog.TryGetSkill(id, out _) || !inTree && !inPath)
                throw new ArgumentException($"Unknown Arena rank '{id}'.");
        }
        foreach (ContentId id in Loadout)
            if (!catalog.TryGetSkill(id, out SkillSpec skill) || skill.Kind != SkillKind.Active)
                throw new ArgumentException($"Unknown Arena active '{id}'.");
        foreach (ContentId id in Equipped)
        {
            if (!catalog.TryGetSkill(id, out var skill))
                throw new ArgumentException($"Unknown Arena active '{id}'.");
            // RunSession registers the purchased Volley passive as a castable slot.
            // It can be equipped in the tree, never supplied by a starting loadout.
            if (skill.Kind == SkillKind.Active || hero.Volley != null && Taken.Contains(id) &&
                tree != null && tree.TryLocate(id, out _, out _) && skill.Kind == SkillKind.Passive &&
                skill.Effects.Any(effect => effect is ModifyStat { Target: StatTarget.Player, Stat: PlayerStat.VolleyEvery }))
                continue;
            throw new ArgumentException($"Invalid Arena equipped skill '{id}'.");
        }
    }

    private static IReadOnlyList<ContentId> Ids(IReadOnlyList<ContentId> values, int limit, bool slots = false)
    {
        var ids = ArenaSnapshot.Copy(values, limit);
        var seen = new HashSet<ContentId>();
        foreach (ContentId id in ids)
            if (id.Value == null ? !slots : !seen.Add(id))
                throw new ArgumentException("Missing or repeated Arena skill.");
        return ids;
    }
}
