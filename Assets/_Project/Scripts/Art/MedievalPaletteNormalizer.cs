using UnityEngine;

namespace RiverLord.Art
{
    /// <summary>
    /// Runtime and editor weathering pass for imported Quaternius / KayKit GLB materials.
    /// Pulls neon or flat pack colors onto a muted medieval palette: worn iron, aged timber,
    /// mossy stone, olive cloth, ochre leather, and deep slate-emerald water tones.
    /// Always preserves glTFast / URP albedo maps so imported wolves and heroes never
    /// collapse to untextured white.
    /// </summary>
    public static class MedievalPaletteNormalizer
    {
        public static readonly Color WornIron = new Color(0.42f, 0.43f, 0.44f, 1f);
        public static readonly Color AgedTimber = new Color(0.40f, 0.27f, 0.16f, 1f);
        public static readonly Color MossyStone = new Color(0.48f, 0.47f, 0.40f, 1f);
        public static readonly Color WarmEarth = new Color(0.46f, 0.34f, 0.22f, 1f);
        public static readonly Color AgedGold = new Color(0.62f, 0.50f, 0.26f, 1f);
        public static readonly Color Parchment = new Color(0.78f, 0.70f, 0.54f, 1f);
        public static readonly Color Ember = new Color(0.72f, 0.38f, 0.16f, 1f);
        public static readonly Color RiverDeep = new Color(0.10f, 0.24f, 0.26f, 1f);
        public static readonly Color OliveCloth = new Color(0.34f, 0.38f, 0.24f, 1f);
        public static readonly Color SlateCloth = new Color(0.28f, 0.32f, 0.36f, 1f);

        private static readonly string[] AlbedoProps =
        {
            "_BaseMap", "_MainTex", "baseColorTexture", "_baseColorTexture", "_BaseColorMap"
        };

        private static readonly string[] NormalProps =
        {
            "_BumpMap", "normalTexture", "_normalTexture"
        };

        private static readonly string[] MetallicProps =
        {
            "_MetallicGlossMap", "metallicRoughnessTexture", "_metallicRoughnessTexture"
        };

        private static readonly string[] EmissionMapProps =
        {
            "_EmissionMap", "emissiveTexture", "_emissiveTexture"
        };

        private static readonly string[] ColorProps =
        {
            "_BaseColor", "_Color", "baseColorFactor", "_baseColorFactor"
        };

        public static void Apply(GameObject root)
        {
            if (root == null) return;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Apply(renderers[i]);
            }
        }

        public static void Apply(Renderer renderer)
        {
            if (renderer == null) return;
            var shared = renderer.sharedMaterials;
            if (shared == null || shared.Length == 0) return;

            var instanced = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                instanced[i] = WeatherMaterial(shared[i], renderer.gameObject.name);
            }
            renderer.sharedMaterials = instanced;
        }

        public static Material WeatherMaterial(Material source, string hint)
        {
            Texture albedo = ReadTexture(source, AlbedoProps);
            Texture normal = ReadTexture(source, NormalProps);
            Texture metallicMap = ReadTexture(source, MetallicProps);
            Texture emissionMap = ReadTexture(source, EmissionMapProps);
            Color sourceColor = ReadColor(source);

            Material mat = source != null ? new Material(source) : CreateFallbackLit();
            EnsureUrpCompatible(mat, albedo, normal, metallicMap, emissionMap, sourceColor);

            albedo = albedo ?? ReadTexture(mat, AlbedoProps);
            BindAlbedo(mat, albedo);

            Color color = sourceColor;
            if (albedo != null)
            {
                // Keep textured GLB albedo readable. A white factor is the glTF default
                // when the pack stores color in the map; weathering that factor to grey
                // would muddy the texture, and dropping the map yields a flat white mesh.
                color = new Color(
                    Mathf.Clamp01(sourceColor.r <= 0.001f ? 1f : sourceColor.r),
                    Mathf.Clamp01(sourceColor.g <= 0.001f ? 1f : sourceColor.g),
                    Mathf.Clamp01(sourceColor.b <= 0.001f ? 1f : sourceColor.b),
                    sourceColor.a <= 0.001f ? 1f : sourceColor.a);
                Color weathered = WeatherColor(color, hint + " " + (source != null ? source.name : string.Empty));
                color = Color.Lerp(color, weathered, 0.18f);
            }
            else
            {
                if (IsNearWhite(color)) color = WarmEarth;
                color = WeatherColor(color, hint + " " + (source != null ? source.name : string.Empty));
            }

            WriteColor(mat, color);
            TuneSurface(mat, hint + " " + (source != null ? source.name : string.Empty), color);
            MuteEmission(mat);
            return mat;
        }

        public static Color WeatherColor(Color color, string hint)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            string key = hint != null ? hint.ToLowerInvariant() : string.Empty;

            if (LooksLike(key, "gold", "brass"))
            {
                color = Color.Lerp(color, AgedGold, 0.55f);
                Color.RGBToHSV(color, out h, out s, out v);
            }
            else if (LooksLike(key, "iron", "steel", "metal", "blade", "armor"))
            {
                color = Color.Lerp(color, WornIron, 0.42f);
                Color.RGBToHSV(color, out h, out s, out v);
            }
            else if (LooksLike(key, "wood", "timber", "bark", "leather"))
            {
                color = Color.Lerp(color, AgedTimber, 0.28f);
                Color.RGBToHSV(color, out h, out s, out v);
            }
            else if (LooksLike(key, "stone", "rock", "cobble"))
            {
                color = Color.Lerp(color, MossyStone, 0.30f);
                Color.RGBToHSV(color, out h, out s, out v);
            }

            if (s > 0.34f)
            {
                float targetHue = h;
                if (h >= 0.18f && h <= 0.45f) targetHue = 0.20f;          // neon green -> olive
                else if (h > 0.45f && h <= 0.58f) targetHue = 0.48f;     // cyan -> slate teal
                else if (h > 0.58f && h <= 0.72f) targetHue = 0.60f;     // electric blue -> slate
                else if (h > 0.78f || h < 0.04f) targetHue = 0.02f;      // hot pink/red -> dried crimson
                else if (h > 0.08f && h < 0.18f) targetHue = 0.10f;      // hot orange -> ochre

                Color muted = Color.HSVToRGB(targetHue, Mathf.Min(s, 0.32f), Mathf.Min(v, 0.78f));
                color = Color.Lerp(color, muted, 0.72f);
                Color.RGBToHSV(color, out h, out s, out v);
            }

            if (s > 0.42f) s = Mathf.Lerp(s, 0.30f, 0.8f);
            if (v > 0.86f) v = Mathf.Lerp(v, 0.74f, 0.65f);
            if (v < 0.08f) v = 0.10f;

            Color weathered = Color.HSVToRGB(h, s, v);
            weathered.a = color.a;
            return weathered;
        }

        public static Color MuteUi(Color color)
        {
            return WeatherColor(color, "ui");
        }

        private static void TuneSurface(Material mat, string hint, Color color)
        {
            string key = hint != null ? hint.ToLowerInvariant() : string.Empty;
            float metallic = 0.04f;
            float smoothness = 0.22f;

            if (LooksLike(key, "iron", "steel", "metal", "blade", "armor", "helm"))
            {
                metallic = 0.78f;
                smoothness = 0.42f;
            }
            else if (LooksLike(key, "gold", "brass"))
            {
                metallic = 0.70f;
                smoothness = 0.38f;
            }
            else if (LooksLike(key, "stone", "rock", "cobble"))
            {
                metallic = 0.03f;
                smoothness = 0.16f;
            }
            else if (LooksLike(key, "wood", "timber", "bark"))
            {
                metallic = 0.02f;
                smoothness = 0.18f;
            }
            else if (LooksLike(key, "leaf", "foliage", "grass"))
            {
                metallic = 0.0f;
                smoothness = 0.14f;
            }
            else
            {
                Color.RGBToHSV(color, out _, out float s, out _);
                smoothness = Mathf.Lerp(0.18f, 0.28f, 1f - s);
            }

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        }

        private static void MuteEmission(Material mat)
        {
            if (!mat.HasProperty("_EmissionColor")) return;
            Color emission = mat.GetColor("_EmissionColor");
            float mag = emission.maxColorComponent;
            if (mag <= 0.01f) return;
            Color muted = WeatherColor(emission, "emissive");
            mat.SetColor("_EmissionColor", muted * Mathf.Min(mag, 0.85f));
        }

        private static void EnsureUrpCompatible(Material mat, Texture albedo, Texture normal, Texture metallicMap, Texture emissionMap, Color sourceColor)
        {
            if (mat == null) return;

            bool shaderBroken = mat.shader == null
                || string.IsNullOrEmpty(mat.shader.name)
                || mat.shader.name.IndexOf("InternalError", System.StringComparison.OrdinalIgnoreCase) >= 0
                || mat.shader.name == "Hidden/InternalErrorShader";

            bool hasUrpAlbedoSlot = mat.HasProperty("_BaseMap") || mat.HasProperty("_MainTex");
            bool needsConversion = shaderBroken || (albedo != null && !hasUrpAlbedoSlot);

            if (needsConversion)
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (lit != null) mat.shader = lit;
            }

            BindAlbedo(mat, albedo);
            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (metallicMap != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metallicMap);
            }
            if (emissionMap != null && mat.HasProperty("_EmissionMap"))
            {
                mat.SetTexture("_EmissionMap", emissionMap);
            }
            WriteColor(mat, sourceColor);
        }

        private static void BindAlbedo(Material mat, Texture albedo)
        {
            if (mat == null || albedo == null) return;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("baseColorTexture")) mat.SetTexture("baseColorTexture", albedo);
            if (mat.HasProperty("_baseColorTexture")) mat.SetTexture("_baseColorTexture", albedo);
        }

        private static Texture ReadTexture(Material mat, string[] props)
        {
            if (mat == null || props == null) return null;
            for (int i = 0; i < props.Length; i++)
            {
                if (!mat.HasProperty(props[i])) continue;
                var tex = mat.GetTexture(props[i]);
                if (tex != null) return tex;
            }
            try
            {
                if (mat.mainTexture != null) return mat.mainTexture;
            }
            catch (System.Exception)
            {
                // glTFast Shader Graph materials often have no _MainTex.
            }
            return null;
        }

        private static Material CreateFallbackLit()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            if (lit == null)
            {
                var fallback = Resources.Load<Material>("RiverLord/FallbackLit");
                if (fallback != null) return new Material(fallback);
                lit = Shader.Find("Hidden/InternalErrorShader");
            }
            if (lit == null)
            {
                throw new System.InvalidOperationException("River Lord could not resolve a fallback lit shader.");
            }
            var mat = new Material(lit);
            WriteColor(mat, WarmEarth);
            return mat;
        }

        private static Color ReadColor(Material mat)
        {
            if (mat == null) return Color.white;
            for (int i = 0; i < ColorProps.Length; i++)
            {
                if (!mat.HasProperty(ColorProps[i])) continue;
                Color c = mat.GetColor(ColorProps[i]);
                if (c.maxColorComponent > 0.001f || c.a > 0.001f) return c;
            }
            try
            {
                Color fallback = mat.color;
                if (fallback.maxColorComponent > 0.001f) return fallback;
            }
            catch (System.Exception)
            {
            }
            return Color.white;
        }

        private static void WriteColor(Material mat, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("baseColorFactor")) mat.SetColor("baseColorFactor", color);
            if (mat.HasProperty("_baseColorFactor")) mat.SetColor("_baseColorFactor", color);
            try { mat.color = color; }
            catch (System.Exception) { }
        }

        private static bool IsNearWhite(Color color)
        {
            return color.r > 0.92f && color.g > 0.92f && color.b > 0.92f;
        }

        private static bool LooksLike(string key, params string[] tokens)
        {
            if (string.IsNullOrEmpty(key) || tokens == null) return false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (key.IndexOf(tokens[i], System.StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }
    }
}
