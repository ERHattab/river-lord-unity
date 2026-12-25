using UnityEngine;

namespace RiverLord.World
{
    public sealed class WindSway : MonoBehaviour
    {
        public float amplitude = 6f;
        public float speed = 1.3f;
        public Vector3 axis = new Vector3(0f, 0f, 1f);
        private Quaternion _base;
        private float _phase;

        private void Start()
        {
            _base = transform.localRotation;
            _phase = Random.Range(0f, 10f);
        }

        private void Update()
        {
            float wave = Mathf.Sin((Time.time + _phase) * speed) * amplitude;
            transform.localRotation = _base * Quaternion.AngleAxis(wave, axis);
        }
    }

    public sealed class TorchFlicker : MonoBehaviour
    {
        public Light pointLight;
        public Transform flame;
        public float baseIntensity = 1.6f;
        private float _seed;

        private void Start()
        {
            _seed = Random.Range(0f, 20f);
            if (pointLight == null) pointLight = GetComponentInChildren<Light>();
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * 6.5f);
            if (pointLight != null) pointLight.intensity = baseIntensity * (0.72f + n * 0.55f);
            if (flame != null)
            {
                float s = 0.10f + n * 0.06f;
                flame.localScale = new Vector3(s, s * 1.4f, s);
            }
        }
    }

    public sealed class WaterWheelSpin : MonoBehaviour
    {
        public float degreesPerSecond = 42f;

        private void Update()
        {
            transform.Rotate(Vector3.right, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }

    public sealed class BirdFlock : MonoBehaviour
    {
        public float radius = 18f;
        public float height = 11f;
        public float speed = 0.18f;
        private Transform[] _birds;
        private float[] _phase;

        public void Build(int count)
        {
            _birds = new Transform[count];
            _phase = new float[count];
            var mat = StudioMaterials.Lit("bird", new Color(0.22f, 0.18f, 0.14f), 0.02f, 0.2f);
            for (int i = 0; i < count; i++)
            {
                var bird = StudioPrims.Empty(transform, "Bird" + i, Vector3.zero);
                StudioPrims.Box(bird.transform, "Body", Vector3.zero, new Vector3(0.18f, 0.06f, 0.28f), mat);
                var wingL = StudioPrims.Box(bird.transform, "WingL", new Vector3(-0.16f, 0f, 0f), new Vector3(0.22f, 0.02f, 0.10f), mat);
                var wingR = StudioPrims.Box(bird.transform, "WingR", new Vector3(0.16f, 0f, 0f), new Vector3(0.22f, 0.02f, 0.10f), mat);
                wingL.AddComponent<WindSway>().amplitude = 28f;
                wingR.AddComponent<WindSway>().amplitude = 28f;
                _birds[i] = bird.transform;
                _phase[i] = i * 0.7f;
            }
        }

        private void Update()
        {
            if (_birds == null) return;
            for (int i = 0; i < _birds.Length; i++)
            {
                if (_birds[i] == null) continue;
                float t = Time.time * speed + _phase[i];
                Vector3 pos = new Vector3(Mathf.Cos(t) * radius, height + Mathf.Sin(t * 2f) * 0.6f, Mathf.Sin(t) * radius * 0.55f + 2f);
                Vector3 next = new Vector3(Mathf.Cos(t + 0.05f) * radius, pos.y, Mathf.Sin(t + 0.05f) * radius * 0.55f + 2f);
                _birds[i].localPosition = pos;
                Vector3 dir = next - pos;
                if (dir.sqrMagnitude > 0.0001f) _birds[i].rotation = Quaternion.LookRotation(dir.normalized);
            }
        }
    }

    public sealed class BannerFlutter : MonoBehaviour
    {
        private Vector3 _baseScale;
        private float _phase;

        private void Start()
        {
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, 8f);
        }

        private void Update()
        {
            float w = 1f + Mathf.Sin((Time.time + _phase) * 3.4f) * 0.08f;
            transform.localScale = new Vector3(_baseScale.x * w, _baseScale.y, _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, Mathf.Sin((Time.time + _phase) * 2.1f) * 10f, Mathf.Sin((Time.time + _phase) * 3.2f) * 6f);
        }
    }
}
