using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Composition;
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
public sealed class BondG8Tests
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
    public IEnumerator PackPressureKeepsItsOwnSignals([Values("mode.jungle", "mode.sunscar")] string place)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        game.Combat.Health.SetExternalInvulnerable(true);
        game.OpenTree();
        game.Run.ChoosePath(new ContentId("path.packleader"));
        Assert.That(game.State.PathId.Value, Is.EqualTo("path.packleader"));
        game.CloseTree();
        game.Resume();
        yield return game.Until(() => pets.CanUseBond, "enter combat");

        // Synthetic maximum pressure through the real pack and Hawk views.
        pets.LeadStats.Resolve(PlayerStat.PackHounds).Base = 2;
        pets.LeadStats.Resolve(PlayerStat.BoarCount).Base = 1;
        game.Hub.Publish(new HawkArrived());
        var views = game.Resolve<PetViews>();
        var pool = game.InScene<RunScope>().transform.Find("Bond feedback");
        Assert.That(views.Active.Count, Is.EqualTo(4));
        Assert.That(pets.Frenzy(.2f, 4f, game.State.Time), Is.EqualTo(4));
        yield return null;
        Assert.That(game.InScene<HawkView>().gameObject.activeInHierarchy, Is.True);
        Assert.That(views.Active.All(v => v.GetComponent<PetHealthBar>().Status.gameObject.activeSelf), Is.True);
        int id = pets.Pets[0].Id;
        var origin = pets.Pets[0].Position;
        var target = game.Enemies.SpawnSummon(new ContentId("enemy.beetle"), origin + Num3.UnitZ * 4f);
        game.Run.FocusTarget(target.Position);
        Assert.That(game.Enemies.Mark(target.Id, 4f), Is.True);
        game.Combat.Health.GrantShield(10, this);
        Assert.That(pets.TryPounce(new Pounce(3, 6, 1, .2f, .35f), game.State.Time,
            game.Enemies, game.Combat), Is.True);
        yield return null;
        Assert.That(game.Combat.Targeter.FocusedTargetId, Is.EqualTo(target.Id));
        BondG5Tests.Capture(game.InScene<SkillArc>(), place + "-pressure", game.State);
        Assert.That(pool.GetComponentsInChildren<LineRenderer>(), Is.Empty);
        pets.ApplyDamage(id, 99999, game.State.Time, target.Id);
        Assert.That(pets.Pets[0].State, Is.EqualTo(PetState.Fallen));
        Assert.That(pets.SwapTo(origin, game.State.Time, .2f), Is.True);
        pets.AddRescueHeadStart(id, 1);
        Assert.That(pets.Pets[0].State, Is.EqualTo(PetState.Heel));
        Assert.That(game.Combat.Health.GrantedShieldOf(this), Is.EqualTo(10));
        Assert.That(pool.GetComponentsInChildren<LineRenderer>(), Is.Empty);
    }

    [UnityTest]
    public IEnumerator FeedbackInCombat([Values("mode.jungle", "mode.sunscar")] string place)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        var lead = game.Resolve<PetViews>().Active.Single();
        var pool = game.InScene<RunScope>().transform.Find("Bond feedback");
        var arc = game.InScene<SkillArc>();
        var bar = (RectTransform)lead.transform.Find("Pet Health");
        var fill = (RectTransform)bar.Find("Fill");
        var player = game.Resolve<PlayerView>();
        bool Visible(string name) => pool.Find(name).gameObject.activeInHierarchy;
        void Shot(string suffix, bool sequence = false)
        {
            BondG5Tests.Capture(arc, place + "-g8-" + suffix, game.State, sequence);
            string folder = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
            if (string.IsNullOrEmpty(folder))
                return;
            Vector3 pt = Camera.main.WorldToViewportPoint(bar.position);
            File.AppendAllText(Path.Combine(folder, "bars.csv"),
                $"{place}-g8-{suffix},{Time.frameCount},{game.State.Time},{pt.x},{pt.y},{fill.anchorMax.x}," +
                string.Join("+", pool.GetComponentsInChildren<LineRenderer>().Select(l => l.name)) + "\n");
        }

        Assert.That(game.State.PathCandidates[2], Is.EqualTo(new ContentId("path.soul-bond")));
        Assert.That(game.State.PathId, Is.EqualTo(default(ContentId)));
        game.Combat.Health.SetExternalInvulnerable(true);
        yield return game.Until(() => pets.CanUseBond, "enter combat");
        Assert.That(pool.childCount, Is.EqualTo(7));
        Assert.That(pool.GetComponentsInChildren<LineRenderer>(), Is.Empty);
        Time.captureDeltaTime = 1f / 30;
        if (place == "mode.sunscar")
        {
            new DeepBondHandler(pets).Apply(new DeepBond(4), this);
            yield return game.Until(() => lead.GetComponentInChildren<Animator>().name.StartsWith("BondDire"), "Dire");
            Shot("dire");
        }
        player.Teleport(player.Position + Vector3.right * 4f);
        yield return null;
        Assert.That(pets.TryBeginApex(game.State.Time, 10f), Is.True);
        yield return null;
        Assert.That(Visible("Form"), Is.True);
        Shot("apex");
        Assert.That(game.Run.SetRide(true), Is.True);
        yield return null;
        Assert.That(Visible("Ride"), Is.True);
        Shot("calling");
        yield return game.Until(() => game.State.RidePhase == RidePhase.Mounted, "mount");
        Assert.That(Visible("Ride"), Is.True);
        Assert.That(bar.sizeDelta.x, Is.EqualTo(116f));
        Assert.That(Quaternion.Angle(bar.rotation, Camera.main.transform.rotation), Is.LessThan(.1f));
        Shot("seat");
        int hurts = 0;
        using var hurt = game.Hub.Subscribe<PetHurt>(_ => ++hurts);
        var hero = game.Combat.Health.Current;
        var enemy = new ContentId("enemy.beetle");
        var origin = pets.Pets[0].Position;
        game.Hub.Publish(new SpawnTelegraphed(enemy, origin + Num3.UnitX * 1.9f + Num3.UnitZ * 1.7f, game.State.Time + 1f));
        var old = fill.anchorMax.x;
        pets.ApplyDamage(lead.Id, 10f, game.State.Time, 17);
        yield return null;
        Assert.That(hurts, Is.EqualTo(1));
        Assert.That(Visible("Hurt"), Is.True);
        Assert.That(fill.anchorMax.x, Is.LessThan(old));
        Assert.That(fill.anchorMax.x, Is.EqualTo(game.State.PetHealthFraction(lead.Id)).Within(0.001f));
        Assert.That(game.Combat.Health.Current, Is.EqualTo(hero));
        Shot("hurt");
        game.OpenPause();
        yield return null;
        yield return null;
        Assert.That(Visible("Hurt"), Is.True);
        game.Resume();

        var clock = new SimulatedClock { Now = game.State.Time };
        new ChallengeHandler(pets, game.Enemies, clock).Apply(new Challenge(1), this);
        yield return null;
        Assert.That(Visible("Attack"), Is.True);
        Shot("challenge");
        new SharedBloodHandler(pets).Apply(new SharedBlood(3), this);
        game.Enemies.SpawnSummon(enemy, origin + Num3.UnitZ);
        var maul = new MaulHandler(pets, game.Enemies, game.Combat, clock);
        var cast = new Maul(4);
        clock.Now = game.State.Time;
        Assert.That(maul.CanCast(cast), Is.True);
        maul.Apply(cast, this);
        yield return game.Until(() => Visible("Heal") && Visible("Attack"), "Maul with Shared Blood");
        Shot("maul");
        if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE")))
        {
            // Difference masks from four renders of the same simulation frame.
            var rider = game.InScene<RunScope>().GetComponentsInChildren<Animator>(true)
                .Single(a => a.name.StartsWith("BondRider"));
            var models = lead.GetComponentsInChildren<Renderer>()
                .Concat(rider.GetComponentsInChildren<Renderer>()).Where(r => !r.forceRenderingOff).ToArray();
            try
            {
                pool.gameObject.SetActive(false);
                Shot("control");
                bar.gameObject.SetActive(false);
                Shot("bare");
                foreach (var model in models)
                    model.forceRenderingOff = true;
                Shot("clean");
            }
            finally
            {
                foreach (var model in models)
                    model.forceRenderingOff = false;
                bar.gameObject.SetActive(true);
                pool.gameObject.SetActive(true);
            }
        }
        new LastStandHandler(pets).Apply(new LastStand(1), this);
        for (int i = 0; i < 36; ++i)
        {
            if (i == 9)
                pets.ApplyDamage(lead.Id, 99999f, game.State.Time, 17);
            yield return null;
            Shot($"seq{i:D2}", true);
            if (i == 10)
            {
                Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
                Assert.That(Visible("Ride") || Visible("Attack") || Visible("Heal"), Is.False);
                Assert.That(Visible("Stand"), Is.True);
                Shot("stand");
            }
        }
        yield return game.Until(() => !Visible("Stand"), "stand expiry");
        pets.ApplyDamage(lead.Id, 99999f, game.State.Time, 17);
        Assert.That(pool.GetComponentsInChildren<LineRenderer>(), Is.Empty);
        Assert.That(bar.gameObject.activeSelf, Is.False);
        Shot("fall");
    }
}
