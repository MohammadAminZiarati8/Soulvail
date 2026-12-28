using System.Collections;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer.Unity;
using Num3 = System.Numerics.Vector3;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BossOwnershipTests
{
    private float _timeScale;
    private float _capture;

    [SetUp]
    public void SetUp()
    {
        _timeScale = Time.timeScale;
        _capture = Time.captureDeltaTime;
        Time.timeScale = 1f;
        VContainerSettings.Instance.GetOrCreateRootLifetimeScopeInstance();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    [UnityTest]
    public IEnumerator SunscarBrood([Values("solo", "A", "B", "beat")] string first)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(AxeMasterCampaignDriver.Sunscar);
        yield return game.StartSeeded(5, 1);
        Time.captureDeltaTime = .05f;
        game.Combat.Health.SetExternalInvulnerable(true);
        var enemies = game.Enemies;
        var views = game.Resolve<EnemyViews>();
        var effects = game.Resolve<BossViews>();
        var cracks = game.Read<RunSession, FissureSystem>(game.Run, "_fissures");
        EnemyAgent[] Live() => enemies.Registry.Alive.ToArray().Where(e => e.IsAlive).ToArray();
        EnemyAgent[] Adds(EnemyAgent owner) => Live().Where(e => e.OwnerId == owner.Id).ToArray();
        void Capture(string step) => BondG5Tests.CapturePanel(game.InScene<SkillArc>(),
            $"owners-{first}-{step}", game.State, true);
        void Hit(EnemyAgent e, float damage) =>
            enemies.ApplyGuardPiercingDamage(e.Id, damage, game.State.Time, game.Combat);
        void Check(EnemyAgent e)
        {
            Assert.IsTrue(views.TryGet(e.Id, out var body));
            Assert.IsTrue(body.isActiveAndEnabled && body.Body.enabled && e.IsAlive);
        }
        void Report(EnemyAgent e) => Debug.Log($"AR27 {first} owner={e.Id} hp={e.Health.Current} " +
            $"phase={((BossBehaviour)e.Behaviour).Phase} adds=" +
            string.Join(",", Adds(e).Select(child => $"{child.Id}/{child.Health.Current}")) +
            $" cracks={cracks.ActiveCount}/{effects.FissureCount}");

        yield return game.ShortenEncounter(() => Live().Any(e => e.Behaviour is BossBehaviour));
        var a = Live().Single(e => e.Behaviour is BossBehaviour);
        Assert.IsInstanceOf<DuneclawBehaviour>(((BossBehaviour)a.Behaviour).Inner);
        var campaignBar = game.InScene<BossBarView>();
        Assert.IsTrue(campaignBar.IsShown);
        Assert.AreEqual(a.Health.Fraction, campaignBar.Fraction, .001f);
        var b = first == "solo" ? null : enemies.SpawnBoss(new ContentId("boss.duneclaw"),
            a.Position + Num3.UnitX * 7);
        if (b != null)
            game.Resolve<PlayerView>().Teleport(new Vector3(a.Position.X + 3.5f, a.Position.Y, a.Position.Z - 4));
        var owners = b == null ? new[] { a } : new[] { a, b };
        foreach (var owner in owners)
            Hit(owner, owner.Health.Current * .4f);
        yield return game.Until(() => owners.All(e => Adds(e).Length == 3), "native scorplings");
        foreach (var e in owners)
            Report(e);
        if (b == null)
        {
            Assert.IsTrue(campaignBar.IsInBeat);
            Assert.AreEqual(a.Health.Fraction, campaignBar.Fraction, .001f);
        }
        if (b != null)
            foreach (var child in owners.SelectMany(Adds))
                child.Health.SetExternalInvulnerable(true);
        Capture("beat");
        if (first == "beat")
        {
            // Damage cannot cross the native invulnerability window. Exercise removal instead.
            Assert.AreEqual(2, effects.BeatCount);
            Hit(a, 100000);
            Assert.IsTrue(a.IsAlive);
            Assert.IsTrue(enemies.Despawn(a.Id));
            Assert.AreEqual(1, effects.BeatCount);
            Assert.IsTrue(effects.TryGetBeat(b.Id, out _));
            Assert.IsTrue(((BossBehaviour)b.Behaviour).IsInBeat);
            Assert.AreEqual(3, Adds(b).Length);
            yield return game.Until(() => !((BossBehaviour)b.Behaviour).IsInBeat, "remaining beat");
            Check(b);
            Hit(b, 100000);
            yield return game.Until(() => views.Count == 0, "retired beat");
            Assert.AreEqual(0, effects.BeatCount);
            yield break;
        }
        yield return game.Until(() => owners.All(e => !((BossBehaviour)e.Behaviour).IsInBeat), "end beat");
        var victim = first == "B" ? b : a;
        var survivor = first == "B" ? a : b;
        var gone = Adds(victim).Select(e => e.Id).ToArray();
        if (survivor != null)
        {
            var locked = survivor.Position;
            var expected = Adds(survivor).Select(e => (e.Id, e.Health.Current)).ToArray();
            foreach (var owner in owners)
                cracks.Open(owner.Position, 1.8f, 4, .5f, 1, game.State.Time, owner.Id);
            yield return null;
            yield return null;
            Assert.AreEqual(2, effects.FissureCount);
            yield return game.Until(() => Num3.Distance(locked, survivor.Position) > .3f, "surviving movement");
            game.OpenPause();
            float frozen = game.State.Time;
            yield return null;
            Assert.AreEqual(frozen, game.State.Time);
            game.Resume();
            Capture("both");
            float hp = survivor.Health.Current;
            var children = Adds(survivor);
            Hit(victim, 100000);
            Assert.AreEqual(hp, survivor.Health.Current);
            Assert.AreEqual(1, cracks.ActiveCount);
            Assert.AreEqual(1, effects.FissureCount);
            Assert.AreEqual(locked, cracks.PositionAt(0));
            yield return game.Until(() => gone.All(id => !views.TryGet(id, out _)), "despawn brood");
            Check(survivor);
            foreach (var child in children)
                Check(child);
            Assert.IsTrue(gone.All(id => !views.TryGet(id, out _)));
            CollectionAssert.AreEqual(expected, Adds(survivor).Select(e => (e.Id, e.Health.Current)).ToArray());
            Report(survivor);
            Capture("survivor");
            int impacts = 0;
            using var subscription = game.Hub.Subscribe<DuneclawImpact>(e =>
            {
                if (e.BossId == survivor.Id)
                    impacts++;
            });
            Assert.IsTrue(views.TryGet(survivor.Id, out var body));
            var dune = body.GetComponent<DuneclawView>();
            yield return game.Until(() => dune.IsShowing, "surviving tell");
            Assert.AreNotEqual(locked, survivor.Position);
            Capture("attack");
            yield return game.Until(() => impacts > 0, "surviving impact");
            Hit(survivor, survivor.Health.Current - survivor.Health.MaxHp.Value * .25f);
            yield return game.Until(() => ((BossBehaviour)survivor.Behaviour).Phase == 2, "last phase");
            Capture("phase");
            yield return game.Until(() => !((BossBehaviour)survivor.Behaviour).IsInBeat, "last beat");
            Hit(survivor, 100000);
        }
        else
            Hit(victim, 100000);
        yield return game.Until(() => views.Count == 0, "clean arena");
        Assert.AreEqual((0, 0, 0), (effects.BeatCount, effects.FissureCount, Live().Length));
        Capture("clear");
        Debug.Log($"AR27 {first} clear");
    }
}
