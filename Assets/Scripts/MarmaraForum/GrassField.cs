using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarmaraForum
{
    /// <summary>
    /// Gercek cim: "Grass" by Cosmic_dust (Sketchfab, CC BY; CREDITS.md). Modeldeki 2400 yapraktan secilen 8 demet
    /// (4 yakin, 4 uzak) Resources/Grass/grass_blades icinde. Cim dokulu zeminlerin ustune, kameranin cevresinde
    /// GPU instancing ile cizilir; uzaklastikca seyrelir ve kisalir, boylece binlerce demet oyunu yavaslatmaz.
    /// Hem oyunda hem Scene onizlemesinde calisir. Rastgele sayi uretecini kullanmaz (yerler konumdan hesaplanir).
    /// </summary>
    [ExecuteAlways]
    public class GrassField : MonoBehaviour
    {
        const float Tile = 0.75f, Chunk = 6f;
        const int N = 8;                 // Chunk / Tile
        static float Far => GameSettings.Quality == 0 ? 15f : 27f;
        static float NearR => GameSettings.Quality == 0 ? 6f : 9.5f;

        struct Tuft { public Vector3 p; public Quaternion rot; public float size; public int kind; }
        class Cell { public Tuft[] tufts; public float made; public int used; }

        readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        // col: Play'de Destroy kare sonunda isler, dunya kurulurken "carpismasiz" patikanin kutusu hala durur. O yuzden burada elenmez,
        // cim ekilirken hala yasiyorsa (gercek zemin/duvar) atlanir, silinmisse yol sayilir.
        readonly Dictionary<Vector2Int, List<(Vector3 a, Vector3 b, Vector3 c, Collider col)>> cover = new Dictionary<Vector2Int, List<(Vector3, Vector3, Vector3, Collider)>>();
        readonly Dictionary<Collider, bool> isGrass = new Dictionary<Collider, bool>();
        Mesh[] meshes; Material mat; Texture grassTex;
        readonly Matrix4x4[][] batch = new Matrix4x4[8][]; readonly int[] count = new int[8];
        readonly Plane[] planes = new Plane[6];
        const float CoverCell = 4f;

        /// <summary>Dunya kurulunca (statik birlestirmeden once) bir kez: carpismasi olmayan yassi parcalar (yol, patika,
        /// cizgi) not edilir ki cim onlarin icinden cikmasin.</summary>
        public static void Create(Transform world, Transform stat)
        {
            var data = Resources.Load<TextAsset>("Grass/grass_blades"); var tex = Resources.Load<Texture2D>("Grass/grass_atlas");
            var tmpl = Resources.Load<Material>("MarmaraForum/MF_GrassBlade");
            if (!data || !tex || !tmpl) return;
            var g = new GameObject("GrassField").AddComponent<GrassField>();
            g.transform.SetParent(world, false);
            g.mat = new Material(tmpl) { enableInstancing = true };
            tex.wrapMode = TextureWrapMode.Clamp;
            g.mat.SetTexture("_BaseMap", tex);
            g.grassTex = Tex.Noise("grass", new Color(0.32f, 0.50f, 0.20f), 0.2f, 128, 5);
            g.LoadMeshes(data.bytes);
            g.CollectCover(stat);
        }

        void LoadMeshes(byte[] bytes)
        {
            using var r = new BinaryReader(new MemoryStream(bytes));
            meshes = new Mesh[r.ReadInt32()];
            for (int m = 0; m < meshes.Length; m++)
            {
                int blades = r.ReadInt32(), rows = r.ReadInt32(), nv = blades * rows * 2;
                var v = new Vector3[nv]; var n = new Vector3[nv]; var uv = new Vector2[nv]; var t = new List<int>();
                for (int i = 0; i < nv; i++) { v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); n[i] = Vector3.up; }
                for (int b = 0; b < blades; b++)
                    for (int k = 0; k < rows - 1; k++) { int q = (b * rows + k) * 2; t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
                meshes[m] = new Mesh { name = "GrassTuft" + m, vertices = v, normals = n, uv = uv, triangles = t.ToArray() };
                meshes[m].RecalculateBounds();
            }
        }

        void CollectCover(Transform root)
        {
            var tris = new Dictionary<Mesh, (Vector3[] v, int[] t)>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.bounds;
                if (b.size.y > 1.2f || b.min.y > 9f || b.size.x < 0.4f || b.size.z < 0.4f || b.min.z < -400f) continue;
                var col = r.GetComponent<Collider>();
                bool had = col;
                if (r.sharedMaterial && r.sharedMaterial.mainTexture == grassTex) continue;
                var m = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (!m || !m.isReadable) continue;
                if (!tris.TryGetValue(m, out var d)) tris[m] = d = (m.vertices, m.triangles);
                if (d.t.Length > 30000) continue;
                var M = r.transform.localToWorldMatrix;
                for (int i = 0; i < d.t.Length; i += 3)
                {
                    Vector3 p = M.MultiplyPoint3x4(d.v[d.t[i]]), q = M.MultiplyPoint3x4(d.v[d.t[i + 1]]), s = M.MultiplyPoint3x4(d.v[d.t[i + 2]]);
                    if (Vector3.Cross(q - p, s - p).normalized.y < 0.5f) continue;   // sadece ust yuzler
                    int x0 = Mathf.FloorToInt((Mathf.Min(p.x, Mathf.Min(q.x, s.x)) - 0.3f) / CoverCell), x1 = Mathf.FloorToInt((Mathf.Max(p.x, Mathf.Max(q.x, s.x)) + 0.3f) / CoverCell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(p.z, Mathf.Min(q.z, s.z)) - 0.3f) / CoverCell), z1 = Mathf.FloorToInt((Mathf.Max(p.z, Mathf.Max(q.z, s.z)) + 0.3f) / CoverCell);
                    if ((x1 - x0 + 1) * (z1 - z0 + 1) > 20000) continue;
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            var k = new Vector2Int(x, z);
                            if (!cover.TryGetValue(k, out var l)) cover[k] = l = new List<(Vector3, Vector3, Vector3, Collider)>();
                            l.Add((p, q, s, had ? col : null));
                        }
                }
            }
        }

        bool Covered(Vector3 p)
        {
            if (!cover.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x / CoverCell), Mathf.FloorToInt(p.z / CoverCell)), out var l)) return false;
            foreach (var (a, b, c, col) in l)
            {
                if (col) continue;
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-6f) continue;
                float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d, v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d, w = 1f - u - v;
                if (u < 0f || v < 0f || w < 0f) continue;
                float y = a.y * u + b.y * v + c.y * w;
                if (y > p.y - 0.03f && y < p.y + 0.7f) return true;
            }
            return false;
        }

        bool IsGrass(Collider c)
        {
            if (isGrass.TryGetValue(c, out var g)) return g;
            var r = c.GetComponent<MeshRenderer>();
            return isGrass[c] = r && r.sharedMaterial && r.sharedMaterial.mainTexture == grassTex;
        }

        static float H(float x, float z, float k) { float v = Mathf.Sin(x * 12.9898f + z * 78.233f + k * 37.719f) * 43758.5453f; return v - Mathf.Floor(v); }

        static readonly RaycastHit[] hits = new RaycastHit[8];

        /// <summary>Altta cim zemin var mi? Uzerinde duran oyuncu, at, zombi ve araclar sayilmaz (cimde delik kalmasin).</summary>
        bool Ground(float x, float z, float top, out RaycastHit h)
        {
            h = default; float best = float.MaxValue;
            int n = Physics.RaycastNonAlloc(new Vector3(x, top, z), Vector3.down, hits, top + 5f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best) continue;
                var c = hits[i].collider;
                if (!IsGrass(c) && (c is CharacterController || c.GetComponentInParent<Horse>() || c.GetComponentInParent<Zombie>() || c.GetComponentInParent<RoadVehicle>())) continue;
                best = hits[i].distance; h = hits[i];
            }
            return best < float.MaxValue && h.normal.y > 0.6f && IsGrass(h.collider) && !Covered(h.point);
        }

        Cell Make(Vector2Int k)
        {
            var list = new List<Tuft>();
            const float top = 45f;
            float x0 = k.x * Chunk, z0 = k.y * Chunk;
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    float gx = x0 + (i + 0.5f) * Tile, gz = z0 + (j + 0.5f) * Tile;
                    float x = gx + (H(gx, gz, 1f) - 0.5f) * 0.22f, z = gz + (H(gx, gz, 2f) - 0.5f) * 0.22f;
                    if (!Ground(x, z, top, out var h)) continue;
                    // demet 0.75 m genis: kenarlari yola/kaldirima tasmasin
                    float size = 1.12f; const float e = 0.36f;
                    if (!Ground(x + e, z, top, out _) || !Ground(x - e, z, top, out _) || !Ground(x, z + e, top, out _) || !Ground(x, z - e, top, out _)) size = 0.45f;
                    list.Add(new Tuft { p = h.point, rot = Quaternion.FromToRotation(Vector3.up, h.normal) * Quaternion.Euler(0, H(gx, gz, 3f) * 360f, 0), size = size * (0.88f + 0.24f * H(gx, gz, 4f)), kind = (int)(H(gx, gz, 5f) * 3.99f) });
                }
            return new Cell { tufts = list.ToArray(), made = Time.realtimeSinceStartup };
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;
        void OnDestroy()
        {
            if (meshes != null) foreach (var m in meshes) B.DestroyGenerated(m);
            B.DestroyGenerated(mat);
        }

        int budgetFrame = -1, budget;

        void Draw(ScriptableRenderContext ctx, Camera cam)
        {
            if (meshes == null || !mat || cam.cameraType == CameraType.Preview || cam.cameraType == CameraType.Reflection) return;
            Vector3 c = cam.transform.position;
            if (c.y > 60f || c.z < -400f) return;   // cok yuksekte ya da AVM icinde
            float far = Far, near = NearR;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            if (budgetFrame != Time.frameCount) { budgetFrame = Time.frameCount; budget = Application.isPlaying ? 2 : 400; }
            for (int i = 0; i < 8; i++) count[i] = 0;
            int R = Mathf.CeilToInt(far / Chunk);
            var cc = new Vector2Int(Mathf.FloorToInt(c.x / Chunk), Mathf.FloorToInt(c.z / Chunk));
            for (int ring = 0; ring <= R; ring++)   // once en yakin parcalar hazirlanir
                for (int dx = -ring; dx <= ring; dx++)
                    for (int dz = -ring; dz <= ring; dz++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) != ring) continue;
                        var k = cc + new Vector2Int(dx, dz);
                        float mx = (k.x + 0.5f) * Chunk - c.x, mz = (k.y + 0.5f) * Chunk - c.z;
                        if (mx * mx + mz * mz > (far + 4.3f) * (far + 4.3f)) continue;
                        if (!cells.TryGetValue(k, out var cell) || (Application.isPlaying && Time.realtimeSinceStartup - cell.made > 40f && budget > 1))
                        {
                            if (budget <= 0) continue;   // kare basina az isin: takilma olmasin
                            budget--; cells[k] = cell = Make(k);   // arada bir yenilenir (oyuncunun kurdugu yapilar cimi ortsun)
                        }
                        cell.used = Time.frameCount;
                        if (cell.tufts.Length == 0) continue;
                        var b = new Bounds(new Vector3(mx + c.x, cell.tufts[0].p.y, mz + c.z), new Vector3(Chunk + 1f, 6f, Chunk + 1f));
                        if (!GeometryUtility.TestPlanesAABB(planes, b)) continue;
                        foreach (var t in cell.tufts)
                        {
                            float d = (t.p - c).magnitude;
                            if (d > far) continue;
                            float s = t.size, hy = Mathf.Clamp01((far - d) / (far * 0.3f));   // sinirda yavasca kisalir
                            int kind = t.kind + (d < near ? 0 : 4);
                            if (batch[kind] == null) batch[kind] = new Matrix4x4[1000];
                            batch[kind][count[kind]++] = Matrix4x4.TRS(t.p, t.rot, new Vector3(s, Mathf.Max(0.05f, hy) * (0.8f + 0.2f * s), s));
                            if (count[kind] == 1000) Flush(kind, cam);
                        }
                    }
            for (int i = 0; i < 8; i++) if (count[i] > 0) Flush(i, cam);
            if (cells.Count > 500)
            {
                var old = new List<Vector2Int>();
                foreach (var kv in cells) if (Time.frameCount - kv.Value.used > 300) old.Add(kv.Key);
                foreach (var k in old) cells.Remove(k);
            }
        }

        void Flush(int kind, Camera cam)
        {
            var rp = new RenderParams(mat) { camera = cam, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(cam.transform.position, Vector3.one * 80f) };
            Graphics.RenderMeshInstanced(rp, meshes[kind], 0, batch[kind], count[kind]);
            count[kind] = 0;
        }
    }
}
