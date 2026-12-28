using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;

namespace Soulvail.Core.Combat;

public enum ShadeKind { Image, Decoy, Crossfire, Hall }

public readonly struct Shade
{
    internal Shade(int id, ShadeKind kind, Vector3 position, float expiresAt, float damageOfWeapon,
        float nextShotAt, int lureId = LureSystem.NoLure)
    {
        Id = id;
        Kind = kind;
        Position = position;
        ExpiresAt = expiresAt;
        DamageOfWeapon = damageOfWeapon;
        NextShotAt = nextShotAt;
        LureId = lureId;
    }

    public int Id { get; }
    public ShadeKind Kind { get; }
    public Vector3 Position { get; }
    public float ExpiresAt { get; }
    public float DamageOfWeapon { get; }
    public float NextShotAt { get; }
    internal int LureId { get; }
}

public sealed class ShadeSystem
{
    public const int Capacity = 8;
    public const float SideOffset = 1.2f;
    public const float BurstRadius = 3f;
    public const float BurstSlowSeconds = 2f;

    private readonly ProjectileSystem _projectiles;
    private readonly LureSystem _lures;
    private readonly CharacterSpec _character;
    private readonly IDomainEvents _events;
    private readonly Stat _range;
    private readonly Stat _fireRate;
    private readonly Stat _damage;
    private readonly Stat _fadeBurst;
    private readonly Stat _fadeBurstSlow;
    private readonly Shade[] _standing = new Shade[Capacity];
    private int _count;
    private int _nextId = 1;

    public ShadeSystem(ProjectileSystem projectiles, LureSystem lures, PlayerStats stats,
        CharacterSpec character, IDomainEvents events)
    {
        _projectiles = projectiles ?? throw new ArgumentNullException(nameof(projectiles));
        _lures = lures ?? throw new ArgumentNullException(nameof(lures));
        _ = stats ?? throw new ArgumentNullException(nameof(stats));
        _character = character ?? throw new ArgumentNullException(nameof(character));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _range = stats.Resolve(PlayerStat.WeaponRange);
        _fireRate = stats.Resolve(PlayerStat.FireRate);
        _damage = stats.Resolve(PlayerStat.WeaponDamage);
        _fadeBurst = stats.Resolve(PlayerStat.FadeBurst);
        _fadeBurstSlow = stats.Resolve(PlayerStat.FadeBurstSlow);
    }

    public ReadOnlySpan<Shade> Standing => _standing.AsSpan(0, _count);

    public int Spawn(ShadeKind kind, Vector3 position, float now, float seconds, float damageOfWeapon)
    {
        if (kind is not (ShadeKind.Image or ShadeKind.Decoy or ShadeKind.Crossfire or ShadeKind.Hall))
        {
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        if (!float.IsFinite(now))
        {
            throw new ArgumentOutOfRangeException(nameof(now));
        }

        float expiresAt = now + seconds;
        if (!(seconds > 0f) || !float.IsFinite(expiresAt))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }

        if (!(damageOfWeapon >= 0f) || !float.IsFinite(damageOfWeapon))
        {
            throw new ArgumentOutOfRangeException(nameof(damageOfWeapon));
        }

        if (_count == Capacity)
        {
            Retire(0, expired: false);
        }

        int id = _nextId++;
        int lureId = kind == ShadeKind.Decoy ? _lures.Drop(position, now, seconds) : LureSystem.NoLure;
        _standing[_count++] = new Shade(id, kind, position, expiresAt, damageOfWeapon, now, lureId);
        _events.Publish(new ShadeAppeared(id, kind, position, expiresAt));
        return id;
    }

    public void Tick(float now, EnemySystem enemies, PlayerCombat player)
    {
        if (!float.IsFinite(now))
        {
            throw new ArgumentOutOfRangeException(nameof(now));
        }

        int index = 0;
        while (index < _count)
        {
            Shade shade = _standing[index];
            if (now >= shade.ExpiresAt)
            {
                Retire(index, expired: true);
                float multiplier = _fadeBurst.Value;
                if (multiplier > 0f)
                {
                    Burst(shade.Position, now, multiplier, enemies, player);
                }

                continue;
            }

            if (now >= shade.NextShotAt && shade.Kind is (ShadeKind.Image or ShadeKind.Hall))
            {
                TryShoot(index, shade, now, enemies);
            }

            index++;
        }
    }

    public int LooseAll(EnemyAgent target, float damage, float now)
    {
        _ = target ?? throw new ArgumentNullException(nameof(target));
        if (!float.IsFinite(now))
        {
            throw new ArgumentOutOfRangeException(nameof(now));
        }

        if (!(damage >= 0f) || !float.IsFinite(damage))
        {
            throw new ArgumentOutOfRangeException(nameof(damage));
        }

        WeaponSpec weapon = _character.Weapon;
        if (weapon.Kind != WeaponKind.Projectile || !target.IsAlive || target.IsHidden)
        {
            return 0;
        }

        int loosed = 0;
        foreach (Shade shade in Standing)
        {
            if (_projectiles.InFlightCount >= _projectiles.Capacity)
            {
                break;
            }

            if (now < shade.ExpiresAt && _projectiles.HasClearShadeShot(shade.Position, target)
                && Fire(shade, target, weapon, damage, now, ShotOrigin.Crossfire, out Vector3 aim))
            {
                loosed++;
                _events.Publish(new ShadeLoosed(shade.Id, aim));
            }
        }

        return loosed;
    }

    public void Clear()
    {
        while (_count > 0)
        {
            int lureId = _standing[0].LureId;
            Retire(0, expired: false);

            // Clearing the field ends the lure. Replacing a shade leaves its lure on its timer.
            _lures.Expire(lureId);
        }
    }

    private void Burst(Vector3 centre, float now, float multiplier, EnemySystem enemies, PlayerCombat player)
    {
        float damage = PlayerCombat.ShotDamage(multiplier * _damage.Value);
        float slow = MathF.Min(_fadeBurstSlow.Value, CrowdControl.MaxSlow);
        bool slows = slow > 0f;

        // ApplyDamage leaves corpses registered, so kills do not invalidate the span.
        foreach (EnemyAgent agent in enemies.Registry.Alive)
        {
            if (!agent.IsAlive)
            {
                continue;
            }

            float dx = agent.Position.X - centre.X;
            float dz = agent.Position.Z - centre.Z;
            float reach = BurstRadius + agent.Spec.BodyRadius;
            if (!((dx * dx) + (dz * dz) <= reach * reach))
            {
                continue;
            }

            DamageResult hit = enemies.ApplyDamage(agent.Id, damage, now, player);
            if (slows && !hit.Blocked && !hit.Killed)
            {
                enemies.Slow(agent.Id, slow, BurstSlowSeconds, allowHalfDurationOnBoss: true);
            }
        }

        _events.Publish(new ShadeBurst(centre, BurstRadius, slows));
    }

    private void TryShoot(int index, Shade shade, float now, EnemySystem enemies)
    {
        WeaponSpec weapon = _character.Weapon;
        float range = _range.Value;
        float fireRate = _fireRate.Value;
        if (weapon.Kind != WeaponKind.Projectile || !(range > 0f) || !(fireRate > 0f)
            || _projectiles.InFlightCount >= _projectiles.Capacity)
        {
            return;
        }

        EnemyAgent target = _projectiles.PickRicochetTarget(enemies, shade.Position, range, 0, fromShade: true);
        if (target == null)
        {
            return;
        }

        float damage = PlayerCombat.ShotDamage(shade.DamageOfWeapon * _damage.Value);
        if (Fire(shade, target, weapon, damage, now, ShotOrigin.Shade, out Vector3 aim))
        {
            _standing[index] = new Shade(shade.Id, shade.Kind, shade.Position, shade.ExpiresAt,
                shade.DamageOfWeapon, now + (1f / fireRate));
            _events.Publish(new ShadeLoosed(shade.Id, aim));
        }
    }

    private bool Fire(Shade shade, EnemyAgent target, WeaponSpec weapon, float damage, float now,
        ShotOrigin origin, out Vector3 aim)
    {
        aim = ProjectileLead.Solve(shade.Position, target.Position, target.Velocity, weapon.ShotSpeed);
        var shot = new Projectile(_character.Id, 0, shade.Position, aim, weapon.ShotSpeed, weapon.ShotRadius,
            damage, ShotSide.AtEnemies, shotOrigin: origin);
        return _projectiles.Fire(shot, now) != ProjectileSystem.NoProjectile;
    }

    private void Retire(int index, bool expired)
    {
        Shade shade = _standing[index];
        _count--;
        Array.Copy(_standing, index + 1, _standing, index, _count - index);
        _events.Publish(new ShadeFaded(shade.Id, shade.Position, expired));
    }

    // Crossfire's temporary shooters belong to the volley. They have no
    // autonomous shot or carry record. Removal must not fire Fading Burst.
    internal void RetireCrossfire()
    {
        for (int i = _count - 1; i >= 0; i--)
            if (_standing[i].Kind == ShadeKind.Crossfire)
                Retire(i, expired: false);
    }

    internal void Carry(HeroCarry c)
    {
        int count = c.Count("shades", _count, Capacity);
        Span<int> counts = stackalloc int[4];
        counts.Clear();
        for (int i = 0; i < count; i++)
        {
            var live = _standing[i];
            var kind = (ShadeKind)c.Count("kind", (int)live.Kind, (int)ShadeKind.Hall);
            float expires = c.Deadline("fade", live.ExpiresAt);
            float limit, power;
            int maximum;
            switch (kind)
            {
                case ShadeKind.Image:
                    power = c.Active<MirrorImage>(out _, expires).DamageOfWeapon;
                    limit = c.Stats.MirrorImageSeconds.Value;
                    maximum = (int)c.Stats.MirrorImageShades.Value;
                    break;
                case ShadeKind.Hall:
                    power = c.Active<HallOfMirrors>(out _, expires).DamageOfWeapon + c.Stats.HallDamage.Value;
                    limit = c.Stats.HallSeconds.Value;
                    maximum = (int)c.Stats.HallShades.Value;
                    break;
                case ShadeKind.Decoy:
                    power = 0;
                    limit = c.Stats.Resolve(PlayerStat.DecoySeconds).Value;
                    maximum = 1;
                    break;
                default:
                    throw new ArgumentException("Crossfire cannot survive a rest.");
            }
            HeroCarry.Require(expires <= c.Now + limit, "shade lifetime");
            float next = c.Until("arrow", live.NextShotAt, 1f / _character.Weapon.SwingsPerSecond);
            float damage = c.Scalar("power", live.DamageOfWeapon, power);
            var position = c.Point("shade", live.Position, 24);
            HeroCarry.Require(++counts[(int)kind] <= maximum && expires > 0 &&
                (kind == ShadeKind.Decoy ? next == 0 : damage > 0), "shade entitlement");
            if (c.Reading)
            {
                int lure = kind == ShadeKind.Decoy ? _lures.Restore(position, expires) : LureSystem.NoLure;
                _standing[_count++] = new Shade(_nextId++, kind, position, expires, damage, next, lure);
            }
        }
    }

    internal void PresentOpening(float now)
    {
        foreach (var shade in Standing)
        {
            DecoySpawned? lure = shade.LureId == LureSystem.NoLure ? null :
                new DecoySpawned(shade.LureId, shade.Position, shade.ExpiresAt - now);
            var body = new ShadeAppeared(shade.Id, shade.Kind, shade.Position, shade.ExpiresAt);
            _events.Publish(new ArenaShadeBound(body, lure));
        }
    }
}
