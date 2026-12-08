using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    public enum NodeKind : byte { Tree, Wreck }

    /// <summary>
    /// MARMARA FORUM: OUTBREAK — kaynak toplama (Asama 14).
    ///
    /// Dunyadaki agaclar (tahta) ve hurda arabalar (hurda metal, bazen civi) "kaynak noktasi"dir. Sopayla ya da
    /// yumrukla vurdukca kaynak verir; yeterince vurulunca agac devrilir / hurda tamamen sokulur, bir sure sonra
    /// yeniden belirir. Sadece Hayatta kalma modunda.
    ///
    /// Ag: dunya her bilgisayarda ayni tohumla ayni sirada uretildigi icin her noktanin numarasi herkeste aynidir.
    /// Vurusu sunucu hesaplar ve "su numarali nokta vuruldu / bitti / geri geldi" diye kisa mesaj yollar.
    /// Sonradan katilan oyuncuya bitmis noktalarin listesi gonderilir. Yeni ag nesnesi (prefab) gerekmez.
    /// </summary>
    public static class ResourceNodes
    {
        public class Node
        {
            public int id;
            public NodeKind kind;
            public Vector3 pos;      // tabani
            public float radius, height;
            public GameObject[] parts;
            /// <summary>Parcalarin asil mesh'leri (statik birlestirme sonra bunlari tek buyuk mesh'e cevirir; devrilen kopya bunlari kullanir).</summary>
            public Mesh[] meshes;
            public bool depleted;
        }

        public static readonly List<Node> All = new List<Node>();

        // sunucu durumu
        static readonly Dictionary<int, float> damage = new Dictionary<int, float>();
        static readonly Dictionary<int, double> regrowAt = new Dictionary<int, double>();
        static float tickAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); damage.Clear(); regrowAt.Clear(); }

        public static int Count(NodeKind k) { int n = 0; foreach (var x in All) if (x.kind == k && !x.depleted) n++; return n; }

        /// <summary>Dunya uretilirken cagrilir (MallGenerator).</summary>
        public static void Register(NodeKind kind, Vector3 pos, float radius, float height, params GameObject[] parts)
        {
            var meshes = new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) { var mf = parts[i] ? parts[i].GetComponent<MeshFilter>() : null; meshes[i] = mf ? mf.sharedMesh : null; }
            All.Add(new Node { id = All.Count, kind = kind, pos = pos, radius = radius, height = height, parts = parts, meshes = meshes });
        }

        /// <summary>Kac "guc" vurusta biter (sopa 1 guc, yumruk 0.5).</summary>
        public static float Toughness(NodeKind k) => k == NodeKind.Tree ? 6f : 8f;
        /// <summary>Bitince kac saniye sonra yeniden belirir (oyun durursa sure de durur).</summary>
        static double RegrowSeconds(NodeKind k) => k == NodeKind.Tree ? 600.0 : 900.0;

        /// <summary>Oyuncunun onundeki, vurus menzilindeki en yakin kaynak noktasi.</summary>
        public static Node FindTarget(Vector3 feet, Vector3 dir, float range)
        {
            Node best = null; float bestD = float.MaxValue;
            dir.y = 0; if (dir.sqrMagnitude < 1e-4f) return null; dir.Normalize();
            foreach (var n in All)
            {
                if (n.depleted) continue;
                Vector3 to = n.pos - feet;
                if (to.y > 2f || to.y < -n.height) continue;   // ustunde/altinda (cati, kopru)
                to.y = 0;
                float d = to.magnitude - n.radius;
                if (d > range || d >= bestD) continue;
                if (d > 0.3f && Vector3.Angle(dir, to) > 65f) continue;   // onunde olmali
                best = n; bestD = d;
            }
            return best;
        }

        // =================================================================== sunucu

        /// <summary>(Sunucu) Noktaya vurur; bitti mi?</summary>
        public static bool ServerHit(Node n, float power)
        {
            float d = (damage.TryGetValue(n.id, out var v) ? v : 0f) + power;
            if (d < Toughness(n.kind)) { damage[n.id] = d; Broadcast(n.id, 0); return false; }
            damage.Remove(n.id);
            regrowAt[n.id] = Time.timeAsDouble + RegrowSeconds(n.kind);
            Broadcast(n.id, 1);
            return true;
        }

        /// <summary>(Sunucu) Saniyede bir: suresi dolan noktalar geri gelir. NetGame.Update cagirir.</summary>
        public static void ServerTick()
        {
            if (regrowAt.Count == 0 || Time.time < tickAt) return;
            tickAt = Time.time + 1f;
            List<int> done = null;
            foreach (var kv in regrowAt) if (Time.timeAsDouble >= kv.Value) (done ??= new List<int>()).Add(kv.Key);
            if (done == null) return;
            foreach (int id in done) { regrowAt.Remove(id); Broadcast(id, 2); }
        }

        /// <summary>Oyundan cikinca: her sey eski haline (menu dunyasi tam olsun).</summary>
        public static void ResetAll()
        {
            damage.Clear(); regrowAt.Clear();
            foreach (var n in All) if (n.depleted) Apply(n.id, 2);
        }

        // =================================================================== ag mesajlari

        const string HitMsg = "mf_node", StateMsg = "mf_nodes";

        /// <summary>(Sunucu) Kendinde uygula ve diger herkese bildir. state: 0 vuruldu, 1 bitti, 2 geri geldi.</summary>
        static void Broadcast(int id, byte state)
        {
            Apply(id, state);
            var nm = NetGame.NM;
            if (!nm || !nm.IsServer) return;
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe(id);
            w.WriteValueSafe(state);
            foreach (var c in nm.ConnectedClientsIds)
                if (c != nm.LocalClientId) nm.CustomMessagingManager.SendNamedMessage(HitMsg, c, w, NetworkDelivery.ReliableSequenced);
        }

        /// <summary>(Sunucu) Yeni katilan oyuncuya bitmis noktalarin listesi.</summary>
        public static void SendStateTo(ulong client)
        {
            var nm = NetGame.NM;
            var ids = new List<int>();
            foreach (var n in All) if (n.depleted) ids.Add(n.id);
            using var w = new FastBufferWriter(8 + ids.Count * 4, Allocator.Temp);
            w.WriteValueSafe(ids.Count);
            foreach (int id in ids) w.WriteValueSafe(id);
            nm.CustomMessagingManager.SendNamedMessage(StateMsg, client, w, NetworkDelivery.ReliableSequenced);
        }

        /// <summary>(Istemci) Sunucunun mesajlarini dinle (katilinca bir kez).</summary>
        public static void ListenClient()
        {
            var cm = NetGame.NM.CustomMessagingManager;
            cm.RegisterNamedMessageHandler(HitMsg, (s, r) => { r.ReadValueSafe(out int id); r.ReadValueSafe(out byte st); Apply(id, st); });
            cm.RegisterNamedMessageHandler(StateMsg, (s, r) =>
            {
                r.ReadValueSafe(out int count);
                for (int i = 0; i < count; i++) { r.ReadValueSafe(out int id); if (id >= 0 && id < All.Count && !All[id].depleted) Apply(id, 3); }
            });
        }

        // =================================================================== gorunus (herkes)

        /// <summary>0 vuruldu (ses + talas), 1 bitti (agac devrilir / hurda sokulur), 2 geri geldi, 3 sessizce bitmis say (katilinca).</summary>
        static void Apply(int id, byte state)
        {
            if (id < 0 || id >= All.Count) return;
            var n = All[id];
            bool tree = n.kind == NodeKind.Tree;
            Vector3 mid = n.pos + Vector3.up * Mathf.Min(1.2f, n.height * 0.5f);
            switch (state)
            {
                case 0:
                    Sfx.At(tree ? SfxBank.WoodHit : SfxBank.MetalHit, mid, 0.9f, tree ? 0.8f : 1f, 35f);
                    Chips.Burst(mid, tree ? new Color(0.62f, 0.45f, 0.28f) : new Color(0.45f, 0.3f, 0.22f), 5);
                    break;
                case 1:
                case 3:
                    n.depleted = true;
                    if (state == 1)
                    {
                        if (tree) FallingTree.Spawn(n);
                        else { Sfx.At(SfxBank.MetalHit, mid, 1f, 0.7f, 45f); Chips.Burst(mid, new Color(0.45f, 0.3f, 0.22f), 10); }
                    }
                    foreach (var p in n.parts) if (p) p.SetActive(false);
                    break;
                case 2:
                    n.depleted = false;
                    foreach (var p in n.parts) if (p) p.SetActive(true);
                    break;
            }
        }
    }

    /// <summary>Vurulunca sacilan kucuk parcalar (talas, pas): bir saniyede yere duser ve kaybolur.</summary>
    public class Chips : MonoBehaviour
    {
        Vector3[] vel;
        Transform[] bits;
        float t;
        static Material mat;

        public static void Burst(Vector3 at, Color c, int count)
        {
            if (!Camera.main || (Camera.main.transform.position - at).sqrMagnitude > 60f * 60f) return;   // uzaktakini cizmeye gerek yok
            var go = new GameObject("Chips");
            go.transform.position = at;
            var ch = go.AddComponent<Chips>();
            ch.bits = new Transform[count]; ch.vel = new Vector3[count];
            if (!mat) mat = B.Lit(Color.white, 0.2f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", c);
            for (int i = 0; i < count; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(go.transform, false);
                b.transform.localScale = Vector3.one * Random.Range(0.05f, 0.11f);
                var r = b.GetComponent<Renderer>(); r.sharedMaterial = mat; r.SetPropertyBlock(block);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ch.bits[i] = b.transform;
                ch.vel[i] = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(1.5f, 4f), Random.Range(-2.5f, 2.5f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            for (int i = 0; i < bits.Length; i++)
            {
                vel[i] += Vector3.up * -12f * dt;
                bits[i].localPosition += vel[i] * dt;
                bits[i].Rotate(400f * dt, 300f * dt, 0);
            }
            if (t > 1f) Destroy(gameObject);
        }
    }

    /// <summary>Kesilen agac: ayni gorunuslu bir kopya tabanindan devrilir, yere carpinca biraz bekler ve batip kaybolur.</summary>
    public class FallingTree : MonoBehaviour
    {
        float t;
        Vector3 axis;

        public static void Spawn(ResourceNodes.Node n)
        {
            var root = new GameObject("FallingTree").transform;
            root.position = n.pos;
            for (int i = 0; i < n.parts.Length; i++)
            {
                var p = n.parts[i];
                if (!p || n.meshes[i] == null) continue;
                var mr = p.GetComponent<MeshRenderer>();
                if (!mr) continue;
                var c = new GameObject(p.name, typeof(MeshFilter), typeof(MeshRenderer));
                c.transform.SetParent(root, false);
                c.transform.SetPositionAndRotation(p.transform.position, p.transform.rotation);
                c.transform.localScale = p.transform.lossyScale;
                c.GetComponent<MeshFilter>().sharedMesh = n.meshes[i];
                c.GetComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
            }
            var ft = root.gameObject.AddComponent<FallingTree>();
            var cam = Camera.main;
            // kameradan uzaga dogru devrilsin (oyuncunun ustune degil)
            Vector3 away = cam ? n.pos - cam.transform.position : Vector3.forward;
            away.y = 0; if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            ft.axis = Vector3.Cross(Vector3.up, away.normalized);
            Sfx.At(SfxBank.WoodHit, n.pos + Vector3.up, 1f, 0.5f, 50f);
        }

        void Update()
        {
            t += Time.deltaTime;
            // 1.4 sn'de hizlanarak devrilir (88 derece), 3 sn yerde yatar, sonra 1 sn'de yere batar
            float fall = Mathf.Clamp01(t / 1.4f);
            float ang = 88f * fall * fall;
            transform.rotation = Quaternion.AngleAxis(ang, axis);
            if (t >= 1.4f && t - Time.deltaTime < 1.4f) Sfx.At(SfxBank.Punch, transform.position + Vector3.up, 1f, 0.5f, 50f);   // yere carpma "gum"
            if (t > 4.4f) transform.position += Vector3.down * Time.deltaTime * 2f;
            if (t > 5.4f) Destroy(gameObject);
        }
    }
}
