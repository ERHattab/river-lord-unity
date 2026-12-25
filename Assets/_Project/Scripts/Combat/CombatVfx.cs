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
            var ps = go.AddComponent<ParticleSystem>();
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

        public static ParticleSystem CreateLooping(Transform parent, string name, Vector3 localPos, Color color, float size, float rate, float lifetime, Vector3 velocity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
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
            return ps;
        }
    }
}
