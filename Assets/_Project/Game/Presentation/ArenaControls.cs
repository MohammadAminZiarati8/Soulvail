using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation;

/// <summary>Use the scene's sliced button faces, pressed states and Lilita type on Arena controls.</summary>
internal static class ArenaControls
{
    internal static TMP_Text Label(TMP_Text template, Transform parent, string name, float size)
    {
        var label = Object.Instantiate(template, parent, false);
        label.name = name;
        label.gameObject.SetActive(true);
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.margin = Vector4.zero;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = size * .55f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    internal static Button Button(Button source, Transform parent, string name, UnityAction action, out TMP_Text label)
    {
        var face = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        // Set the sprite transition before OnEnable sees a hidden, non-interactable group.
        face.gameObject.SetActive(false);
        face.transform.SetParent(parent, false);
        var original = (Image)source.targetGraphic;
        face.sprite = original.sprite;
        face.type = Image.Type.Sliced;
        face.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.transition = source.transition;
        button.spriteState = source.spriteState;
        button.onClick.AddListener(action);
        label = Label(source.GetComponentInChildren<TMP_Text>(true), face.transform, "Label", 21);
        var rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(9, 3);
        rect.offsetMax = -rect.offsetMin;
        face.gameObject.SetActive(true);
        return button;
    }
}
