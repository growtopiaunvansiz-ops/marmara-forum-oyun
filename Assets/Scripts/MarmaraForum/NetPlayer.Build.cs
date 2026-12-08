using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarmaraForum
{
    /// <summary>
    /// Insa modu (Asama 8). B ile acilir/kapanir. Onunde yari saydam bir "hayalet" parca gorunur:
    /// yesil = konabilir, kirmizi = konamaz (nedeni ekranda yazar).
    ///   1-5 / tekerlek: parca sec (Duvar, Kapı, Barikat, Platform, Rampa)   •   R: 90 derece dondur
    ///   Sol tik: insa et (tahta + civi harcar)   •   Sag tik: baktigin parcayi sok (malzemenin yarisi geri gelir)
    /// Insa modu disinda E: baktigin kapiyi ac/kapat.
    /// Oyuncu sadece istek gonderir; sunucu yeri, malzemeyi ve mesafeyi kendisi kontrol edip parcayi dogurur.
    /// </summary>
    public partial class NetPlayer
    {
        public bool Building { get; private set; }
        public PieceId BuildPiece { get; private set; } = PieceId.Wall;
        /// <summary>Hayalet parca su an konabilir mi, konamiyorsa neden (arayuz gosterir).</summary>
        public bool GhostValid { get; private set; }
        public string GhostReason { get; private set; } = "";
        /// <summary>Bakilan yapi (insa modunda sokme icin, disarida kapi icin).</summary>
        public Structure LookStructure { get; private set; }

        int buildRot;
        float nextBuild;
        GameObject ghost;
        PieceId ghostPiece;
        Vector3 ghostPos;
        static Material ghostOk, ghostBad;

        public int ItemCount(ItemId id) => CountOf(id);

        void SetBuilding(bool on)
        {
            if (Building == on) return;
            Building = on;
            if (!on) DestroyGhost();
            else ShowToast("İnşa modu: 1-5 parça seç, R döndür, sol tık kur, sağ tık sök, B çık");
        }

        void DestroyGhost()
        {
            if (ghost) Destroy(ghost);
            ghost = null; ghostPiece = PieceId.None;
        }

        void BuildDespawn() => DestroyGhost();

        /// <summary>InventoryInput'tan cagrilir; insa modundayken true doner (diger tuslar islenmez).</summary>
        bool BuildInput(PlayerController pc, Keyboard kb, Mouse ms, Vector3 fwd)
        {
            if (kb.bKey.wasPressedThisFrame) SetBuilding(!Building);
#if UNITY_EDITOR
            if (kb.f9Key.wasPressedThisFrame) DebugMaterialsRpc();   // TEST KISAYOLU (sadece editorde): 20 tahta + 50 civi + 10 metal
            if (kb.f6Key.wasPressedThisFrame) DebugBossRpc();        // TEST KISAYOLU (sadece editorde): Kasap'i 12 m onune getir (F7 = aksama atla, F8 = aclik testi)
#endif
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            LookStructure = Structure.FindLooked(eye, fwd, Building ? 5f : 3f);
            if (!Building) return false;

            // parca secimi
            var pieces = BuildDB.Pieces;
            int cur = System.Array.FindIndex(pieces, p => p.id == BuildPiece);
            for (int i = 0; i < pieces.Length && i < 9; i++)
                if (kb[Key.Digit1 + i].wasPressedThisFrame) cur = i;
            if (ms != null && !pc.ThirdPerson)   // ucuncu sahista tekerlek kamerayi yakinlastirir
            {
                float wheel = ms.scroll.ReadValue().y;
                if (wheel > 0.1f) cur = (cur + pieces.Length - 1) % pieces.Length;
                else if (wheel < -0.1f) cur = (cur + 1) % pieces.Length;
            }
            BuildPiece = pieces[Mathf.Clamp(cur, 0, pieces.Length - 1)].id;
            if (kb.rKey.wasPressedThisFrame) buildRot = (buildRot + 1) & 3;

            // hayaleti nisan noktasina yerlestir
            var def = BuildDB.Get(BuildPiece);
            Vector3 aim = Physics.Raycast(eye, fwd, out var hit, BuildRules.Reach, ~(1 << BuildRules.GhostLayer), QueryTriggerInteraction.Ignore)
                ? hit.point - fwd * 0.05f : eye + fwd * 5f;
            var rot = BuildRules.Rotation(buildRot);
            bool grounded = BuildRules.Snap(aim, out ghostPos);
            string why = null;
            GhostValid = grounded ? BuildRules.Check(def, ghostPos, rot, this, out why) : false;
            GhostReason = grounded ? why ?? "" : "Düz bir zemine nişan al";
            UpdateGhost(def, ghostPos, rot, grounded);

            if (!pc.Locked || ms == null || Time.time - lockedSince < 0.15f) return true;
            if (ms.leftButton.wasPressedThisFrame && Time.time >= nextBuild)
            {
                nextBuild = Time.time + 0.25f;
                if (GhostValid) BuildRpc((byte)BuildPiece, ghostPos, (byte)buildRot);
                else ShowToast(GhostReason);
            }
            if (ms.rightButton.wasPressedThisFrame && LookStructure) DismantleRpc(LookStructure.NetworkObjectId);
            return true;
        }

        void UpdateGhost(PieceDef def, Vector3 pos, Quaternion rot, bool visible)
        {
            if (!ghostOk) ghostOk = B.Glass(new Color(0.3f, 1f, 0.4f), 0.35f, 0.2f);
            if (!ghostBad) ghostBad = B.Glass(new Color(1f, 0.25f, 0.2f), 0.35f, 0.2f);
            if (ghostPiece != def.id)
            {
                DestroyGhost();
                ghost = new GameObject("BuildGhost");
                StructureModel.Build(def.id, ghost.transform, ghostOk, out _);
                ghostPiece = def.id;
            }
            ghost.SetActive(visible);
            ghost.transform.SetPositionAndRotation(pos + Vector3.up * 0.01f, rot);
            var m = GhostValid ? ghostOk : ghostBad;
            foreach (var r in ghost.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial != m) { r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        // =================================================================== sunucu

        [Rpc(SendTo.Server)]
        void BuildRpc(byte piece, Vector3 hint, byte rotSteps)
        {
            if (IsDead) return;
            var def = BuildDB.Get((PieceId)piece);
            if (def == null) return;
            // zemini ve izgarayi sunucu kendisi bulur; oyuncunun gonderdigi nokta sadece ipucu
            if (!BuildRules.Snap(hint, out var pos)) { ToastRpc("Düz bir zemine nişan al"); return; }
            var rot = BuildRules.Rotation(rotSteps);
            if (!BuildRules.Check(def, pos, rot, this, out var why)) { ToastRpc(why); return; }
            BuildCost(def, out int wood, out int nails);   // Insa yetenegi indirimi; Gezintide 0
            if (CountOf(ItemId.Wood) < wood || CountOf(ItemId.Nails) < nails) { ToastRpc("Malzeme yetmiyor"); return; }
            ServerTake(ItemId.Wood, wood); ServerTake(ItemId.Nails, nails);
            Structure.ServerSpawn(def.id, pos, rot);
            ServerAddXp(Skill.Building, 15f);
        }

        [Rpc(SendTo.Server)]
        void DismantleRpc(ulong id)
        {
            if (IsDead || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no)) return;
            var s = no.GetComponent<Structure>();
            if (!s || Vector3.Distance(s.transform.position, transform.position) > 6f) return;
            var def = s.Def;
            // hasarli parcadan daha az malzeme cikar: yarisi x kalan can orani
            float k = def != null && def.hp > 0 ? 0.5f * s.Hp / def.hp : 0f;
            if (!Outbreak.Enabled) k = 0f;   // Gezinti: insa ucretsiz, sokunce malzeme cikmaz
            int wood = def != null ? Mathf.FloorToInt(def.wood * k) : 0, nails = def != null ? Mathf.FloorToInt(def.nails * k) : 0;
            no.Despawn(true);
            GiveOrDrop(new ItemStack(ItemId.Wood, wood));
            GiveOrDrop(new ItemStack(ItemId.Nails, nails));
            ToastRpc(Outbreak.Enabled ? $"{def?.name} söküldü (+{wood} tahta, +{nails} çivi)" : $"{def?.name} söküldü");
        }

        void GiveOrDrop(ItemStack s)
        {
            if (s.IsEmpty) return;
            int left = ServerAdd(s);
            if (left > 0 && LootDirector.Instance) LootDirector.Instance.Spawn(transform.position + transform.forward * 0.9f, false, -1, new ItemStack(s.Item, left));
        }

        [Rpc(SendTo.Server)]
        void DebugMaterialsRpc()
        {
            if (!Application.isEditor) return;   // gercek oyunda calismaz
            GiveOrDrop(new ItemStack(ItemId.Wood, 20));
            GiveOrDrop(new ItemStack(ItemId.Nails, 50));
            GiveOrDrop(new ItemStack(ItemId.Metal, 10));
            ToastRpc("Test: +20 tahta, +50 çivi, +10 metal");
        }

        [Rpc(SendTo.Server)]
        void DebugBossRpc()
        {
            if (!Application.isEditor) return;   // gercek oyunda calismaz
            if (!Bosses.ServerDebugSpawn(ZombieDirector.Prefab, transform.position + transform.forward * 12f, NetPlayer.All)) ToastRpc("Test: boss doğurulamadı");
        }

        [Rpc(SendTo.Server)]
        void DoorRpc(ulong id)
        {
            if (IsDead || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no)) return;
            var s = no.GetComponent<Structure>();
            if (s && s.IsDoor && Vector3.Distance(s.transform.position, transform.position) < 4f) s.ServerToggleDoor();
        }
    }
}
