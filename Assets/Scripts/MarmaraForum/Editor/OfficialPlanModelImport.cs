using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    // OBJ/MTL defaults to legacy shaders. Keep source-plan assets usable in this URP project.
    sealed class OfficialPlanModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Models/MarmaraForumReference/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.importTangents = ModelImporterTangents.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.preserveHierarchy = true;
        }

        [MenuItem("Marmara Forum/Resmi Plan Modellerini Kontrol Et")]
        static void VerifyModels()
        {
            int renderers = 0;
            for (int floor = 0; floor < 4; floor++)
            {
                string path = "Assets/Models/MarmaraForumReference/MarmaraForum_Kat" + floor + "_KaynakPlan.obj";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!model) throw new System.InvalidOperationException("Model yuklenemedi: " + path);
                int units = 0;
                foreach (var item in model.GetComponentsInChildren<Transform>(true))
                    if (item.name.StartsWith("K" + floor + "_store_")) units++;
                if (units == 0) throw new System.InvalidOperationException("Kaynak birim adlari modelde korunmadi: " + path);
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderers++;
                    foreach (var material in renderer.sharedMaterials)
                        if (!material || material.shader.name != "Universal Render Pipeline/Unlit")
                            throw new System.InvalidOperationException("URP malzemesi eksik: " + path + " / " + renderer.name);
                }
            }
            if (renderers < 4) throw new System.InvalidOperationException("Model meshleri eksik.");
            Debug.Log("Resmi plan OBJ kontrolu: 4/4 model yuklendi, " + renderers + " mesh renderer ve URP malzemeleri dogrulandi.");
        }

        void OnPostprocessMaterial(Material material)
        {
            if (!assetPath.StartsWith("Assets/Models/MarmaraForumReference/")) return;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) return;
            var color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            material.shader = shader;
            material.SetColor("_BaseColor", color);
        }
    }
}
