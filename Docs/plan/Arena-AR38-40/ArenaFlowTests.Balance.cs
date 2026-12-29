using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Core.Ports;
using Soulvail.Core.Combat;
using Soulvail.Core.Director;
using Soulvail.Tests.Core.Support;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test, Timeout(900000)]
    public void Balance()
    {
        var dir = Environment.GetEnvironmentVariable("BALANCE");
        var styles = Environment.GetEnvironmentVariable("STYLES").Split(',');
        int count = int.Parse(Environment.GetEnvironmentVariable("SEEDS"));
        var replayFile = Path.Combine(dir, "deaths.csv");
        var deaths = File.Exists(replayFile) ? File.ReadLines(replayFile).Skip(1).Select(line => line.Split(','))
            .ToDictionary(row => (int.Parse(row[1]), row[0]), row => (int.Parse(row[2]), float.Parse(row[3], System.Globalization.CultureInfo.InvariantCulture)))
            : new Dictionary<(int, string), (int, float)>();
        var jobs = from seed in Enumerable.Range(0, count)
                   from key in Paths
                   from style in styles
                   where !style.StartsWith("step") || deaths.ContainsKey((seed, key))
                   select (seed, key, style);
        var results = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 8 }, job =>
        {
            var play = new ArenaFlowTests { _catalog = _catalog };
            Array.Copy(_pads, play._pads, _pads.Length);
            try
            {
                deaths.TryGetValue((job.seed, job.key), out var death);
                results.Add(play.Measure(job.seed, job.key, job.style, death));
            }
            catch (Exception ex)
            {
                throw new Exception(job.ToString(), ex);
            }
            finally
            {
                play.Stop();
            }
        });
        File.WriteAllText(Path.Combine(dir, "runs.csv"),
            "style,path,seed,wave,card,first,clear,seconds,elapsed,level,points,ranks,pre,post,heal,hurt,base,bosses,attacks,casts,still,travel,empty,immune,bodies,shots,basicKills,basicHits,hitList,support,tells,firstHit,firstDeath,xp,help,planned,release,lastHit,marks,guards,hash\n"
            + string.Concat(results.OrderBy(s => s, StringComparer.Ordinal)));
    }

    private static Vector3 Clamp(Vector3 p) => new(Math.Clamp(p.X, -17.3f, 17.3f), 0, Math.Clamp(p.Z, -17.3f, 17.3f));

    private void Integrate(PetSystem pets)
    {
        _world.EnemyCount = _world.PetCount = 0;
        foreach (var a in _enemies.Registry.Alive)
        {
            if (!a.IsAlive)
                continue;
            ref var sense = ref _world.AddEnemy();
            sense = default;
            sense.Id = a.Id;
            sense.Position = a.Position;
            foreach (var move in _intents.EnemyMoves)
                if (move.Id == a.Id)
                {
                    sense.Velocity = move.Velocity;
                    sense.Position = Clamp(move.LandingPosition ?? (a.Position + move.Velocity * _world.Dt));
                }
            foreach (var shove in _intents.Knockbacks)
                if (shove.Id == a.Id)
                    sense.Position = Clamp(sense.Position + new Vector3(shove.DirectionXZ.X, 0, shove.DirectionXZ.Y) * shove.Distance);
            var toward = _world.PlayerPosition - sense.Position;
            sense.PathDirectionToPlayer = new Vector2(toward.X, toward.Z) / Math.Max(.001f, toward.Length());
            sense.HasLineOfSight = true;
        }
        if (pets == null)
            return;
        foreach (var pet in pets.Pets)
        {
            ref var sense = ref _world.AddPet();
            sense = default;
            sense.Id = pet.Id;
            sense.Position = pet.Position;
            foreach (var move in _intents.PetMoves)
                if (move.Id == pet.Id)
                    sense.Position = Clamp(pet.Position + move.Velocity * _world.Dt);
            foreach (var leap in _intents.PetLeaps)
                if (leap.PetId == pet.Id)
                    sense.Position = Clamp(leap.To);
        }
    }

    private string Measure(int seed, string key, string style, (int Wave, float Age) death)
    {
        var path = _catalog.Path(new ContentId("path." + key));
        _hub = new DomainEventHub();
        _random = new SeededRandom(seed);
        _intents = new IntentBuffer();
        _run = new RunSession(_catalog, _random, _hub, _intents,
            new RunRecorder(_random, new FixedClock(default), _hub), 64, 18, 32);
        _run.Start(RunConfig.ArenaPractice(path.CharacterId, seed));
        _enemies = Read<EnemySystem>("Enemies");
        _combat = Read<PlayerCombat>("Combat");
        _world = new WorldSnapshot(64) { PlayerPosition = new Vector3(0, 0, -6), Dt = .05f, SpawnPoints = _pads, ClearApproach = (_, _, _) => true };
        var pets = Read<PetSystem>("Pets");
        bool lab = style.StartsWith("lab-");
        bool carry = style.StartsWith("carry-");
        int step = style.StartsWith("step") ? int.Parse(style.Substring(4)) : -1;
        string policy = step >= 0 ? "normal" : lab || carry ? style.Substring(style.IndexOf('-') + 1) : style;
        // Earn the full build normally, then trade decisions for a fixed-radius orbit.
        bool switchAtCap = style.StartsWith("switch-");
        var pilot = new ArenaPilot(_run, _enemies, _hub, switchAtCap ? "normal" :
            lab && policy == "normal" ? "walk" : policy);
        int attacks = 0, casts = 0, support = 0, tells = 0, xp = 0, marks = 0;
        float hurt = 0, age = 0, firstHit = 0, firstDeath = 0, release = 0, lastHit = 0;
        var hits = new Dictionary<int, int>();
        var basics = new List<int>();
        _hub.Subscribe<EnemySpawned>(x =>
        {
            if (x.SpecId.Value is "enemy.frog" or "enemy.scorpion")
                hits[x.Id] = 0;
            if (x.SpecId.Value is "enemy.shaman" or "enemy.jackal-priest")
                support++;
            release = age;
        });
        _hub.Subscribe<PlayerAttacked>(_ => attacks++);
        _hub.Subscribe<CrescentStarted>(_ => attacks++);
        _hub.Subscribe<SkillCast>(_ => casts++);
        _hub.Subscribe<XpChanged>(e => xp += (int)e.Gained);
        _hub.Subscribe<PlayerDamaged>(x => { hurt += x.ToHp; if (x.ToHp > 0) lastHit = age; });
        _hub.Subscribe<EnemyTelegraph>(_ => tells++);
        _hub.Subscribe<ArenaStrikeCue>(e => { if (e.Phase == StrikePhase.Warning && e.Progress == 0) marks++; });
        _hub.Subscribe<EnemyDamaged>(x =>
        {
            if (x.Amount > 0 && firstHit == 0)
                firstHit = age;
            if (hits.ContainsKey(x.Id) && x.Amount > 0)
                hits[x.Id]++;
        });
        _hub.Subscribe<EnemyDied>(x =>
        {
            if (firstDeath == 0)
                firstDeath = age;
            if (hits.TryGetValue(x.Id, out int n))
                basics.Add(n);
        });
        var output = new System.Text.StringBuilder();
        var dash = Vector3.Zero;
        float left = 0;
        Step();
        for (int w = 1; w <= (lab || carry ? 36 : step >= 0 ? death.Wave : 35); w++)
        {
            if (switchAtCap && w == 13)
            {
                if (State.TakenNodeCount != 29)
                    throw new Exception("incomplete " + State.TakenNodeCount);
                pilot = new ArenaPilot(_run, _enemies, _hub, style.Substring(7));
            }
            bool prep = (lab || carry) && w <= 12;
            if (lab || carry && w <= 13)
                _combat.Health.Heal(10000);
            var plan = State.FreezeArenaPlan();
            float start = State.ArenaCombatSeconds;
            age = hurt = firstHit = firstDeath = lastHit = release = 0;
            attacks = casts = support = tells = marks = 0;
            hits.Clear();
            basics.Clear();
            float still = 0, empty = 0, immune = 0, travel = 0;
            int bodies = 0, shots = 0, help = 0;
            bool attempted = false;
            while (_run.IsRunning && State.ArenaWave == w)
            {
                if (age > 190)
                {
                    File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("BALANCE"), $"{style}-{key}-{seed}.txt"),
                        $"{w} {plan.Objective} {State.ArenaPhase} {State.PlayerPosition} {State.ArenaReleased}/{plan.Arrivals.Count} {State.ArenaWarnings} {State.EnemiesLeft} " +
                        string.Join(" ", _enemies.Registry.Alive.ToArray().Select(e => $"{e.Spec.Id}:{e.Position}:{e.Health.Current}:{e.IsVulnerable}")));
                    return output.ToString();
                }

                bool resting = State.ArenaPhase == ArenaRunPhase.Rest;
                bool fight = State.ArenaPhase == ArenaRunPhase.Combat;
                if (!fight && State.ArenaTotals.Cleared == w)
                {
                    if (w == 12 && style != "weak" && State.TakenNodeCount != 29)
                        throw new Exception("incomplete " + State.TakenNodeCount);
                }
                if (prep || lab && _combat.Health.Fraction < .2f)
                {
                    if (!prep && fight)
                        help++;
                    _combat.Health.Heal(10000);
                }
                if (prep && age > 160)
                    _world.PlayerPosition = new Vector3(0, 0, (int)age % 2 == 0 ? 6 : -6);
                if (prep)
                    foreach (var a in _enemies.Registry.Alive)
                        if (a.IsAlive)
                            _enemies.ApplyGuardPiercingDamage(a.Id, 10000, State.Time, _combat);
                _world.MoveInput = prep ? default : pilot.Move();
                // 0..7 walk, 8 exact replay, 9..16 one movement request,
                // 17..24 walk sooner. Leave the regular pilot active otherwise.
                if (step >= 0 && step != 8 && w == death.Wave && fight &&
                    age >= death.Age - (step >= 17 ? 3f : 1.5f) && age <= death.Age + 1)
                {
                    float angle = (step < 8 ? step : (step - 9) % 8) * MathF.PI / 4;
                    _world.MoveInput = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                    if (step is >= 9 and < 17 && !attempted && age >= death.Age - .6f)
                    {
                        attempted = true;
                        _run.MovementSkill();
                    }
                }
                if (fight)
                {
                    if (_world.MoveInput == default)
                        still += _world.Dt;
                    if (_enemies.LivingCount() == 0)
                        empty += _world.Dt;
                    foreach (var a in _enemies.Registry.Alive)
                        if (a.IsAlive && a.Behaviour is BossBehaviour { IsInBeat: true })
                        {
                            immune += _world.Dt;
                            break;
                        }
                }
                Integrate(pets);
                _intents.Clear();
                _run.Tick(_world);
                _world.PlayerVelocity = _intents.HasPlayerMove ? _intents.PlayerMove.Velocity : default;
                if (_intents.HasCharge)
                {
                    var c = _intents.Charge;
                    left = c.Duration;
                    dash = new Vector3(c.DirectionXZ.X, 0, c.DirectionXZ.Y) * (c.Distance / left);
                }
                if (left > 0)
                {
                    _world.PlayerVelocity = dash * (Math.Min(left, _world.Dt) / _world.Dt);
                    left = Math.Max(0, left - _world.Dt);
                }
                _world.PlayerPosition = Clamp(_world.PlayerPosition + _world.PlayerVelocity * _world.Dt);
                if (fight)
                    travel += _world.PlayerVelocity.Length() * _world.Dt;
                if (_run.IsRunning)
                    foreach (var probe in _intents.BindProbes)
                        _run.ReportBindAnchor(probe.TargetId, false, default);
                age = State.ArenaCombatSeconds - start;
                bodies = Math.Max(bodies, _enemies.LivingCount() + State.ArenaWarnings);
                shots = Math.Max(shots, State.InFlightProjectiles);
                if (age >= 80 && age < 80.06f && style == "lab-normal")
                    File.AppendAllText(Path.Combine(Environment.GetEnvironmentVariable("BALANCE"), $"{key}-{seed}.trace"),
                        $"{w} {plan.Objective} {State.PlayerPosition} target={_combat.Targeter.CurrentTargetId} range={_combat.Weapon.Range.Value} {State.ArenaReleased}/{plan.Arrivals.Count} {State.ArenaWarnings} {State.EnemiesLeft} " +
                        string.Join(" ", _enemies.Registry.Alive.ToArray().Select(e => $"{e.Id}-{e.Spec.Id}:{e.Position}:{e.Health.Current}:{e.IsVulnerable}")) + "\n");
                if (bodies > 18 || shots > 32)
                    throw new Exception($"capacity {w} {bodies} {shots}");
                if (State.ArenaWave != w || resting && _run.IsRunning)
                    continue;
                bool clear = State.ArenaTotals.Cleared == w;
                if (!clear && _run.IsRunning && (age < 160 || prep && age < 189))
                    continue;
                var t = State.ArenaTotals;
                float heal = clear ? State.ArenaBossRecovery : 0;
                var pre = 100 * (State.PlayerHp - heal) / State.PlayerMaxHp;
                if (!prep && (step < 0 || w == death.Wave))
                    output.AppendLine(FormattableString.Invariant($"{style},{key},{seed},{w},{plan.Objective},{plan.Arrivals[0].Id},{(clear ? 1 : 0)},{age:F2},{t.Elapsed:F2},{State.Level},{State.SkillPoints},{State.TakenNodeCount},{pre:F2},{100 * State.PlayerHpFraction:F2},{heal:F2},{hurt:F2},{t.BaseDue},{t.Bosses},{attacks},{casts},{still:F2},{travel:F1},{empty:F2},{immune:F2},{bodies},{shots},{basics.Count},{basics.Sum()},{string.Join("|", basics)},{support},{tells},{firstHit:F2},{firstDeath:F2},{xp},{help},{plan.Arrivals.Count},{release:F2},{lastHit:F2},{marks},{plan.Arrivals.Count(a => a.Id.Value == "enemy.mossguard")},{plan.Random.Spawn}"));
                if (!clear)
                {
                    if (!lab || !_run.IsRunning)
                        return output.ToString();
                    prep = true;
                    _world.PlayerPosition = default;
                    continue;
                }

                if (State.SkillPoints > 0 && (style != "bank" || w >= 12) && (style != "weak" || w <= 1))
                {
                    if (State.IsPathChoiceOpen)
                        _run.ChoosePath(path.Id);
                    foreach (var branch in ArenaPilot.Branches(_catalog, path, State))
                        for (int tier = 1; tier <= branch.TierCount && State.SkillPoints > 0; tier++)
                        {
                            var id = branch.Tier(tier)[0];
                            if (State.IsNodeAvailable(id))
                                _run.TakeNode(id);
                        }
                    _run.SettleFullTree();
                }
            }
        }
        return output.ToString();
    }
}
