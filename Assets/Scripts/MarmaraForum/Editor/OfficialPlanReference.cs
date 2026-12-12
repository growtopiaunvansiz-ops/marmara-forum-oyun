using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarmaraForum.EditorTools
{
    /// <summary>
    /// Evidence preview only: independently registered floor diagrams, never a finished building.
    /// Does not replace gameplay geometry, portals, spawn positions or saved scene contents.
    /// </summary>
    public sealed class OfficialPlanReference : EditorWindow
    {
        [Serializable] public class Plan { public string sourceUrl, coordinateNote; public Floor[] floors; }
        [Serializable] public class Floor { public int number; public string name; public Shape plate; public Unit[] units; }
        [Serializable] public class Ring { public float[] points; }
        [Serializable] public class Shape { public float[] vertices; public int[] triangles; public Ring[] rings; }
        [Serializable] public class Unit : Shape { public string id, name, directoryName, directoryFloor, status; }
        const string DataPath = "Assets/Resources/MarmaraForumReference/official-plan.json";
        const HideFlags Temporary = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        // Diagram display scale, deliberately not described as a real-world measurement.
        const float DisplayScale = 0.05f;
        static readonly Vector3 Origin = new Vector3(8000f, 0f, 0f);
        static GameObject root;
        static readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        Plan plan;
        int selected = 2;
        string search = "";
        Vector2 scroll;

        [MenuItem("Marmara Forum/Resmi Kat Planini Incele")]
        static void Open() => GetWindow<OfficialPlanReference>("Resmi Marmara Forum Plani");

        void OnEnable()
        {
            minSize = new Vector2(450f, 400f);
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(DataPath);
            if (text) plan = JsonUtility.FromJson<Plan>(text.text);
            EditorApplication.playModeStateChanged += OnPlayState;
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.quitting += Clear;
        }
        void OnDisable()
        {
            Clear();
            EditorApplication.playModeStateChanged -= OnPlayState;
            AssemblyReloadEvents.beforeAssemblyReload -= Clear;
            EditorApplication.quitting -= Clear;
        }
        static void OnPlayState(PlayModeStateChange state) { if (state == PlayModeStateChange.ExitingEditMode) Clear(); }
        static void Clear()
        {
            if (root && Selection.activeGameObject &&
                (Selection.activeGameObject == root || Selection.activeGameObject.transform.IsChildOf(root.transform)))
                Selection.activeObject = null;
            if (root) DestroyImmediate(root);
            root = null;
            foreach (var asset in assets) if (asset) DestroyImmediate(asset);
            assets.Clear();
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("BAKIRKOY / MARMARA FORUM", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Resmi yonlendirme haritasindan alinan kat geometrisi. Olculu roleve veya bitmis oyun modeli degildir. Katlarin ham koordinatlari ust uste konulamaz.", MessageType.Info);
            if (plan?.floors == null) { EditorGUILayout.HelpBox("Plan verisi yuklenemedi: " + DataPath, MessageType.Error); return; }
            var names = Array.ConvertAll(plan.floors, f => f.name);
            selected = GUILayout.Toolbar(selected, names);
            var floor = plan.floors[selected];
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Secili kati Scene'de goster (gecici referans)")) ShowFloor(floor);
            if (GUILayout.Button("Resmi haritayi ac")) Application.OpenURL(plan.sourceUrl);
            if (GUILayout.Button("Gecici referansi kapat")) Clear();
            if (GUILayout.Button("Bes kaynak kati PNG olarak kaydet")) ExportPlans();
            EditorGUILayout.LabelField(floor.units.Length + " cizili birim / yesil: dizin+harita / turuncu: yalniz harita");
            search = EditorGUILayout.TextField("Magaza / birim ara", search);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var unit in floor.units)
            {
                var label = string.IsNullOrEmpty(unit.directoryName) ? unit.name : unit.directoryName;
                if (string.IsNullOrEmpty(label)) label = "Isletme atanmamis";
                if (!string.IsNullOrEmpty(search) && (label + unit.id).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(unit.id + " | dizin kati: " + (string.IsNullOrEmpty(unit.directoryFloor) ? "eslesme yok" : unit.directoryFloor));
            }
            EditorGUILayout.EndScrollView();
        }
        static Material Material(Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = color, hideFlags = Temporary };
            assets.Add(m); return m;
        }
        static Vector3 Point(float x, float y, float height) => new Vector3((x - 1793f) * DisplayScale, height, (876.5f - y) * DisplayScale);
        static void Surface(Shape shape, string name, float height, float thickness, Material material)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < shape.vertices.Length; i += 2) vertices.Add(Point(shape.vertices[i], shape.vertices[i+1], height));
            for (int i = 0; i < shape.triangles.Length; i += 3)
            {
                int a = shape.triangles[i], b = shape.triangles[i+1], c = shape.triangles[i+2];
                triangles.Add(a);
                bool up = Vector3.Cross(vertices[b]-vertices[a], vertices[c]-vertices[a]).y > 0f;
                triangles.Add(up ? b : c); triangles.Add(up ? c : b);
            }
            foreach (var ring in shape.rings)
                for (int i = 0; i < ring.points.Length; i += 2)
                {
                    int j = (i+2)%ring.points.Length, k = vertices.Count;
                    var a = Point(ring.points[i], ring.points[i+1], height);
                    var b = Point(ring.points[j], ring.points[j+1], height);
                    vertices.AddRange(new[]{a,b,b-Vector3.up*thickness,a-Vector3.up*thickness});
                    // Sides are double-sided in this schematic preview.
                    triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3,k,k+2,k+1,k,k+3,k+2});
                }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = Temporary };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); assets.Add(mesh);
            var go = new GameObject(name) { hideFlags = Temporary }; go.transform.SetParent(root.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
        static void ShowFloor(Floor floor)
        {
            Clear();
            root = new GameObject("RESMI PLAN REFERANSI / " + floor.name + " / BITMIS MODEL DEGIL") { hideFlags = Temporary };
            root.transform.position = Origin;
            SceneManager.MoveGameObjectToScene(root, SceneManager.GetActiveScene());
            SceneVisibilityManager.instance.Show(root, true);
            var plate = Material(new Color(0.88f,0.88f,0.85f));
            var matched = Material(new Color(0.34f,0.63f,0.50f));
            var uncertain = Material(new Color(0.86f,0.58f,0.28f));
            var unassigned = Material(new Color(0.60f,0.65f,0.69f));
            Surface(floor.plate, "Kaynak kat dosemesi / bosluklar korunur", 0f, 0.3f, plate);
            foreach (var unit in floor.units)
                Surface(unit, unit.id + " / " + unit.name, 1.2f, 1.2f,
                    unit.status == "directory-and-map" ? matched : unit.status == "map-only" ? uncertain : unassigned);
            SceneVisibilityManager.instance.Show(root, true);
            var view = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
            view.LookAt(Origin, Quaternion.Euler(90f,0f,0f), 100f, true, true);
            view.Focus(); view.Repaint();
            view.Frame(root.GetComponentInChildren<MeshRenderer>().bounds, true);
            Debug.Log("Resmi Marmara Forum " + floor.name + ": " + floor.units.Length + " kaynak birimi, bagimsiz gecici referans. Oyun geometrisi degismedi.");
        }

        void ExportPlans()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath,"../../../outputs/Marmara-Forum-Resmi-Planlar"));
            Directory.CreateDirectory(output);
            foreach (var floor in plan.floors)
            {
                ShowFloor(floor);
                foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 31;
                var cameraObject = new GameObject("Reference render camera") { hideFlags = Temporary };
                var camera = cameraObject.AddComponent<Camera>();
                cameraObject.transform.SetPositionAndRotation(Origin + Vector3.up*250f,Quaternion.Euler(90f,0f,0f));
                camera.orthographic = true; camera.orthographicSize = 55f; camera.nearClipPlane = 0.1f; camera.farClipPlane = 500f;
                camera.cullingMask = 1 << 31; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.12f,0.17f,0.21f);
                camera.enabled = false; camera.allowHDR = false; camera.allowMSAA = false;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                var target = new RenderTexture(1800,1050,24); target.Create();
                var texture = new Texture2D(1800,1050,TextureFormat.RGB24,false);
                var previous = RenderTexture.active;
                try
                {
                    var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                    RenderPipeline.SubmitRenderRequest(camera,request);
                    RenderTexture.active = target; texture.ReadPixels(new Rect(0,0,1800,1050),0,0); texture.Apply();
                    File.WriteAllBytes(Path.Combine(output,"kat-"+floor.number+".png"),texture.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous; DestroyImmediate(texture); target.Release(); DestroyImmediate(target); DestroyImmediate(cameraObject);
                    if (root) foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
                }
            }
            ShowFloor(plan.floors[selected]);
            Debug.Log("Resmi plan PNG: " + output);
        }
    }
}
