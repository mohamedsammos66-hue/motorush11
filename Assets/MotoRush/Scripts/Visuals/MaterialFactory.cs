// =============================================================================
// MaterialFactory.cs
// Creates materials with different shading properties:
//   - Lit (PBR) materials: matte rubber, shiny metal, emissive glow
//   - Our own Blinn-Phong shader (Resources/MotoRushBlinnPhong.shader) for the
//     bike body, when the Built-in Render Pipeline is used
//   - A transparent unlit material for particles
// Works in the Built-in pipeline (Standard shader) and in URP (URP/Lit),
// because it takes the shader from Unity's default primitive material.
// =============================================================================
using UnityEngine;
using UnityEngine.Rendering;

namespace MotoRush.Visuals
{
    public static class MaterialFactory
    {
        private static Shader litShader;

        public static bool IsURP => GraphicsSettings.currentRenderPipeline != null;

        /// <summary>The default lit shader of the active render pipeline.</summary>
        private static Shader LitShader
        {
            get
            {
                if (litShader != null) return litShader;
                // The default material of a primitive always uses the pipeline's lit shader
                // (Standard in Built-in, Universal Render Pipeline/Lit in URP).
                var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                litShader = temp.GetComponent<Renderer>().sharedMaterial.shader;
                Object.DestroyImmediate(temp);
                if (litShader == null) litShader = Shader.Find(IsURP ? "Universal Render Pipeline/Lit" : "Standard");
                return litShader;
            }
        }

        /// <summary>
        /// A lit material.
        /// metallic 0..1 and smoothness 0..1 change how shiny it is (specular highlight size/strength).
        /// </summary>
        public static Material Lit(Color color, Texture2D texture = null, Vector2? tiling = null,
                                   float metallic = 0f, float smoothness = 0.3f)
        {
            var m = new Material(LitShader) { color = color };
            if (texture != null)
            {
                m.mainTexture = texture;
                if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            }
            SetFloat(m, "_Metallic", metallic);
            SetFloat(m, "_Glossiness", smoothness); // Built-in Standard
            SetFloat(m, "_Smoothness", smoothness); // URP Lit
            return m;
        }

        /// <summary>A material that glows (emission). If useTextureForGlow, the texture itself glows.</summary>
        public static Material Emissive(Color color, Color glow, Texture2D texture = null, bool useTextureForGlow = false)
        {
            var m = Lit(color, texture, null, 0f, 0.5f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SetColor(m, "_EmissionColor", glow);
            if (useTextureForGlow && texture != null && m.HasProperty("_EmissionMap"))
                m.SetTexture("_EmissionMap", texture);
            return m;
        }

        public static Material Rubber() => Lit(new Color(0.06f, 0.06f, 0.06f), null, null, 0f, 0.15f);
        public static Material Chrome() => Lit(new Color(0.8f, 0.8f, 0.85f), null, null, 1f, 0.92f);

        /// <summary>
        /// Shiny bike paint. Uses our hand-written Blinn-Phong shader in the Built-in pipeline,
        /// otherwise a metallic lit material that looks similar.
        /// </summary>
        public static Material BikePaint(Color color)
        {
            Shader phong = IsURP ? null : Shader.Find("MotoRush/BlinnPhong");
            if (phong != null)
            {
                var m = new Material(phong);
                m.SetColor("_Color", color);
                m.SetColor("_SpecColor", Color.white);
                m.SetFloat("_Shininess", 64f);
                return m;
            }
            return Lit(color, null, null, 0.55f, 0.88f);
        }

        /// <summary>Transparent unlit material for particle effects (smoke / dust / nitro).</summary>
        public static Material Particles(Texture2D texture)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find(IsURP ? "Universal Render Pipeline/Particles/Unlit" : "Particles/Standard Unlit");
            if (s == null) s = LitShader;
            var m = new Material(s) { mainTexture = texture };
            return m;
        }

        private static void SetFloat(Material m, string name, float v)
        {
            if (m.HasProperty(name)) m.SetFloat(name, v);
        }

        private static void SetColor(Material m, string name, Color c)
        {
            if (m.HasProperty(name)) m.SetColor(name, c);
        }
    }
}
