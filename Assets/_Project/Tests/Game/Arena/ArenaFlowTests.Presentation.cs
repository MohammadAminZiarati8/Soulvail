using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Game.Authoring;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using Tier = Soulvail.Game.Composition.MobilePresentation.Tier;

namespace Soulvail.Tests.Game.Arena;

public sealed partial class ArenaFlowTests
{
    [Test]
    public void SurvivorSkinIsTheBodyAcrossTheRoster()
    {
        using var boot = PackleaderPathTests.Boot();
        var looks = boot.Resolve<EnemyLookBook>();
        var ids = new HashSet<ContentId>();
        foreach (var row in _catalog.Mode(ArenaSnapshot.Mode).Roster)
        {
            ids.Add(row.SpecId);
            if (_catalog.Enemy(row.SpecId).Brood is { } brood)
                ids.Add(brood.Child);
        }
        ids.Add(new ContentId("enemy.scorpling"));
        foreach (var id in ids)
        {
            var body = looks.For(id).Body;
            Assert.IsNotNull(body, id.Value);
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.IsNotNull(skin, id.Value);
            using var feedback = new SerializedObject(body.Feedback);
            Assert.AreEqual(feedback.FindProperty("_renderer").objectReferenceValue, skin, id.Value);
            Assert.AreEqual(1, skin.sharedMesh.subMeshCount, id.Value);
            Assert.IsTrue(skin.sharedMaterial.HasProperty("_BaseColor"), id.Value);
        }
        TestContext.WriteLine($"Survivor skins checked: {ids.Count}");
    }

    [TestCase(ArenaObjective.Normal, 11, "NORMAL", "CLEAR ALL")]
    [TestCase(ArenaObjective.Horde, 11, "HORDE", "CLEAR ALL")]
    [TestCase(ArenaObjective.Elite, 11, "ELITE", "CLEAR ALL")]
    [TestCase(ArenaObjective.Ambush, 11, "AMBUSH", "CLEAR ALL")]
    [TestCase(ArenaObjective.Hazard, 11, "HAZARD", "CLEAR ALL")]
    [TestCase(ArenaObjective.Hunt, 11, "HUNT", "KILL MARKED")]
    [TestCase(ArenaObjective.Survival, 11, "SURVIVE", "SURVIVE")]
    [TestCase(ArenaObjective.Boss, 15, "BOSS", "DEFEAT")]
    [TestCase(ArenaObjective.DoubleBoss, 20, "DUO", "DEFEAT")]
    public void ObjectiveChipOnAdmissionAndReplay(ArenaObjective card, int wave, string label, string goal)
    {
        LocalizationTable Table(string name) => AssetDatabase.LoadAssetAtPath<LocalizationTable>(
            $"Assets/_Project/Data/Localisation/{name}.asset");
        var english = new TableLocalizer(Table("English"));
        var pseudo = new TableLocalizer(new[] { Table("English"), Table("Pseudo") }, "qps-ploc");
        var hud = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/UI/Hud.prefab"));
        var chip = hud.GetComponentInChildren<StageReadout>(true);
        void Invoke(string method) => typeof(StageReadout).GetMethod(method, Internal).Invoke(chip, null);
        var title = (TMP_Text)typeof(StageReadout).GetField("_stageText", Internal).GetValue(chip);
        var line = (TMP_Text)typeof(StageReadout).GetField("_waveText", Internal).GetValue(chip);
        bool preview = false;
        try
        {
            var opening = Reach(wave, card, observe: () =>
            {
                chip.Construct(_hub, _run, english);
                Invoke("Start");
                _hub.Subscribe<ArenaRestStarted>(e =>
                {
                    if (e.PreviewWave != wave)
                        return;
                    Invoke("Update");
                    Assert.AreEqual($"NEXT {wave}", title.text);
                    Assert.AreEqual($"{label}  {Mathf.CeilToInt(e.Seconds)}s", line.text);
                    Assert.AreEqual(Palette.HudText, line.color);
                    preview = true;
                });
            });
            Assert.IsTrue(preview);
            var plan = opening.Plan;
            int count = card switch
            {
                ArenaObjective.Survival => Mathf.CeilToInt(plan.Duration),
                ArenaObjective.Hunt => plan.Arrivals.Count(a => a.Role == ArenaRole.Marked),
                ArenaObjective.Boss or ArenaObjective.DoubleBoss => plan.BossCount,
                _ => plan.Arrivals.Count
            };
            Check(true, count);
            _run.End();
            _random.Restore(plan.Random);
            _run.Start(new RunConfig(opening.ModeId, opening.HeroId, opening.Seed, 1, SpawnPlan.Empty, null,
                arenaRestore: opening));
            Check(true, count);
            _enemies = Read<Soulvail.Core.Ai.EnemySystem>("Enemies");
            _world.Dt = .125f;
            for (int i = 0; i < 11; i++)
                Step();
            Check(true, card == ArenaObjective.Survival ? count - 1 : count);
            Step();
            Check(false, card == ArenaObjective.Survival ? count - 1 : count);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(hud);
        }

        void Check(bool start, int value)
        {
            foreach (var words in new[] { english, pseudo })
            {
                chip.Construct(_hub, _run, words);
                Invoke("Update");
                string Text(string s) => words == english ? s : LocalisationSweepTests.Pseudolocalise(s);
                bool timed = card == ArenaObjective.Survival;
                string header = start && !timed ? Text("W{0:0}") + "  " + Text(label) : Text("WAVE {0:0}");
                string number = timed ? string.Format(Text("{0:0}s"), value) : value.ToString();
                Assert.AreEqual(string.Format(header, wave), title.text);
                Assert.AreEqual(Text(start ? goal : label) + "  " + number, line.text);
                Assert.AreEqual(start ? Palette.Player : Palette.HudText, line.color);
                Assert.IsTrue(line.gameObject.activeSelf);
                Assert.IsFalse(title.raycastTarget || line.raycastTarget);
            }
        }
    }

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
