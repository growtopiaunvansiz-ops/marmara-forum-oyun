using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Play acikken ekran arayuzu (giris menusu, HUD) Scene penceresinde haritanin ustunde dev bir pano gibi gorunuyor
    /// ve manzarayi kapatiyordu. Bu arac onu yalnizca Scene penceresinde gizler; Game penceresi ve build etkilenmez.
    /// Dunyadaki tabelalar (WorldSpace) gizlenmez.
    /// </summary>
    [InitializeOnLoad]
    static class HideScreenUIInScene
    {
        static double next;

        static HideScreenUIInScene() => EditorApplication.update += Tick;

        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1.0;
            if (SceneView.sceneViews.Count == 0) return;
            var vis = SceneVisibilityManager.instance;
            foreach (var cv in Object.FindObjectsByType<Canvas>())
            {
                if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                // arayuz sonradan yeni parca ekleyebilir: hepsi gizli degilse yeniden gizle
                if (!vis.IsHidden(cv.gameObject) || !vis.AreAllDescendantsHidden(cv.gameObject)) vis.Hide(cv.gameObject, true);
            }
        }
    }
}
