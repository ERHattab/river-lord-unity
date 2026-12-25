using UnityEngine;
using RiverLord.World;

namespace RiverLord.Combat
{
    public static class CombatVfx
    {
        public static TrailRenderer AttachSlashTrail(Transform weapon)
        {
            if (weapon == null) return null;
            var existing = weapon.GetComponent<TrailRenderer>();
            if (existing != null) return existing;

            var trail = weapon.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.minVertexDistance = 0.02f;
            trail.startWidth = 0.14f;
            trail.endWidth = 0.01f;
            trail.emitting = false;
            trail.material = StudioMaterials.Particle(new Color(0.78f, 0.66f, 0.38f, 0.78f));
            trail.startColor = new Color(0.82f, 0.70f, 0.42f, 0.82f);
            trail.endColor = new Color(0.62f, 0.34f, 0.14f, 0f);
            return trail;
        }

        public static void PlaySlash(Transform weapon)
        {
            var trail = AttachSlashTrail(weapon);
            if (trail == null) return;
            trail.Clear();
            trail.emitting = true;
        }

        public static void StopSlash(Transform weapon)
        {
            if (weapon == null) return;
            var trail = weapon.GetComponent<TrailRenderer>();
            if (trail != null) trail.emitting = false;
        }

        public static void SpawnImpact(Vector3 position, Color color, int count = 14)
        {
            var go = new GameObject("ImpactVfx");
            go.transform.position = position;
            var ps = CreateStoppedSystem(go);
            var main = ps.main;
            main.duration = 0.35f;
            main.loop = false;
            main.startLifetime = 0.28f;
            main.startSpeed = 3.4f;
            main.startSize = 0.08f;
            main.startColor = color;
            main.gravityModifier = 0.6f;
            main.maxParticles = 32;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = StudioMaterials.Particle(color);
            ps.Play();
            Object.Destroy(go, 0.8f);
        }

        public static void SpawnSparks(Vector3 position)
        {
            SpawnImpact(position, new Color(0.72f, 0.58f, 0.28f), 18);
        }

        public static void SpawnBuildBurst(Vector3 position)
        {
            SpawnImpact(position + Vector3.up * 1.4f, new Color(0.70f, 0.56f, 0.30f), 22);
        }

        public static void SpawnSlashArc(Vector3 origin, Vector3 forward, Color color, float radius = 1.55f)
        {
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.y = 0f;
            forward.Normalize();

            var go = new GameObject("SlashArcVfx");
            go.transform.position = origin + Vector3.up * 1.05f;
            go.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = BuildCrescentMesh(radius, 0.22f, 18, 110f);
            var mat = StudioMaterials.Particle(color);
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var fade = go.AddComponent<SlashArcFade>();
            fade.lifetime = 0.22f;
            fade.startColor = color;

            var ps = CreateStoppedSystem(go);
            var main = ps.main;
            main.duration = 0.18f;
            main.loop = false;
            main.startLifetime = 0.16f;
            main.startSpeed = 2.4f;
            main.startSize = 0.07f;
            main.startColor = color;
            main.maxParticles = 24;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.12f;
            go.GetComponent<ParticleSystemRenderer>().material = StudioMaterials.Particle(color);
            ps.Play();
            Object.Destroy(go, 0.45f);
        }

        public static void SpawnShockwave(Vector3 position, Color color, float radius = 4.2f)
        {
            var go = new GameObject("ShockwaveVfx");
            go.transform.position = new Vector3(position.x, 0.05f, position.z);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ShockwaveRing";
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = new Vector3(0.4f, 0.02f, 0.4f);
            Object.Destroy(ring.GetComponent<Collider>());
            var rend = ring.GetComponent<Renderer>();
            rend.sharedMaterial = StudioMaterials.Emissive("shockwave", color, color, 0.85f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var expand = go.AddComponent<ShockwaveExpand>();
            expand.targetRadius = radius;
            expand.lifetime = 0.38f;
            Object.Destroy(go, 0.45f);
        }

        public static void SpawnDustTrail(Vector3 position, Vector3 direction)
        {
            var go = new GameObject("DodgeDustVfx");
            go.transform.position = position + Vector3.up * 0.12f;
            if (direction.sqrMagnitude > 0.01f)
            {
                go.transform.rotation = Quaternion.LookRotation(-direction.normalized, Vector3.up);
            }
            var ps = CreateStoppedSystem(go);
            var main = ps.main;
            main.duration = 0.28f;
            main.loop = false;
            main.startLifetime = 0.32f;
            main.startSpeed = 1.6f;
            main.startSize = 0.18f;
            main.startColor = new Color(0.62f, 0.54f, 0.38f, 0.7f);
            main.gravityModifier = 0.15f;
            main.maxParticles = 20;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            go.GetComponent<ParticleSystemRenderer>().material = StudioMaterials.Particle(new Color(0.62f, 0.54f, 0.38f, 0.7f));
            ps.Play();
            Object.Destroy(go, 0.7f);
        }

        public static ParticleSystem CreateLooping(Transform parent, string name, Vector3 localPos, Color color, float size, float rate, float lifetime, Vector3 velocity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = CreateStoppedSystem(go);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = 0.35f;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = velocity.x;
            vel.y = velocity.y;
            vel.z = velocity.z;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = StudioMaterials.Particle(color);
            ps.Play();
            return ps;
        }

        public static ParticleSystem CreateStoppedSystem(GameObject go)
        {
            var ps = go.GetComponent<ParticleSystem>() ?? go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            return ps;
        }

        private static Mesh BuildCrescentMesh(float radius, float thickness, int segments, float arcDegrees)
        {
            var mesh = new Mesh { name = "SlashCrescent" };
            int vertsPer = segments + 1;
            var verts = new Vector3[vertsPer * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segments * 6];
            float half = arcDegrees * 0.5f * Mathf.Deg2Rad;
            for (int i = 0; i < vertsPer; i++)
            {
                float t = i / (float)segments;
                float ang = Mathf.Lerp(-half, half, t);
                float inner = radius - thickness;
                verts[i] = new Vector3(Mathf.Sin(ang) * inner, 0f, Mathf.Cos(ang) * inner);
                verts[i + vertsPer] = new Vector3(Mathf.Sin(ang) * radius, 0f, Mathf.Cos(ang) * radius);
                uvs[i] = new Vector2(t, 0f);
                uvs[i + vertsPer] = new Vector2(t, 1f);
            }
            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i;
                int b = i + 1;
                int c = i + vertsPer;
                int d = i + 1 + vertsPer;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class SlashArcFade : MonoBehaviour
    {
        public float lifetime = 0.22f;
        public Color startColor = Color.white;
        private float _age;
        private MeshRenderer _renderer;
        private Material _mat;

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            if (_renderer != null)
            {
                _mat = _renderer.material;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / Mathf.Max(0.05f, lifetime));
            transform.localScale = Vector3.one * (1f + t * 0.18f);
            transform.Rotate(0f, 0f, -220f * Time.deltaTime, Space.Self);
            if (_mat != null)
            {
                Color c = startColor;
                c.a = startColor.a * (1f - t);
                StudioMaterials.ApplyColor(_mat, c);
            }
            if (_age >= lifetime) Destroy(gameObject);
        }
    }

    public sealed class ShockwaveExpand : MonoBehaviour
    {
        public float targetRadius = 4.2f;
        public float lifetime = 0.38f;
        private float _age;
        private Transform _ring;

        private void Awake()
        {
            _ring = transform.Find("ShockwaveRing");
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / Mathf.Max(0.05f, lifetime));
            if (_ring != null)
            {
                float d = Mathf.Lerp(0.4f, targetRadius * 2f, t);
                _ring.localScale = new Vector3(d, 0.02f, d);
                var rend = _ring.GetComponent<Renderer>();
                if (rend != null && rend.material != null)
                {
                    Color c = rend.material.HasProperty("_BaseColor") ? rend.material.GetColor("_BaseColor") : rend.material.color;
                    c.a = 0.55f * (1f - t);
                    StudioMaterials.ApplyColor(rend.material, c);
                }
            }
        }
    }
}
