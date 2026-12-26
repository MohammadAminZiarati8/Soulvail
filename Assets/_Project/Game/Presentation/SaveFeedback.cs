using System;
using Soulvail.Core.Content;
using Soulvail.Core.Ports;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace Soulvail.Game.Presentation;

/// <summary>Boot has no input module. Create a temporary one only while recovery needs it.</summary>
public sealed class SaveFeedback : IStartable, IDisposable
{
    private readonly ArenaSaveWriter _arena;
    private readonly BootFlow _boot;
    private readonly ProfileStore _profiles;
    private readonly ILocalizer _text;
    private GameObject _canvas;
    private TMP_Text _message;
    private Button _retry;

    public SaveFeedback(BootFlow boot, ProfileStore profiles, ILocalizer text, ArenaSaveWriter arena)
    {
        _arena = arena;
        _boot = boot;
        _profiles = profiles;
        _text = text;
    }

    public void Start()
    {
        _arena.Changed += Draw;
        _boot.Changed += Draw;
        _profiles.PersistenceChanged += Draw;
        Draw();
    }

    public void Dispose()
    {
        _arena.Changed -= Draw;
        _boot.Changed -= Draw;
        _profiles.PersistenceChanged -= Draw;
        Hide();
    }

    private void Hide()
    {
        if (_canvas == null)
            return;

        _canvas.SetActive(false);
        Object.Destroy(_canvas);
        _canvas = null;
    }

    private void Draw()
    {
        if (_boot.Ready && _profiles.LastError == null && !_arena.RequiresRetry)
        {
            Hide();
            return;
        }

        if (_canvas == null)
            Create();

        bool profileOk = _boot.ProfileStatus is SaveStatus.Missing or SaveStatus.Loaded;
        bool runOk = _boot.RunStatus is SaveStatus.Missing or SaveStatus.Loaded;
        LocKey message = _arena.RequiresRetry ? new("ui.save.arena")
            : _boot.Ready ? new("ui.save.pending")
            : _boot.Loading ? new("ui.save.loading")
            : _boot.ProfileStatus == SaveStatus.Unsupported ? new("ui.save.profileVersion")
            : _boot.RunStatus == SaveStatus.Unsupported ? new("ui.save.runVersion")
            : _boot.ProfileStatus == SaveStatus.RecoveryRequired || _boot.RunStatus == SaveStatus.RecoveryRequired
                ? new("ui.save.recovery")
            : profileOk ? new("ui.save.checkpoint")
            : runOk ? new("ui.save.profile") : new("ui.save.both");
        _message.text = _text.Get(message);
        _retry.gameObject.SetActive(!_boot.Loading);
        _retry.interactable = !_arena.Busy && _profiles.LastWrite.IsCompleted;
    }

    private void Retry()
    {
        if (!_boot.Ready)
            _boot.Retry();
        else if (_arena.RequiresRetry)
            _arena.Retry();
        else
        {
            _profiles.Retry();
            Draw();
        }
    }

    private void Create()
    {
        _canvas = new GameObject("Save feedback", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Object.DontDestroyOnLoad(_canvas);
        var canvas = _canvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = _canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (EventSystem.current == null)
        {
            _canvas.AddComponent<EventSystem>();
            _canvas.AddComponent<InputSystemUIInputModule>();
        }

        var panel = Rect(_canvas.transform, "Notice", 920, 116);
        if (_boot.Ready)
            panel.anchoredPosition = new Vector2(0, 204);
        panel.gameObject.AddComponent<Image>().color = Palette.Ink;
        _message = Label(panel, 680, -100, Palette.HudText);
        var action = Rect(panel, "Retry save", 180, 78);
        action.anchoredPosition = new Vector2(350, 0);
        var face = action.gameObject.AddComponent<Image>();
        face.color = Palette.Player;
        _retry = action.gameObject.AddComponent<Button>();
        _retry.targetGraphic = face;
        _retry.onClick.AddListener(Retry);
        Label(action, 164, 0, Palette.Ink).text = _text.Get(new LocKey("ui.save.retry"));
    }

    private static RectTransform Rect(Transform parent, string name, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static TMP_Text Label(Transform parent, int width, float x, Color color)
    {
        var rect = Rect(parent, "Label", width, 96);
        rect.anchoredPosition = new Vector2(x, 0);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20;
        label.fontSizeMax = 32;
        label.raycastTarget = false;
        return label;
    }
}
