using LastStand.Core.Combat;
using LastStand.Core.Run;
using UnityEngine;
using UnityEngine.UI;

namespace LastStand.Game
{
    /// <summary>
    /// Placeholder HUD: health, weapon, ammo, reload, kills, run time, death message.
    /// Strings are rebuilt only when a shown value changes.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        private CombatRoomGame _game;
        private RectTransform _healthFill;
        private Text _healthText;
        private Text _weaponText;
        private Text _ammoText;
        private RectTransform _reloadBar;
        private RectTransform _reloadFill;
        private Text _killsText;
        private Text _timeText;
        private Text _roundText;
        private Text _deathText;

        private int _shownHealth = -1;
        private WeaponState _shownWeapon;
        private int _shownMag = -1, _shownReserve = -1;
        private int _shownKills = -1;
        private int _shownSeconds = -1;
        private int _shownRound = -1, _shownRoundValue = -1;
        private RoundPhase _shownPhase;
        private bool _shownDead;

        public void Init(CombatRoomGame game)
        {
            _game = game;
            Canvas canvas = UiFactory.CreateCanvas("HUD Canvas", transform, 10);
            Transform root = canvas.transform;

            _healthFill = UiFactory.CreateBar("Health", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(420f, 34f),
                new Color(0f, 0f, 0f, 0.6f), new Color(0.85f, 0.2f, 0.2f, 1f));
            _healthText = UiFactory.CreateText("HealthText", root, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 80f), new Vector2(420f, 36f), 28, TextAnchor.LowerLeft);

            _weaponText = UiFactory.CreateText("Weapon", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 96f), new Vector2(500f, 44f), 36, TextAnchor.LowerRight);
            _ammoText = UiFactory.CreateText("Ammo", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(500f, 52f), 46, TextAnchor.LowerRight);
            _reloadFill = UiFactory.CreateBar("Reload", root, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 146f), new Vector2(260f, 16f),
                new Color(0f, 0f, 0f, 0.6f), new Color(1f, 0.85f, 0.3f, 1f));
            _reloadBar = (RectTransform)_reloadFill.parent;

            _killsText = UiFactory.CreateText("Kills", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(400f, 40f), 32, TextAnchor.UpperLeft);
            _timeText = UiFactory.CreateText("Time", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(300f, 40f), 36, TextAnchor.UpperCenter);

            _roundText = UiFactory.CreateText("Round", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(700f, 40f), 30, TextAnchor.UpperCenter);
            _roundText.color = new Color(1f, 0.92f, 0.6f, 1f);

            _deathText = UiFactory.CreateText("Death", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 120f), 64, TextAnchor.MiddleCenter);
            _deathText.text = "You died — Enter to restart";
            _deathText.color = new Color(1f, 0.35f, 0.3f, 1f);
            _deathText.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_game == null) return;
            PlayerController player = _game.Player;

            Health health = player.Health;
            int hp = Mathf.CeilToInt(health.Current);
            if (hp != _shownHealth)
            {
                _shownHealth = hp;
                UiFactory.SetBar(_healthFill, health.Fraction);
                _healthText.text = "HP " + hp + " / " + Mathf.CeilToInt(health.Max);
            }

            WeaponState w = player.Loadout.Active;
            if (w != null)
            {
                if (w != _shownWeapon)
                {
                    _shownWeapon = w;
                    _weaponText.text = w.Definition.DisplayName;
                    _shownMag = -1;
                }
                int reserve = w.HasUnlimitedReserve ? -2 : w.Reserve;
                if (w.AmmoInMagazine != _shownMag || reserve != _shownReserve)
                {
                    _shownMag = w.AmmoInMagazine;
                    _shownReserve = reserve;
                    _ammoText.text = w.HasUnlimitedReserve
                        ? _shownMag + " / ∞"
                        : _shownMag + " / " + w.Reserve;
                }
                bool reloading = w.IsReloading;
                if (_reloadBar.gameObject.activeSelf != reloading) _reloadBar.gameObject.SetActive(reloading);
                if (reloading) UiFactory.SetBar(_reloadFill, w.ReloadProgress);
            }

            int kills = _game.Session.Log.TotalKills;
            if (kills != _shownKills)
            {
                _shownKills = kills;
                _killsText.text = "Kills " + kills;
            }

            int seconds = Mathf.FloorToInt(_game.Session.Time);
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            }

            UpdateRound();

            bool dead = _game.Session.IsOver;
            if (dead != _shownDead)
            {
                _shownDead = dead;
                _deathText.gameObject.SetActive(dead);
            }
        }

        /// <summary>"Round N — Combat m:ss", "Break m:ss", or "Round N — X left" in clear-rounds combat.</summary>
        private void UpdateRound()
        {
            RoundController r = _game.Rounds;
            if (r == null) return;
            bool clearCombat = r.Phase == RoundPhase.Combat && r.TimeRemaining < 0f;
            int value = clearCombat ? r.RoundEnemiesRemaining : Mathf.CeilToInt(r.TimeRemaining);
            if (r.Round == _shownRound && r.Phase == _shownPhase && value == _shownRoundValue) return;
            _shownRound = r.Round;
            _shownPhase = r.Phase;
            _shownRoundValue = value;
            if (r.Phase == RoundPhase.Break)
                _roundText.text = "Break " + Clock(value);
            else if (clearCombat)
                _roundText.text = "Round " + r.Round + " — " + value + " left";
            else
                _roundText.text = "Round " + r.Round + " — Combat " + Clock(value);
        }

        private static string Clock(int seconds) => (seconds / 60) + ":" + (seconds % 60).ToString("00");
    }
}
