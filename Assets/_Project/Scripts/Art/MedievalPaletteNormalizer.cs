using UnityEngine;

namespace RiverLord.Art
{
    /// <summary>
    /// Runtime and editor weathering pass for imported Quaternius / KayKit GLB materials.
    /// Pulls neon or flat pack colors onto a muted medieval palette: worn iron, aged timber,
    /// mossy stone, olive cloth, ochre leather, and deep slate-emerald water tones.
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
            Material mat = source != null ? new Material(source) : CreateFallbackLit();
            EnsureUrpLit(mat);

            Color color = ReadColor(mat);
            color = WeatherColor(color, hint + " " + (source != null ? source.name : string.Empty));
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
            mat.SetColor("_EmissionColor", muted * Mathf.Min(mag, 1.35f));
        }

        private static void EnsureUrpLit(Material mat)
        {
            if (mat == null) return;
            if (mat.shader != null)
            {
                string name = mat.shader.name;
                if (!string.IsNullOrEmpty(name) && name.IndexOf("InternalError", System.StringComparison.OrdinalIgnoreCase) < 0
                    && name != "Hidden/InternalErrorShader")
                {
                    return;
                }
            }

            var lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (lit != null) mat.shader = lit;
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
            if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
            if (mat.HasProperty("_Color")) return mat.GetColor("_Color");
            return mat.color;
        }

        private static void WriteColor(Material mat, Color color)
        {
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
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
