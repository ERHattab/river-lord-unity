using UnityEngine;

namespace RiverLord.World
{
    /// <summary>
    /// Runtime 1024x1024 hand-painted village ground: olive-sage grass, sandy paths,
    /// and baked ambient-occlusion discs under buildings, trees, and fence posts.
    /// </summary>
    public static class HandPaintedGround
    {
        public const int Size = 1024;
        public const float WorldExtent = 47.5f;

        private static Texture2D _cached;

        public static Texture2D GetOrCreate()
        {
            if (_cached != null) return _cached;
            _cached = Build();
            return _cached;
        }

        public static Material CreateMaterial()
        {
            var tex = GetOrCreate();
            var mat = StudioMaterials.Lit("hand_painted_village_ground", Color.white, 0f, 0.14f, tex);
            StudioMaterials.ApplyColor(mat, Color.white);
            return mat;
        }

        private static Texture2D Build()
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "HandPaintedVillageGround",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var px = new Color[Size * Size];
            Color grassA = Hex(0x55634A);
            Color grassB = Hex(0x627154);
            Color dirtA = Hex(0x8C7B5E);
            Color dirtB = Hex(0x7B6B51);

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)(Size - 1);
                    float v = y / (float)(Size - 1);
                    float n = Fbm(u * 7.4f, v * 7.4f);
                    float brush = Fbm(u * 18f + 3.1f, v * 18f - 1.7f);
                    Color grass = Color.Lerp(grassA, grassB, n);
                    grass = Color.Lerp(grass, grass * (0.92f + brush * 0.16f), 0.55f);

                    float path = PathMask(u, v);
                    Color dirt = Color.Lerp(dirtB, dirtA, Fbm(u * 11f, v * 11f));
                    Color c = Color.Lerp(grass, dirt, path);

                    float ao = AmbientOcclusion(u, v);
                    c.r *= ao;
                    c.g *= ao;
                    c.b *= ao;
                    c.a = 1f;
                    px[y * Size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static float PathMask(float u, float v)
        {
            float mask = 0f;
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(-3.6f, -1.2f), WorldToUv(0f, -2.2f), 0.028f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(0f, -2.2f), WorldToUv(0f, 6.2f), 0.026f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(0f, 6.2f), WorldToUv(0f, 14.2f), 0.024f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(-3.6f, -1.2f), WorldToUv(-7.4f, 3.8f), 0.022f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(-3.6f, -1.2f), WorldToUv(4.6f, -3.2f), 0.022f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(4.6f, -3.2f), WorldToUv(8.2f, -1.6f), 0.020f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(-3.6f, -1.2f), WorldToUv(0.2f, -8.4f), 0.020f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(0.2f, -8.4f), WorldToUv(3.8f, -11.5f), 0.018f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(-3.6f, -1.2f), WorldToUv(-8.5f, -4.5f), 0.018f));
            mask = Mathf.Max(mask, Capsule(u, v, WorldToUv(6.8f, 4.2f), WorldToUv(0f, 5.6f), 0.018f));
            mask = Mathf.Max(mask, Disc(u, v, WorldToUv(-3.6f, -1.2f), 0.055f) * 0.85f);
            mask = Mathf.Max(mask, Disc(u, v, WorldToUv(0f, -2.2f), 0.048f) * 0.8f);
            return Mathf.SmoothStep(0.18f, 0.92f, mask);
        }

        private static float AmbientOcclusion(float u, float v)
        {
            float ao = 1f;
            ao = Mathf.Min(ao, Shadow(u, v, -3.6f, -1.2f, 0.055f));
            ao = Mathf.Min(ao, Shadow(u, v, 6.8f, 4.2f, 0.042f));
            ao = Mathf.Min(ao, Shadow(u, v, -7.4f, 3.8f, 0.046f));
            ao = Mathf.Min(ao, Shadow(u, v, 8.2f, -1.6f, 0.042f));
            ao = Mathf.Min(ao, Shadow(u, v, 0.2f, -8.4f, 0.040f));
            ao = Mathf.Min(ao, Shadow(u, v, 4.6f, -3.2f, 0.040f));
            ao = Mathf.Min(ao, Shadow(u, v, -8.5f, -4.5f, 0.038f));
            ao = Mathf.Min(ao, Shadow(u, v, -11f, -1.5f, 0.036f));
            ao = Mathf.Min(ao, Shadow(u, v, 8.8f, -5.2f, 0.036f));
            ao = Mathf.Min(ao, Shadow(u, v, 11.2f, -2.0f, 0.036f));
            ao = Mathf.Min(ao, Shadow(u, v, -3.5f, -11f, 0.036f));
            ao = Mathf.Min(ao, Shadow(u, v, 3.8f, -11.5f, 0.036f));
            ao = Mathf.Min(ao, Shadow(u, v, -14f, -10f, 0.034f));
            ao = Mathf.Min(ao, Shadow(u, v, 16f, -12f, 0.034f));
            ao = Mathf.Min(ao, Shadow(u, v, -18f, 2f, 0.034f));
            ao = Mathf.Min(ao, Shadow(u, v, 19f, 1f, 0.034f));
            for (int i = 0; i < 18; i++)
            {
                float x = -16f + i * 1.9f;
                ao = Mathf.Min(ao, Shadow(u, v, x, -19.2f, 0.016f));
                ao = Mathf.Min(ao, Shadow(u, v, x, 5.4f, 0.014f));
            }
            return ao;
        }

        private static float Shadow(float u, float v, float wx, float wz, float radius)
        {
            Vector2 p = WorldToUv(wx, wz);
            float d = Vector2.Distance(new Vector2(u, v), p) / radius;
            if (d >= 1.35f) return 1f;
            float t = Mathf.Clamp01(d / 1.35f);
            return Mathf.Lerp(0.62f, 1f, t * t);
        }

        private static Vector2 WorldToUv(float x, float z)
        {
            float u = (x + WorldExtent) / (WorldExtent * 2f);
            float v = (z + WorldExtent) / (WorldExtent * 2f);
            return new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
        }

        private static float Capsule(float u, float v, Vector2 a, Vector2 b, float radius)
        {
            Vector2 p = new Vector2(u, v);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            float d = Vector2.Distance(p, a + ab * t);
            return 1f - Mathf.SmoothStep(radius * 0.45f, radius, d);
        }

        private static float Disc(float u, float v, Vector2 c, float radius)
        {
            float d = Vector2.Distance(new Vector2(u, v), c);
            return 1f - Mathf.SmoothStep(radius * 0.4f, radius, d);
        }

        private static float Fbm(float x, float y)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            for (int i = 0; i < 5; i++)
            {
                sum += ValueNoise(x * freq, y * freq) * amp;
                freq *= 2.03f;
                amp *= 0.5f;
            }
            return Mathf.Clamp01(sum);
        }

        private static float ValueNoise(float x, float y)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);
            float n00 = Hash(x0, y0);
            float n10 = Hash(x0 + 1, y0);
            float n01 = Hash(x0, y0 + 1);
            float n11 = Hash(x0 + 1, y0 + 1);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, sx), Mathf.Lerp(n01, n11, sx), sy);
        }

        private static float Hash(int x, int y)
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            n ^= n >> 16;
            return (n & 0x7fffffff) / 2147483647f;
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
    }
}
