using UnityEngine;

namespace LastStand.Game
{
    /// <summary>Fixed ring of LineRenderers for shot tracers; no runtime instantiation.</summary>
    public sealed class TracerPool : MonoBehaviour
    {
        [SerializeField] private Material material;
        [SerializeField] private int capacity = 96;
        [SerializeField] private int sortingOrder = 15;

        private LineRenderer[] _lines;
        private float[] _remaining;
        private Color[] _colors;
        private int _next;
        private FeelData _feel;

        public void Init(FeelData feel)
        {
            _feel = feel;
            _lines = new LineRenderer[capacity];
            _remaining = new float[capacity];
            _colors = new Color[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = material;
                lr.positionCount = 2;
                lr.useWorldSpace = true;
                lr.numCapVertices = 0;
                lr.sortingOrder = sortingOrder;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                _lines[i] = lr;
            }
        }

        public void Show(Vector2 from, Vector2 to, Color color)
        {
            if (_lines == null || _feel.tracerDuration <= 0f) return;
            LineRenderer lr = _lines[_next];
            _remaining[_next] = _feel.tracerDuration;
            _colors[_next] = color;
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.startWidth = _feel.tracerWidth;
            lr.endWidth = _feel.tracerWidth * 0.5f;
            lr.startColor = color;
            lr.endColor = color;
            lr.enabled = true;
            _next = (_next + 1) % _lines.Length;
        }

        private void Update()
        {
            if (_lines == null) return;
            float dt = Time.deltaTime;
            float duration = Mathf.Max(0.0001f, _feel.tracerDuration);
            for (int i = 0; i < _lines.Length; i++)
            {
                if (_remaining[i] <= 0f) continue;
                _remaining[i] -= dt;
                LineRenderer lr = _lines[i];
                if (_remaining[i] <= 0f)
                {
                    lr.enabled = false;
                    continue;
                }
                Color c = _colors[i];
                c.a *= _remaining[i] / duration;
                lr.startColor = c;
                lr.endColor = c;
            }
        }
    }
}
