using System.Collections.Generic;
using UnityEngine;
using RiverLord.Art;

namespace RiverLord.World
{
    /// <summary>
    /// Cached URP Lit / Water materials with warm medieval-fantasy colors and metallic PBR sheen.
    /// </summary>
    public static class StudioMaterials
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _lit;
        private static Shader _unlit;
        private static Shader _water;
        private static Shader _particles;

        public static Shader LitShader => _lit != null ? _lit : (_lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        public static Shader UnlitShader => _unlit != null ? _unlit : (_unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
        public static Shader ParticleShader => _particles != null ? _particles : (_particles =
            Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? UnlitShader);

        public static Material Lit(string key, Color color, float metallic = 0f, float smoothness = 0.28f, Texture2D albedo = null)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = new Material(LitShader != null ? LitShader : UnlitShader);
            ApplyColor(mat, color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (albedo != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            }
            Cache[key] = mat;
            return mat;
        }

        public static Material Metal(string key, Color color, float smoothness = 0.78f)
        {
            return Lit(key, color, 0.92f, smoothness);
        }

        public static Material Emissive(string key, Color color, Color emission, float intensity = 2.2f)
        {
            var mat = Lit(key, color, 0.05f, 0.45f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission * intensity);
            }
            return mat;
        }

        public static Material Water()
        {
            const string key = "river_water";
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            var resourceMat = Resources.Load<Material>("RiverLord/RiverLordWater");
            if (resourceMat != null)
            {
                Cache[key] = resourceMat;
                return resourceMat;
            }

            _water ??= Shader.Find("RiverLord/Water");
            Material mat;
            if (_water != null)
            {
                mat = new Material(_water);
            }
            else
            {
                mat = Lit("river_water_fallback", new Color(0.12f, 0.48f, 0.52f, 0.88f), 0.05f, 0.85f);
            }
            Cache[key] = mat;
            return mat;
        }

        public static Material Particle(Color color)
        {
            string key = "pt_" + ColorUtility.ToHtmlStringRGBA(color);
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = new Material(ParticleShader != null ? ParticleShader : UnlitShader);
            ApplyColor(mat, color);
            Cache[key] = mat;
            return mat;
        }

        public static Material GroundGrass()
        {
            var tex = AssetOverrideRegistry.LoadTexture("grass_color");
            return Lit("ground_grass", new Color(0.46f, 0.62f, 0.32f), 0f, 0.18f, tex);
        }

        public static Material GroundDirt()
        {
            var tex = AssetOverrideRegistry.LoadTexture("dirt_color");
            return Lit("ground_dirt", new Color(0.52f, 0.38f, 0.22f), 0f, 0.16f, tex);
        }

        public static Material GroundPebble()
        {
            var tex = AssetOverrideRegistry.LoadTexture("pebbles_color");
            return Lit("ground_pebble", new Color(0.55f, 0.52f, 0.46f), 0.04f, 0.22f, tex);
        }

        public static void ApplyColor(Material mat, Color color)
        {
            if (mat == null) return;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        public static void TintRenderer(Renderer renderer, Material material)
        {
            if (renderer == null || material == null) return;
            renderer.sharedMaterial = material;
        }
    }
}
