using System.Collections.Generic;
using UnityEngine;

namespace MadluRelic
{
    /// <summary>
    /// Materials for the code-built models. Shaders are only available in the
    /// game if they were included in its build, so each material tries a list of
    /// known shaders and falls back to a copy of the base sword's own material
    /// with its textures removed (so the colour comes only from the tint).
    /// </summary>
    public static class RelicMaterials
    {
        private static Material lit, glow;

        public static Material Lit(List<Renderer> baseRenderers)
        {
            if (lit != null) return lit;
            lit = FromShaders(new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Standard" })
                  ?? FromBase(baseRenderers);
            if (lit != null)
            {
                lit.name = "MadluRelic_Lit";
                SetFloat(lit, "_Metallic", 0.75f);
                SetFloat(lit, "_Smoothness", 0.7f);
                SetFloat(lit, "_Glossiness", 0.7f);
            }
            return lit;
        }

        public static Material Glow(List<Renderer> baseRenderers)
        {
            if (glow != null) return glow;
            glow = FromShaders(new[] { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default" });
            if (glow == null)
            {
                glow = FromBase(baseRenderers);
                if (glow != null) glow.EnableKeyword("_EMISSION");
            }
            if (glow != null) glow.name = "MadluRelic_Glow";
            return glow;
        }

        private static Material FromShaders(string[] names)
        {
            foreach (string name in names)
            {
                Shader shader = Shader.Find(name);
                if (shader != null && shader.isSupported) return new Material(shader);
            }
            return null;
        }

        private static Material FromBase(List<Renderer> renderers)
        {
            foreach (Renderer r in renderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                Material m = new Material(r.sharedMaterial);
                foreach (string tex in new[] { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap",
                                               "_OcclusionMap", "_EmissionMap", "_MaskMap", "_DetailAlbedoMap" })
                    if (m.HasProperty(tex)) m.SetTexture(tex, null);
                return m;
            }
            return null;
        }

        private static void SetFloat(Material m, string name, float value)
        {
            if (m.HasProperty(name)) m.SetFloat(name, value);
        }
    }
}
