using System;
using System.Globalization;
using Soulvail.Core.Content;
using Soulvail.Core.Run;
using Soulvail.Core.Save;
using Soulvail.Game.Adapters;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Soulvail.Game.Presentation
{
    public sealed partial class RunEndPresenter
    {
        [SerializeField] private Sprite _resultCard;
        [SerializeField] private Sprite _homeFace;
        [SerializeField] private Sprite _bonusFace;
        [SerializeField] private Sprite _bonusPressed;
        private Button _retry, _bonus;
        private TMP_Text _bonusLabel, _bonusAmount, _credited, _status, _bonusState;

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private string ResultText(LocKey key, params object[] args) =>
            _localizer.Format(key, args);

        private static void Fit(TMP_Text label, float max)
        {
            label.enableAutoSizing = true;
            label.fontSizeMax = max;
            label.fontSizeMin = 18;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = TextAlignmentOptions.Center;
            label.margin = Vector4.zero;
            label.raycastTarget = false;
        }

        private string Duration(float seconds)
        {
            if (seconds >= long.MaxValue)
                return ResultText(new LocKey("ui.result.seconds"), seconds.ToString("0.#####E+0", CultureInfo.CurrentCulture));
            long whole = (long)seconds;
            return $"{whole / 3600:00}:{whole / 60 % 60:00}:{whole % 60:00}";
        }

        private void BuildResult(ArenaSnapshot terminal)
        {
            var safe = _return.transform.parent;
            var t = terminal.Totals;
            bool death = terminal.Outcome == ArenaOutcome.Death;
            _emblem.gameObject.SetActive(false);
            _openedIcon.gameObject.SetActive(false);
            _depth.transform.parent.gameObject.SetActive(false);
            _bosses.transform.parent.gameObject.SetActive(false);
            _shards.transform.parent.gameObject.SetActive(false);
            _frame.type = Image.Type.Sliced;
            _frame.pixelsPerUnitMultiplier = 1.65f;
            Stretch(_frame.rectTransform, .055f, .016f, .945f, .92f);
            _ribbon.sprite = death ? _ribbonDefeat : _ribbonVictory;
            _ribbon.type = Image.Type.Sliced;
            Stretch(_ribbon.rectTransform, .19f, .837f, .81f, .992f);
            HudLayout.FitSlices(_ribbon);
            _title.text = ResultText(death ? new LocKey("ui.result.death") : new LocKey("ui.result.finish"),
                _localizer.Get(_catalog.Character(terminal.HeroId).NameKey));
            Stretch(_title.rectTransform, .092f, .31f, .908f, .96f);
            Fit(_title, 72);

            Material plain = null;
            TMP_Text Text(Transform parent, string name, string value, float size, Color color,
                float left, float bottom, float right, float top)
            {
                var label = ArenaControls.Label(_depthLabel, parent, name, size);
                label.text = value;
                label.color = color;
                if (parent == safe)
                {
                    if (plain == null)
                    {
                        label.outlineWidth = 0;
                        plain = label.fontMaterial;
                        plain.SetFloat(ShaderUtilities.ID_FaceDilate, 0);
                        plain.DisableKeyword("UNDERLAY_ON");
                    }
                    else
                        label.fontSharedMaterial = plain;
                }
                Fit(label, size);
                Stretch(label.rectTransform, left, bottom, right, top);
                return label;
            }

            RectTransform Pill(string name, bool reward, float bottom, float top)
            {
                var pill = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                pill.transform.SetParent(safe, false);
                pill.raycastTarget = false;
                pill.sprite = _depth.transform.parent.GetComponent<Image>().sprite;
                pill.type = Image.Type.Sliced;
                Stretch(pill.rectTransform, reward ? .524f : .087f, bottom, reward ? .913f : .512f, top);
                HudLayout.FitSlices(pill);
                return pill.rectTransform;
            }

            var combat = Pill("Combat", false, .234f, .634f);
            var rewards = Pill("Rewards", true, .315f, .634f);
            foreach (var panel in new[] { combat, rewards })
            {
                var stone = panel.GetComponent<Image>();
                stone.sprite = _resultCard;
                stone.color = Palette.NodeLocked;
                stone.pixelsPerUnitMultiplier = 2.5f;
            }

            TMP_Text Row(LocKey label, int index, object value, bool reward = false)
            {
                string key = label.Key["ui.result.".Length..];
                var row = new GameObject(key, typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(reward ? rewards : combat, false);
                float height = reward ? .23f : .184f;
                float top = .96f - height * index;
                Stretch(row, 0, top - height, 1, top);
                if (index > 0)
                {
                    var rule = new GameObject("Divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    rule.transform.SetParent(row, false);
                    rule.raycastTarget = false;
                    rule.color = new Color(1, 1, 1, .14f);
                    Stretch(rule.rectTransform, .04f, .975f, .96f, 1);
                }
                bool longNumber = key is "kills" or "damage" or "time";
                float split = longNumber ? .44f : .594f;
                Text(row, "Label", ResultText(label), 42, Palette.HudCaption, .045f, .04f, split, .96f)
                    .alignment = TextAlignmentOptions.MidlineLeft;
                var amount = Text(row, "Value", value.ToString(), 46, reward ? Palette.Essence : Palette.HudText,
                    split + .012f, .04f, .955f, .96f);
                amount.alignment = TextAlignmentOptions.MidlineRight;
                return amount;
            }

            TMP_Text Highlight(LocKey label, bool reward, Image icon, long number)
            {
                var row = Pill(label.Key["ui.result.".Length..], reward, .73f, .85f);
                icon.transform.SetParent(row, false);
                icon.preserveAspect = true;
                Stretch(icon.rectTransform, .022f, .14f, .14f, .86f);
                Text(row, "Label", ResultText(label), 50, Palette.HudText, .15f, .05f, .548f, .95f)
                    .alignment = TextAlignmentOptions.MidlineLeft;
                var amount = Text(row, "Value", number.ToString(), 78, reward ? Palette.Essence : Palette.Player,
                    .59f, .03f, .95f, .97f);
                amount.alignment = TextAlignmentOptions.MidlineRight;
                return amount;
            }

            Highlight(new LocKey("ui.result.reached"), false, _depthIcon, t.Reached);
            _credited = Highlight(new LocKey("ui.result.credited"), true, _shardIcon, 0);
            string previous = t.PreviousBest == 0 ? ResultText(new LocKey("ui.result.none")) : t.PreviousBest.ToString();
            string record = t.PreviousBest == 0 ? ResultText(new LocKey("ui.result.first")) : t.Reached > t.PreviousBest ?
                ResultText(new LocKey("ui.result.new"), t.Reached - t.PreviousBest) : t.Reached == t.PreviousBest ?
                ResultText(new LocKey("ui.result.tie")) : ResultText(new LocKey("ui.result.best"));
            Text(safe, "Previous", ResultText(new LocKey("ui.result.previous"), previous),
                39, Palette.Ink, .089f, .64f, .317f, .728f);
            Text(safe, "Record", record, 42, Palette.PlayerLow, .327f, .64f, .51f, .728f);
            Text(safe, "Rates", ResultText(new LocKey("ui.result.rates"), ArenaRewards.MaxClearRate, ArenaRewards.MaxBossRate),
                37, Palette.Ink, .53f, .64f, .91f, .728f);
            Row(new LocKey("ui.result.cleared"), 0, t.Cleared);
            Row(new LocKey("ui.result.time"), 1, Duration(t.Elapsed));
            Row(new LocKey("ui.result.kills"), 2, t.Kills);
            Row(new LocKey("ui.result.bosses"), 3, t.Bosses);
            Row(new LocKey("ui.result.damage"), 4, t.Damage.ToString(t.Damage >= 1e15 ? "0.#####E+0" : "0.##"));
            Row(new LocKey("ui.result.wavePay"), 0, t.ClearShards, true);
            Row(new LocKey("ui.result.bossPay"), 1, t.BossShards, true);
            Row(new LocKey("ui.result.base"), 2, t.BaseDue, true);
            _bonusAmount = Row(new LocKey("ui.result.bonus"), 3, 0, true);
            _bonusState = Text(safe, "BonusState", "", 38, Palette.Ink, .53f, .231f, .91f, .31f);

            _retry = ArenaControls.Button(_return, safe, "ArenaRetry", RetryArena, out var again);
            _bonus = ArenaControls.Button(_return, safe, "ArenaBonus", RequestBonus, out _bonusLabel);
            _bonus.image.sprite = _bonusFace;
            _bonus.spriteState = new SpriteState { pressedSprite = _bonusPressed };
            _return.image.sprite = _homeFace;
            _return.transition = Selectable.Transition.ColorTint;
            Stretch((RectTransform)_return.transform, .094f, .063f, .325f, .213f);
            Stretch((RectTransform)_bonus.transform, .345f, .063f, .655f, .213f);
            Stretch((RectTransform)_retry.transform, .675f, .063f, .906f, .213f);
            foreach (var face in new[] { _return, _bonus, _retry })
                HudLayout.FitSlices(face.image);
            Fit(again, 59);
            Fit(_returnLabel, 54);
            Fit(_bonusLabel, 46);
            Stretch(_bonusLabel.rectTransform, .06f, .06f, .94f, .95f);
            Stretch(_returnLabel.rectTransform, .05f, .06f, .95f, .95f);
            Write(_returnLabel, ReturnKey);
            again.text = ResultText(new LocKey("ui.result.retry"));
            _status = Text(safe, "ResultStatus", "", 40, Palette.Ink, .336f, .061f, .664f, .216f);
            _status.textWrappingMode = TextWrappingModes.Normal;
        }

        private void DrawPayment(ArenaReceipt receipt, LocKey status, ArenaOffer offer, bool enabled)
        {
            _credited.text = receipt.TotalPaid.ToString();
            _bonusAmount.text = receipt.BonusPaid.ToString();
            _return.interactable = enabled;
            _retry.interactable = enabled && _attempt.Sequence < long.MaxValue;
            bool available = offer is ArenaOffer.Reward or ArenaOffer.Supporter;
            _bonus.gameObject.SetActive(available);
            _bonus.interactable = available;
            _status.gameObject.SetActive(!available);
            LocKey bonusState = receipt.BonusClaimed ? new LocKey("ui.result.claimed") :
                receipt.BasePaid == 0 ? new LocKey("ui.result.zero") :
                _retired ? new LocKey("ui.result.closed") :
                available || _request != null || _savingBonus ? new LocKey("ui.result.available") : new LocKey("ui.result.offline");
            _bonusState.text = ResultText(available && _notice.HasValue ? _notice.Value : bonusState);
            if (available)
                _bonusLabel.text = ResultText(offer == ArenaOffer.Supporter ? new LocKey("ui.result.supporter") :
                    new LocKey("ui.result.double"), receipt.BasePaid);
            else
                _status.text = ResultText(status);
        }
    }
}
