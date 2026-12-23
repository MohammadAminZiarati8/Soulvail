using System.Reflection;
using NUnit.Framework;
using Soulvail.Core.Combat;
using Soulvail.Core.Content;
using Soulvail.Core.Effects;
using Soulvail.Core.Progression;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Presentation;
using Soulvail.Tests.Core.Fakes;
using Soulvail.Tests.Core.Support;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>MK-05: the status row under the HP bar, drawn off the shipped HUD prefab.</summary>
[TestFixture]
public sealed class StatusRowTests
{
    private const string HudPath = "Assets/_Project/Prefabs/UI/Hud.prefab";
    private const string Icons = "Assets/_Project/Art/UI/Icons/";
    private const string Tables = "Assets/_Project/Data/Localisation/";
    private static readonly ContentId Rhythm = new(BattleRhythm.StatusKey);
    private static readonly ContentId Storm = new(AxeStormHandler.StatusKey);
    private static readonly ContentId Poison = new("status.poisoned");

    private GameObject _hud;
    private StatusRow _row;
    private StatusBoard _board;
    private LocalizationTable _english;

    [SetUp]
    public void BuildRow()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
        Assert.That(prefab, Is.Not.Null, $"No prefab at {HudPath}.");
        _hud = Object.Instantiate(prefab);
        _row = _hud.GetComponentInChildren<StatusRow>(true);
        Assert.That(_row, Is.Not.Null, "The HUD has no StatusRow.");
        _board = new StatusBoard();
        _english = AssetDatabase.LoadAssetAtPath<LocalizationTable>(Tables + "English.asset");
        _row.Construct(null, new TableLocalizer(_english));
    }

    [TearDown]
    public void Destroy() => Object.DestroyImmediate(_hud);

    private void Redraw()
    {
        for (int i = 0; i < _board.Count; i++)
            _row.Draw(i, _board[i]);
        _row.HideFrom(_board.Count);
    }

    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void Rhythm_EveryKillRefreshesOneSlotEvenAtCap(int cap)
    {
        var hero = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
            "Assets/_Project/Data/Characters/Beastmaster.asset").ToSpec();
        var events = new RecordingEvents();
        var combat = new PlayerCombat(hero, events, new RecordingIntents(), 8);
        var stats = new PlayerStats(combat, new PlayerMotor(hero.Movement, System.Numerics.Vector3.UnitZ),
            new LevelTracker(new XpCurve(1f, 1f, 1f), events));
        stats.BattleRhythmMaxStacks.Base = cap;
        var rhythm = new BattleRhythm(stats, _board);
        _board.Post(Storm, true, 8f, 1);
        for (int i = 0; i < cap; i++)
        {
            rhythm.OnAxeKill(0f);
            Redraw();
            Assert.That(_row.Stacks(1).enabled, Is.True);
            Assert.That(_row.Stacks(1).text, Is.EqualTo($"×{i + 1}"));
        }

        _board.Tick(2.75f);
        Redraw();
        Assert.That(_row.Timer(1).text, Is.EqualTo("0.3 s"));
        Assert.That(_row.Sweep(1).fillAmount, Is.EqualTo(0.25f / 3f).Within(1e-5f));
        rhythm.OnAxeKill(2.75f);
        Redraw();
        Assert.That(_row.Stacks(1).text, Is.EqualTo($"×{cap}"));
        Assert.That(_row.Timer(1).text, Is.EqualTo("3.0 s"));
        Assert.That(_row.Sweep(1).fillAmount, Is.EqualTo(1f));
        Assert.That(_row.Timer(0).text, Is.EqualTo("5.3 s"));
        Assert.That(_row.IsShown(2), Is.False);
    }

    [TestCase(6f, false)]
    [TestCase(8f, true)]
    public void EitherEffectExpires_CompactsAroundPoisonAndKeepsSurvivor(float duration, bool stormFirst)
    {
        if (stormFirst)
        {
            _board.Post(Storm, true, duration, 1);
            _board.Tick(duration - 1f);
        }
        _board.Post(Rhythm, true, 3f, 1);
        if (!stormFirst)
            _board.Post(Storm, true, duration, 1);
        _board.Post(Poison, false, 10f, 2);
        Redraw();
        Assert.That(_row.IsShown(2), Is.True);
        _board.Tick(stormFirst ? 1f : 3f);
        Redraw();
        Assert.That(_row.Rim(0).color, Is.EqualTo(StatusRow.DebuffRim));
        Assert.That(_row.Stacks(0).text, Is.EqualTo("2"));
        Assert.That(_row.Icon(1).sprite.name, Is.EqualTo(stormFirst ? "Icon_BattleRhythm" : "Icon_AxeStorm"));
        Assert.That(_row.Timer(1).text, Is.EqualTo(stormFirst ? "2.0 s" : "3.0 s"));
        Assert.That(_row.Stacks(1).text, Is.EqualTo(stormFirst ? "×1" : ""));
        Assert.That(_row.Sweep(1).fillAmount, Is.EqualTo(stormFirst ? 2f / 3f : 0.5f).Within(1e-5f));
        AssertEmpty(2);
        _board.Clear(Poison);
        Redraw();
        Assert.That(_row.Icon(0).overrideSprite, Is.SameAs(_row.Icon(0).sprite));
        Assert.That(_row.Icon(0).color, Is.EqualTo(Color.white));
        Assert.That(_row.Timer(0).text, Is.EqualTo(stormFirst ? "2.0 s" : "3.0 s"));
        AssertEmpty(1);
        _board.Reset();
        Redraw();
        AssertEmpty(0);
    }

    [TestCase(8f, "8.0 s")]
    [TestCase(1.01f, "1.1 s")]
    [TestCase(1f, "1.0 s")]
    [TestCase(0.001f, "0.1 s")]
    public void Storm_RoundsUpUntilRemoval(float remaining, string expected)
    {
        _row.Draw(0, new StatusEntry(Storm, true, remaining, 8f, 1));
        Assert.That(_row.Timer(0).text, Is.EqualTo(expected));
        Assert.That(_row.Stacks(0).enabled, Is.False);
        Assert.That(_row.Sweep(0).fillAmount, Is.EqualTo(remaining / 8f).Within(1e-5f));
    }

    [Test]
    public void Reuse_ResetsEqualCountsUntimedSweepAndMissingSession()
    {
        var aim = new ContentId(SteadyAim.StatusKey);
        _row.Draw(0, new StatusEntry(Rhythm, true, 3f, 3f, 2));
        _row.Draw(0, new StatusEntry(aim, true, float.PositiveInfinity, float.PositiveInfinity, 2));
        Assert.That(_row.Stacks(0).text, Is.EqualTo("2"));
        Assert.That(_row.Timer(0).text, Is.Empty);
        Assert.That(_row.Timer(0).enabled, Is.False);
        Assert.That(_row.Sweep(0).enabled, Is.False);
        Assert.That(_row.Sweep(0).fillAmount, Is.Zero);
        _row.Draw(0, new StatusEntry(aim, true, 1f, 2f, 1));
        Assert.That(_row.Stacks(0).text, Is.Empty);
        _row.Draw(0, new StatusEntry(Rhythm, true, 3f, 3f, 2));
        _row.Draw(1, new StatusEntry(Poison, false, 1f, 4f, 2));
        typeof(StatusRow).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_row, null);
        AssertEmpty(0);
        AssertEmpty(1);
        _row.Draw(0, new StatusEntry(Rhythm, true, 3f, 3f, 2));
        Assert.That(_row.Timer(0).text, Is.EqualTo("3.0 s"));
        Assert.That(_row.Stacks(0).text, Is.EqualTo("×2"));
    }

    private void AssertEmpty(int slot)
    {
        Assert.That(_row.IsShown(slot), Is.False);
        Assert.That(_row.Icon(slot).overrideSprite, Is.Null);
        Assert.That(_row.Icon(slot).sprite, Is.Null);
        Assert.That(_row.Icon(slot).color, Is.EqualTo(Color.white));
        Assert.That(_row.Stacks(slot).text, Is.Empty);
        Assert.That(_row.Timer(slot).text, Is.Empty);
        Assert.That(_row.Sweep(slot).enabled, Is.False);
        Assert.That(_row.Sweep(slot).fillAmount, Is.Zero);
    }

    [Test]
    public void PausedRedraw_LeavesSweepsAndTextFrozenWithoutAllocations()
    {
        _board.Post(Rhythm, true, 3f, 5);
        _board.Post(Storm, true, 8f, 1);
        _board.Post(Poison, false, 4f, 2);
        _board.Tick(0.5f);
        Redraw();
        AllocationAssert.None(Redraw, 1000);
        Assert.That(_row.Timer(1).text, Is.EqualTo("2.5 s"));
        Assert.That(_row.Timer(2).text, Is.EqualTo("7.5 s"));
        Assert.That(_row.Sweep(1).fillAmount, Is.EqualTo(2.5f / 3f).Within(1e-5f));
        Assert.That(_row.Sweep(2).fillAmount, Is.EqualTo(7.5f / 8f));
        _board.Tick(0.5f);
        Redraw();
        Assert.That(_row.Timer(1).text, Is.EqualTo("2.0 s"));
        Assert.That(_row.Timer(2).text, Is.EqualTo("7.0 s"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void PhoneLayout_DistinctBadgesAndTimersFitBesidePoison(bool pseudo)
    {
        if (pseudo)
        {
            var table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(Tables + "Pseudo.asset");
            _row.Construct(null, new TableLocalizer(new[] { _english, table }, table.Locale));
        }
        _board.Post(Rhythm, true, 3f, 5);
        _board.Post(Storm, true, 8f, 1);
        _board.Post(Poison, false, 4f, 2);
        Redraw();
        Assert.That(_row.Icon(1).sprite, Is.EqualTo(AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "Icon_BattleRhythm.png")));
        Assert.That(_row.Icon(2).sprite, Is.EqualTo(AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "Icon_AxeStorm.png")));
        Assert.That(_row.Timer(0).enabled, Is.False);
        Assert.That(_row.Stacks(1).text, Is.EqualTo(pseudo ? "[×5" : "×5"));
        Assert.That(_row.Stacks(2).enabled, Is.False);
        Assert.That(_row.Timer(2).text, Does.StartWith(pseudo ? "[8.0 s" : "8.0 s"));
        Assert.That(_row.Timer(1).text, Does.StartWith("3.0 s"));
        foreach (Graphic graphic in _row.GetComponentsInChildren<Graphic>())
            Assert.That(graphic.raycastTarget, Is.False, graphic.name);

        float px = _row.Rim(0).rectTransform.rect.width / HudLayout.StatusSizeDp;
        TMP_Text count = _row.Stacks(1);
        count.ForceMeshUpdate();
        Assert.That(count.textInfo.lineCount, Is.EqualTo(1));
        Assert.That(count.isTextOverflowing, Is.False);
        for (int i = 1; i <= 2; i++)
        {
            Assert.That(_row.Rim(i).color, Is.EqualTo(Palette.Player));
            Assert.That(_row.Sweep(i).fillMethod, Is.EqualTo(Image.FillMethod.Radial360));
            TMP_Text timer = _row.Timer(i);
            timer.ForceMeshUpdate();
            Assert.That(timer.enabled, Is.True);
            Assert.That(timer.font.name, Is.EqualTo("LilitaOne_SDF"));
            Assert.That(timer.isTextOverflowing, Is.False, timer.text);
            Assert.That(timer.textInfo.lineCount, Is.InRange(1, pseudo ? 2 : 1));
            Assert.That(timer.fontSize / px, Is.InRange(8.9f, 12.1f));
            Assert.That(timer.renderedWidth / px, Is.LessThan(HudLayout.StatusSizeDp + HudLayout.StatusGapDp));
            Assert.That(timer.rectTransform.anchorMax.y, Is.Zero);
            Assert.That(HudLayout.SkillRowTopDp + HudLayout.StatusSizeDp + timer.renderedHeight / px,
                Is.LessThan(HudLayout.BossTopDp));
        }
        Assert.That(count.fontSize, Is.GreaterThan(_row.Timer(1).fontSize));
    }

    [Test]
    public void PerfectRhythmRetainsItsOwnSlotAmongBuffsAndDebuffs()
    {
        var id = new ContentId("status.perfect-rhythm");
        _board.Post(id, true, float.PositiveInfinity, 1);
        _board.Post(Poison, false, 1f, 2);
        for (int i = 2; i < StatusBoard.Capacity; i++)
            _board.Post(new ContentId("status.test." + i), i % 2 == 0, 2f, 1);
        for (int n = 1; n <= 5; n++)
        {
            _board.Post(id, true, float.PositiveInfinity, n);
            Redraw();
            Assert.That(_board.Count, Is.EqualTo(8));
            Assert.That(_board.HasRefused, Is.False);
            Assert.That(_row.Icon(4).sprite.name, Is.EqualTo("Icon_PerfectRhythm"));
            Assert.That(_row.Stacks(4).text, Is.EqualTo(n.ToString()));
        }
        _board.Tick(1f);
        Redraw();
        Assert.That(_row.Icon(3).sprite.name, Is.EqualTo("Icon_PerfectRhythm"));
        _board.Tick(1f);
        Redraw();
        for (int n = 5; n > 0; n--)
        {
            _row.Draw(0, new StatusEntry(id, true, 0.25f, 1f, n));
            Assert.That(_row.Stacks(0).text, Is.EqualTo(n.ToString()));
            Assert.That(_row.Timer(0).text, Is.EqualTo("0.3 s"));
            Assert.That(_row.Sweep(0).fillAmount, Is.EqualTo(0.25f));
        }
        _board.Clear(id);
        Redraw();
        Assert.That(_row.IsShown(0) || _row.Timer(0).enabled || _row.Sweep(0).enabled, Is.False);
    }

    [Test]
    public void Row_SweepAndStacks()
    {
        var aim = new ContentId(SteadyAim.StatusKey);
        _row.Draw(0, new StatusEntry(new ContentId("status.test.slow"), false, 1.5f, 6f, 1));
        _row.Draw(1, new StatusEntry(aim, true, float.PositiveInfinity, float.PositiveInfinity, 4));
        _row.HideFrom(2);

        Assert.That(_row.Sweep(0).enabled, Is.True);
        Assert.That(_row.Sweep(0).type, Is.EqualTo(Image.Type.Filled));
        Assert.That(_row.Sweep(0).sprite, Is.Not.Null, "a filled image needs a sprite to sweep");
        Assert.That(_row.Sweep(0).fillAmount, Is.EqualTo(0.25f).Within(1e-5f));
        Assert.That(_row.Stacks(0).enabled, Is.False, "one stack shows no count");

        Assert.That(_row.Sweep(1).enabled, Is.False, "untimed shows no sweep");
        Assert.That(_row.Stacks(1).enabled, Is.True);
        Assert.That(_row.Stacks(1).text, Is.EqualTo("4"));
        Assert.That(_row.Icon(1).sprite, Is.Not.Null, "Steady Aim has an icon");

        Assert.That(_row.IsShown(0) && _row.IsShown(1), Is.True);
        Assert.That(_row.IsShown(2), Is.False);
        _row.HideFrom(1);
        Assert.That(_row.IsShown(1), Is.False);

        RectTransform first = _row.Rim(0).rectTransform;
        RectTransform second = _row.Rim(1).rectTransform;
        float px = first.sizeDelta.x / HudLayout.StatusSizeDp;
        Assert.That(px, Is.GreaterThan(0f));
        Assert.That(first.anchoredPosition.x, Is.EqualTo(HudLayout.BarLeftDp * px).Within(0.01f));
        Assert.That(second.anchoredPosition.x - first.anchoredPosition.x,
            Is.EqualTo((HudLayout.StatusSizeDp + HudLayout.StatusGapDp) * px).Within(0.01f));
        Assert.That(first.anchoredPosition.y, Is.EqualTo(-HudLayout.SkillRowTopDp * px).Within(0.01f));
    }

    [Test]
    public void Row_RimColours()
    {
        _row.Draw(0, new StatusEntry(new ContentId("status.test.slow"), false, 1f, 1f, 1));
        _row.Draw(1, new StatusEntry(new ContentId("status.test.haste"), true, 1f, 1f, 1));

        Assert.That(_row.Rim(0).color, Is.EqualTo(StatusRow.DebuffRim));
        Assert.That(_row.Rim(1).color, Is.EqualTo(StatusRow.BuffRim));
        Assert.That(StatusRow.BuffRim, Is.EqualTo(Palette.Player));
        Color debuff = StatusRow.DebuffRim;
        Assert.That(debuff.b, Is.GreaterThan(debuff.g), "violet, not red");
        Assert.That(debuff.b, Is.GreaterThanOrEqualTo(debuff.r), "violet, not red");
        Assert.That(debuff, Is.Not.EqualTo(Palette.Danger));
    }
}
