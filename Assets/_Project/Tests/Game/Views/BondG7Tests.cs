using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Soulvail.Core.Ai;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Game.Adapters;
using Soulvail.Game.Authoring;
using Soulvail.Game.Controls;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;
using static Soulvail.Tests.Game.Authoring.PackleaderPathTests;

namespace Soulvail.Tests.Game.Views;

public sealed class BondG7Tests : BondPreview
{
    [Test]
    public void EveryRankDescribesItsOwnValues()
    {
        string[][] values =
        {
            new[] { "+15% +10%", "+30% +20%", "+45% +30%", "+60% +40% 1.8" },
            new[] { "3 0.6 1.5 10", "4 0.6 1.5 10", "4 0.6 1.5 1 10", "4 0.6 1.5 1 8" },
            new[] { "10%", "15%", "20% 25%" },
            new[] { "4 40% 3 14", "5 40% 3 14", "5 40% 4 11" },
            new[] { "1 1.5", "1 2.5", "1 2.5" },
            new[] { "8 +50% 2 30", "10 +50% 2 30", "10 +50% 2 +30% 3 0.8 30" }
        };
        string[] names = { "Deep Bond", "Maul", "Shared Blood", "Challenge", "Last Stand", "Apex Form" };
        Assert.That(_text.Get(_path.DescriptionKey), Does.Contain("takes all damage while mounted")
            .And.Contain("Rampage adds 50% bite damage").And.Contain("Dash 3 m instead of Wild Swap"));
        for (int i = 0; i < values.Length; ++i)
        {
            var branch = _path.Skills[i].Ranks;
            Assert.That(branch.TierCount, Is.EqualTo(values[i].Length));
            for (int rank = 1; rank <= branch.TierCount; ++rank)
            {
                var skill = _catalog.Skill(branch.Tier(rank)[0]);
                string text = _text.Get(skill.DescriptionKey);
                Assert.That(_text.Get(skill.NameKey), Is.EqualTo(names[i] + (rank == 1 ? "" : " " + rank)));
                var numbers = Regex.Matches(text, @"\+?\d+(?:\.\d+)?%?").Cast<Match>().Select(m => m.Value);
                Assert.That(numbers, Is.EqualTo(values[i][rank - 1].Split(' ')), text);
                if (i == 4)
                    Assert.That(text, Does.StartWith(rank == 3 ? "Twice per stage" : "Once per stage"));
                if (i == 1 && rank >= 3)
                    Assert.That(text, Does.Contain("last bite stuns non-bosses"));
                if (i == 3)
                    Assert.That(text, Does.Contain("all non-boss enemies"));
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void HoldingWaitExplainsRecoveryWithoutRequestingARide(bool pseudo)
    {
        if (pseudo)
            _text.SetLocale(LocalisationSweepTests.PseudoLocale);
        _run = StartRun(_catalog, _hub, _hero, 30);
        var pets = (PetSystem)typeof(RunState).GetProperty("Pets", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(_run.State);
        var snapshot = new WorldSnapshot(64)
        {
            Dt = .1f,
            SpawnPoints = new[] { System.Numerics.Vector3.UnitX * 12, -System.Numerics.Vector3.UnitX * 12,
                System.Numerics.Vector3.UnitZ * 12 }
        };
        for (int i = 0; i < 50 && !pets.CanUseBond; ++i)
            _run.Tick(snapshot);
        Assert.That(pets.TryBeginApex(_run.State.Time, 8), Is.True);
        var input = new SkillArcInput(_run, _run);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/Hud.prefab"));
        var arc = _screen.GetComponentInChildren<SkillArc>(true);
        arc.Construct(_run, _catalog, _icons, _boot.Resolve<CharacterLookBook>(), input, _text);
        arc.Refresh();
        var ride = _screen.GetComponentInChildren<RideControl>();
        var pointer = new PointerEventData(null) { pointerId = 7 };
        Inspect("ui.ride.call", "ui.ride.summon");
        ride.OnPointerDown(pointer);
        ride.OnPointerUp(pointer);
        input.Poll();
        Inspect("ui.ride.cancel", "ui.ride.stop");
        for (int i = 0; i < 20 && !pets.Ride.Mounted; ++i)
            _run.Tick(snapshot);
        Assert.That(pets.Ride.Mounted, Is.True);
        Inspect("ui.ride.exit", "ui.ride.leave");
        ride.OnPointerDown(pointer);
        ride.OnPointerUp(pointer);
        input.Poll();
        var lead = pets.Pets[0];
        pets.ApplyDamage(lead.Id, lead.Health.Current - 1, _run.State.Time, 1);
        Assert.That(_run.State.CanChangeRide, Is.False);
        Inspect("ui.ride.wait", "ui.ride.heal");
        ride.OnPointerDown(pointer);
        lead.Health.Heal(lead.Health.MaxHp.Value);
        Assert.That(_run.State.CanChangeRide, Is.True);
        ride.OnPointerUp(pointer);
        input.Poll();
        Assert.That(_run.State.RidePhase, Is.EqualTo(RidePhase.OnFoot));

        void Inspect(string label, string tip)
        {
            arc.Refresh();
            Assert.That(Field<TMP_Text>(ride, "_action").text, Is.EqualTo(_text.Get(new LocKey(label))));
            ride.OnPointerDown(pointer);
            typeof(RideControl).GetField("_start", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(ride, Time.unscaledTime - 1);
            arc.Refresh();
            var hint = Field<TMP_Text>(ride, "_tip");
            Assert.That(hint.gameObject.activeInHierarchy, Is.True, tip);
            Assert.That(hint.text, Is.EqualTo(_text.Get(new LocKey(tip))));
            CheckLabels(ride);
            ride.OnPointerUp(pointer);
            input.Poll();
        }
    }

    [Test]
    public void TablesHaveOneRowPerKeyAndMatchingFormats()
    {
        var english = Load<LocalizationTable>("Data/Localisation/English.asset");
        var pseudo = Load<LocalizationTable>("Data/Localisation/Pseudo.asset");
        var en = english.ToDictionary();
        var ps = pseudo.ToDictionary();
        Assert.That(en.Count, Is.EqualTo(english.RowCount));
        Assert.That(ps.Count, Is.EqualTo(pseudo.RowCount));
        Assert.That(ps.Keys, Is.EquivalentTo(en.Keys));
        var keys = new[] { "ride.call", "ride.summon", "ride.cancel", "ride.stop", "ride.exit", "ride.leave",
            "ride.wait", "ride.heal", "tree.locked", "tree.preview", "tree.insufficient-points", "tree.learnable",
            "tree.path.choose", "tree.path.rank", "tree.path.max", "tree.current", "tree.next", "tree.unlearned",
            "tree.active", "tree.passive", "tree.unlocks-at", "tree.learn", "tree.cost", "skills.cooldown",
            "skills.close", "skills.cancel", "skills.slotsFull", "skills.manual", "skills.auto" };
        foreach (var suffix in keys)
        {
            var key = new LocKey("ui." + suffix);
            Assert.That(en[key], Is.Not.Empty.And.Not.EqualTo(key.Key));
            Assert.That(ps[key], Is.EqualTo(LocalisationSweepTests.Pseudolocalise(en[key])), suffix);
        }
    }

    [TestCase(1280, false)]
    [TestCase(1280, true)]
    [TestCase(1920, false)]
    [TestCase(1920, true)]
    public void RanksAndAutoManualRowsFit(int width, bool pseudo)
    {
        if (pseudo)
            _text.SetLocale(LocalisationSweepTests.PseudoLocale);
        string language = pseudo ? "pseudo" : "english";
        Choose(30, width);
        foreach (var skill in _path.Skills)
        {
            var cell = Cell(skill);
            Tap(cell, "_button");
            int total = skill.Ranks.TierCount;
            for (int rank = 0; rank <= total; ++rank)
            {
                var description = Field<TMP_Text>(Detail, "_description");
                var viewport = Scroll(description, 1);
                CheckLabels(Detail);
                foreach (string line in description.text.Split('\n'))
                {
                    float height = description.GetPreferredValues(line, description.rectTransform.rect.width, Mathf.Infinity).y;
                    Assert.That(height, Is.LessThanOrEqualTo(viewport.rect.height), line);
                }
                if (rank > 0)
                    Assert.That(description.text, Does.Contain(Description(rank)));
                if (rank < total)
                    Assert.That(description.text, Does.Contain(Description(rank + 1)));
                var rect = description.rectTransform;
                Assert.That(rect.rect.width, Is.LessThanOrEqualTo(viewport.rect.width));
                Assert.That(viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.max)).y,
                    Is.LessThanOrEqualTo(viewport.rect.yMax + 1));
                Scroll(description, 0);
                Assert.That(viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.min)).y,
                    Is.GreaterThanOrEqualTo(viewport.rect.yMin - 1));
                if (skill.UnlockLevel == 20 && rank == 2)
                {
                    Scroll(cell, 1);
                    Capture(width, "rank-" + language);
                }
                if (rank < total)
                    Tap(Detail, "_learn");
            }

            string Description(int rank) => _text.Get(_catalog.Skill(skill.Ranks.Tier(rank)[0]).DescriptionKey);
        }

        Object.DestroyImmediate(_screen);
        _screen = Object.Instantiate(Load<GameObject>("Prefabs/UI/Skills.prefab"));
        SizeScreen(width);
        var presenter = _screen.GetComponent<SkillsPresenter>();
        presenter.Construct(_run, _run, _hub, _catalog, _text, _icons);
        typeof(SkillsPresenter).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(presenter, null);
        presenter.Open();
        // Match the tree's two pixels per dp even on the batch runner's low-DPI display.
        typeof(SkillsPresenter).GetMethod("LayoutList", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(presenter, new object[] { Field<ScrollRect>(presenter, "_scroll"), Field<SkillRow[]>(presenter, "_rows"),
                Field<Button>(presenter, "_close"), Field<TMP_Text>(presenter, "_closeLabel"), 2f });
        var rows = _screen.GetComponentsInChildren<SkillRow>().Where(row => row.IsShown).ToArray();
        Assert.That(rows, Has.Length.EqualTo(3));
        foreach (var row in rows)
        {
            var spec = _catalog.Skill(row.SkillId);
            var clause = spec.Active.Trigger.Clauses.Single();
            Assert.That(_path.TryLocate(row.SkillId, out int index, out _), Is.True);
            float seconds = index switch { 1 => 8, 3 => 11, 5 => 30, _ => throw new AssertionException(row.SkillId.Value) };
            Assert.That(Field<TMP_Text>(row, "_cooldown").text, Is.EqualTo(_text.Format(new LocKey("ui.skills.cooldown"), seconds)));
            Assert.That(Field<TMP_Text>(row, "_trigger").text, Is.EqualTo(_text.Get(TriggerText.KeyFor(clause))));
            Assert.That(Field<TMP_Text>(row, "_mode").text, Is.EqualTo(_text.Get(new LocKey("ui.skills.auto"))));
            CheckLabels(row);
            Field<Toggle>(row, "_autoManual").isOn = false;
            Assert.That(Field<TMP_Text>(row, "_mode").text, Is.EqualTo(_text.Get(new LocKey("ui.skills.manual"))));
        }
        CheckLabels(presenter);
        Capture(width, "manual-" + language);
    }

    private static void CheckLabels(Component view)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var label in view.GetComponentsInChildren<TMP_Text>())
        {
            if (!label.isActiveAndEnabled || string.IsNullOrEmpty(label.text))
                continue;
            label.ForceMeshUpdate();
            string message = $"{label.name} {label.rectTransform.rect.size} {label.text}";
            Assert.That(label.text, Does.Not.Match(@"(?:ui|path|skill|trigger)\.|\{\d|\uFFFD"), message);
            Assert.That(label.isTextTruncated || label.isTextOverflowing, Is.False, message);
            Assert.That(label.textInfo.characterCount, Is.GreaterThan(0), message);
        }
    }
}
