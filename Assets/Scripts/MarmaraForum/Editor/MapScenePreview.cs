using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// SampleScene acikken Play kapali olsa da haritayi Scene'de gosterir.
    /// Onizleme sahneye/build'e kaydedilmez; oyun her zaman kendi temiz dunyasini kurar.
    /// </summary>
    [InitializeOnLoad]
    static class MapScenePreview
    {
        const string ScenePath = "Assets/Scenes/SampleScene.unity";
        const string RootName = "Marmara Forum (Scene Onizlemesi)";
        const HideFlags PreviewFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        static GameObject root;
        static readonly List<Object> generatedAssets = new List<Object>();
        static bool queued;

        static MapScenePreview()
        {
            EditorSceneManager.sceneOpened += (_, __) => Queue();
            EditorSceneManager.sceneClosing += (scene, _) =>
            {
                if (root && root.scene == scene) Clear();
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) Clear();
                if (state == PlayModeStateChange.EnteredEditMode) Queue();
            };
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.quitting += Clear;
            Queue();
        }

        static void Queue()
        {
            if (queued) return;
            queued = true;
            EditorApplication.update += WhenReady;
        }

        static void WhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= WhenReady;
            queued = false;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Ensure();
        }

        [MenuItem("Marmara Forum/Sahne Onizlemesini Yenile")]
        static void Refresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Clear();
            Ensure();
            FrameMap();
        }

        [MenuItem("Marmara Forum/Sahne Onizlemesini Yenile", true)]
        static bool CanRefresh() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Marmara Forum/Ic Galeriyi Scene'de Goster")]
        static void OpenGallery()
        {
            Open();
            if (!root) return;
            var view = SceneView.lastActiveSceneView;
            view.LookAtDirect(MallGenerator.InteriorSpawn + new Vector3(3f, 6.6f, 13f),
                Quaternion.Euler(-25f, 0f, 0f), 5f);
            view.Focus();
            view.Repaint();
        }

        [MenuItem("Marmara Forum/Ic Galeriyi Scene'de Goster", true)]
        static bool CanOpenGallery() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Marmara Forum/AVM Girisini Scene'de Goster")]
        static void OpenEntrance()
        {
            Open();
            if (!root) return;
            var view = SceneView.lastActiveSceneView;
            view.LookAt(new Vector3(-15f, 12f, 15f), Quaternion.Euler(16f, 180f, 0f), 95f);
            view.Focus();
            view.Repaint();
        }

        [MenuItem("Marmara Forum/AVM Girisini Scene'de Goster", true)]
        static bool CanOpenEntrance() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Marmara Forum/Haritayi Scene'de Goster")]
        static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            Ensure();
            FrameMap();
        }

        static HashSet<Object> TransientAssets()
        {
            return new HashSet<Object>(Resources.FindObjectsOfTypeAll<Object>().Where(obj =>
                (obj is Mesh || obj is Material || obj is Texture2D) &&
                !EditorUtility.IsPersistent(obj) && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(obj))));
        }

        static void Ensure()
        {
            var scene = SceneManager.GetActiveScene();
            if (root || !scene.isLoaded || scene.path != ScenePath ||
                EditorApplication.isPlayingOrWillChangePlaymode ||
                PrefabStageUtility.GetCurrentPrefabStage() != null) return;

            var before = TransientAssets();
            var randomState = Random.state;
            try
            {
                root = new GameObject(RootName) { hideFlags = PreviewFlags };
                SceneManager.MoveGameObjectToScene(root, scene);
                root.AddComponent<MallGenerator>().BuildEditorPreview();
                // Children must also be excluded from scene serialization and Play mode reloads.
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.hideFlags = PreviewFlags;
                    foreach (var component in t.GetComponents<Component>())
                        if (component) component.hideFlags = PreviewFlags;
                }
                Debug.Log("Marmara Forum: Scene onizlemesi hazir (Play kapali). Harita oyunla ayni koddan uretilir.");
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                if (root) Object.DestroyImmediate(root);
                root = null;
            }
            finally
            {
                Random.state = randomState;
                generatedAssets.AddRange(TransientAssets().Where(obj => !before.Contains(obj)));
                SceneView.RepaintAll();
            }
        }

        static void FrameMap()
        {
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.LookAt(new Vector3(0f, 4f, 25f), Quaternion.Euler(40f, -35f, 0f), 180f);
            view.Focus();
            view.Repaint();
        }

        static void Clear()
        {
            if (root) Object.DestroyImmediate(root);
            root = null;
            foreach (var asset in generatedAssets)
                if (asset && !EditorUtility.IsPersistent(asset)) Object.DestroyImmediate(asset);
            generatedAssets.Clear();
            // The generator also registers signs, resources and civilians in static lists.
            // Remove edit-only entries before the runtime's SubsystemRegistration resets them.
            if (!Application.isPlaying)
            {
                MallHUD.Zones.Clear();
                Perf.Signs.RemoveAll(sign => !sign.t);
                ResourceNodes.All.RemoveAll(node => node.parts == null || node.parts.All(part => !part));
                Outbreak.Civilians.RemoveAll(go => !go);
                Outbreak.SurvivalOnly.RemoveAll(go => !go);
            }
        }
    }
}
