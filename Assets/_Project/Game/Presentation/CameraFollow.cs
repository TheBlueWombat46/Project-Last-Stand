using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Fixed-zoom orthographic follow with light smoothing (DEC-02) and trauma-based screen shake.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private float smoothTime = 0.08f;

        private Camera _camera;
        private Transform _target;
        private FeelData _feel;
        private Vector3 _base;
        private Vector3 _velocity;
        private float _trauma;

        public Camera Camera => _camera;

        /// <summary>World rect the camera currently shows (without shake).</summary>
        public Rect ViewRect
        {
            get
            {
                float h = _camera.orthographicSize * 2f;
                float w = h * _camera.aspect;
                return new Rect(_base.x - w * 0.5f, _base.y - h * 0.5f, w, h);
            }
        }

        public void Init(Transform target, FeelData feel)
        {
            _camera = GetComponent<Camera>();
            _target = target;
            _feel = feel;
            _base = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = _base;
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            Vector3 goal = new Vector3(_target.position.x, _target.position.y, _base.z);
            _base = Vector3.SmoothDamp(_base, goal, ref _velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            Vector3 offset = Vector3.zero;
            if (_trauma > 0f && _feel != null)
            {
                float s = _feel.maxShakeOffset * _trauma * _trauma;
                Vector2 r = Random.insideUnitCircle;
                offset = new Vector3(r.x * s, r.y * s, 0f);
                _trauma = Mathf.Max(0f, _trauma - _feel.shakeDecayPerSecond * Time.unscaledDeltaTime);
            }
            transform.position = _base + offset;
        }
    }
}
