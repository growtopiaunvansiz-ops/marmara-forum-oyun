using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Disaridan (Claude Code) sahne goruntusu almak icin: Library/mf_shot_request dosyasindaki her satir
    /// "ad px py pz pitch yaw fov" -> Library/mf_shots/ad.png (1280x720). Play kapaliyken Scene onizlemesini cizer.
    /// </summary>
    static class ShotTool
    {
        const string Request = "Library/mf_shot_request", OutDir = "Library/mf_shots";
        static double next;

        [InitializeOnLoadMethod]
        static void Watch()
        {
            EditorApplication.update += () =>
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + 1.5;
                if (!File.Exists(Request) || EditorApplication.isCompiling) return;
                var lines = File.ReadAllLines(Request);
                File.Delete(Request);
                Directory.CreateDirectory(OutDir);
                foreach (var l in lines)
                {
                    var p = l.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length < 7) continue;
                    float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                    try { Shot(p[0], new Vector3(F(1), F(2), F(3)), Quaternion.Euler(F(4), F(5), 0), F(6)); }
                    catch (System.Exception e) { File.WriteAllText(Path.Combine(OutDir, p[0] + ".err"), e.ToString()); }
                }
                File.WriteAllText(Path.Combine(OutDir, "done"), System.DateTime.Now.ToString("T"));
            };
        }

        /// <summary>Ad "cab_model_fp|tp|npc[_aci]" ise: havada bir araba kurup icinden/disindan ceker (konum araba ekseninde).</summary>
        static GameObject Cab(string name, ref Vector3 pos, ref Quaternion rot)
        {
            var k = name.Split('_'); var root = new GameObject("CabTest"); root.transform.position = new Vector3(0, 500f, 0);
            CarModels.AttachNamed(root.transform, k[1] + "_baked");
            var cab = root.GetComponent<CarCabin>(); cab.Steer(k.Length > 3 ? float.Parse(k[3]) : 0f, 0f);
            if (k[2] == "npc") CarTheft.BuildSeated(root.transform, 5); else cab.ShowPlayer(3, k[2] == "fp");
            cab.Steer(k.Length > 3 ? float.Parse(k[3]) : 0f, 0f);
            pos = root.transform.position + (k[2] == "fp" ? cab.Eye : pos);
            return root;
        }

        static void Shot(string name, Vector3 pos, Quaternion rot, float fov)
        {
            var cabin = name.StartsWith("cab_") ? Cab(name, ref pos, ref rot) : null;
            var go = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov; cam.nearClipPlane = cabin ? 0.08f : 0.3f; cam.farClipPlane = 3000f;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go); if (cabin) Object.DestroyImmediate(cabin);
        }
    }
}
