using LastStand.Core.Math;
using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Boundary conversions between Unity vectors and Core maths types.</summary>
    public static class Conversions
    {
        public static Float2 ToFloat2(this Vector2 v) => new Float2(v.x, v.y);
        public static Float2 ToFloat2(this Vector3 v) => new Float2(v.x, v.y);
        public static Vector2 ToVector2(this Float2 v) => new Vector2(v.X, v.Y);
        public static Rect2 ToRect2(this Rect r) => new Rect2(r.min.ToFloat2(), r.max.ToFloat2());
    }

    /// <summary>Physics layers. Set by the scene builder in ProjectSettings/TagManager.</summary>
    public static class Layers
    {
        public const int Player = 6;
        public const int Enemy = 7;
        public const int Wall = 8;

        public const int ShotMask = (1 << Enemy) | (1 << Wall);
    }

    /// <summary>
    /// Owns Time.timeScale: a base scale (debug slow motion) and short real-time hit-stops on top.
    /// </summary>
    public static class GameTime
    {
        public static float BaseScale { get; private set; } = 1f;
        public static bool InHitStop => _hitStopRemaining > 0f;

        private static float _hitStopRemaining;

        public static void Reset()
        {
            BaseScale = 1f;
            _hitStopRemaining = 0f;
            Apply();
        }

        public static void SetBaseScale(float scale)
        {
            BaseScale = Mathf.Max(0f, scale);
            Apply();
        }

        public static void HitStop(float realSeconds)
        {
            if (realSeconds <= 0f) return;
            _hitStopRemaining = Mathf.Max(_hitStopRemaining, realSeconds);
            Apply();
        }

        /// <summary>Call once per frame with unscaled delta time.</summary>
        public static void Tick(float unscaledDt)
        {
            if (_hitStopRemaining <= 0f) return;
            _hitStopRemaining -= unscaledDt;
            if (_hitStopRemaining <= 0f)
            {
                _hitStopRemaining = 0f;
                Apply();
            }
        }

        private static void Apply() => Time.timeScale = _hitStopRemaining > 0f ? 0f : BaseScale;
    }

    /// <summary>
    /// Build id shown in the dev overlay and written to run logs. The build tool writes it into
    /// Resources/LastStandBuildId.txt for the duration of a player build (git short hash + time).
    /// </summary>
    public static class BuildInfo
    {
        public const string ResourceName = "LastStandBuildId";
        private static string _id;

        public static string Id
        {
            get
            {
                if (_id != null) return _id;
                TextAsset asset = Resources.Load<TextAsset>(ResourceName);
                _id = asset != null ? asset.text.Trim() : (Application.isEditor ? "editor" : "dev-unknown");
                return _id;
            }
        }
    }
}
