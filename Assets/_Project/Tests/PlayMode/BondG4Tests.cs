using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Events;
using Soulvail.Core.Run;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Game.Views;
using Soulvail.Tests.PlayMode.Support;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using VContainer.Unity;

namespace Soulvail.Tests.PlayMode;

[PrebuildSetup(typeof(SaveShelter))]
[PostBuildCleanup(typeof(SaveShelter))]
public sealed class BondG4Tests
{
    private float _timeScale;
    private float _capture;
    private FloatingStick _stick;
    private PointerEventData _move;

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
        if (_stick != null && _move != null)
            _stick.OnPointerUp(_move);
        Time.captureDeltaTime = _capture;
        yield return BootSmokeTests.RestoreMenu(_timeScale);
    }

    [UnityTest]
    public IEnumerator Campaign_SeatMoveDashPauseCancelAndFall(
        [Values("mode.jungle", "mode.sunscar")] string place)
    {
        var game = new AxeMasterCampaignDriver();
        yield return game.Boot(new ContentId(place));
        yield return game.TestStart(26);
        var player = game.Resolve<PlayerView>();
        var body = game.InScene<BeastmasterAnimatorView>();
        var lead = game.Resolve<PetViews>().Active.Single();
        var pets = game.Read<RunState, PetSystem>(game.State, "Pets", true);
        var rider = game.InScene<RunScope>().GetComponentsInChildren<Animator>(true)
            .Single(a => a.name.StartsWith("BondRider"));
        var home = body.transform.localPosition;
        game.Combat.Health.SetExternalInvulnerable(true);
        yield return game.Until(() => pets.CanUseBond, "enter Waves with a standing lead");
        var origin = player.Position;
        Time.captureDeltaTime = 1f / 30;
        Assert.That(pets.TryBeginApex(game.State.Time, 10f), Is.True);
        Assert.That(game.Run.SetRide(true), Is.True);
        Assert.That(rider.gameObject.activeSelf, Is.False);
        yield return game.Until(() => rider.gameObject.activeSelf, "the lead reaches the owner");
        var mount = lead.GetComponentInChildren<Animator>();
        var tack = mount.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Tack");
        var hand = rider.GetComponentsInChildren<Transform>().Single(t => t.name == "hand.l");
        var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(mount.name, Does.StartWith("BondFenrir"));
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.Mounted));
        Assert.That(skin.forceRenderingOff, Is.True);
        string folder = System.Environment.GetEnvironmentVariable("SOULVAIL_CAPTURE");
        int throws = 0;
        using var onThrow = game.Hub.Subscribe<AxeThrown>(_ => ++throws);
        _stick = game.Resolve<HudPresenter>().GetComponentInChildren<FloatingStick>();
        _move = new PointerEventData(EventSystem.current) { pointerId = 7 };
        var centre = RectTransformUtility.WorldToScreenPoint(null, _stick.transform.Find("Base").position);
        bool dashed = false;
        bool landing = false;
        bool wasDashing = false;
        bool ran = false;
        for (int i = 0; i < 54; i++)
        {
            if (i == 9)
            {
                _move.position = centre;
                _stick.OnPointerDown(_move);
                Drag(Vector2.up);
            }
            if (i == 18)
                Drag(Vector2.right);
            if (i == 24)
                game.Run.MovementSkill();
            if (i == 36)
                _stick.OnPointerUp(_move);
            yield return null;
            var a = mount.GetCurrentAnimatorStateInfo(0);
            var b = rider.GetCurrentAnimatorStateInfo(0);
            float lag = Mathf.Abs(a.normalizedTime - b.normalizedTime) * 96;
            Assert.That(a.shortNameHash, Is.EqualTo(b.shortNameHash));
            Assert.That(lag, Is.LessThanOrEqualTo(1f));
            Assert.That(tack.gameObject.activeInHierarchy && rider.gameObject.activeInHierarchy, Is.True);
            Assert.That(Vector3.Distance(mount.transform.position, player.Position), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(rider.transform.position, player.Position), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(mount.transform.rotation, rider.transform.rotation), Is.LessThan(0.05f));
            dashed |= a.IsName("RideDash");
            if (wasDashing && !game.State.IsRideDashing)
            {
                Assert.That(a.IsName("RideDash"), Is.True);
                Assert.That(a.normalizedTime * 36f, Is.EqualTo(19f).Within(0.01f));
                landing = true;
            }
            wasDashing = game.State.IsRideDashing;
            ran |= a.IsName("RideRun");
            BondG3Tests.Capture(lead, $"{place}-seq{i:D2}", true);
            if (!string.IsNullOrEmpty(folder))
                File.AppendAllText(Path.Combine(folder, "pairs.csv"),
                    $"{place},{i},{Time.frameCount},{a.shortNameHash},{a.normalizedTime},{b.normalizedTime},{lag}\n");
            if (i % 9 == 2)
            {
                BondG3Tests.Capture(lead, $"{place}-pair{i:D2}");
                CloseUp(lead, $"{place}-side{i:D2}");
            }
        }
        Assert.That(ran, Is.True);
        Assert.That(dashed, Is.True);
        Assert.That(landing, Is.True);
        Assert.That(Vector3.Distance(origin, player.Position), Is.GreaterThan(1f));
        Assert.That(throws, Is.Zero);
        game.OpenPause();
        var held = hand.position;
        yield return null;
        yield return null;
        Assert.That(Vector3.Distance(held, hand.position), Is.LessThan(0.001f));
        Assert.That(game.Run.SetRide(false), Is.True);
        OnFoot();
        game.Resume();
        Assert.That(game.Run.SetRide(true), Is.True);
        yield return game.Until(() => rider.gameObject.activeSelf, "mount a second time");
        pets.ApplyDamage(lead.Id, 9999f, game.State.Time, 11);
        Assert.That(game.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));
        OnFoot();
        yield return null;
        OnFoot();
        BondG3Tests.Capture(lead, place + "-fall");

        void Drag(Vector2 direction)
        {
            _move.position = centre + direction * StickShaper.FullSpeedDp * StickShaper.PixelsPerDp(Screen.dpi);
            _stick.OnDrag(_move);
        }

        void OnFoot()
        {
            Assert.That(skin.forceRenderingOff || rider.gameObject.activeSelf || tack.gameObject.activeSelf, Is.False);
            Assert.That(body.transform.parent, Is.SameAs(player.transform));
            Assert.That(body.transform.localPosition, Is.EqualTo(home));
        }
    }

    private static void CloseUp(PetView lead, string name)
    {
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        float size = camera.orthographicSize;
        try
        {
            var target = lead.transform.position + Vector3.up * 1.4f;
            camera.transform.position = target + lead.transform.right * 5 + Vector3.up * 1.2f;
            camera.transform.LookAt(target);
            camera.orthographicSize = 2.2f;
            BondG3Tests.Capture(lead, name);
        }
        finally
        {
            camera.orthographicSize = size;
            camera.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
