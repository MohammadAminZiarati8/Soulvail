using Soulvail.Core.Save;
using System;
using System.Numerics;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Ports;
using Soulvail.Core.Run;

namespace Soulvail.Core.Ai;

public sealed class PetSystem
{
    public const int Capacity = 4;
    public const int BoarSlot = 3;
    public const int MaxHunters = 2;
    public const float HuntMemory = 2f;
    public const float RetargetInterval = 0.5f;
    public const float AtHeelRadius = 2f;
    public const float RoarRadius = 3f;
    public const float RoarSlowSeconds = 2f;

    private const float SwapImmunityTrail = 0.2f;
    private const float SwapRescueHeadStart = 0.5f;

    private readonly PetSpec _spec;
    private readonly BondState _bond;
    private readonly PetSpit _spit;
    private readonly PetAgent[] _live = new PetAgent[Capacity];
    private int _liveCount;
    private bool _boarActive;
    private readonly IDomainEvents _events;
    private readonly IIntentSink _intents;
    private readonly long[] _biteCounts = new long[Capacity];
    private readonly (float Bonus, float Until)[] _frenzyBuffs = new (float, float)[Capacity];
    private readonly PetAgent[] _pets = new PetAgent[Capacity];
    private readonly int[,] _hunters = new int[Capacity, MaxHunters];
    private readonly PackFormation _formation = new();
    private EnemyRegistry _enemies;
    private EnemySystem _challengeEnemies;
    private float _now;
    private float _leapUntil = float.NegativeInfinity;
    private Vector3 _playerPosition;
    private Vector3 _leapLanding;
    private int _leapTargetId;
    private Pounce _pounce;
    private readonly Stat _entryReach = new(Pounce.DefaultMaxReach);
    private readonly Stat _entrySeconds = new(0.35f);
    private readonly Stat _entryRadius = new(3f);
    private readonly Stat _entryStun = new(0.8f);
    private float _entryLandedAt = float.NegativeInfinity;
    private Maul _maul;
    private int _maulTargetId;
    private int _maulHits;
    private float _maulStart;
    private readonly Stat _maulMultiplier = new(1.5f);
    private readonly Stat _maulStun = new(0f);
    private float _swapImmuneUntil = float.NegativeInfinity;
    private Vector3 _spawnFacing;
    private Vector2 _leadFacing;
    private bool _spawnAnnounced;
    private bool _restoring;
    private int _count;
    private int _nextId = 1;
    private int _lastThrowTargetId;

    public PetSystem(PetSpec spec, IDomainEvents events, IIntentSink intents)
        : this(spec, null, events, intents)
    {
    }

    public PetSystem(PetSpec hound, PetSpec boar, IDomainEvents events, IIntentSink intents)
    {
        _spec = hound;
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _intents = intents ?? throw new ArgumentNullException(nameof(intents));
        _spit = new PetSpit(events);
        Hits = new HoundHit(events);
        if (hound is not null)
        {
            for (int index = 0; index < BoarSlot; index++)
            {
                _pets[index] = new PetAgent(hound, index == 0 ? PetKind.Hound : PetKind.PackHound);
            }

            PetAgent lead = _pets[0];
            _bond = new BondState(lead, _events);
            lead.Stats.PackHounds.Changed += OnPackHoundsChanged;
            lead.Stats.PackShare.Changed += OnPackShareChanged;
            lead.MaxHp.Changed += OnPackShareChanged;
            lead.ContactDamage.Changed += OnPackShareChanged;
            if (boar is not null)
            {
                _pets[BoarSlot] = new PetAgent(boar, PetKind.Boar);
                lead.Stats.BoarCount.Changed += OnBoarCountChanged;
            }
        }
    }

    public ReadOnlySpan<PetAgent> Pets => _live.AsSpan(0, _liveCount);
    public PetSpit Spit => _spit;
    internal HoundHit Hits { get; }
    internal bool InPassage { get; set; }
    public IStatBlock LeadStats => _count == 0 ? null : _pets[0].Stats;
    public Vector2 FormationFacing => _formation.Facing;

    // Duration-only form changes have no skill rank. The active skill uses BeginApex below.
    public bool TryBeginApex(float now, float seconds) =>
        _spawnAnnounced && _bond.TryBeginApex(now, seconds);

    public RideState Ride => _bond?.Ride;

    internal float ApexRemaining(float now) => _bond?.Read(now).ApexRemaining ?? 0f;

    internal bool CanSetRide(bool requested, float now)
    {
        if (!_spawnAnnounced || InPassage || _bond == null || !(now >= 0f && now < _bond.ApexUntil))
            return false;

        PetAgent lead = _pets[0];
        return !requested || (!lead.RecoveringAtHeel && lead.State != PetState.Fallen
            && lead.Health.Fraction >= lead.HeelAt.Value);
    }

    public bool SetRide(bool requested, float now)
    {
        if (!CanSetRide(requested, now))
        {
            return false;
        }

        if (!requested)
        {
            Ride.Change(RidePhase.OnFoot);
            return true;
        }

        if (!Ride.Mounted)
        {
            Ride.Change(RidePhase.Calling);
        }
        return true;
    }

    internal bool EnteringApex { get; private set; }
    internal bool LandingAttackPending => EnteringApex || _pounce != null && _leapUntil > _now;

    internal bool CanBeginApex(ApexForm cast, float now) => _spawnAnnounced && CanUseBond && !_pets[0].Health.IsDead
        && now >= _bond.ApexUntil && float.IsFinite(now) && (cast.Rank < 3 || _maul == null);

    internal void BeginApex(ApexForm cast, float now, EnemyRegistry enemies)
    {
        if (!_bond.TryBeginApex(now, cast.Duration, cast) || cast.Rank != 3 || enemies == null)
        {
            return;
        }

        EnemyAgent target = FindLeapTarget(0f, _entryReach.Value, enemies, out _, allowUnmarked: true);
        if (target == null)
        {
            return;
        }

        PetAgent lead = _pets[0];
        EnteringApex = true;
        BeginLeap(lead, target, enemies, now, _entrySeconds.Value);
        _events.Publish(new ApexEntry(lead.Id, target.Id, lead.Position, _leapLanding, _leapUntil));
    }

    public bool ResistsStunAndKnockdown(int petId, float now) =>
        _count > 0 && _pets[0].Id == petId && _bond.ResistsStunAndKnockdown(now);

    internal void ExpireApex(float now)
    {
        if (EnteringApex && now >= _bond.ApexUntil)
        {
            CancelEntry();
        }
        _bond?.Expire(now);
    }

    private void CancelEntry()
    {
        if (EnteringApex)
        {
            EnteringApex = false;
            _leapUntil = float.NegativeInfinity;
            _leapTargetId = 0;
        }
    }

    internal void EndApex(ApexExitReason reason)
    {
        CancelEntry();
        CancelMaul();
        if (reason is ApexExitReason.Stage or ApexExitReason.RunEnded or ApexExitReason.Fallen)
        {
            EndChallenge();
        }
        _bond?.Exit(reason);
    }

    internal void ApplyLastStand(LastStand effect) => _bond?.Learn(effect);

    internal void ApplyDeepBond(DeepBond growth)
    {
        if (_count > 0)
        {
            _bond.Grow(growth, _spawnAnnounced);
        }
    }

    public void SpawnBeside(Vector3 player, float now) => SpawnBeside(player, Vector3.UnitZ, now);

    internal void SpawnBeside(Vector3 player, Vector3 facing, float now)
    {
        PlaceBeside(player, facing, now);
        AnnounceSpawn();
    }

    // The opening pet must exist for restored stats before any run events are published.
    internal void PlaceBeside(Vector3 player, Vector3 facing, float now)
    {
        if (_spec is null)
        {
            return;
        }

        Clear();
        _playerPosition = player;
        _spawnFacing = facing;
        _formation.Reset(new Vector2(facing.X, facing.Z));
        _leadFacing = _formation.Facing == Vector2.Zero ? Vector2.UnitY : _formation.Facing;
        _now = now;
        _bond.StartStage();
        PlacePet(0, player - facing * _spec.HeelDistance);
    }

    internal void AnnounceSpawn()
    {
        if (_count == 0 || _spawnAnnounced)
        {
            return;
        }

        AnnouncePet(_pets[0]);
        _spawnAnnounced = true;
        MatchPackSize();
        MatchBoar();
    }

    private void PlacePet(int index, Vector3 position)
    {
        PetAgent pet = _pets[index];
        pet.Id = _nextId++;
        pet.Position = position;
        pet.State = PetState.Heel;
        pet.QuarryId = 0;
        pet.RecoveringAtHeel = false;
        pet.RescueProgress = 0f;
        pet.NextBiteAt = _now;
        pet.NextRetargetAt = _now;
        _biteCounts[index] = 0;
        _frenzyBuffs[index] = default;
        if (index == BoarSlot)
        {
            _boarActive = true;
        }
        else
        {
            _count++;
        }

        RefreshLive();
    }

    private bool IsActive(int index) => index < _count || (index == BoarSlot && _boarActive);

    // Hounds stay contiguous from slot 0 and the boar keeps slot 3, so Pets is a compact copy made
    // only when an animal joins or leaves, never on a tick.
    private void RefreshLive()
    {
        _liveCount = 0;
        for (int index = 0; index < Capacity; index++)
        {
            if (IsActive(index))
            {
                _live[_liveCount++] = _pets[index];
            }
        }
    }

    private void AnnouncePet(PetAgent pet)
    {
        if (_restoring)
            return;
        pet.Health.Reset();
        _events.Publish(new PetSpawned(pet.Id, pet.Position, _playerPosition, pet.Health.Fraction, pet.IsLead,
            pet.Kind));
    }

    private void OnBoarCountChanged(Stat _) => MatchBoar();

    // BT-07a rule 1: BoarCount 1 or more joins one boar at slot 3; 0 sends it away.
    private void MatchBoar()
    {
        PetAgent boar = _pets[BoarSlot];
        if (!_spawnAnnounced || boar is null)
        {
            return;
        }

        bool wanted = _pets[0].Stats.BoarCount.Value >= 1f;
        if (wanted && !_boarActive)
        {
            UpdateBoarScale(boar);
            Vector2 slot = _formation.WorldOffset(BoarSlot);
            PlacePet(BoarSlot, _playerPosition + new Vector3(slot.X, 0f, slot.Y));
            AnnouncePet(boar);
        }
        else if (!wanted && _boarActive)
        {
            ReleaseHunters(BoarSlot);
            _boarActive = false;
            RefreshLive();
            _events.Publish(new PetDespawned(boar.Id));
        }
    }

    // BT-07a rule 1: the boar grows by the lead's own ratio, so level growth and Thick Hide reach it.
    private void UpdateBoarScale(PetAgent boar)
    {
        float previousMax = boar.MaxHp.Value;
        boar.MaxHp.Base = boar.Spec.MaxHp * (_bond.SharedMaxHp / _spec.MaxHp);
        boar.ContactDamage.Base = boar.Spec.BiteDamage * (_bond.SharedDamage / _spec.BiteDamage);
        float gain = boar.MaxHp.Value - previousMax;
        if (_boarActive && boar.State != PetState.Fallen && gain > 0f)
        {
            boar.Health.Heal(gain);
        }
    }

    private void OnPackHoundsChanged(Stat _) => MatchPackSize();

    private void MatchPackSize()
    {
        if (!_spawnAnnounced)
        {
            return;
        }

        int count = 1 + (int)Math.Clamp(_pets[0].Stats.PackHounds.Value, 0f, BoarSlot - 1);
        while (_count > count)
        {
            int index = _count - 1;
            ReleaseHunters(index);
            _count--;
            RefreshLive();
            _events.Publish(new PetDespawned(_pets[index].Id));
        }

        Vector3 right = new(_spawnFacing.Z, 0f, -_spawnFacing.X);
        while (_count < count)
        {
            int index = _count;
            PetAgent pet = _pets[index];
            UpdateShare(pet);
            Vector3 side = index == 1 ? right : -right;
            PlacePet(index, _playerPosition + (side - _spawnFacing) * (_spec.HeelDistance * 0.70710677f));
            AnnouncePet(pet);
        }
    }

    private void OnPackShareChanged(Stat _)
    {
        if (_bond.UpdatingGrowth)
        {
            return;
        }

        for (int index = 1; index < _count; index++)
        {
            UpdateShare(_pets[index]);
        }

        if (_pets[BoarSlot] is PetAgent boar)
        {
            UpdateBoarScale(boar);
        }
    }

    private void UpdateShare(PetAgent pet)
    {
        PetAgent lead = _pets[0];
        float share = lead.Stats.PackShare.Value;
        float previousMax = pet.MaxHp.Value;
        pet.MaxHp.Base = share * _bond.SharedMaxHp;
        pet.ContactDamage.Base = share * _bond.SharedDamage;
        float gain = pet.MaxHp.Value - previousMax;
        if (pet.State != PetState.Fallen && gain > 0f)
        {
            pet.Health.Heal(gain);
        }
    }

    public void Ingest(WorldSnapshot snapshot)
    {
        _playerPosition = snapshot.PlayerPosition;
        foreach (PetAgent pet in Pets)
        {
            if (pet.IsLead && Ride.Mounted)
            {
                pet.Position = snapshot.PlayerPosition;
                continue;
            }

            for (int i = 0; i < snapshot.PetCount; i++)
            {
                ref EnemySense sense = ref snapshot.Pets[i];
                if (sense.Id == pet.Id && pet.State != PetState.Fallen)
                {
                    pet.Position = sense.Position;
                    break;
                }
            }
        }
    }

    public void Tick(float dt, float now, Vector3 player, EnemySystem enemies, PlayerCombat combat,
        Vector3 playerFacing = default, Func<Vector3, Vector3, Vector3?> traceCover = null)
    {
        _playerPosition = player;
        _now = now;
        combat?.AttachPets(this);
        if (Ride?.Mounted == true)
        {
            _pets[0].Position = player;
        }
        ExpireApex(now);
        ExpireChallenge(now);
        if (_count > 0 && _bond.HasLastStand && _pets[0].Health.IsInvulnerable)
        {
            RefreshSwapImmunity(now);
            _pets[0].Health.Tick(0f, now);
        }

        _formation.Tick(dt, new Vector2(playerFacing.X, playerFacing.Z));
        // BT-04 rule 5: spacing reads where everyone stood at the start of the tick.
        Span<Vector2> standing = stackalloc Vector2[Capacity];
        Span<int> standingSlot = stackalloc int[Capacity];
        int standingCount = GatherStanding(now, standing, standingSlot);
        _enemies = enemies?.Registry;
        int throwTargetId = combat?.LastThrowTargetId ?? 0;
        // BT-03 rule 3: a new throw at a marked enemy pulls every hunter onto it this tick.
        bool switchToThrow = SwitchToThrow(throwTargetId, _enemies);
        _lastThrowTargetId = throwTargetId;
        int ready = 0;
        for (int index = 0; index < Capacity; index++)
        {
            if (!IsActive(index))
            {
                continue;
            }

            PetAgent pet = _pets[index];
            float playerDistanceSquared = Offset(pet.Position, player).LengthSquared();
            if (pet.IsLead && (EnteringApex || Ride.Phase != RidePhase.OnFoot) && combat.IsDead)
            {
                EndApex(ApexExitReason.RunEnded);
                continue;
            }
            if (pet.IsLead && pet.Health.Fraction < pet.HeelAt.Value)
            {
                Ride.Change(RidePhase.OnFoot);
                CancelEntry();
            }
            // A repeated simulation timestamp cannot also turn the landing into a normal bite.
            if (pet.IsLead && now == _entryLandedAt)
            {
                continue;
            }
            if (pet.IsLead && now >= _leapUntil && _leapUntil != float.NegativeInfinity)
            {
                _leapUntil = float.NegativeInfinity;
                if (EnteringApex)
                {
                    LandEntry(pet, now, enemies);
                    continue;
                }
                if (_pounce is not null)
                {
                    LandPounce(pet, now, enemies, combat);
                    continue;
                }

                if (pet.State != PetState.Fallen)
                {
                    Roar(pet, enemies);
                }
            }

            if (pet.State == PetState.Fallen)
            {
                if (dt > 0f && playerDistanceSquared <= pet.Spec.RescueRadius * pet.Spec.RescueRadius)
                {
                    float seconds = _pets[0].RescueSeconds.Value;
                    AdvanceRescue(pet, seconds > 0f ? dt / seconds : 1f);
                }

                continue;
            }

            if (pet.IsLead && now < _leapUntil)
            {
                continue;
            }

            if (!pet.RecoveringAtHeel && pet.Health.Fraction < pet.HeelAt.Value)
            {
                if (pet.IsLead)
                {
                    CancelMaul();
                    EndChallenge();
                }
                pet.RecoveringAtHeel = true;
                pet.State = PetState.Heel;
                SetQuarry(pet, 0);
                _events.Publish(new PetHeeled(pet.Id));
            }

            if (pet.IsLead && Ride.Phase == RidePhase.Calling
                && Approach(pet, player, dt, now, combat, traceCover))
            {
                continue;
            }

            EnemyAgent quarry = pet.IsLead && _maul != null ? LockedTarget(pet) : null;
            if (quarry == null && !pet.RecoveringAtHeel)
            {
                quarry = ChooseQuarry(pet, now, player, enemies, throwTargetId, switchToThrow);
            }
            if (pet.State == PetState.Heel && dt > 0f && playerDistanceSquared <= AtHeelRadius * AtHeelRadius
                && !(pet.IsLead && Ride.Mounted))
            {
                pet.Health.Heal(pet.HeelRegen.Value * pet.MaxHp.Value * dt);
            }

            if (pet.RecoveringAtHeel && pet.Health.Fraction >= pet.ReturnAt.Value)
            {
                pet.RecoveringAtHeel = false;
                if (pet.IsLead)
                {
                    _bond.EndRetreat();
                }

                quarry = ChooseQuarry(pet, now, player, enemies, throwTargetId, false);
                _events.Publish(new PetReturned(pet.Id));
            }
            Vector2 velocity2;
            Vector2 facing;
            bool canStrike;
            if (quarry is null)
            {
                velocity2 = HeelVelocity(pet, index, dt, player, playerDistanceSquared, out facing);
                canStrike = false;
            }
            else if (pet.Spec.IsRanged)
            {
                velocity2 = RangedVelocity(pet, index, quarry, dt, now, traceCover, out facing, out canStrike);
            }
            else
            {
                Vector2 offset = Offset(pet.Position, quarry.Position);
                float distance = offset.Length();
                facing = distance > 0.0001f ? offset / distance : Vector2.Zero;
                float speed = MathF.Max(0f, pet.MoveSpeed.Value) * FrenzyMultiplier(index, now);
                canStrike = distance <= pet.Reach.Value;
                if (canStrike)
                {
                    speed = 0f;
                }
                else if (dt > 0f)
                {
                    speed = MathF.Min(speed, distance / dt);
                }

                velocity2 = facing * speed;
            }

            int standingIndex = standingSlot.Slice(0, standingCount).IndexOf(index);
            if (standingIndex >= 0)
            {
                velocity2 += PackFormation.Separation(standing.Slice(0, standingCount), standingIndex);
            }

            var velocity = new Vector3(velocity2.X, 0f, velocity2.Y);
            if (pet.IsLead && facing != Vector2.Zero)
            {
                _leadFacing = facing;
            }
            if (!pet.IsLead || !Ride.Mounted)
            {
                _intents.PetMove(new EnemyMoveIntent(pet.Id, velocity, facing));
            }

            if (quarry is not null && canStrike)
            {
                ready |= 1 << index;
            }
        }

        // Globs already in the air move before this tick's are loosed.
        if (enemies is not null)
        {
            _spit.Tick(dt, now, enemies, combat, traceCover);
        }

        // Resolve every pet's quarry before biting so both can qualify on the first tick.
        for (int index = 0; index < Capacity; index++)
        {
            if (!IsActive(index))
            {
                continue;
            }

            PetAgent pet = _pets[index];
            if (pet.IsLead && _maul != null)
            {
                StepMaul(pet, now, enemies, combat);
                continue;
            }

            float bite = BiteDamage(pet, index, now);
            if ((ready & (1 << index)) == 0 || !(bite > 0f) || !BiteReady(pet, index, now)
                || !_enemies.TryGet(pet.QuarryId, out EnemyAgent quarry) || !quarry.IsAlive || quarry.IsHidden)
            {
                continue;
            }

            if (pet.Spec.IsRanged)
            {
                // BT-07a rule 3: a glob carries the boar's bite times SpitDamage, and SpitSlow.
                PetStats lead = _pets[0].Stats;
                float damage = bite * lead.SpitDamage.Value;
                if (_spit.TryLaunch(pet.Id, pet.Position, quarry.Id, damage, lead.SpitSlow.Value, pet.Spec.SpitSpeed))
                {
                    pet.NextBiteAt = now + pet.Spec.SpitInterval;
                }

                continue;
            }

            pet.NextBiteAt = now + _spec.BiteInterval;
            Bite(pet, quarry, bite, now, enemies, combat);

            _events.Publish(new PetBit(pet.Id, quarry.Id, bite));
            CountBite(pet, index, quarry, enemies);
        }
    }

    private bool Approach(PetAgent lead, Vector3 player, float dt, float now, PlayerCombat combat,
        Func<Vector3, Vector3, Vector3?> traceCover)
    {
        if (!(dt > 0f) || combat.Charge.IsActive)
        {
            return true;
        }

        Vector2 delta = Offset(lead.Position, player);
        float distance = delta.Length();
        if (!float.IsFinite(distance))
        {
            return true;
        }

        Vector3? wall = traceCover?.Invoke(lead.Position, player);
        if (!wall.HasValue && distance <= Ride.SeatRadius)
        {
            lead.Position = player;
            Ride.Change(RidePhase.Mounted);
            return false;
        }

        Vector2 facing = distance > 0f ? delta / distance : Vector2.Zero;
        float gap = wall.HasValue ? Offset(lead.Position, wall.Value).Length() : distance;
        float speed = MathF.Min(MathF.Max(0f, lead.MoveSpeed.Value) * FrenzyMultiplier(0, now), gap / dt);
        var velocity = new Vector3(facing.X, 0f, facing.Y) * speed;
        _intents.PetMove(new EnemyMoveIntent(lead.Id, velocity, facing));
        return true;
    }

    private float BiteDamage(PetAgent pet, int index, float now)
    {
        float damage = pet.ContactDamage.Value * FrenzyMultiplier(index, now);
        return pet.IsLead && Ride.Mounted ? damage * (1f + pet.Stats.RampageBonus.Value) : damage;
    }

    private float Bite(PetAgent pet, EnemyAgent primary, float damage, float now, EnemySystem enemies, PlayerCombat combat)
    {
        float radius = pet.IsLead ? _bond.ConeRadius : 0f;
        if (radius <= 0f)
        {
            return Hits.Strike(pet, primary, damage, now, enemies, combat);
        }

        Vector2 axis = Offset(pet.Position, primary.Position);
        float applied = Hits.Strike(pet, primary, damage, now, enemies, combat);
        // Registry entries are unique. Exclude the primary even if it died on contact.
        if (axis == Vector2.Zero)
        {
            axis = _leadFacing;
        }
        foreach (EnemyAgent other in enemies.Registry.Alive)
        {
            if (other.Id == primary.Id || !other.IsAlive || other.IsHidden)
            {
                continue;
            }

            Vector2 offset = Offset(pet.Position, other.Position);
            // A 45-degree half-angle includes both edges without normalizing either vector.
            float cross = axis.X * offset.Y - axis.Y * offset.X;
            if (offset.LengthSquared() <= radius * radius && Vector2.Dot(axis, offset) >= MathF.Abs(cross))
            {
                Hits.Strike(pet, other, damage, now, enemies, combat);
            }
        }
        return applied;
    }

    private void CountBite(PetAgent pet, int index, EnemyAgent quarry, EnemySystem enemies)
    {
        long biteCount = ++_biteCounts[index];
        int stunEvery = (int)Math.Clamp(pet.Stats.BiteStunEvery.Value, 0f, 10f);
        float stunSeconds = pet.Stats.BiteStunSeconds.Value;
        if (pet.IsLead && stunEvery > 0 && biteCount % stunEvery == 0 && stunSeconds > 0f && enemies.IsLight(quarry.Id))
        {
            enemies.Stun(quarry.Id, stunSeconds);
        }
    }

    // BT-07a rule 2: close until within HoldDistance with a clear line, stand, and back off inside
    // BackOffDistance. It may spit whenever the line is clear and the quarry is within SpitRange.
    private Vector2 RangedVelocity(PetAgent pet, int index, EnemyAgent quarry, float dt, float now,
        Func<Vector3, Vector3, Vector3?> traceCover, out Vector2 facing, out bool canSpit)
    {
        PetSpec spec = pet.Spec;
        Vector2 offset = Offset(pet.Position, quarry.Position);
        float distance = offset.Length();
        facing = distance > 0.0001f ? offset / distance : Vector2.Zero;
        bool clear = traceCover is null || !traceCover(pet.Position, quarry.Position).HasValue;
        canSpit = clear && distance <= spec.SpitRange;
        float speed = MathF.Max(0f, pet.MoveSpeed.Value) * FrenzyMultiplier(index, now);
        float gap;
        Vector2 direction;
        if (!clear || distance > spec.HoldDistance)
        {
            gap = clear ? distance - spec.HoldDistance : distance;
            direction = facing;
        }
        else if (distance < spec.BackOffDistance)
        {
            gap = spec.BackOffDistance - distance;
            direction = distance > 0.0001f ? -facing : -_formation.Facing;
        }
        else
        {
            return Vector2.Zero;
        }

        if (dt > 0f)
        {
            speed = MathF.Min(speed, gap / dt);
        }

        return direction * speed;
    }

    // BT-04 rules 1, 3, 4, 6: walk the lagged slot, ease in, and stand still in the dead zone — but
    // only inside the heel-regen ring, so a recovering animal never parks where it cannot heal.
    private Vector2 HeelVelocity(PetAgent pet, int index, float dt, Vector3 player, float playerDistanceSquared,
        out Vector2 facing)
    {
        Vector2 slot = new Vector2(player.X, player.Z) + _formation.WorldOffset(index);
        Vector2 toSlot = slot - new Vector2(pet.Position.X, pet.Position.Z);
        float distance = toSlot.Length();
        bool atHeel = playerDistanceSquared <= AtHeelRadius * AtHeelRadius;
        if ((distance <= PackFormation.DeadZone && atHeel) || !(distance > 0.0001f))
        {
            facing = _formation.Facing;
            return Vector2.Zero;
        }

        facing = toSlot / distance;
        float speed = PackFormation.ArrivalSpeed(distance, MathF.Max(0f, pet.MoveSpeed.Value) * FrenzyMultiplier(index, _now));
        if (dt > 0f)
        {
            speed = MathF.Min(speed, distance / dt);
        }

        return facing * speed;
    }

    private int GatherStanding(float now, Span<Vector2> positions, Span<int> slots)
    {
        int count = 0;
        for (int index = 0; index < Capacity; index++)
        {
            if (!IsActive(index))
            {
                continue;
            }

            PetAgent pet = _pets[index];
            bool leaping = pet.IsLead && _leapUntil != float.NegativeInfinity;
            if (pet.State == PetState.Fallen || leaping)
            {
                continue;
            }

            positions[count] = new Vector2(pet.Position.X, pet.Position.Z);
            slots[count] = index;
            count++;
        }

        return count;
    }

    private bool BiteReady(PetAgent pet, int index, float now) => now >= BiteDeadline(pet, index, now);

    private float BiteDeadline(PetAgent pet, int index, float now)
    {
        (float bonus, float until) = _frenzyBuffs[index];
        float interval = pet.Spec.IsRanged ? pet.Spec.SpitInterval : pet.Spec.BiteInterval;
        // Keep the base deadline so a buff can change a pending bite only while it is active.
        float reduction = now < until ? interval - interval / (1f + bonus) : 0f;
        return pet.NextBiteAt - reduction;
    }

    public PetPoseReading ReadPose(int id, float now)
    {
        int index = IndexOf(id);
        if (index < 0)
            return default;

        PetAgent pet = _pets[index];
        BondReading bond = pet.IsLead ? _bond.Read(now) : default;
        if (_enemies != null && _enemies.TryGet(pet.QuarryId, out EnemyAgent target)
            && target.IsAlive && !target.IsHidden && pet.State != PetState.Fallen)
        {
            return new PetPoseReading(target.Id, target.Position - pet.Position, target.Velocity,
                pet.Reach.Value, BiteDeadline(pet, index, now) - now, pet.RescueProgress, bond);
        }

        float idleReach = pet.IsLead && _bond.HasGrowth ? pet.Reach.Value : 0f;
        return new PetPoseReading(0, default, default, idleReach, 0f, pet.RescueProgress, bond);
    }

    internal bool HasStandingPet()
    {
        foreach (PetAgent pet in Pets)
        {
            if (pet.State != PetState.Fallen)
            {
                return true;
            }
        }

        return false;
    }

    internal float LowestStandingHpFraction()
    {
        float lowest = 1f;
        foreach (PetAgent pet in Pets)
        {
            if (pet.State != PetState.Fallen)
            {
                lowest = MathF.Min(lowest, pet.Health.Fraction);
            }
        }

        return lowest;
    }

    public int Howl(float healFraction, float now)
    {
        int standing = 0;
        for (int index = 0; index < Capacity; index++)
        {
            PetAgent pet = _pets[index];
            if (!IsActive(index) || pet.State == PetState.Fallen)
            {
                continue;
            }

            standing++;
            if (healFraction > 0f)
            {
                pet.Health.Heal(healFraction * pet.MaxHp.Value);
            }
        }

        if (standing > 0)
        {
            _events.Publish(new PackHowled(_pets[0].Position));
        }

        return standing;
    }

    /// <summary>BT-06a rule 1: every standing animal bites, runs and hits <paramref name="bonus"/> harder.</summary>
    public int Frenzy(float bonus, float seconds, float now)
    {
        if (!(bonus > 0f) || !(seconds > 0f) || float.IsInfinity(bonus) || float.IsInfinity(seconds))
        {
            return 0;
        }

        int standing = 0;
        for (int index = 0; index < Capacity; index++)
        {
            if (!IsActive(index) || _pets[index].State == PetState.Fallen)
            {
                continue;
            }

            standing++;
            (float held, float until) = _frenzyBuffs[index];
            float strongest = now < until ? MathF.Max(held, bonus) : bonus;
            _frenzyBuffs[index] = (strongest, now + seconds);
        }

        if (standing > 0)
        {
            _events.Publish(new PetsFrenzied(seconds, bonus));
        }

        return standing;
    }

    public bool IsFrenzied(int petId, float now)
    {
        int index = IndexOf(petId);
        return index >= 0 && now < _frenzyBuffs[index].Until;
    }

    private float FrenzyMultiplier(int index, float now)
    {
        if (index < 0)
        {
            return 1f;
        }

        (float bonus, float until) = _frenzyBuffs[index];
        return now < until ? 1f + bonus : 1f;
    }

    public void Clear()
    {
        _spawnAnnounced = false;
        EndApex(ApexExitReason.Stage);
        for (int index = 0; index < Capacity; index++)
        {
            if (IsActive(index))
            {
                ReleaseHunters(index);
            }
        }

        _count = 0;
        _boarActive = false;
        _liveCount = 0;
        _spit.Clear();
        _entryLandedAt = float.NegativeInfinity;
        _leapUntil = float.NegativeInfinity;
        _swapImmuneUntil = float.NegativeInfinity;
        _pounce = null;
        _enemies = null;
    }

    private void RefreshSwapImmunity(float now)
    {
        if (_swapImmuneUntil != float.NegativeInfinity)
        {
            bool active = now < _swapImmuneUntil;
            _pets[0].Health.SetExternalInvulnerable(active);
            if (!active)
            {
                _swapImmuneUntil = float.NegativeInfinity;
            }
        }
    }

    public DamageResult ApplyDamage(int petId, float amount, float now, int enemyId)
    {
        RideImpact impact = default;
        return ApplyDamage(petId, amount, now, enemyId, ref impact);
    }

    public DamageResult ApplyDamage(int petId, float amount, float now, int enemyId, ref RideImpact impact)
    {
        int index = IndexOf(petId);
        if (index < 0 || _pets[index].State == PetState.Fallen)
        {
            return DamageResult.None;
        }

        PetAgent pet = _pets[index];
        float damageTaken = Math.Clamp(_pets[0].Stats.PetDamageTaken.Value, 0.1f, 1f);
        if (pet.IsLead)
        {
            ExpireApex(now);
            if (!impact.TryClaim(Ride.Mounted))
            {
                return DamageResult.None;
            }
            ExpireChallenge(now);
            damageTaken *= _bond.ChallengeDamageFactor;
        }
        bool saved = false;
        DamageResult result;
        if (pet.IsLead && _bond.HasLastStand)
        {
            RefreshSwapImmunity(now);
            result = _bond.DamageLead(amount * damageTaken, now, out saved);
        }
        else
        {
            pet.Health.SetExternalInvulnerable(pet.IsLead && now < _swapImmuneUntil);
            result = pet.Health.ApplyDamage(amount * damageTaken, now);
        }

        if (pet.IsLead && (saved || pet.Health.Fraction < pet.HeelAt.Value))
        {
            Ride.Change(RidePhase.OnFoot);
        }
        if (saved)
        {
            CancelEntry();
            CancelMaul();
            _now = now;
            _leapUntil = float.NegativeInfinity;
            _pounce = null;
            bool alreadyHealing = pet.RecoveringAtHeel;
            pet.RecoveringAtHeel = true;
            pet.State = PetState.Heel;
            SetQuarry(pet, 0);
            ReleaseHunters(index);
            _events.Publish(new LastStandTriggered(petId, _bond.StandSeconds));
            if (!alreadyHealing)
            {
                _events.Publish(new PetHeeled(petId));
            }
        }
        else if (result.Killed)
        {
            pet.State = PetState.Fallen;
            _frenzyBuffs[index] = default;
            pet.QuarryId = 0;
            if (pet.IsLead)
            {
                EndApex(ApexExitReason.Fallen);
            }
        }

        if (result.Applied > 0f)
        {
            _events.Publish(new PetHurt(petId, result.Applied, enemyId));
        }

        if (result.Killed)
        {
            ReleaseHunters(index);
            _events.Publish(new PetFell(petId, pet.Position));
        }

        return result;
    }

    public bool SwapTo(Vector3 playerFrom, float now, float seconds)
    {
        if (_count == 0 || EnteringApex || Ride.Mounted)
        {
            return false;
        }

        PetAgent pet = _pets[0];
        if (pet.State == PetState.Fallen)
        {
            AddRescueHeadStart(pet.Id, SwapRescueHeadStart);
            return true;
        }

        _now = now;
        CancelMaul();
        _leapUntil = now + seconds;
        _leapLanding = playerFrom;
        _pounce = null;
        _swapImmuneUntil = _leapUntil + SwapImmunityTrail;
        _intents.PetLeap(new PetLeapIntent(pet.Id, playerFrom, seconds));
        DropHunters(pet.Id);
        _events.Publish(new Swapped(pet.Id, playerFrom, pet.Position, seconds));
        return true;
    }

    internal EnemyAgent MaulTarget(float now, PlayerCombat combat, EnemyRegistry enemies)
    {
        if (_maul != null || !CanUseBond || !(_pets[0].ContactDamage.Value > 0f))
        {
            return null;
        }

        EnemyAgent quarry = BiteTarget(now, combat.Blackboard.PlayerPosition, enemies, combat.LastThrowTargetId);
        if (quarry != null)
        {
            return quarry;
        }

        // A manual cast can still hit a neighbour while the hunt is tracking a distant mark.
        PetAgent lead = _pets[0];
        float nearest = lead.Reach.Value;
        foreach (EnemyAgent enemy in enemies.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden)
            {
                continue;
            }

            float distance = Offset(lead.Position, enemy.Position).Length();
            if (distance <= nearest && (quarry == null || distance < nearest || enemy.Id < quarry.Id))
            {
                nearest = distance;
                quarry = enemy;
            }
        }
        return quarry;
    }

    internal void BeginMaul(Maul cast, EnemyAgent target, float now)
    {
        _maul = cast;
        _maulTargetId = target.Id;
        _maulStart = now;
        _maulHits = 0;
        _maulStun.Base = cast.StunSeconds;
        PetAgent lead = _pets[0];
        lead.State = PetState.Hunt;
        lead.NextBiteAt = MathF.Max(lead.NextBiteAt, now + _spec.BiteInterval);
        SetQuarry(lead, target.Id);
    }

    internal void RetireTargets()
    {
        _lastThrowTargetId = 0;
        _spit.Clear();
        CancelMaul();
        // Let a committed leap finish physically, including Apex and Wild Swap.
        // Its old victim can no longer receive a landing strike.
        _leapTargetId = 0;
        foreach (var pet in Pets)
            SetQuarry(pet, 0);
    }

    private void CancelMaul()
    {
        _maul = null;
        _maulTargetId = 0;
        _maulHits = 0;
        _maulStart = 0f;
    }

    private EnemyAgent LockedTarget(PetAgent lead)
    {
        if (CanUseBond && _enemies.TryGet(_maulTargetId, out EnemyAgent target) && target.IsAlive
            && !target.IsHidden && Offset(lead.Position, target.Position).Length() <= lead.Reach.Value)
        {
            return target;
        }

        CancelMaul();
        return null;
    }

    private void StepMaul(PetAgent lead, float now, EnemySystem enemies, PlayerCombat combat)
    {
        while (_maul != null && LockedTarget(lead) is { } target)
        {
            int ordinal = _maulHits + 1;
            float due = _maulStart + _maul.Offset(ordinal);
            if (now < due)
            {
                return;
            }

            int count = _maul.HitCount;
            _maulHits = ordinal;
            float damage = BiteDamage(lead, 0, due) * _maulMultiplier.Value;
            float applied = Bite(lead, target, damage, now, enemies, combat);
            if (applied > 0f)
            {
                CountBite(lead, 0, target, enemies);
                if (ordinal == count && _maulStun.Value > 0f && target.IsAlive && target.Behaviour is not BossBehaviour)
                {
                    enemies.Stun(target.Id, _maulStun.Value);
                }
            }

            if (ordinal == count || !target.IsAlive)
            {
                CancelMaul();
            }
            _events.Publish(new MaulHit(lead.Id, target.Id, ordinal, count, due, damage, applied));
        }
    }

    internal bool CanPounce(Pounce pounce, EnemySystem enemies) =>
        LeadCanPounce() && FindLeapTarget(pounce.MinReach, pounce.MaxReach, enemies.Registry, out _) is not null;

    internal int CountMarkedInPounceReach(EnemySystem enemies)
    {
        if (Ride?.Mounted == true)
        {
            return 0;
        }
        FindLeapTarget(Pounce.DefaultMinReach, Pounce.DefaultMaxReach, enemies.Registry, out int count);
        return count;
    }

    public bool TryPounce(in Pounce pounce, float now, EnemySystem enemies, PlayerCombat combat)
    {
        if (!LeadCanPounce())
        {
            return false;
        }

        EnemyAgent target = FindLeapTarget(pounce.MinReach, pounce.MaxReach, enemies.Registry, out _);
        if (target is null)
        {
            return false;
        }

        PetAgent pet = _pets[0];
        _pounce = pounce;
        BeginLeap(pet, target, enemies.Registry, now, pounce.LeapSeconds);
        _events.Publish(new PetPounced(pet.Id, target.Id, pet.Position, _leapLanding));
        return true;
    }

    private void BeginLeap(PetAgent pet, EnemyAgent target, EnemyRegistry enemies, float now, float seconds)
    {
        _enemies = enemies;
        _now = now;
        _leapUntil = now + seconds;
        _leapTargetId = target.Id;
        _leapLanding = target.Position;
        _intents.PetLeap(new PetLeapIntent(pet.Id, _leapLanding, seconds));
        ReleaseHunters(0, keepChallenge: EnteringApex);
    }

    private bool LeadCanPounce() => _maul == null && LeadAvailable() && !Ride.Mounted;

    private bool LeadAvailable() => _count != 0 && _leapUntil == float.NegativeInfinity
        && _pets[0].State != PetState.Fallen && !_pets[0].RecoveringAtHeel;

    private EnemyAgent FindLeapTarget(float minReach, float maxReach, EnemyRegistry enemies, out int count,
        bool allowUnmarked = false)
    {
        count = 0;
        if (_count == 0)
        {
            return null;
        }

        Vector3 from = _pets[0].Position;
        float minSquared = minReach * minReach;
        float maxSquared = maxReach * maxReach;
        EnemyAgent nearest = null;
        float best = maxSquared;
        foreach (EnemyAgent enemy in enemies.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden || (!allowUnmarked && !enemy.CrowdControl.IsMarked))
            {
                continue;
            }

            float distance = Offset(from, enemy.Position).LengthSquared();
            if (!(distance >= minSquared && distance <= maxSquared))
            {
                continue;
            }

            count++;
            bool preferMark = nearest != null && enemy.CrowdControl.IsMarked != nearest.CrowdControl.IsMarked;
            if (preferMark && !enemy.CrowdControl.IsMarked)
            {
                continue;
            }
            if (nearest is null || preferMark || distance < best || (distance == best && enemy.Id < nearest.Id))
            {
                nearest = enemy;
                best = distance;
            }
        }

        return nearest;
    }

    private void LandEntry(PetAgent lead, float now, EnemySystem enemies)
    {
        int targetId = _leapTargetId;
        CancelEntry();
        _entryLandedAt = now;
        lead.Position = _leapLanding;
        // The destination is fixed at launch. Only the victims are sampled at impact.
        float radius = _entryRadius.Value;
        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (enemy.IsAlive && !enemy.IsHidden && Offset(_leapLanding, enemy.Position).LengthSquared() <= radius * radius
                && enemies.IsLight(enemy.Id))
            {
                enemies.Stun(enemy.Id, _entryStun.Value);
            }
        }
        _events.Publish(new PetLanded(lead.Id, targetId));
    }

    private void LandPounce(PetAgent pet, float now, EnemySystem enemies, PlayerCombat combat)
    {
        Pounce pounce = _pounce;
        int targetId = _leapTargetId;
        _pounce = null;
        if (pet.State == PetState.Fallen)
        {
            return;
        }

        pet.Position = _leapLanding;
        if (enemies.Registry.TryGet(targetId, out EnemyAgent target) && target.IsAlive && !target.IsHidden)
        {
            float bite = pet.ContactDamage.Value * FrenzyMultiplier(IndexOf(pet.Id), now);
            if (bite > 0f)
            {
                bite *= pounce.BiteMultiplier;
                pet.NextBiteAt = now + _spec.BiteInterval;
                Hits.Strike(pet, target, bite, now, enemies, combat);
                _events.Publish(new PetBit(pet.Id, targetId, bite, isLanding: true));
            }

            if (enemies.IsLight(targetId))
            {
                enemies.Stun(targetId, pounce.KnockdownSeconds);
            }

            if (target.IsAlive)
            {
                pet.State = PetState.Hunt;
                pet.NextRetargetAt = now + RetargetInterval;
                SetQuarry(pet, targetId);
            }
        }

        _events.Publish(new PetLanded(pet.Id, targetId));
    }

    private void Roar(PetAgent pet, EnemySystem enemies)
    {
        float slow = pet.Stats.SwapRoarSlow.Value;
        if (!(slow > 0f))
        {
            return;
        }

        slow = MathF.Min(slow, CrowdControl.MaxSlow);
        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (enemy.IsAlive && Offset(_leapLanding, enemy.Position).LengthSquared() <= RoarRadius * RoarRadius)
            {
                enemies.Slow(enemy.Id, slow, RoarSlowSeconds);
            }
        }

        _events.Publish(new PetRoared(pet.Id, _leapLanding, RoarRadius));
    }

    public void AddRescueHeadStart(int petId, float fraction)
    {
        int index = IndexOf(petId);
        if (index >= 0 && _pets[index].State == PetState.Fallen && fraction > 0f)
        {
            AdvanceRescue(_pets[index], fraction);
        }
    }

    private void AdvanceRescue(PetAgent pet, float fraction)
    {
        float progress = MathF.Min(1f, pet.RescueProgress + fraction);
        if (progress == pet.RescueProgress)
        {
            return;
        }

        pet.RescueProgress = progress;
        _events.Publish(new RescueProgressed(pet.Id, progress));
        if (progress == 1f)
        {
            pet.Health.Restore(pet.Spec.RiseFraction * pet.MaxHp.Value, 0f);
            pet.State = PetState.Heel;
            pet.RecoveringAtHeel = true;
            pet.RescueProgress = 0f;
            _events.Publish(new PetRose(pet.Id));
        }
    }

    public bool BitWithin(int petId, int enemyId, float now, float seconds)
    {
        return IndexOf(petId) >= 0 && _enemies is not null
            && _enemies.TryGet(enemyId, out EnemyAgent enemy)
            && WasBitten(enemy.Blackboard, petId, now, seconds);
    }

    internal bool CanChallenge(float now) => CanUseBond && now >= _bond.ChallengeUntil && float.IsFinite(now);

    internal void BeginChallenge(Challenge effect, float now, EnemySystem enemies)
    {
        ExpireChallenge(now);
        _now = now;
        _challengeEnemies = enemies;
        PetAgent lead = _pets[0];
        float radius = _bond.StartChallenge(effect, now);
        int count = 0;
        foreach (EnemyAgent enemy in enemies.Registry.Alive)
        {
            if (EnemySystem.CanChallenge(enemy)
                && Offset(lead.Position, enemy.Position).LengthSquared() <= radius * radius)
            {
                enemies.SetChallenge(enemy, lead);
                count++;
            }
        }

        // Release occupied slots, preserving bite memory for ordinary evaluation at expiry.
        ReviewHunters(enemies.Registry, _playerPosition, now);
        _events.Publish(new ChallengeChanged(lead.Id, true, _bond.ChallengeUntil, count));
    }

    internal PetAgent ChallengeQuarry(EnemyAgent enemy) =>
        _challengeEnemies != null && enemy.Blackboard.ChallengePetId == _pets[0].Id ? _pets[0] : null;

    private void ExpireChallenge(float now)
    {
        if (_challengeEnemies != null && now >= _bond.ChallengeUntil)
        {
            EndChallenge();
        }
    }

    private void EndChallenge()
    {
        if (_challengeEnemies == null)
        {
            return;
        }

        int id = _pets[0].Id;
        foreach (EnemyAgent enemy in _challengeEnemies.Registry.Alive)
        {
            if (enemy.Blackboard.ChallengePetId == id)
            {
                _challengeEnemies.SetChallenge(enemy, null);
            }
        }
        _challengeEnemies = null;
        _bond.StopChallenge();
        _events.Publish(new ChallengeChanged(id, false, 0f, 0));
    }

    public int HuntersOf(int petId)
    {
        int index = IndexOf(petId);
        int count = 0;
        if (index >= 0)
        {
            for (int slot = 0; slot < MaxHunters; slot++)
            {
                if (_hunters[index, slot] != 0)
                {
                    count++;
                }
            }
        }

        return count;
    }

    public void DropHunters(int petId)
    {
        if (_count != 0 && _pets[0].Id == petId)
        {
            ReleaseHunters(0);
        }
    }

    private void ReleaseHunters(int index, bool keepChallenge = false)
    {
        if (index == 0 && !keepChallenge)
        {
            EndChallenge();
        }
        int petId = _pets[index].Id;
        Span<int> dropped = stackalloc int[MaxHunters];
        for (int slot = 0; slot < MaxHunters; slot++)
        {
            int enemyId = _hunters[index, slot];
            dropped[slot] = enemyId;
            _hunters[index, slot] = 0;
            if (enemyId != 0 && _enemies is not null && _enemies.TryGet(enemyId, out EnemyAgent enemy))
            {
                enemy.Blackboard.PetHuntSuppressedUntil = _now + HuntMemory;
            }
        }

        foreach (int enemyId in dropped)
        {
            if (enemyId != 0)
            {
                _events.Publish(new PetHunted(petId, enemyId, false));
            }
        }
    }

    internal void ReviewHunters(EnemyRegistry enemies, Vector3 player, float now)
    {
        _enemies = enemies;
        _now = now;
        ExpireChallenge(now);
        for (int index = 0; index < Capacity; index++)
        {
            if (!IsActive(index))
            {
                continue;
            }

            for (int slot = 0; slot < MaxHunters; slot++)
            {
                int enemyId = _hunters[index, slot];
                if (enemyId != 0 && (!enemies.TryGet(enemyId, out EnemyAgent enemy)
                    || !CanHunt(enemy, _pets[index], player)))
                {
                    ReleaseHunter(index, slot);
                }
            }
        }
    }

    internal PetAgent HuntQuarry(EnemyAgent enemy, Vector3 player)
    {
        for (int index = 0; index < Capacity; index++)
        {
            PetAgent pet = _pets[index];
            if (!IsActive(index) || !CanHunt(enemy, pet, player))
            {
                continue;
            }

            for (int slot = 0; slot < MaxHunters; slot++)
            {
                if (_hunters[index, slot] == enemy.Id)
                {
                    return pet;
                }
            }

            for (int slot = 0; slot < MaxHunters; slot++)
            {
                if (_hunters[index, slot] == 0)
                {
                    _hunters[index, slot] = enemy.Id;
                    _events.Publish(new PetHunted(pet.Id, enemy.Id, true));
                    return pet;
                }
            }
        }

        return null;
    }

    private bool CanHunt(EnemyAgent enemy, PetAgent pet, Vector3 player)
    {
        EnemyBlackboard board = enemy.Blackboard;
        return enemy.IsAlive && board.ChallengePetId == 0
            && enemy.Behaviour is not BossBehaviour
            && enemy.Spec.Behaviour is EnemyBehaviourKind.Chaser or EnemyBehaviourKind.Lunger
            && pet.State != PetState.Fallen
            && (!pet.IsLead || (_pounce is null && !EnteringApex && !_bond.Retreating))
            && _now >= board.PetHuntSuppressedUntil
            && WasBitten(board, pet.Id, _now, HuntMemory)
            && Offset(enemy.Position, pet.Position).LengthSquared()
                < Offset(enemy.Position, player).LengthSquared();
    }

    private static bool WasBitten(EnemyBlackboard board, int petId, float now, float seconds)
    {
        float age = now - board.LastBitAt;
        return board.LastBitBy == petId && age >= 0f && age < seconds;
    }

    private void ReleaseHunter(int index, int slot)
    {
        int enemyId = _hunters[index, slot];
        _hunters[index, slot] = 0;
        _events.Publish(new PetHunted(_pets[index].Id, enemyId, false));
    }

    private int IndexOf(int petId)
    {
        for (int index = 0; index < Capacity; index++)
        {
            if (IsActive(index) && _pets[index].Id == petId)
            {
                return index;
            }
        }

        return -1;
    }

    public bool CanUseBond => !InPassage && LeadAvailable()
        && _pets[0].Health.Fraction >= _pets[0].HeelAt.Value;

    public void RefreshBondTriggers(CombatBlackboard board, float now, EnemyRegistry enemies, int throwTargetId)
    {
        if (!CanUseBond)
        {
            board.Bond = default;
            return;
        }

        Vector3 player = board.PlayerPosition;
        PetAgent lead = _pets[0];
        bool markedBite = _maul == null && BiteReady(lead, 0, now)
            && BiteTarget(now, player, enemies, throwTargetId) is { } target && target.CrowdControl.IsMarked;
        board.Bond = new BondReadings(markedBite, player, lead.Position, enemies);
    }

    // Predict the same quarry as Tick without advancing the retarget timer or publishing a change.
    private EnemyAgent BiteTarget(float now, Vector3 player, EnemyRegistry enemies, int throwTargetId)
    {
        if (!CanUseBond || !(_pets[0].ContactDamage.Value > 0f))
        {
            return null;
        }

        PetAgent lead = _pets[0];
        EnemyAgent target = SelectQuarry(lead, now, player, enemies, throwTargetId,
            SwitchToThrow(throwTargetId, enemies), out _);
        return target != null && Offset(lead.Position, target.Position).Length() <= lead.Reach.Value ? target : null;
    }

    private EnemyAgent ChooseQuarry(PetAgent pet, float now, Vector3 player, EnemySystem enemies,
        int throwTargetId, bool switchToThrow)
    {
        EnemyAgent quarry = SelectQuarry(pet, now, player, enemies.Registry, throwTargetId, switchToThrow, out bool refresh);
        if (refresh)
        {
            pet.NextRetargetAt = now + RetargetInterval;
        }

        int id = quarry?.Id ?? 0;
        pet.State = id == 0 ? PetState.Heel : PetState.Hunt;
        SetQuarry(pet, id);
        return quarry;
    }

    private static EnemyAgent SelectQuarry(PetAgent pet, float now, Vector3 player, EnemyRegistry enemies,
        int throwTargetId, bool switchToThrow, out bool refresh)
    {
        if (!switchToThrow && now < pet.NextRetargetAt && enemies.TryGet(pet.QuarryId, out EnemyAgent current)
            && current.IsAlive && !current.IsHidden)
        {
            refresh = false;
            return current;
        }

        refresh = true;
        return FindQuarry(pet, player, throwTargetId, enemies);
    }

    private bool SwitchToThrow(int id, EnemyRegistry enemies) => id != _lastThrowTargetId && id > 0
        && enemies != null && enemies.TryGet(id, out EnemyAgent enemy) && enemy.IsAlive
        && !enemy.IsHidden && enemy.CrowdControl.IsMarked;

    private void SetQuarry(PetAgent pet, int id)
    {
        if (pet.QuarryId != id)
        {
            pet.QuarryId = id;
            _events.Publish(new PetRetargeted(pet.Id, id));
        }
    }

    // BT-03 rule 2: the last throw's target while marked, then the marked enemy nearest the
    // animal, then the enemy nearest the player — anywhere in the arena.
    private static EnemyAgent FindQuarry(PetAgent pet, Vector3 player, int throwTargetId, EnemyRegistry enemies)
    {
        if (enemies.TryGet(throwTargetId, out EnemyAgent thrown) && thrown.IsAlive && !thrown.IsHidden && thrown.CrowdControl.IsMarked)
        {
            return thrown;
        }

        EnemyAgent nearest = null;
        EnemyAgent marked = null;
        float nearestDistance = float.PositiveInfinity;
        float markedDistance = float.PositiveInfinity;
        foreach (EnemyAgent enemy in enemies.Alive)
        {
            if (!enemy.IsAlive || enemy.IsHidden)
            {
                continue;
            }

            float playerDistance = Offset(player, enemy.Position).LengthSquared();
            if (playerDistance < nearestDistance)
            {
                nearest = enemy;
                nearestDistance = playerDistance;
            }

            if (enemy.CrowdControl.IsMarked)
            {
                float petDistance = Offset(pet.Position, enemy.Position).LengthSquared();
                if (petDistance < markedDistance)
                {
                    marked = enemy;
                    markedDistance = petDistance;
                }
            }
        }

        return marked ?? nearest;
    }

    private static Vector2 Offset(Vector3 from, Vector3 to) => new Vector2(to.X - from.X, to.Z - from.Z);

    private Vector3 _leapFrom;
    private float _travelElapsed, _travelDuration;

    internal void ResolvePose(int id, Vector3 position, Vector3 from, float elapsed)
    {
        int index = IndexOf(id);
        if (index >= 0)
            _pets[index].Position = position;
        if (index == 0)
        {
            _leapFrom = from;
            _travelElapsed = elapsed;
        }
    }

    internal void Carry(HeroCarry c, EnemySystem enemies, ChargeSkill charge)
    {
        _bond.Carry(c);
        if (c.Reading)
        {
            _challengeEnemies = _bond.ChallengeUntil > c.Now ? enemies : null;
            // Resolve membership and share modifiers before reading any current HP.
            _restoring = _spawnAnnounced = true;
            MatchPackSize();
            MatchBoar();
            _spawnAnnounced = _restoring = false;
        }
        // A later pack purchase uses the original arrival direction, even after turning.
        // Keep its last sensed centre separate from the controller's post-step pose.
        var spawn = c.Direction("packOrigin", new Vector2(_spawnFacing.X, _spawnFacing.Z));
        var sample = c.Point("packSample", _playerPosition);
        var facing = c.Direction("formation", FormationFacing);
        var leadFacing = c.Direction("leadFacing", _leadFacing);
        float leap = c.Until("swapLeap", _leapUntil, charge.TravelDuration);
        float immunity = c.Until("swapProtection", _swapImmuneUntil, charge.TravelDuration + SwapImmunityTrail);
        HeroCarry.Require(leap > 0 ? leap == charge.GlideEndsAt && MathF.Abs(immunity - leap - SwapImmunityTrail) < .0001f :
            immunity <= c.Now + SwapImmunityTrail, "swap leap");
        if (leap > 0)
        {
            var landing = c.Point("landing", _leapLanding);
            float elapsed = c.Scalar("leapSample", _travelElapsed, charge.TravelDuration);
            var from = elapsed > 0 ? c.Point("leapFrom", _leapFrom) : default;
            if (c.Reading)
            {
                _leapLanding = landing;
                _leapFrom = from;
                _travelDuration = charge.TravelDuration;
                _travelElapsed = elapsed;
            }
        }
        if (c.Reading)
        {
            _spawnFacing = new Vector3(spawn.X, 0, spawn.Y);
            _playerPosition = sample;
            _formation.Restore(facing);
            _leadFacing = leadFacing;
            _leapUntil = leap > 0 ? leap : float.NegativeInfinity;
            _swapImmuneUntil = immunity > 0 ? immunity : float.NegativeInfinity;
        }
        c.Count("pack", _liveCount, _liveCount, _liveCount);
        int ids = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (!IsActive(i))
                continue;
            var pet = _pets[i];
            int id = c.Count(pet.Kind.ToString(), pet.Id, _liveCount, 1);
            HeroCarry.Require((ids & (1 << id)) == 0 && pet.IsLead == (id == 1), "pet identity");
            ids |= 1 << id;
            var position = c.Point("pet", pet.Position);
            if (pet.IsLead && Ride.Mounted)
                HeroCarry.Require(MathF.Abs(position.Y) <= .1f && leap == 0, "mounted pose");
            float hp = c.Scalar("petHp", pet.Health.Current, pet.MaxHp.Value);
            bool fallen = c.Flag("fallen", pet.State == PetState.Fallen);
            bool healing = c.Flag("heel", pet.RecoveringAtHeel);
            float rescue = c.Scalar("rescue", pet.RescueProgress, fallen ? 1 : 0);
            HeroCarry.Require(rescue < 1 && fallen == (hp == 0) && (!pet.IsLead || !fallen || immunity == 0), "pet rescue");
            HeroCarry.Require(!pet.IsLead || (!fallen || _bond.ApexUntil == 0 && leap == 0) &&
                (Ride.Phase == RidePhase.OnFoot || !healing && hp / pet.MaxHp.Value >= pet.HeelAt.Value), "mount");
            float bite = c.Until("bite", pet.NextBiteAt, pet.Spec.IsRanged ? pet.Spec.SpitInterval : pet.Spec.BiteInterval);
            double bites = c.Number("bites", _biteCounts[i], 0, int.MaxValue);
            HeroCarry.Require((int)bites == bites, "bite count");
            float until = c.Until("frenzy", _frenzyBuffs[i].Until, fallen ? 0 : c.Stats.FrenzySeconds.Value);
            float bonus = 0;
            if (until > 0)
            {
                c.Active<Frenzy>(out _, until);
                bonus = c.Scalar("bonus", _frenzyBuffs[i].Bonus, c.Stats.FrenzyBonus.Value, float.Epsilon);
            }
            if (c.Reading)
            {
                pet.Id = id;
                pet.Position = position;
                pet.Health.Restore(hp, 0);
                pet.State = fallen ? PetState.Fallen : PetState.Heel;
                pet.RecoveringAtHeel = healing;
                pet.RescueProgress = rescue;
                pet.NextBiteAt = bite;
                _biteCounts[i] = (long)bites;
                _frenzyBuffs[i] = (bonus, until);
            }
            pet.Health.Carry(c, pet.IsLead && immunity > 0, pet.IsLead && _bond.SpentStand && !fallen ? _bond.StandSeconds : 0);
        }
    }

    internal void PresentOpening()
    {
        _spawnAnnounced = true;
        foreach (var pet in Pets)
        {
            var body = new PetSpawned(pet.Id, pet.Position, null, pet.Health.Fraction, pet.IsLead, pet.Kind);
            _events.Publish(new ArenaPetBound(body, pet.State == PetState.Fallen,
                pet.RescueProgress, pet.RecoveringAtHeel, MathF.Max(0, _frenzyBuffs[IndexOf(pet.Id)].Until - _now),
                pet.IsLead && _travelElapsed > 0 ? _travelDuration : 0, _leapLanding, _leapFrom, _travelElapsed,
                pet.IsLead && Ride.Mounted, pet.IsLead ? pet.Health.HitProtectionRemaining : 0));
        }
    }
}
