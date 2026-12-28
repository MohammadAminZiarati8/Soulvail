using Soulvail.Core.Content;
using Soulvail.Core.Director;
using Soulvail.Core.Ports;
using Soulvail.Core.Progression;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using Soulvail.Game.Composition;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation;

/// <summary>One persistent card beside the Campaign scroll view. Arena never becomes the picked place.</summary>
internal sealed class ArenaMenu
{
    private readonly ILocalizer _text;
    private readonly ContentCatalog _catalog;
    private readonly RectTransform _list;
    private readonly Button _hero, _action, _campaign, _shortcut;
    private readonly TMP_Text _heroName, _best, _overall, _status, _actionLabel, _destination, _shortcutLabel;
    private ArenaState _shown;
    private ContentId _selected;
    private ArenaStamp? _stamp;

    internal ArenaMenu(ILocalizer text, ContentCatalog catalog, RectTransform list, Sprite frame,
        Button play, Button resume, TMP_Text template, Transform home, UnityAction places,
        UnityAction heroes, UnityAction launch, UnityAction campaign)
    {
        _text = text;
        _catalog = catalog;
        _list = list;
        var panel = new GameObject("Arena", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(list.parent, false);
        panel.sprite = frame;
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 2.5f;
        panel.color = Palette.NodeBanished;
        Stretch(panel.rectTransform, .51f, 0, 1, 1, 8, 8);

        TMP_Text Row(string name, float bottom, float top, float size, Color color)
        {
            var label = ArenaControls.Label(template, panel.transform, name, size);
            label.color = color;
            Stretch(label.rectTransform, 0, bottom, 1, top, 12, 0);
            return label;
        }

        Row("Title", .83f, .99f, 27, Palette.Player).text = _text.Get(new LocKey("mode.arena.name"));
        _hero = ArenaControls.Button(resume, panel.transform, "ArenaHero", heroes, out _heroName);
        Stretch((RectTransform)_hero.transform, 0, .62f, 1, .84f, 19, 0);
        _best = Row("Personal", .50f, .62f, 19, Palette.HudText);
        _overall = Row("Overall", .39f, .51f, 19, Palette.HudText);
        _status = Row("Status", .245f, .39f, 18, Palette.PlayerGhost);
        _status.textWrappingMode = TextWrappingModes.Normal;
        _action = ArenaControls.Button(play, panel.transform, "ArenaAction", launch, out _actionLabel);
        Stretch((RectTransform)_action.transform, 0, .025f, 1, .245f, 19, 0);
        _campaign = ArenaControls.Button(resume, list.parent, "CampaignContinue", campaign, out _destination);
        Stretch((RectTransform)_campaign.transform, 0, 0, .51f, 0, 14, 0);
        var rect = (RectTransform)_campaign.transform;
        rect.offsetMin = new Vector2(14, 8);
        rect.offsetMax = new Vector2(-14, 58);

        _shortcut = ArenaControls.Button(resume, home, "OpenArena", places, out _shortcutLabel);
        var shortcut = (RectTransform)_shortcut.transform;
        shortcut.anchorMin = shortcut.anchorMax = new Vector2(.75f, 0);
        shortcut.sizeDelta = new Vector2(178, 48);
        shortcut.anchoredPosition = new Vector2(70, 38);
    }

    private static void Stretch(RectTransform rect, float left, float bottom, float right, float top, float x, float y)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = new Vector2(x, y);
        rect.offsetMax = new Vector2(-x, -y);
    }

    private string Name(ContentId hero) => _text.Get(_catalog.Character(hero).NameKey);

    internal void SetCampaignEnabled(bool value) => _campaign.interactable = value;
    internal void ShowFailure() => _status.text = _text.Get(new LocKey("ui.arena.failed"));

    internal bool Matches(ArenaState state, ContentId hero, SavedArena slot) =>
        _action.interactable && _shown == state && hero == _selected &&
        (_stamp.HasValue ? slot.IsPresent && _stamp.Value.Equals(slot.Value.Stamp) : !slot.IsPresent);

    internal void Draw(ProfileStore profiles, ContentId hero, SavedArena slot, ArenaSaveWriter writer,
        SavedRun campaign, bool starting, bool loading)
    {
        bool hasCampaign = campaign.IsPresent && !campaign.Blocked &&
            _catalog.TryGetMode(campaign.Value.ModeId, out var mode) && mode.UsesStages;
        Stretch(_list, 0, 0, .51f, 1, 0, 0);
        _list.offsetMin = new Vector2(0, hasCampaign ? 64 : 0);
        _campaign.gameObject.SetActive(hasCampaign);
        _campaign.interactable = !starting;
        if (hasCampaign)
            _destination.text = _text.Format(new LocKey("ui.menu.destination"),
                _text.Get(_catalog.Mode(campaign.Value.ModeId).NameKey), campaign.Value.StageIndex);

        var profile = profiles.Current;
        ArenaSnapshot? saved = slot.IsPresent ? slot.Value : null;
        _selected = hero;
        _stamp = saved?.Stamp;
        _shown = writer.State;
        bool active = _shown == ArenaState.Active;
        bool paid = _shown == ArenaState.Paid;
        bool eligible = ArenaRecorder.SupportsHero(_catalog, hero) && ClassUnlocks.IsUnlocked(hero, profile, _catalog);
        bool busy = starting || writer.Busy || profiles.IsDirty;
        bool locked = !profiles.ArenaUnlocked;
        bool ready = RunLaunch.CanUseArena(_catalog, profile, slot);
        _hero.interactable = !busy;
        _heroName.text = _text.Format(active ? new LocKey("ui.arena.records") : new LocKey("ui.arena.hero"), Name(hero));
        int best = ArenaSettlement.BestWave(profile, saved, _catalog, hero);
        int overall = ArenaSettlement.BestWave(profile, saved, _catalog);
        _best.text = best == 0 ? _text.Get(new LocKey("ui.arena.noBest")) : _text.Format(new LocKey("ui.arena.best"), best);
        _overall.text = overall == 0 ? _text.Get(new LocKey("ui.arena.noOverall")) : _text.Format(new LocKey("ui.arena.overall"), overall);
        _shortcutLabel.text = active ? _text.Format(new LocKey("ui.arena.link"), slot.Value.Totals.Reached)
            : _text.Get(locked ? new LocKey("ui.arena.lockedLink") : new LocKey("mode.arena.name"));
        _shortcut.interactable = !starting;
        _action.interactable = !locked && !busy && (paid || ready && (active || eligible));
        _action.image.color = _action.interactable ? Color.white : Palette.Neutral;
        _actionLabel.text = _text.Get(locked ? new LocKey("ui.heroes.locked") : busy ? new LocKey("ui.arena.saving") :
            paid ? new LocKey("ui.result.view") : !ready || !active && !eligible ? new LocKey("ui.arena.unavailable") :
            active ? new LocKey("ui.arena.resume") : new LocKey("ui.arena.start"));
        _status.color = paid ? Palette.Essence : Palette.PlayerGhost;
        if (locked)
            _status.text = _text.Get(new LocKey("ui.arena.locked"));
        else if (paid)
            _status.text = _text.Format(new LocKey("ui.arena.paid"), profiles.Persisted.Value.Arena.Receipt.Value.TotalPaid);
        else if (!ready)
            _status.text = _text.Get(busy || loading ? new LocKey("ui.save.loading") : new LocKey("ui.arena.recovery"));
        else if (active)
        {
            var run = slot.Value;
            LocKey key = run.Phase != ArenaPhase.Rest ? new LocKey("ui.arena.opening") :
                ArenaBossRules.IsBossWave(run.Totals.Cleared) ? new LocKey("ui.arena.bossRest") : new LocKey("ui.arena.rest");
            _status.text = _text.Format(key, Name(run.HeroId), run.Totals.Reached);
        }
        else
            _status.text = _text.Get(eligible ? new LocKey("ui.arena.free") : new LocKey("ui.arena.choose"));
    }
}
