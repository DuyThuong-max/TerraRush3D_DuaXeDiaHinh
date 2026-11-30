using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    public static class TerraShaderBank
    {
        static Shader urpLit;
        static Shader urpUnlit;
        static Shader particleUnlit;
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
        static Font displayFont, boldFont, regFont;
        static Sprite roundedRectSprite, hexBadgeSprite, softCircleSprite, glowRingSprite;

        public static Font DisplayFont => displayFont != null ? displayFont : (displayFont = Resources.Load<Font>("TR/Fonts/DisplayTech") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Font BoldFont => boldFont != null ? boldFont : (boldFont = Resources.Load<Font>("TR/Fonts/BodyBold") ?? DisplayFont);
        public static Font RegularFont => regFont != null ? regFont : (regFont = Resources.Load<Font>("TR/Fonts/BodyRegular") ?? BoldFont);

        static Shader LitShader
        {
            get
            {
                if (urpLit == null)
                    urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                return urpLit;
            }
        }

        static Shader UnlitShader
        {
            get
            {
                if (urpUnlit == null)
                    urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                return urpUnlit;
            }
        }

        public static Material Solid(Color color, float smoothness = 0.45f, float metallic = 0.1f, Texture2D tex = null, float tile = 1f)
        {
            string key = $"S_{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:F2}_{metallic:F2}_{(tex != null ? tex.name : "none")}_{tile:F1}";
            if (matCache.TryGetValue(key, out var m) && m != null) return m;

            var tpl = Resources.Load<Material>("TR/MatTemplates/TplLitOpaque");
            m = tpl != null ? new Material(tpl) : new Material(LitShader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap"))
                {
                    m.SetTexture("_BaseMap", tex);
                    m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
                }
                else if (m.HasProperty("_MainTex"))
                {
                    m.SetTexture("_MainTex", tex);
                    m.SetTextureScale("_MainTex", new Vector2(tile, tile));
                }
            }
            matCache[key] = m;
            return m;
        }

        public static Material CarPaint(Color color)
        {
            return Solid(color, 0.82f, 0.32f);
        }

        public static Material Metal(Color color, float smoothness = 0.72f)
        {
            return Solid(color, smoothness, 0.78f);
        }

        public static Material Rubber()
        {
            return Solid(new Color(0.11f, 0.12f, 0.14f), 0.22f, 0.05f);
        }

        public static Material Emissive(Color baseCol, Color hdrGlow, float intensity = 2.6f)
        {
            string key = $"E_{ColorUtility.ToHtmlStringRGBA(baseCol)}_{ColorUtility.ToHtmlStringRGBA(hdrGlow)}_{intensity:F1}";
            if (matCache.TryGetValue(key, out var m) && m != null) return m;

            var tpl = Resources.Load<Material>("TR/MatTemplates/TplLitEmissive");
            m = tpl != null ? new Material(tpl) : new Material(LitShader);
            Color finalGlow = hdrGlow * intensity;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Color")) m.SetColor("_Color", baseCol);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", finalGlow);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.65f);
            matCache[key] = m;
            return m;
        }

        public static Material UnlitColor(Color color)
        {
            string key = $"U_{ColorUtility.ToHtmlStringRGBA(color)}";
            if (matCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(UnlitShader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            matCache[key] = m;
            return m;
        }

        public static Material Translucent(Color color, float smoothness = 0.88f)
        {
            string key = $"T_{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:F2}";
            if (matCache.TryGetValue(key, out var m) && m != null) return m;

            var tpl = Resources.Load<Material>("TR/MatTemplates/TplLitTransparent");
            m = tpl != null ? new Material(tpl) : new Material(LitShader);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); // Transparent in URP
                m.SetFloat("_Blend", 0f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = 3000;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            matCache[key] = m;
            return m;
        }

        public static Material ParticleMat(Color tint, bool additive = false)
        {
            if (particleUnlit == null)
                particleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? UnlitShader;

            var tpl = Resources.Load<Material>(additive ? "TR/MatTemplates/TplParticleAdd" : "TR/MatTemplates/TplParticleAlpha");
            var m = tpl != null ? new Material(tpl) : new Material(particleUnlit);
            var tex = SoftDiscTexture();
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetInt("_ZWrite", 0);
                m.renderQueue = 3000;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            return m;
        }

        static Texture2D softDiscTex;
        public static Texture2D SoftDiscTexture()
        {
            if (softDiscTex != null) return softDiscTex;
            int sz = 64;
            softDiscTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - sz * 0.5f + 0.5f) / (sz * 0.5f);
                    float dy = (y - sz * 0.5f + 0.5f) / (sz * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    softDiscTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            softDiscTex.Apply();
            return softDiscTex;
        }

        public static Material ProceduralSky(Color top, Color horizon, Color bottom)
        {
            var skyTpl = Resources.Load<Material>("TR/MatTemplates/TplSkyProcedural");
            if (skyTpl != null)
            {
                var m = new Material(skyTpl);
                m.SetColor("_SkyTint", Color.Lerp(top, horizon, 0.45f));
                m.SetColor("_GroundColor", bottom);
                m.SetFloat("_AtmosphereThickness", 1.15f);
                m.SetFloat("_Exposure", 1.15f);
                m.SetFloat("_SunSize", 0.045f);
                return m;
            }
            Shader s = Shader.Find("Skybox/Procedural");
            if (s != null)
            {
                var m = new Material(s);
                m.SetColor("_SkyTint", Color.Lerp(top, horizon, 0.45f));
                m.SetColor("_GroundColor", bottom);
                m.SetFloat("_AtmosphereThickness", 1.15f);
                m.SetFloat("_Exposure", 1.15f);
                m.SetFloat("_SunSize", 0.045f);
                return m;
            }
            return UnlitColor(horizon);
        }

        static readonly Dictionary<string, Texture2D> surfaceTexCache = new Dictionary<string, Texture2D>();

        public static Texture2D BiomeRoadTexture(BiomeId biome)
        {
            string k = "road_" + biome;
            if (surfaceTexCache.TryGetValue(k, out var t) && t != null) return t;

            int sz = 128;
            t = new Texture2D(sz, sz, TextureFormat.RGBA32, true)
            {
                name = k,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            for (int y = 0; y < sz; y++)
            {
                float uEdge = Mathf.Abs((y / (float)sz) - 0.5f) * 2f; // 0 ở tim đường, 1 ở sát mép
                for (int x = 0; x < sz; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.11f + (int)biome * 17f, y * 0.11f);
                    float n2 = Mathf.PerlinNoise(x * 0.31f + 9f, y * 0.31f + 5f);
                    float trackGroove = Mathf.Sin(y * Mathf.PI * 6f) * 0.04f;
                    float shade = 0.84f + n1 * 0.14f + n2 * 0.07f + trackGroove;

                    // Vạch dẫn hướng viễn chinh hai bên lề
                    if (uEdge > 0.84f && uEdge < 0.93f && ((x / 16) % 2 == 0))
                        shade = 1.18f;
                    else if (uEdge >= 0.93f)
                        shade *= 0.72f;

                    t.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                }
            }
            t.Apply(true);
            surfaceTexCache[k] = t;
            return t;
        }

        // =================== UI PROCEDURAL SPRITES (PHONG CÁCH CÔNG NGHỆ VIỄN CHINH) ===================
        public static Sprite RoundedSprite
        {
            get
            {
                if (roundedRectSprite != null) return roundedRectSprite;
                int sz = 64;
                int rad = 14;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float cx = Mathf.Clamp(x, rad, sz - 1 - rad);
                        float cy = Mathf.Clamp(y, rad, sz - 1 - rad);
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        float a = Mathf.Clamp01(rad - dist + 0.5f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                roundedRectSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(rad, rad, rad, rad));
                return roundedRectSprite;
            }
        }

        public static Sprite TechCutSprite
        {
            get
            {
                if (hexBadgeSprite != null) return hexBadgeSprite;
                int sz = 64;
                int cut = 14;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        // Cắt vát chéo 2 góc đối xứng kiểu sci-fi expedition (góc trên-trái và dưới-phải)
                        float d1 = (cut - x) + (y - (sz - 1 - cut));
                        float d2 = (x - (sz - 1 - cut)) + (cut - y);
                        float m = Mathf.Max(d1, d2);
                        float a = Mathf.Clamp01(1f - m);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                hexBadgeSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(cut + 2, cut + 2, cut + 2, cut + 2));
                return hexBadgeSprite;
            }
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (softCircleSprite != null) return softCircleSprite;
                int sz = 64;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(sz * 0.5f, sz * 0.5f));
                        float a = Mathf.Clamp01((sz * 0.48f) - d + 0.5f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                softCircleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
                return softCircleSprite;
            }
        }

        public static Sprite RingSprite
        {
            get
            {
                if (glowRingSprite != null) return glowRingSprite;
                int sz = 96;
                var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(sz * 0.5f, sz * 0.5f)) / (sz * 0.5f);
                        float ring = 1f - Mathf.Abs(d - 0.82f) / 0.14f;
                        float a = Mathf.Clamp01(ring);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                glowRingSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
                return glowRingSprite;
            }
        }
    }
}
