using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Composition;
using UnityEngine;
using UnityEngine.SceneManagement;
using Tier = Soulvail.Game.Composition.MobilePresentation.Tier;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    // Same prepared attempt, same input and facts, including the first Double Boss.
    // Keep comparison outside the allocation test. This intentionally records history.
    [Test]
    public void PresentationCannotChangeArena([ValueSource(nameof(Paths))] string key)
    {
        const int seed = 4;
        var path = _catalog.Path(new ContentId("path." + key));
        var opening = First(path.CharacterId, seed);
        var expected = new List<object>();
        var boundaries = new List<ArenaSnapshot>();
        var rate = Application.targetFrameRate;
        try
        {
            foreach (Tier tier in Enum.GetValues(typeof(Tier)))
            {
                var policy = new MobilePresentation(tier);
                Application.targetFrameRate = policy.FrameRate(false);
                int step = 0, cursor = 0, boundary = 0;
                void Compare<T>(T value) where T : struct
                {
                    if (tier == Tier.Low)
                        expected.Add(value);
                    else if (cursor >= expected.Count || !value.Equals(expected[cursor]))
                        Assert.Fail($"{tier} diverged at step {step}, item {cursor}: {value}");
                    cursor++;
                }

                Start(seed, opening: opening);
                _hub.Subscribe<ArenaWarning>(e => Compare((step, e.Ordinal, e.Position, e.Progress)));
                _hub.Subscribe<EnemySpawned>(e => Compare((step, e.Id, e.SpecId)));
                _hub.Subscribe<SkillCast>(e => Compare((step, e.SkillId)));
                _hub.Subscribe<ProjectileFired>(e => Compare((step, e.Id, e.Origin, e.Target, e.FlightTime)));
                var recorder = _run.OpeningRecorder;
                for (int wave = 1; wave <= 20; wave++)
                {
                    float start = State.ArenaCombatSeconds;
                    while (State.ArenaWave == wave)
                    {
                        if (++step > 30000)
                            Assert.Fail($"Stalled in wave {wave}");
                        float age = State.ArenaCombatSeconds - start;
                        _combat.Health.Heal(1000);
                        if (age > 13)
                            foreach (var actor in _enemies.Registry.Alive)
                                if (actor.IsAlive)
                                    _enemies.ApplyGuardPiercingDamage(actor.Id, 10000, State.Time, _combat);
                        Step(close: age > 8);
                        Compare((State.ArenaObjective, State.ArenaWarnings, State.ArenaReleased, State.EnemyCount,
                            State.ArenaBossHealth, State.ArenaBossFraction(2), State.InFlightProjectiles));
                        Compare((State.Time, State.PlayerPosition, State.PlayerHp, State.PlayerShield, State.Xp,
                            State.Level, State.SkillPoints, State.MovementSkillCooldownFraction));
                        foreach (var actor in _enemies.Registry.Alive)
                            Compare((actor.Id, actor.Position, actor.Health.Current, actor.IsSummon));
                        for (int i = 0; i < State.OwnedActiveCount; i++)
                            Compare((State.SkillIdAt(i), State.SkillCooldownFraction(i)));
                        if (!recorder.NeedsCapture)
                            continue;
                        var saved = Accept();
                        if (tier == Tier.Low)
                            boundaries.Add(saved);
                        else
                            Assert.IsTrue(saved.Matches(boundaries[boundary]), $"{tier} wave {wave} boundary {boundary}");
                        boundary++;
                    }
                    if (wave == 12)
                    {
                        _run.ChoosePath(path.Id);
                        _catalog.TryGetTreeFor(State.CharacterId, out var tree);
                        foreach (var branch in tree.Branches.Concat(path.Skills.Select(skill => skill.Ranks)))
                            for (int rank = 1; rank <= branch.TierCount; rank++)
                                _run.TakeNode(branch.Tier(rank)[0]);
                        _run.SettleFullTree();
                    }
                }
                Assert.AreEqual(expected.Count, cursor);
                Assert.AreEqual(boundaries.Count, boundary);
                Assert.AreEqual(310, State.ArenaTotals.BaseDue);
                Stop();
            }
        }
        finally
        {
            Application.targetFrameRate = rate;
        }
    }
}
