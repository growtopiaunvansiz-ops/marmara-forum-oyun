using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Creates template materials in Assets/Resources so that the URP shader variants
    /// used by the runtime-generated mall are included in player builds (otherwise they render magenta).
    /// </summary>
    [InitializeOnLoad]
    static class MaterialTemplates
    {
        const string Dir = "Assets/Resources/MarmaraForum";

        static MaterialTemplates() => EditorApplication.delayCall += Ensure;

        [MenuItem("Tools/Marmara Forum/Recreate Material Templates")]
        static void Recreate()
        {
            AssetDatabase.DeleteAsset(Dir);
            Ensure();
        }

        static void Ensure()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources", "MarmaraForum");

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!lit || !unlit) return;

            Make("MF_Lit", lit, m => { });
            Make("MF_LitTransparent", lit, m =>
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            Make("MF_LitDoubleSided", lit, m => { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; });
            Make("MF_Unlit", unlit, m => { });
            // duman parcaciklari (TireSmoke.cs): isiksiz parcacik shader'i (isikli olani gokyuzu isigini alip maviye donuyordu);
            // gunduz/gece parlakligi koddan verilir
            var ps = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (ps) Make("MF_ParticleSmokeUnlit", ps, m =>
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            AssetDatabase.SaveAssets();
        }

        static void Make(string name, Shader s, System.Action<Material> setup)
        {
            string path = $"{Dir}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var m = new Material(s);
            // give it a texture slot user so the textured variant path is identical
            setup(m);
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
