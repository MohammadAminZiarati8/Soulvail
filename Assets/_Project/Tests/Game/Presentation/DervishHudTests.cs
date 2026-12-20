using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Composition;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Combat;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Position = System.Numerics.Vector3;

namespace Soulvail.Tests.Game.Presentation;

[TestFixture]
public sealed class DervishHudTests
{
    private GameObject _hud;
    private HudPresenter _presenter;
    private DomainEventHub _hub;
    private RunSession _run;
    private WorldSnapshot _world;
    private LocalizationTable _table;
    private RectTransform _track;
    private RectTransform _badge;
    private Image _fill;
    private TMP_Text _count;
    private HpBarView _hp;

    private void Open(float safeWidth = 640f, CharacterSpec hero = null)
    {
        (_run, _world, _) = CrescentDanceTests.Start(new[] { Position.UnitZ * 2f }, hero: hero);
        _world.Dt = 0.125f;
        _hud = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/Hud.prefab"));
        _hud.GetComponent<Canvas>().scaleFactor = 1f;
        _presenter = _hud.GetComponent<HudPresenter>();
        _hp = _hud.GetComponentInChildren<HpBarView>(true);
        var safe = (RectTransform)_hp.transform.parent;
        safe.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, safeWidth * StickShaper.PixelsPerDp(Screen.dpi));
        _track = (RectTransform)safe.Find("FlowTrack");
        _badge = (RectTransform)safe.Find("TranceBadge");
        _fill = _track.Find("FlowFill").GetComponent<Image>();
        _count = _badge.GetComponentInChildren<TMP_Text>(true);
        Assert.That(_track.gameObject.activeSelf || _badge.gameObject.activeSelf, Is.False);
        _hub = new DomainEventHub();
        _table = ScriptableObject.CreateInstance<LocalizationTable>();
        _presenter.Construct(_hub, _run, new TableLocalizer(_table));
        Invoke("Start");
    }

    [TearDown]
    public void Close()
    {
        Object.DestroyImmediate(_hud);
        Object.DestroyImmediate(_table);
        _hub?.Dispose();
    }

    private void Invoke(string method) =>
        typeof(HudPresenter).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_presenter, null);

    private void Advance(int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            _run.Tick(_world);
            Invoke("LateUpdate");
        }
    }

    [Test]
    public void OtherWeaponLeavesBothHidden()
    {
        Open(hero: new CharacterSpec(new ContentId("character.oathbound"), new LocKey("hero.name"),
            new LocKey("hero.desc"), 100f, new MovementSpec(3f, 0.06f, 0.08f, 720f),
            new TargetingSpec(12f, 3f, 2f, 1f, 1.5f, 0.1f), new WeaponSpec(WeaponKind.Cone, 13f, 3f, 8f, 60f, 0.4f),
            new FocusSpec(0.4f, 1f, 1f), new MovementSkillSpec(MovementSkillKind.None, 6f, 0.3f, 3f, 0.15f, 0f, 0f, 0.05f)));
        Advance(12);
        Assert.That(_run.State.FlowThreshold, Is.Zero);
        Assert.That(_track.gameObject.activeSelf || _badge.gameObject.activeSelf, Is.False);
    }

    [TestCase(432f)]
    [TestCase(840f)]
    public void TrackAndCountFitBelowHealthAndClearTheStatusRowAndChips(float width)
    {
        Open(width);
        Advance(19);
        var hp = (RectTransform)_hp.transform;
        float px = StickShaper.PixelsPerDp(Screen.dpi);
        Assert.That(_track.anchoredPosition.x, Is.EqualTo(hp.anchoredPosition.x));
        Assert.That(_track.rect.width, Is.EqualTo(hp.rect.width));
        Assert.That(-_track.anchoredPosition.y, Is.GreaterThan(-hp.anchoredPosition.y + hp.rect.height));
        Assert.That(-_track.anchoredPosition.y + _track.rect.height, Is.LessThan(HudLayout.SkillRowTopDp * px));
        Assert.That(_badge.anchoredPosition.x, Is.GreaterThan(hp.anchoredPosition.x + hp.rect.width));
        Assert.That(_badge.anchoredPosition.x + _badge.rect.width, Is.LessThanOrEqualTo((width - HudLayout.RightReserveDp) * px + 0.01f));
        Assert.That(-_badge.anchoredPosition.y + _badge.rect.height, Is.LessThan(HudLayout.SkillRowTopDp * px));
        Assert.That(_count.fontSize / px, Is.GreaterThanOrEqualTo(18f));
        _count.ForceMeshUpdate(true);
        Assert.That(_count.textInfo.characterCount, Is.EqualTo(1));
        Assert.That(_count.textInfo.characterInfo[0].isVisible, Is.True);
        Assert.That(_count.isTextOverflowing, Is.False);
        Assert.That(_count.raycastTarget || _fill.raycastTarget || _track.GetComponent<Image>().raycastTarget
            || _badge.GetComponent<Image>().raycastTarget, Is.False);
    }

    [Test]
    public void GrantSegmentTracksPartialAbsorptionWithoutAnHpHit()
    {
        Open();
        var combat = (PlayerCombat)typeof(RunState).GetProperty("Combat",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_run.State);
        var shield = (RectTransform)_hp.transform.Find("Well/ShieldSegment");
        combat.Health.GrantShield(15f, this);
        Advance(1);
        Assert.That(shield.anchorMax.x - shield.anchorMin.x, Is.EqualTo(0.15f).Within(1e-5f));
        combat.ApplyPulse(5f, _run.State.Time);
        Advance(1);
        Assert.That(shield.anchorMax.x - shield.anchorMin.x, Is.EqualTo(0.1f).Within(1e-5f));
        combat.Health.RemoveGrantedShield(this);
        Advance(1);
        Assert.That(shield.GetComponent<Image>().enabled, Is.False);
        Assert.That(_run.State.PlayerHp, Is.EqualTo(100f));
    }

    [Test]
    public void FlowIsIndependentOfGrantedShield_CountChangesOnReleaseEvenThroughMisses()
    {
        Open();
        Assert.That(_track.gameObject.activeSelf, Is.True);
        Assert.That(_fill.type, Is.EqualTo(Image.Type.Filled));
        Assert.That(_fill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));
        Assert.That(_fill.fillAmount, Is.Zero);
        _hp.SetGrantedShield(0.25f);
        var shield = (RectTransform)_hp.transform.Find("Well/ShieldSegment");
        Advance(3);
        Assert.That(_fill.fillAmount, Is.EqualTo(0.2f).Within(0.001f));
        Assert.That(_badge.gameObject.activeSelf, Is.False);
        Advance(16);
        Assert.That(_fill.fillAmount, Is.EqualTo(1f));
        _world.TraceWaveCover = (_, _, _) => 0f;
        for (int remaining = 3; remaining > 0; remaining--)
        {
            Advance(2);
            Assert.That(_badge.gameObject.activeSelf, Is.True);
            Assert.That(_count.text, Is.EqualTo(remaining.ToString()));
            Advance(1);
            Assert.That(_badge.gameObject.activeSelf, Is.EqualTo(remaining > 1));
            if (remaining > 1)
            {
                Assert.That(_count.text, Is.EqualTo((remaining - 1).ToString()));
            }
            Advance(1);
        }
        Assert.That(_fill.fillAmount, Is.Zero);
        Assert.That(shield.GetComponent<Image>().enabled, Is.True);
        Assert.That(shield.anchorMax.x - shield.anchorMin.x, Is.EqualTo(0.25f));
    }

    [TestCase(3)]
    [TestCase(19)]
    public void PausedFramesHoldTheDisplayAndSilentCleanupResetsIt(int steps)
    {
        Open();
        Advance(steps);
        float fill = _fill.fillAmount;
        bool active = _badge.gameObject.activeSelf;
        using var pause = new RunPause();
        pause.Pause(PauseReason.Menu);
        // RunTicker skips simulation while the menu is up. HUD frames still run.
        for (int i = 0; i < 30; i++)
        {
            Invoke("LateUpdate");
        }
        Assert.That(_fill.fillAmount, Is.EqualTo(fill));
        Assert.That(_badge.gameObject.activeSelf, Is.EqualTo(active));
        Assert.That(_run.State.TranceRemaining, Is.EqualTo(steps == 19 ? 3 : 0));
        Assert.That(_run.State.FlowPoints, Is.EqualTo(steps == 3 ? 1 : 0));
        pause.Resume(PauseReason.Menu);
        _run.End();
        Invoke("LateUpdate");
        Assert.That(_fill.fillAmount, Is.Zero);
        Assert.That(_badge.gameObject.activeSelf, Is.False);
    }
}
