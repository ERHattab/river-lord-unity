using System.Collections.Generic;
using UnityEngine;
using RiverLord.Art;

namespace RiverLord.World
{
    /// <summary>
    /// Cached URP Lit / Water materials with muted medieval-fantasy colors and PBR maps.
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
            ApplyColor(mat, MedievalPaletteNormalizer.WeatherColor(color, key));
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            BindAlbedo(mat, albedo, Vector2.one);
            Cache[key] = mat;
            return mat;
        }

        public static Material Metal(string key, Color color, float smoothness = 0.78f)
        {
            return Lit(key, color, 0.82f, Mathf.Min(smoothness, 0.48f));
        }

        public static Material Emissive(string key, Color color, Color emission, float intensity = 2.2f)
        {
            var mat = Lit(key, color, 0.05f, 0.32f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                Color muted = MedievalPaletteNormalizer.WeatherColor(emission, key);
                mat.SetColor("_EmissionColor", muted * Mathf.Min(intensity, 1.45f));
            }
            return mat;
        }

        public static Material Water()
        {
            const string key = "river_water";
            if (Cache.TryGetValue(key, out var existing) && existing != null)
            {
                BindWaterMaps(existing);
                return existing;
            }

            var resourceMat = Resources.Load<Material>("RiverLord/RiverLordWater");
            if (resourceMat != null)
            {
                BindWaterMaps(resourceMat);
                Cache[key] = resourceMat;
                return resourceMat;
            }

            _water ??= Shader.Find("RiverLord/Water");
            Material mat;
            if (_water != null)
            {
                mat = new Material(_water);
                ApplyMutedWaterColors(mat);
                BindWaterMaps(mat);
            }
            else
            {
                mat = Lit("river_water_fallback", new Color(0.12f, 0.28f, 0.28f, 0.88f), 0.05f, 0.62f);
            }
            Cache[key] = mat;
            return mat;
        }

        public static void BindWaterMaps(Material mat)
        {
            if (mat == null) return;
            ApplyMutedWaterColors(mat);
            var normal = AssetOverrideRegistry.LoadTexture("water_normal_1024");
            var foam = AssetOverrideRegistry.LoadTexture("water_foam_1024");
            var caustics = AssetOverrideRegistry.LoadTexture("water_caustics_1024");
            if (normal != null && mat.HasProperty("_NormalMap")) mat.SetTexture("_NormalMap", normal);
            if (foam != null && mat.HasProperty("_FoamMap")) mat.SetTexture("_FoamMap", foam);
            if (caustics != null && mat.HasProperty("_CausticsMap")) mat.SetTexture("_CausticsMap", caustics);
        }

        public static Material Particle(Color color)
        {
            Color muted = MedievalPaletteNormalizer.WeatherColor(color, "particle");
            muted.a = color.a;
            string key = "pt_" + ColorUtility.ToHtmlStringRGBA(muted);
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = new Material(ParticleShader != null ? ParticleShader : UnlitShader);
            ApplyColor(mat, muted);
            Cache[key] = mat;
            return mat;
        }

        public static Material GroundGrass() => PbrGround("ground_grass", "grass", new Color(0.38f, 0.44f, 0.28f), 0.16f, 14f);
        public static Material GroundDirt() => PbrGround("ground_dirt", "dirt", new Color(0.44f, 0.33f, 0.22f), 0.14f, 10f);
        public static Material GroundPebble() => PbrGround("ground_pebble", "pebbles", new Color(0.46f, 0.44f, 0.38f), 0.18f, 8f);
        public static Material GroundCobble() => PbrGround("ground_cobble", "cobble", new Color(0.42f, 0.40f, 0.36f), 0.20f, 7f);
        public static Material GroundMud() => PbrGround("ground_mud", "mud", new Color(0.32f, 0.26f, 0.18f), 0.12f, 9f);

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

        private static Material PbrGround(string key, string prefix, Color fallback, float smoothness, float tiling)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var albedo = AssetOverrideRegistry.LoadTexture(prefix + "_color");
            var normal = AssetOverrideRegistry.LoadTexture(prefix + "_normal");
            var rough = AssetOverrideRegistry.LoadTexture(prefix + "_rough");
            var mat = Lit(key, fallback, prefix == "pebbles" || prefix == "cobble" ? 0.04f : 0f, smoothness, albedo);
            BindAlbedo(mat, albedo, new Vector2(tiling, tiling));
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
            }
            if (rough != null && mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            }
            Cache[key] = mat;
            return mat;
        }

        private static void BindAlbedo(Material mat, Texture2D albedo, Vector2 tiling)
        {
            if (mat == null || albedo == null) return;
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", albedo);
                mat.SetTextureScale("_MainTex", tiling);
            }
        }

        private static void ApplyMutedWaterColors(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_ShallowColor")) mat.SetColor("_ShallowColor", new Color(0.16f, 0.34f, 0.32f, 0.78f));
            if (mat.HasProperty("_DeepColor")) mat.SetColor("_DeepColor", new Color(0.07f, 0.16f, 0.18f, 0.92f));
            if (mat.HasProperty("_FoamColor")) mat.SetColor("_FoamColor", new Color(0.78f, 0.76f, 0.68f, 1f));
            if (mat.HasProperty("_SpecularTint")) mat.SetColor("_SpecularTint", new Color(0.86f, 0.78f, 0.58f, 1f));
        }
    }
}
