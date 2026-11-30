using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block namespace, deliberately — see the note in BootScope.cs: a file-scoped namespace on a
// MonoBehaviour makes every scene reference to it deserialise as null (Traps §5).
namespace Soulvail.Game.Presentation
{
    /// <summary>
    /// Top shell bar of <c>Menu.unity</c> (UI-13a): displays the game title, the player's Soul
    /// Shard balance in <see cref="Palette.Essence"/>, and a settings button.
    /// </summary>
    public sealed class MenuTopBar : MonoBehaviour
    {
        /// <summary>Bar height in dp, used by <c>MenuLayoutTests</c> and <c>Play</c> tab offsets.</summary>
        public const float HeightDp = 56f;

        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _shards;
        [SerializeField] private Button _settings;

        private bool _wired;

        /// <summary>Raised when the player taps the settings button.</summary>
        public event Action SettingsTapped;

        private void OnEnable()
        {
            Wire();
        }

        private void OnDisable()
        {
            if (_wired && _settings != null)
            {
                _settings.onClick.RemoveListener(OnSettingsClicked);
                _wired = false;
            }
        }

        /// <summary>Writes <paramref name="title"/> uppercase and <paramref name="shards"/> in <see cref="Palette.Essence"/>.</summary>
        public void Show(string title, int shards)
        {
            Wire();
            SetTitle(title);

            if (_shards != null)
            {
                _shards.text = shards.ToString();
                _shards.color = Palette.Essence;
            }
        }

        /// <summary>Updates the displayed title uppercase without changing the Shard balance.</summary>
        public void SetTitle(string title)
        {
            if (_title != null)
            {
                _title.text = string.IsNullOrEmpty(title) ? string.Empty : title.ToUpperInvariant();
            }
        }

        private void Wire()
        {
            if (_wired || _settings == null)
            {
                return;
            }

            _wired = true;
            _settings.onClick.AddListener(OnSettingsClicked);
        }

        private void OnSettingsClicked()
        {
            SettingsTapped?.Invoke();
        }
    }
}
