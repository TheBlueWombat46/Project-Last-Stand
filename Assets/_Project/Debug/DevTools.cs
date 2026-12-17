using System.Collections.Generic;
using LastStand.Core.Run;
using LastStand.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastStand.DevTools
{
    /// <summary>
    /// Attaches the dev overlay and debug panel to every combat room. This assembly only compiles in the
    /// editor and development builds (asmdef define constraint), so release builds carry none of it.
    /// </summary>
    internal static class DevToolsBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            CombatRoomGame.Started -= Attach;
            CombatRoomGame.Started += Attach;
        }

        private static void Attach(CombatRoomGame game)
        {
            if (game.GetComponent<DevOverlay>() != null) return;
            game.gameObject.AddComponent<DevOverlay>();
            game.gameObject.AddComponent<DebugPanel>().enabled = false;
        }
    }

    /// <summary>Always-on overlay: build id, seed, alive enemies, FPS (refreshed twice a second).</summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        private const float RefreshInterval = 0.5f;

        private CombatRoomGame _game;
        private DebugPanel _panel;
        private InputAction _toggle;
        private Text _text;
        private int _frames;
        private float _elapsed;

        private void Start()
        {
            _game = GetComponent<CombatRoomGame>();
            _panel = GetComponent<DebugPanel>();
            _toggle = _game.Controls.FindAction("Gameplay/DebugToggle", true);
            Canvas canvas = UiFactory.CreateCanvas("Dev Overlay", transform, 50);
            _text = UiFactory.CreateText("DevText", canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f),
                new Vector2(520f, 190f), 22, TextAnchor.UpperRight);
            _text.color = new Color(0.7f, 1f, 0.7f, 0.9f);
        }

        private void Update()
        {
            if (_toggle != null && _toggle.WasPressedThisFrame() && _panel != null) _panel.enabled = !_panel.enabled;

            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < RefreshInterval) return;
            float fps = _frames / _elapsed;
            _frames = 0;
            _elapsed = 0f;
            _text.text = string.Format("build {0}\nseed {1}\nenemies {2}\nstall resets {3}\nFPS {4:0}\nF1 debug panel",
                BuildInfo.Id, _game.Session.Seed, _game.Enemies.AliveCount, _game.Enemies.StallResets, fps);
        }
    }

    /// <summary>F1 debug panel (IMGUI). Disabled while closed so OnGUI costs nothing.</summary>
    public sealed class DebugPanel : MonoBehaviour
    {
        private CombatRoomGame _game;
        private readonly List<string> _ids = new List<string>();
        private readonly List<string> _spawnLabels = new List<string>();

        private void Start()
        {
            _game = GetComponent<CombatRoomGame>();
            foreach (string id in _game.Enemies.ArchetypeIds)
            {
                _ids.Add(id);
                _spawnLabels.Add("Spawn " + id);
            }
        }

        private void OnGUI()
        {
            if (_game == null) return;
            GUILayout.BeginArea(new Rect(16f, 120f, 300f, 640f), GUI.skin.box);
            GUILayout.Label("Debug (F1)");

            _game.Player.GodMode = GUILayout.Toggle(_game.Player.GodMode, " God mode");
            _game.Enemies.SpawnerEnabled = GUILayout.Toggle(_game.Enemies.SpawnerEnabled, " Spawner on");
            _game.Enemies.AntiStallEnabled = GUILayout.Toggle(_game.Enemies.AntiStallEnabled, " Anti-stall reset");

            GUILayout.Label("Rounds: " + _game.Rounds.Settings.Mode + " (round " + _game.Rounds.Round + ", " + _game.Rounds.Phase + ")");
            if (GUILayout.Button("Skip phase")) _game.SkipPhase();
            if (GUILayout.Button(_game.Rounds.Settings.Mode == RoundMode.TimedWaves
                    ? "Switch to clear-rounds (restarts)"
                    : "Switch to timed waves (restarts)")) _game.SwitchRoundMode();

            for (int i = 0; i < _ids.Count; i++)
                if (GUILayout.Button(_spawnLabels[i])) _game.SpawnEnemies(_ids[i], 1);
            if (GUILayout.Button("Spawn 50 walkers (stress)")) _game.SpawnEnemies("walker", 50);

            if (GUILayout.Button("Refill ammo")) _game.RefillAmmo();
            if (GUILayout.Button("Kill all")) _game.KillAllEnemies();

            GUILayout.Label("Time scale: " + GameTime.BaseScale.ToString("0.##"));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0.25x")) GameTime.SetBaseScale(0.25f);
            if (GUILayout.Button("1x")) GameTime.SetBaseScale(1f);
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_game.LastRunLogPath)) GUILayout.Label("Last log:\n" + _game.LastRunLogPath);
            GUILayout.EndArea();
        }
    }
}
