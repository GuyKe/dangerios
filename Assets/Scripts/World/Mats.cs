using UnityEngine;

namespace Dangerios
{
    /// <summary>Runtime materials. Works with URP (Quest default) and falls back to built-in shaders.</summary>
    public static class Mats
    {
        static Shader lit, unlit;
        static Material trim, brick, wood, glass, fence, grass, dirt, road, roadLine, metal;
        static Material fabric, pillow, blanket, apple, bread, water, tower;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            lit = unlit = null;
            trim = brick = wood = glass = fence = grass = dirt = road = roadLine = metal = null;
            fabric = pillow = blanket = apple = bread = water = tower = null;
        }

        static Shader Find(params string[] names)
        {
            foreach (var n in names)
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            Debug.LogWarning("Dangerios: shader not found (" + names[0] + "). Add it to Project Settings > Graphics > Always Included Shaders.");
            return Shader.Find("Sprites/Default");
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static Material Make(string name, Color c, float smooth = 0.1f, float metallic = 0f, Texture tex = null, float tile = 1f)
        {
            lit ??= Find("Universal Render Pipeline/Lit", "Standard");
            var m = new Material(lit) { name = name };
            SetColor(m, c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null) { m.mainTexture = tex; m.mainTextureScale = new Vector2(tile, tile); }
            return m;
        }

        static Texture2D GrassTexture()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "GrassTex" };
            var a = new Color(0.27f, 0.44f, 0.19f);
            var b = new Color(0.40f, 0.55f, 0.27f);
            var rng = new System.Random(7);
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float tau = Mathf.PI * 2f;
                float low = 0.5f + 0.25f * Mathf.Sin(tau * 2f * x / N) * Mathf.Sin(tau * 3f * y / N)
                                 + 0.15f * Mathf.Sin(tau * 5f * x / N + tau * 4f * y / N);
                float t = Mathf.Clamp01(low + ((float)rng.NextDouble() - 0.5f) * 0.35f);
                tex.SetPixel(x, y, Color.Lerp(a, b, t));
            }
            tex.Apply();
            return tex;
        }

        public static Material Trim => trim ??= Make("Trim", new Color(0.96f, 0.96f, 0.94f), 0.2f);
        public static Material Brick => brick ??= Make("Foundation", new Color(0.55f, 0.38f, 0.30f), 0.05f);
        public static Material Wood => wood ??= Make("Wood", new Color(0.56f, 0.43f, 0.31f), 0.15f);
        public static Material Fence => fence ??= Make("Fence", new Color(0.95f, 0.95f, 0.93f), 0.15f);
        public static Material Grass => grass ??= Make("Grass", Color.white, 0.02f, 0f, GrassTexture(), 0.2f);
        public static Material Dirt => dirt ??= Make("Path", new Color(0.78f, 0.72f, 0.58f), 0.02f);
        public static Material Road => road ??= Make("Road", new Color(0.23f, 0.23f, 0.25f), 0.05f);
        public static Material RoadLine => roadLine ??= Make("RoadLine", new Color(0.85f, 0.78f, 0.35f), 0.05f);
        public static Material Metal => metal ??= Make("Metal", new Color(0.62f, 0.64f, 0.68f), 0.85f, 0.9f);
        public static Material Fabric => fabric ??= Make("Mattress", new Color(0.86f, 0.88f, 0.92f), 0.05f);
        public static Material Pillow => pillow ??= Make("Pillow", new Color(0.97f, 0.97f, 0.97f), 0.05f);
        public static Material Blanket => blanket ??= Make("Blanket", new Color(0.35f, 0.5f, 0.68f), 0.05f);
        public static Material Apple => apple ??= Make("Apple", new Color(0.75f, 0.1f, 0.1f), 0.5f);
        public static Material Bread => bread ??= Make("Bread", new Color(0.8f, 0.6f, 0.32f), 0.1f);
        public static Material Water => water ??= Make("Water", new Color(0.4f, 0.7f, 0.95f), 0.9f);
        public static Material Tower => tower ??= Make("Tower", new Color(0.86f, 0.88f, 0.9f), 0.2f);

        /// <summary>Unlit so the "lights on" look needs no shader keywords.</summary>
        public static Material Glass
        {
            get
            {
                if (glass == null)
                {
                    unlit ??= Find("Universal Render Pipeline/Unlit", "Unlit/Color");
                    glass = new Material(unlit) { name = "WindowGlass" };
                    SetGlassLit(false);
                }
                return glass;
            }
        }

        public static void SetGlassLit(bool lit)
        {
            if (glass == null) return;
            SetColor(glass, lit ? new Color(1f, 0.82f, 0.45f) : new Color(0.10f, 0.14f, 0.20f));
        }
    }
}
