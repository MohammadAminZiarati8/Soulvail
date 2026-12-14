using System.Collections.Generic;
using NUnit.Framework;
using Soulvail.Game.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Soulvail.Tests.Game.Presentation;

/// <summary>
/// UI-13a: UGUI anchors and layout groups under <c>Safe</c> fit 9:20 portrait (<c>411×914</c> and
/// <c>360×780</c>) with zero overlap.
/// </summary>
[TestFixture]
public sealed class MenuLayoutTests
{
    private const string ScenePath = "Assets/_Project/Scenes/Menu.unity";

    private static readonly Vector2 Portrait = new Vector2(411f, 914f);
    private static readonly Vector2 Narrow = new Vector2(360f, 780f);

    private Scene _scene;
    private RectTransform _safe;
    private MenuPresenter _menu;
    private SerializedObject _fields;

    [SetUp]
    public void OpenMenu()
    {
        _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        _menu = null;

        foreach (GameObject root in _scene.GetRootGameObjects())
        {
            _menu = root.GetComponentInChildren<MenuPresenter>(true);

            if (_menu != null)
            {
                break;
            }
        }

        Assert.That(_menu, Is.Not.Null, "Menu.unity has no MenuPresenter.");

        _menu.transform.localScale = Vector3.one;
        _safe = (RectTransform)_menu.transform.Find("Safe");
        _fields = new SerializedObject(_menu);
    }

    [TearDown]
    public void CloseMenu()
    {
        EditorSceneManager.CloseScene(_scene, true);
    }

    [Test]
    public void PlayTab_Layout_FitsPortraitWithoutOverlap([Values(true, false)] bool hasSave, [Values(0, 1)] int size)
    {
        Vector2 area = size == 0 ? Portrait : Narrow;
        Layout(area, hasSave);

        var safe = new Rect(Vector2.zero, area);
        Rect background = InSafe(Field<Image>("_background").rectTransform);

        Assert.That(background.size, Is.EqualTo(area), "the background fills the canvas");

        var topBar = Field<MenuTopBar>("_topBar");
        var tabBar = Field<TabBar>("_tabs");
        var play = Field<Button>("_descend");
        var cont = Field<Button>("_continue");
        var placePill = Field<Button>("_placeCard");
        var infoPill = Field<Button>("_classCard");
        var heroName = Field<TMP_Text>("_className");

        Assert.That(InSafe((RectTransform)topBar.transform).yMax, Is.EqualTo(area.y).Within(0.01f));
        Assert.That(InSafe((RectTransform)tabBar.transform).yMin, Is.EqualTo(0f).Within(0.01f));
        Assert.That(InSafe((RectTransform)tabBar.transform).height, Is.EqualTo(TabBar.HeightDp).Within(0.01f));

        Assert.That(SpriteFile(play), Is.EqualTo("Button_Green.png"));
        Assert.That(cont.gameObject.activeSelf, Is.EqualTo(hasSave));

        if (hasSave)
        {
            Assert.That(SpriteFile(cont), Is.EqualTo("Button_Blue.png"));
            Assert.That(InSafe(cont).center.y, Is.GreaterThan(InSafe(play).center.y));
        }

        var pieces = new List<(string Name, Rect Rect)>
        {
            ("top bar", InSafe((RectTransform)topBar.transform)),
            ("tab bar", InSafe((RectTransform)tabBar.transform)),
            ("place pill", InSafe(placePill)),
            ("info pill", InSafe(infoPill)),
            ("hero name", InSafe(heroName.rectTransform)),
            ("play", InSafe(play)),
        };

        if (hasSave)
        {
            pieces.Add(("continue", InSafe(cont)));
        }

        foreach ((string name, Rect rect) in pieces)
        {
            Assert.That(
                rect.xMin >= -0.01f && rect.yMin >= -0.01f && rect.xMax <= safe.xMax + 0.01f && rect.yMax <= safe.yMax + 0.01f,
                Is.True,
                $"{name} {rect} leaves {safe}");
        }

        for (int a = 0; a < pieces.Count; a++)
        {
            for (int b = a + 1; b < pieces.Count; b++)
            {
                Assert.That(pieces[a].Rect.Overlaps(pieces[b].Rect), Is.False, $"{pieces[a].Name} overlaps {pieces[b].Name}");
            }
        }

        var topSettings = (Button)new SerializedObject(topBar).FindProperty("_settings").objectReferenceValue;

        foreach (Button tap in new[] { placePill, infoPill, play, topSettings })
        {
            Rect rect = InSafe(tap);
            Assert.That(rect.width, Is.GreaterThanOrEqualTo(48f), tap.name);
            Assert.That(rect.height, Is.GreaterThanOrEqualTo(48f), tap.name);
        }

        foreach (string label in new[] { "_descendLabel", "_continueLabel", "_placeName", "_placeBest", "_infoLabel", "_className" })
        {
            Assert.That(Field<TMP_Text>(label).fontSize, Is.GreaterThanOrEqualTo(12f), label);
        }
    }

    [Test]
    public void MenuLayout_PlayTab_PlacesCardAboveButtonsAndRoleInfoBelowName()
    {
        Layout(Portrait, true);

        Rect placeCard = InSafe(Field<Button>("_placeCard"));
        Rect cont = InSafe(Field<Button>("_continue"));
        Rect play = InSafe(Field<Button>("_descend"));
        Rect className = InSafe(Field<TMP_Text>("_className").rectTransform);
        Rect classCard = InSafe(Field<Button>("_classCard"));

        Assert.That(placeCard.center.y, Is.GreaterThan(cont.center.y));
        Assert.That(cont.center.y, Is.GreaterThan(play.center.y));
        Assert.That(className.center.y, Is.GreaterThan(classCard.center.y));
        Assert.That(classCard.center.y, Is.GreaterThan(placeCard.center.y));
        Assert.That(className.center.x, Is.EqualTo(Portrait.x * 0.5f).Within(0.01f));
        Assert.That(classCard.center.x, Is.EqualTo(Portrait.x * 0.5f).Within(0.01f));
        Assert.That(placeCard.center.x, Is.EqualTo(Portrait.x * 0.5f).Within(0.01f));
    }

    private void Layout(Vector2 areaDp, bool hasSave)
    {
        var canvas = (RectTransform)_menu.transform;
        canvas.anchorMin = canvas.anchorMax = canvas.pivot = Vector2.zero;
        canvas.anchoredPosition = Vector2.zero;
        canvas.sizeDelta = areaDp;

        _safe.anchorMin = Vector2.zero;
        _safe.anchorMax = Vector2.zero;
        _safe.pivot = Vector2.zero;
        _safe.anchoredPosition = Vector2.zero;
        _safe.sizeDelta = areaDp;

        _menu.Layout(1f, hasSave);
        LayoutRebuilder.ForceRebuildLayoutImmediate(_safe);
    }

    private T Field<T>(string name) where T : Object
    {
        var value = _fields.FindProperty(name).objectReferenceValue as T;
        Assert.That(value, Is.Not.Null, $"{name} is not wired in Menu.unity.");

        return value;
    }

    private static string SpriteFile(Button button)
    {
        return System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(((Image)button.targetGraphic).sprite));
    }

    private Rect InSafe(Button button) => InSafe((RectTransform)button.transform);

    private Rect InSafe(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector3 min = _safe.InverseTransformPoint(corners[0]);
        Vector3 max = _safe.InverseTransformPoint(corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
