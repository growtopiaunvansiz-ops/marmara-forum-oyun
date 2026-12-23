using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MarmaraForum
{
    /// <summary>
    /// Zombilerin yol bulmasi icin "yurunebilir alan" haritasi (NavMesh).
    ///
    /// Normalde NavMesh editorde "bake" edilir; bu projede dunya oyun acilinca koddan uretildigi icin NavMesh de
    /// oyun icinde, dunyanin carpisma kutularindan (collider) cikarilir. Sadece SUNUCU (host) cikarir, cunku zombileri
    /// sadece sunucu yurutur; diger oyuncular zombi konumunu agdan alir.
    ///
    /// Arka planda (async) calisir: oyun donmaz, birkac saniye surer. Bitince <see cref="Ready"/> true olur.
    /// Unity'nin yerlesik AI modulunu kullanir (ek paket gerekmez).
    /// </summary>
    public class WorldNavMesh : MonoBehaviour
    {
        public static bool Ready { get; private set; }
        static WorldNavMesh instance;

        // Dis dunya (AVM cevresi, cadde, park) ve AVM ici (z = -2500'de) iki ayri bolge
        static readonly Bounds[] Regions =
        {
            new Bounds(new Vector3(180f, 10f, 85f), new Vector3(800f, 60f, 1230f)),   // x -220..580, z -530..700 (Ismail Erez Blv. yukarisi, Fikret Yuzatli Cd. ve ucundaki kavsak dahil)
            new Bounds(new Vector3(0f, 14f, -2500f), new Vector3(210f, 44f, 160f)),
        };

        readonly List<NavMeshDataInstance> instances = new List<NavMeshDataInstance>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Ready = false; instance = null; }

        /// <summary>Sunucu baslayinca cagrilir. Birden cok cagri zararsiz.</summary>
        public static void BuildIfNeeded()
        {
            if (instance) return;
            var go = new GameObject("WorldNavMesh");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<WorldNavMesh>();
        }

        IEnumerator Start()
        {
            var world = FindFirstObjectByType<MallGenerator>();
            if (!world) { Debug.LogError("WorldNavMesh: dunya (MallGenerator) bulunamadi."); yield break; }

            float t0 = Time.realtimeSinceStartup;
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.4f;     // zombi omuz genisligi
            settings.agentHeight = 1.8f;
            settings.agentClimb = 0.4f;      // kaldirim, basamak
            settings.agentSlope = 45f;       // rampa, yuruyen merdiven
            settings.overrideVoxelSize = true; settings.voxelSize = 0.2f;   // 20 cm hassasiyet: hizli ve yeterli
            settings.overrideTileSize = true; settings.tileSize = 128;

            // dunyanin tum fiziksel carpisma kutulari; oyuncunun kendi CharacterController'i haric
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(world.transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component is CharacterController || (s.component is Collider c && c.isTrigger));

            foreach (var region in Regions)
            {
                var data = new NavMeshData(settings.agentTypeID);
                instances.Add(NavMesh.AddNavMeshData(data));
                var op = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, region);
                while (!op.isDone) yield return null;
            }

            Ready = true;
            Debug.Log($"Marmara Forum: NavMesh hazir ({sources.Count} kaynak, {Time.realtimeSinceStartup - t0:0.0} sn).");
        }

        void OnDestroy()
        {
            foreach (var i in instances) i.Remove();
            instances.Clear();
            Ready = false;
        }
    }
}
