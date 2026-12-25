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

        public static Shader LitShader => _lit != null ? _lit : (_lit = ResolveShader(
            "Universal Render Pipeline/Lit", "Standard", "Unlit/Color", "Sprites/Default"));
        public static Shader UnlitShader => _unlit != null ? _unlit : (_unlit = ResolveShader(
            "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default", "Universal Render Pipeline/Lit"));
        public static Shader ParticleShader => _particles != null ? _particles : (_particles = ResolveShader(
            "Sprites/Default",
            "Universal Render Pipeline/Unlit",
            "Unlit/Color"));

        public static Material Lit(string key, Color color, float metallic = 0f, float smoothness = 0.28f, Texture2D albedo = null)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = CreateSafeMaterial(LitShader ?? UnlitShader, "RiverLord/FallbackLit");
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
                // Keep emission under the URP bloom threshold so torches and telegraphs
                // never blow out to a pure white blob.
                float capped = Mathf.Min(intensity, 0.95f);
                Color emit = muted * capped;
                emit.r = Mathf.Min(emit.r, 0.92f);
                emit.g = Mathf.Min(emit.g, 0.78f);
                emit.b = Mathf.Min(emit.b, 0.62f);
                mat.SetColor("_EmissionColor", emit);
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

            _water ??= ResolveShader("RiverLord/Water");
            Material mat;
            if (_water != null)
            {
                mat = CreateSafeMaterial(_water, "RiverLord/RiverLordWater");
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

        public static readonly Color TerritoryMistTint = new Color(0.851f, 0.886f, 0.925f, 0.22f);

        public static Material TerritoryMist()
        {
            const string key = "territory_mist";
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = CreateSafeMaterial(LitShader ?? UnlitShader, "RiverLord/FallbackUnlit");
            ApplyTransparentSurface(mat, TerritoryMistTint);
            Cache[key] = mat;
            return mat;
        }

        public static void ApplyTerritoryMist(GameObject go)
        {
            if (go == null) return;
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;
            renderer.sharedMaterial = TerritoryMist();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public static void ApplyTransparentSurface(Material mat, Color color)
        {
            if (mat == null) return;
            ApplyColor(mat, color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public static Material Particle(Color color)
        {
            Color muted = MedievalPaletteNormalizer.WeatherColor(color, "particle");
            muted.a = color.a;
            string key = "pt_" + ColorUtility.ToHtmlStringRGBA(muted);
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            var mat = CreateSafeMaterial(ParticleShader ?? UnlitShader, "RiverLord/FallbackParticles");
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

        private static Shader ResolveShader(params string[] names)
        {
            if (names != null)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.IsNullOrEmpty(names[i])) continue;
                    var found = Shader.Find(names[i]);
                    if (found != null) return found;
                }
            }

            var litFallback = Resources.Load<Material>("RiverLord/FallbackLit");
            if (litFallback != null && litFallback.shader != null) return litFallback.shader;
            var unlitFallback = Resources.Load<Material>("RiverLord/FallbackUnlit");
            if (unlitFallback != null && unlitFallback.shader != null) return unlitFallback.shader;
            var sprite = Shader.Find("Sprites/Default");
            if (sprite != null) return sprite;
            return Shader.Find("Hidden/InternalErrorShader");
        }

        private static Material CreateSafeMaterial(Shader shader, string resourcePath)
        {
            if (shader != null) return new Material(shader);
            if (!string.IsNullOrEmpty(resourcePath))
            {
                var resourceMat = Resources.Load<Material>(resourcePath);
                if (resourceMat != null) return new Material(resourceMat);
            }

            var fallbackShader = ResolveShader(
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                "Unlit/Color");
            if (fallbackShader != null) return new Material(fallbackShader);

            var litFallback = Resources.Load<Material>("RiverLord/FallbackLit");
            if (litFallback != null) return new Material(litFallback);

            var last = Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/InternalErrorShader");
            if (last != null) return new Material(last);
            var any = Resources.Load<Material>("RiverLord/FallbackUnlit") ?? Resources.Load<Material>("RiverLord/FallbackParticles");
            if (any != null && any.shader != null) return new Material(any.shader);
            throw new System.InvalidOperationException("River Lord could not resolve a valid shader for runtime materials.");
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
