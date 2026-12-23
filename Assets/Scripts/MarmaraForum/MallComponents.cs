using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MarmaraForum
{
    // ------------------------------------------------------------------ first person player

    [RequireComponent(typeof(CharacterController))]
    public partial class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance;
        public static bool InMenu;
        float menuT;
        /// <summary>Karakter secme sayfasi acik: fareyle karakter dondurulup yakinlastirilabilir.</summary>
        public static bool MenuInspect;
        /// <summary>Inceleme kamerasinin hedef acisi/uzakligi (menu butonlari da degistirir).</summary>
        public static float InspYaw, InspPitch = 6f, InspDist = 3.4f;
        float curYaw, curPitch = 6f, curDist = 3.4f;
        bool dragging;
        public float crouchSpeed = 2f, walkSpeed = 4.5f, runSpeed = 9f, jumpSpeed = 5.5f, gravity = -20f, mouseSensitivity = 0.1f;
        public Vector3 spawnPos;
        public float spawnYaw;

        CharacterController cc;
        Transform cam;
        Camera camComp;
        float pitch, yaw, verticalVel, bobT;
        public bool Locked => BotInput.Active || Cursor.lockState == CursorLockMode.Locked;   // bot penceresi: imlec kilidi gerekmez
        public bool ThirdPerson { get; private set; } = false;
        /// <summary>C basili: kamera karakterin onune gecip yuzune bakar (arkaya bakma / ozcekim).</summary>
        public bool LookingBack { get; private set; }
        /// <summary>Ctrl basili: egilmis (alcak boy, yavas, sessiz). Ustte engel varsa birakinca da kalkamaz.</summary>
        public bool Crouching { get; private set; }
        float crouchT;   // 0 ayakta .. 1 egilmis (kamera yumusak iner/kalkar)
        const float StandH = 1.8f, CrouchH = 1.15f;
        /// <summary>Envanter gibi bir ekran acik: imlec serbest, tiklama imleci kilitlemez, hareket yok.</summary>
        public static bool UIOpen;
        /// <summary>Oyun ici ESC menusu acik (oyun cok oyunculu oldugu icin dunya durmaz; sadece kontrol birakilir).</summary>
        public static bool Paused;

        /// <summary>Play her basladiginda (Unity'de alan yeniden yuklenmeden) onceki oyundan kalan durumlari sifirla:
        /// yoksa duraklatilmis cikilan oyun yeni oyunda da duraklatilmis basliyordu (ESC'ye basmak gerekiyordu).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPlayerStatics()
        {
            Paused = false; InMenu = false; MenuInspect = false; UIOpen = false; EscUsedFrame = -1;
            InspYaw = 0f; InspPitch = 6f; InspDist = 3.4f;
            Instance = null;
            // proje ayarinda zaman hizi 0 kaydedilmisti (duraklatilmis cikilan bir oyundan): her sey donuk basliyordu
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
        /// <summary>ESC'yi bu karede baska bir ekran (envanter) kullandi: menu acilmasin.</summary>
        public static int EscUsedFrame = -1;
        public float Pitch => pitch;
        float camDist = 3.2f;
        /// <summary>Oldu (NetPlayer can sistemi ayarlar): hareket yok, kamera yere yatar.</summary>
        public bool Dead;
        float deadT;

        void Awake()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
            cc.slopeLimit = 50f; cc.stepOffset = 0.35f; cc.skinWidth = 0.04f;
            cam = GetComponentInChildren<Camera>().transform;
        }

        int lookSkip;
        bool wasLocked;

        void Start()
        {
            // the editor can keep the cursor locked from the previous play session: start unlocked
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            Respawn();
        }

        /// <summary>Otobusun icindeysek otobus bu karede ne kadar gittiyse/dondiyse biz de o kadar gideriz (93T'ye binmek).</summary>
        void SetCrouch(bool on)
        {
            Crouching = on;
            float h = on ? CrouchH : StandH;
            if (!Mathf.Approximately(cc.height, h)) { cc.height = h; cc.center = new Vector3(0, h / 2f, 0); }
        }

        /// <summary>Kafamizin ustunde ayaga kalkacak kadar bos yer var mi? (masa, raf, otobus tavani...)</summary>
        bool CanStand()
        {
            Vector3 top = transform.position + Vector3.up * (CrouchH - cc.radius);
            return !Physics.SphereCast(top, cc.radius * 0.9f, Vector3.up, out _, StandH - CrouchH + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        }

        void RideBus()
        {
            foreach (var b in RouteBus.Buses)
                if (b && b.Carry(transform.position, out var p, out float dy))
                {
                    if ((p - transform.position).sqrMagnitude < 1e-8f && Mathf.Abs(dy) < 1e-4f) return;
                    cc.enabled = false;
                    transform.position = p;
                    yaw += dy;
                    transform.rotation = Quaternion.Euler(0, yaw, 0);
                    cc.enabled = true;
                    return;
                }
        }

        /// <summary>Moves the player instantly (used by the mall doors).</summary>
        public void Teleport(Vector3 pos, float yawDeg)
        {
            cc.enabled = false;
            transform.position = pos;
            yaw = yawDeg; verticalVel = 0;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cc.enabled = true;
        }

        public void Respawn()
        {
            // once araçtan / attan in: yoksa bir sonraki karede "menude araba surulmez" kurali oyuncuyu arabanin yanina indirir
            if (DrivenCar) ExitCar();
            if (RiddenHorse) DismountHorse();
            if (DrivenTruck) ExitTruck();
            Sitting = false;
            cc.enabled = false;
            transform.position = spawnPos;
            yaw = spawnYaw; pitch = 0;
            verticalVel = 0;
            SetCrouch(false); crouchT = 0f;
            cc.enabled = true;
        }

        void Update()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            if (kb == null) return;
            float dt = Time.deltaTime;
            if (camComp || (camComp = cam.GetComponent<Camera>())) camComp.fieldOfView = GameSettings.Fov;   // menu > AYARLAR > Gorus alani
            RideBus();

            if (InMenu && DrivenCar) ExitCar();   // ana menuye donuldu: arabadan in
            if (InMenu && RiddenHorse) DismountHorse();
            if (InMenu && DrivenTruck) ExitTruck();
            if (InMenu || Dead) StandUp();
            if (InMenu)
            {
                // menu: keep the character standing and frame it from the front, slightly off-centre to the right
                verticalVel = cc.isGrounded ? -1f : verticalVel + gravity * dt;
                cc.Move(Vector3.up * verticalVel * Mathf.Min(dt, 0.05f));
                transform.rotation = Quaternion.Euler(0, yaw, 0);
                // ana menu: canli sehir turu (PlayerController.MenuCam.cs); karakter sadece KARAKTER SEC sayfasinda
                if (!MenuInspect && MenuCinematic(dt)) { dragging = false; wasLocked = false; return; }
                shotT = ShotLen;   // menuye donunce yeni cekimle baslasin
                // inceleme (karakter secme sayfasi): sag tarafta surukle = dondur, tekerlek = yakinlastir
                if (MenuInspect && ms != null)
                {
                    bool overUI = UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                    if (ms.leftButton.wasPressedThisFrame) dragging = !overUI;
                    if (!ms.leftButton.isPressed) dragging = false;
                    if (dragging)
                    {
                        Vector2 d = ms.delta.ReadValue();
                        InspYaw += d.x * 0.35f;
                        InspPitch = Mathf.Clamp(InspPitch - d.y * 0.2f, -15f, 45f);
                    }
                    float wheel = ms.scroll.ReadValue().y;
                    if (!overUI && Mathf.Abs(wheel) > 0.01f)
                        InspDist = Mathf.Clamp(InspDist * (wheel > 0 ? 0.85f : 1f / 0.85f), 0.55f, 4.5f);
                }
                else { dragging = false; InspYaw = 0f; InspPitch = 6f; InspDist = 3.4f; menuT += dt; }   // menude yavas salinim

                float k = 1f - Mathf.Exp(-10f * dt);   // yumusak gecis
                curYaw = Mathf.Lerp(curYaw, InspYaw, k); curPitch = Mathf.Lerp(curPitch, InspPitch, k); curDist = Mathf.Lerp(curDist, InspDist, k);
                float orbit = Mathf.Sin(menuT * 0.35f) * 18f;
                var look = Quaternion.Euler(curPitch, yaw + 180f + orbit + curYaw, 0);
                // yaklastikca odak gogusten yuze cikar; karakter sag bolmede kalsin diye kaydirma mesafeyle kuculur
                float zoom = Mathf.InverseLerp(3.4f, 0.7f, curDist);
                Vector3 target = transform.position + Vector3.up * Mathf.Lerp(1.05f, 1.62f, zoom);
                cam.position = target - look * Vector3.forward * curDist - look * Vector3.right * (0.9f * curDist / 3.4f);
                cam.rotation = look;
                wasLocked = false;
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame && !UIOpen && EscUsedFrame != Time.frameCount) MainMenu.TogglePause();

            if (Dead && DrivenCar) ExitCar();   // arabada oldu: araba oldugu yerde kalir
            if (Dead && RiddenHorse) DismountHorse();
            if (Dead && DrivenTruck) ExitTruck();
            if (Dead)
            {
                // olu: yere yigil, kamera yan yatarak asagi iner; yeniden dogana kadar kontrol yok
                deadT = Mathf.Min(deadT + dt, 1f);
                verticalVel = cc.isGrounded ? -1f : verticalVel + gravity * dt;
                cc.Move(Vector3.up * verticalVel * Mathf.Min(dt, 0.05f));
                float e = 1f - (1f - deadT) * (1f - deadT);
                cam.localPosition = new Vector3(0, Mathf.Lerp(1.65f, 0.25f, e), 0);
                cam.localRotation = Quaternion.Euler(Mathf.Lerp(pitch, -10f, e), 0, Mathf.Lerp(0, 75f, e));
                return;
            }
            deadT = 0f;

            if (!Locked)
            {
                if (!UIOpen && !Paused && ms != null && ms.leftButton.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            }

            if (Locked && !wasLocked) lookSkip = 3; // ignore the jump of the cursor when the lock engages
            wasLocked = Locked;
            if (DrivenCar) { DriveUpdate(kb, ms, dt); return; }   // araba suruyor (PlayerController.Drive.cs)
            if (RiddenHorse) { RideUpdate(kb, ms, dt); return; }
            if (Sitting) { SitUpdate(kb, ms, dt); return; }   // bankta oturuyor (PlayerController.Sit.cs)
            if (DrivenTruck) { TruckUpdate(kb, ms, dt); return; }   // tir suruyor (PlayerController.Truck.cs)   // ata biniyor (PlayerController.Ride.cs)
            if (BotInput.Active)
            {
                // test botu: bakis yonunu BotDriver belirler
                yaw += BotInput.YawDelta * dt;
                pitch = Mathf.MoveTowards(pitch, BotInput.Pitch, dt * 30f);
            }
            else if (Locked && ms != null && lookSkip-- <= 0)
            {
                Vector2 raw = Vector2.ClampMagnitude(ms.delta.ReadValue(), 200f);
                Vector2 d = raw * GameSettings.MouseSens;   // menu > AYARLAR > Fare hassasiyeti
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            Vector2 mv = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1;
            bool running = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if (!Locked) mv = Vector2.zero;
            if (BotInput.Active) { mv = BotInput.Move; running = BotInput.Run; }

            // egilme: Ctrl basili tutulur; birakinca ustte yer varsa kalkar
            bool wantCrouch = Locked && !UIOpen && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed || (BotInput.Active && BotInput.Crouch));
            if (wantCrouch) { if (!Crouching) SetCrouch(true); }
            else if (Crouching && CanStand()) SetCrouch(false);
            crouchT = Mathf.MoveTowards(crouchT, Crouching ? 1f : 0f, dt * 7f);

            Vector3 move = (transform.forward * mv.y + transform.right * mv.x);
            if (move.sqrMagnitude > 1) move.Normalize();
            move *= Crouching ? crouchSpeed : running ? runSpeed * (NetPlayer.Local ? NetPlayer.Local.RunMultiplier : 1f) : walkSpeed;   // Kosu yetenegi

            if (cc.isGrounded)
            {
                if (verticalVel < 0) verticalVel = -6f;
                if ((kb.spaceKey.wasPressedThisFrame || BotInput.TakeJump()) && !Crouching) verticalVel = jumpSpeed;
            }
            verticalVel += gravity * dt;

            Vector3 push = Escalator.GetPush(transform.position);
            cc.Move((move + push + Vector3.up * verticalVel) * Mathf.Min(dt, 0.05f));

            // R artik sarjor degistirme (Asama 6); "girise don" isinlanmasi hayatta kalma oyununda hile olacagi icin kaldirildi
            if (kb.vKey.wasPressedThisFrame) ThirdPerson = !ThirdPerson;
            if (transform.position.y < -20) Respawn();

            // head bob
            float sp = new Vector2(move.x, move.z).magnitude;
            if (cc.isGrounded && sp > 0.1f) bobT += dt * sp * 1.8f; else bobT = Mathf.Lerp(bobT, Mathf.Round(bobT / Mathf.PI) * Mathf.PI, dt * 5);
            if (!ThirdPerson)
            {
                cam.localPosition = new Vector3(0, Mathf.Lerp(1.65f, 1.1f, crouchT) + Mathf.Sin(bobT * 2) * 0.035f, 0);
                cam.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            else
            {
                // over-the-shoulder orbit camera, pulled in when a wall is behind the character
                if (ms != null) camDist = Mathf.Clamp(camDist - ms.scroll.ReadValue().y * 0.003f, 1.6f, 7f);
                var rot = Quaternion.Euler(pitch, yaw, 0);
                Vector3 pivot = transform.position + Vector3.up * Mathf.Lerp(1.6f, 1.1f, crouchT);
                Vector3 dir = rot * new Vector3(0.35f, 0, -1f).normalized;
                float d = camDist;
                if (Physics.SphereCast(pivot, 0.2f, dir, out var hit, camDist, ~0, QueryTriggerInteraction.Ignore))
                    d = Mathf.Max(0.5f, hit.distance - 0.05f);
                cam.position = pivot + dir * d;
                cam.rotation = rot;
            }

            // C basili tutulunca: kamera karakterin onunde, yuzune bakar (1. ve 3. sahista calisir)
            LookingBack = Locked && kb.cKey.isPressed;
            if (LookingBack)
            {
                Vector3 face = transform.position + Vector3.up * Mathf.Lerp(1.62f, 1.18f, crouchT);
                Vector3 fwd = Quaternion.Euler(Mathf.Clamp(-pitch * 0.3f, -20f, 20f), yaw, 0) * Vector3.forward;
                float d = 1.6f;
                if (Physics.SphereCast(face, 0.15f, fwd, out var hit, d, ~0, QueryTriggerInteraction.Ignore))
                    d = Mathf.Max(0.45f, hit.distance - 0.05f);
                cam.position = face + fwd * d + Vector3.up * 0.05f;
                cam.rotation = Quaternion.LookRotation(face - cam.position);
            }
        }
    }

    // ------------------------------------------------------------------ escalator

    public class Escalator : MonoBehaviour
    {
        static readonly List<Escalator> all = new List<Escalator>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
        public float x0, x1, zLow, zHigh, rise = 6f, speed = 1.3f, y0;
        public bool goesUp = true, alongX;   // alongX: travels along x (x0/x1 are then the lateral z range)
        public Material stepMat;
        float offset;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static Vector3 GetPush(Vector3 feet)
        {
            foreach (var e in all)
            {
                float ax = e.alongX ? feet.x : feet.z, lat = e.alongX ? feet.z : feet.x;
                float zMin = Mathf.Min(e.zLow, e.zHigh), zMax = Mathf.Max(e.zLow, e.zHigh);
                if (lat < e.x0 || lat > e.x1 || ax < zMin || ax > zMax) continue;
                float t = Mathf.Clamp01((ax - e.zLow) / (e.zHigh - e.zLow));
                if (Mathf.Abs(feet.y - (e.y0 + t * e.rise)) > 0.8f) continue;
                float dir = Mathf.Sign(e.zHigh - e.zLow) * (e.goesUp ? 1 : -1);
                return e.alongX ? new Vector3(dir * e.speed, 0, 0) : new Vector3(0, 0, dir * e.speed);
            }
            return Vector3.zero;
        }

        void Update()
        {
            if (!stepMat) return;
            offset += Time.deltaTime * speed * 2.2f * (goesUp ? -1 : 1);
            stepMat.SetTextureOffset("_BaseMap", new Vector2(0, offset));
        }
    }

    // ------------------------------------------------------------------ doors between the street and the mall interior

    /// <summary>When the player walks into `area`, fades the screen and moves them to `target`.</summary>
    public class MallPortal : MonoBehaviour
    {
        public Bounds area;
        public Vector3 target;
        public float targetYaw;
        static Image fade;
        static float busyUntil;

        void Update()
        {
            var p = PlayerController.Instance;
            if (!p || Time.time < busyUntil) return;
            if (area.Contains(p.transform.position + Vector3.up * 0.5f)) StartCoroutine(Go(p));
        }

        System.Collections.IEnumerator Go(PlayerController p)
        {
            busyUntil = Time.time + 1.2f;
            if (!fade)
            {
                var go = new GameObject("Fade", typeof(Canvas), typeof(Image));
                var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true; cv.sortingOrder = 500;
                fade = go.GetComponent<Image>(); fade.raycastTarget = false;
            }
            for (float t = 0; t < 1f; t += Time.deltaTime * 5f) { fade.color = new Color(0, 0, 0, t); yield return null; }
            fade.color = Color.black;
            p.Teleport(target, targetYaw);
            yield return null;
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 3f) { fade.color = new Color(0, 0, 0, t); yield return null; }
            fade.color = new Color(0, 0, 0, 0);
        }
    }

    // ------------------------------------------------------------------ automatic sliding doors

    public class SlidingDoor : MonoBehaviour
    {
        public Transform left, right;
        public Vector3 leftClosed, rightClosed, openOffset = new Vector3(3.8f, 0, 0);
        public float triggerDist = 7f;
        float k;

        void Update()
        {
            var p = PlayerController.Instance;
            bool near = p && Vector3.Distance(p.transform.position, transform.position) < triggerDist;
            k = Mathf.MoveTowards(k, near ? 1 : 0, Time.deltaTime * 1.8f);
            float e = k * k * (3 - 2 * k);
            left.localPosition = leftClosed - openOffset * e;
            right.localPosition = rightClosed + openOffset * e;
        }
    }

    // ------------------------------------------------------------------ texture scrolling (screens)

    public class TexScroll : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.15f, 0);
        Material m; Vector2 off;
        void Start() { m = GetComponent<Renderer>().material; }
        void Update() { off += speed * Time.deltaTime; m.SetTextureOffset("_BaseMap", off); }
    }

    public class Pulse : MonoBehaviour
    {
        public float amount = 0.15f, freq = 3f;
        Vector3 baseScale; float phase;
        void Start() { baseScale = transform.localScale; phase = Random.value * 10; }
        void Update()
        {
            float k = 1 + Mathf.Sin(Time.time * freq + phase) * amount;
            transform.localScale = new Vector3(baseScale.x, baseScale.y * k, baseScale.z);
        }
    }

    // ------------------------------------------------------------------ waving flag

    public class FlagWave : MonoBehaviour
    {
        Mesh mesh; Vector3[] basePos, pos; float phase;
        void Start()
        {
            mesh = GetComponent<MeshFilter>().mesh;
            basePos = mesh.vertices; pos = new Vector3[basePos.Length];
            phase = Random.value * 6;
        }
        void Update()
        {
            float t = Time.time * 4 + phase;
            for (int i = 0; i < basePos.Length; i++)
            {
                var b = basePos[i];
                float k = b.x; // 0 at pole
                pos[i] = new Vector3(b.x, b.y + Mathf.Sin(t * 0.7f + b.x) * 0.04f * k, Mathf.Sin(t + b.x * 2.2f) * 0.13f * k);
            }
            mesh.vertices = pos;
            mesh.RecalculateNormals();
        }

        public static Mesh MakeGrid(float w, float h, int sx, int sy)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= sy; y++)
                for (int x = 0; x <= sx; x++)
                {
                    v.Add(new Vector3(w * x / sx, h * y / sy - h / 2, 0));
                    uv.Add(new Vector2(x / (float)sx, y / (float)sy));
                }
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                {
                    int a = y * (sx + 1) + x, b = a + 1, c = a + sx + 1, d = c + 1;
                    t.Add(a); t.Add(c); t.Add(b);
                    t.Add(b); t.Add(c); t.Add(d);
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals();
            return m;
        }
    }

    // ------------------------------------------------------------------ shoppers

    public partial class NPCWalker : MonoBehaviour
    {
        public Rect area;      // x,z area to wander in
        public float y;
        public Transform legL, legR, armL, armR;

        // Cok oyunculu: her yaya, olusturulma sirasindan gelen sabit bir tohumla ve ortak ag saatiyle (NetGame.Clock)
        // yurur. Boylece her bilgisayar ayni yayayi ayni anda ayni yerde gorur, aga hic veri gitmez.
        static int counter;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCounter() => counter = 0;

        int seed;
        System.Random r;
        Vector3 home, from, to;
        float speed;
        double segStart, moveDur, segEnd;

        void Awake() { seed = 7919 + counter++; }

        void Start()
        {
            home = transform.position;
            Restart();
            SetupModel();   // gercek yaya modeli varsa kutu govdenin yerine (People.cs)
            lastPos = transform.position;
        }

        /// <summary>Rotayi saat 0'dan bastan kurar (oyuna katilinca saat geri gidebilir).</summary>
        void Restart()
        {
            r = new System.Random(seed);
            speed = 0.9f + 0.6f * (float)r.NextDouble();
            to = home; segEnd = 0;
            NextSegment();
        }

        void NextSegment()
        {
            from = to;
            to = new Vector3(Mathf.Lerp(area.xMin, area.xMax, (float)r.NextDouble()), y, Mathf.Lerp(area.yMin, area.yMax, (float)r.NextDouble()));
            segStart = segEnd;
            moveDur = Vector3.Distance(from, to) / speed;
            double wait = r.NextDouble() < 0.4 ? 1.0 + 3.0 * r.NextDouble() : 0.0;
            segEnd = segStart + moveDur + wait;
        }

        void Update()
        {
            double now = NetGame.Clock;
            // r == null: oyun acikken kod yeniden derlendi (Unity bu alani koruyamaz) -> rotayi yeniden kur
            if (r == null || now < segStart) Restart();
            for (int guard = 0; now >= segEnd && guard < 200000; guard++) NextSegment();

            double into = now - segStart;
            bool waiting = into >= moveDur;   // hedefte bekliyor
            Vector3 calm = waiting ? to : Vector3.Lerp(from, to, (float)(into / moveDur));
            float dt = Time.deltaTime;
            if (Brain(calm, dt)) { Animate(dt); return; }   // kavga / kacma / yerde (People.cs)

            transform.position = calm;
            if (HitByVehicle(calm)) { Animate(dt); return; }   // arac carpti (People.cs)
            Vector3 d = to - from; d.y = 0;
            if (!waiting && d.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), dt * 6);
            if (model) Animate(dt);
            else Swing(waiting ? 0f : Mathf.Sin((float)(into * speed * 5.5)) * 28f);
        }

        void Swing(float a)
        {
            if (legL) legL.localRotation = Quaternion.Euler(a, 0, 0);
            if (legR) legR.localRotation = Quaternion.Euler(-a, 0, 0);
            if (armL) armL.localRotation = Quaternion.Euler(-a * 0.7f, 0, 0);
            if (armR) armR.localRotation = Quaternion.Euler(a * 0.7f, 0, 0);
        }
    }

    // ------------------------------------------------------------------ cars on the ring road

    public class CarDriver : MonoBehaviour
    {
        public float L, r, s, maxSpeed = 9f, dir = 1;
        float speed;
        Transform[] wheels;

        void Start()
        {
            speed = maxSpeed;
            var list = new List<Transform>();
            foreach (Transform c in transform) if (c.name == "Wheel") list.Add(c);
            wheels = list.ToArray();
        }

        void Update()
        {
            B.StadiumAt(L, r, s, out var p, out var d);
            Vector3 fwd = new Vector3(d.x, 0, d.y) * dir;
            float target = maxSpeed;
            var pl = PlayerController.Instance;
            if (pl)
            {
                Vector3 rel = pl.transform.position - transform.position; rel.y = 0;
                if (rel.magnitude < 9f && Vector3.Dot(rel.normalized, fwd) > 0.6f) target = 0;
            }
            speed = Mathf.MoveTowards(speed, target, Time.deltaTime * (target < speed ? 14f : 4f));
            s += speed * dir * Time.deltaTime;
            B.StadiumAt(L, r, s, out p, out d);
            transform.position = new Vector3(p.x, 0, p.y);
            transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0, d.y) * dir);
            foreach (var w in wheels) w.Rotate(Vector3.up, speed * Time.deltaTime * 160f, Space.Self);
        }
    }

    // ------------------------------------------------------------------ cars on the main avenue (straight, wrapping)

    /// <summary>Shared red/amber/green cycle for every signal on the avenue (lamps use shared materials whose colour is switched).</summary>
    public class TrafficSignals : MonoBehaviour
    {
        public const float Green = 18f, Amber = 3f, Red = 15f, Cycle = Green + Amber + Red;
        public static int CarState;          // 0 green, 1 amber, 2 red
        public static bool PedGo;
        static Material red, amber, green, pedRed, pedGreen, sideRed, sideAmber, sideGreen;
        static readonly Color RedOn = new Color(1f, 0.12f, 0.08f), AmberOn = new Color(1f, 0.7f, 0.05f), GreenOn = new Color(0.2f, 1f, 0.45f);
        static Material Make(ref Material m, Color c) { if (!m) m = B.Unlit(c, null, null, true); return m; }
        public static Material RedMat => Make(ref red, RedOn);
        public static Material AmberMat => Make(ref amber, AmberOn);
        public static Material GreenMat => Make(ref green, GreenOn);
        public static Material PedRedMat => Make(ref pedRed, RedOn);
        public static Material PedGreenMat => Make(ref pedGreen, GreenOn);
        public static Material SideRedMat => Make(ref sideRed, RedOn);
        public static Material SideAmberMat => Make(ref sideAmber, AmberOn);
        public static Material SideGreenMat => Make(ref sideGreen, GreenOn);
        /// <summary>Yan yoldan (Ismail Erez) caddeye inenlerin isigi: cadde kirmizidayken yesil yanar.</summary>
        public static int SideStateAt(double clock) { float t = (float)(clock % Cycle); return t >= 22.5f && t < 31f ? 0 : t >= 31f && t < 34f ? 1 : 2; }
        /// <summary>Verilen ortak saat anindaki arac isigi (0 yesil, 1 sari, 2 kirmizi). Otobus filosu kullanir.</summary>
        public static int CarStateAt(double clock) { float t = (float)(clock % Cycle); return t < Green ? 0 : t < Green + Amber ? 1 : 2; }
        static void Set(Material m, Color on, bool lit) => m.SetColor("_BaseColor", lit ? on * 1.6f : Color.Lerp(on, Color.black, 0.82f));

        void Update()
        {
            // ortak ag saati: tum oyuncular isiklari ayni anda ayni renkte gorur
            double clock = NetGame.Clock;
            if (Outbreak.Enabled && !Outbreak.Traffic)
            {
                // kiyamet: sistem arizada, tum isiklar sonuk, sadece sari yanip soner
                bool on = clock % 1.2 < 0.6;
                Set(RedMat, RedOn, false); Set(GreenMat, GreenOn, false); Set(AmberMat, AmberOn, on);
                Set(PedGreenMat, GreenOn, false); Set(PedRedMat, RedOn, false);
                Set(SideRedMat, RedOn, false); Set(SideGreenMat, GreenOn, false); Set(SideAmberMat, AmberOn, on);
                return;
            }
            float t = (float)(clock % Cycle);
            CarState = t < Green ? 0 : t < Green + Amber ? 1 : 2;
            // pedestrians get green one second after the cars stop, and lose it two seconds before the cars go
            PedGo = t > Green + Amber + 1f && t < Cycle - 2f;
            bool pedBlink = PedGo && t > Cycle - 6f && (clock * 2.0) % 1.0 < 0.5;
            Set(RedMat, RedOn, CarState == 2);
            Set(AmberMat, AmberOn, CarState == 1);
            Set(GreenMat, GreenOn, CarState == 0);
            Set(PedGreenMat, GreenOn, PedGo && !pedBlink);
            Set(PedRedMat, RedOn, !PedGo);
            int side = SideStateAt(clock);
            Set(SideRedMat, RedOn, side == 2); Set(SideAmberMat, AmberOn, side == 1); Set(SideGreenMat, GreenOn, side == 0);
        }
    }

    /// <summary>Anything driving along the avenue: keeps its distance, stops at red lights and for the player.</summary>
    public abstract class RoadVehicle : MonoBehaviour
    {
        public static readonly List<RoadVehicle> All = new List<RoadVehicle>();
        /// <summary>Crossing centres for traffic going +x (near carriageway) and -x (far carriageway).</summary>
        public static float[] StopsEast = new float[0], StopsWest = new float[0];
        public float dir = 1, maxSpeed = 12f, halfLen = 2.3f, halfWid = 0.95f;
        /// <summary>Aracin boyu yerel x ekseninde mi (otobus) yoksa z'de mi (araba)?</summary>
        public bool longX;
        protected float speed;
        /// <summary>Anlik hiz (m/s). Carpma kontrolu kullanir: duran arac oldurmez.</summary>
        public float Speed => speed;
        protected Transform[] wheels, spinWheels, steerParts;
        float spinAngle;

        /// <summary>Tekerlekleri yol kadar dondur (dist: gidilen yol, geri giderken eksi). steer: on tekerleklerin
        /// direksiyon acisi (derece).</summary>
        protected void RollWheels(float dist, float steer = 0f)
        {
            if (wheels != null) foreach (var w in wheels) w.Rotate(Vector3.up, dist * 160f, Space.Self);
            if (spinWheels == null || spinWheels.Length == 0) return;
            foreach (var w in steerParts) if (w && w.localPosition.z > 0f) w.localRotation = Quaternion.Euler(0, steer, 0);   // fren kaliperi: yuvarlanmaz
            spinAngle = Mathf.Repeat(spinAngle + dist / 0.32f * Mathf.Rad2Deg, 360f);
            var spin = Quaternion.Euler(spinAngle, 0, 0);
            foreach (var w in spinWheels)
                if (w) w.localRotation = w.localPosition.z > 0f && steer != 0f ? Quaternion.Euler(0, steer, 0) * spin : spin;
        }

        // ---- egime oturma: ag ve surus sadece yon (yaw) tasir; one-arkaya ve yana egim zeminden olculur
        float tiltP, tiltR; bool tiltInit; Vector3 tiltAt; float tiltYaw;
        static readonly RaycastHit[] groundHits = new RaycastHit[16];

        bool GroundY(Vector3 p, out float y)
        {
            y = float.NegativeInfinity;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.6f, Vector3.down, groundHits, 4.5f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = groundHits[i]; var c = h.collider;
                if (h.normal.y < 0.6f || h.point.y <= y || h.point.y > p.y + 1.3f || c is CharacterController) continue;
                if (c.GetComponentInParent<RoadVehicle>() || c.GetComponentInParent<Zombie>() || c.GetComponentInParent<NPCWalker>() || c.GetComponentInParent<Horse>() || c.GetComponent<CarDebris>()) continue;
                y = h.point.y;
            }
            return y > float.NegativeInfinity;
        }

        /// <summary>Araci zemine yatirir: on/arka aks ve sol/sag tekerlek altindaki yuksekliklerden egim (yumusatilarak).</summary>
        protected Quaternion Settle(Vector3 pos, float yaw, float axle, float track, float dt)
        {
            var yr = Quaternion.Euler(0, yaw, 0);
            if (tiltInit && (pos - tiltAt).sqrMagnitude < 1e-6f && Mathf.Abs(Mathf.DeltaAngle(yaw, tiltYaw)) < 0.01f && Time.frameCount % 8 != 0)
                return yr * Quaternion.Euler(tiltP, 0, tiltR);   // duruyor: her karede olcmeye gerek yok
            Vector3 f = yr * Vector3.forward * axle, r = yr * Vector3.right * track;
            float p = 0f, q = 0f;
            if (GroundY(pos + f, out float a) && GroundY(pos - f, out float b)) p = -Mathf.Atan2(a - b, 2f * axle) * Mathf.Rad2Deg;
            if (GroundY(pos + r, out float c) && GroundY(pos - r, out float d)) q = Mathf.Atan2(c - d, 2f * track) * Mathf.Rad2Deg;
            p = Mathf.Clamp(p, -28f, 28f); q = Mathf.Clamp(q, -18f, 18f);
            float k = !tiltInit || (pos - tiltAt).sqrMagnitude > 9f ? 1f : 1f - Mathf.Exp(-10f * dt);
            tiltP = Mathf.Lerp(tiltP, p, k); tiltR = Mathf.Lerp(tiltR, q, k);
            tiltInit = true; tiltAt = pos; tiltYaw = yaw;
            return yr * Quaternion.Euler(tiltP, 0, tiltR);
        }

        protected virtual void OnEnable()
        {
            All.Add(this);
            if (!GetComponent<VehicleAudio>()) gameObject.AddComponent<VehicleAudio>();   // motor sesi, korna (Sfx.cs)
        }
        protected virtual void OnDisable() { All.Remove(this); }

        /// <summary>Ortak benzetimin disinda kalan arac (calinti/park edilmis araba, kacirilmis tir): trafik
        /// onun icinden gecmesin diye onunde durur.</summary>
        protected virtual bool IsBlocker => false;
        static readonly List<RoadVehicle> blockers = new List<RoadVehicle>();
        static int blockFrame = -1;

        /// <summary>p noktasindan d yonunde look metre icindeki en yakin engele mesafe (yoksa cok buyuk sayi).
        /// clear: yan aciklik (gelen aracin yarim genisligi).</summary>
        public static float BlockGap(Vector3 p, Vector3 d, float look, float clear, RoadVehicle self)
        {
            if (blockFrame != Time.frameCount)
            {
                blockFrame = Time.frameCount;
                blockers.Clear();
                foreach (var v in All) if (v && v.IsBlocker) blockers.Add(v);
            }
            float best = float.MaxValue;
            if (blockers.Count == 0) return best;
            float reach = look + 12f;
            foreach (var b in blockers)
            {
                if (ReferenceEquals(b, self)) continue;
                Vector3 bp = b.transform.position;
                if ((bp - p).sqrMagnitude > reach * reach || Mathf.Abs(bp.y + 0.8f - p.y) > 3f) continue;
                for (float g = 0f; g <= look && g < best; g += 1f)
                    if (b.Hits(p + d * g, clear)) { best = g; break; }
            }
            return best;
        }

        /// <summary>Belirli bir araca yol boyunca mesafe (p'den d yonunde, 1 m adimla); yoksa MaxValue.</summary>
        public static float GapTo(RoadVehicle o, Vector3 p, Vector3 d, float look, float clear)
        {
            if (!o) return float.MaxValue;
            float reach = look + 14f;
            if ((o.transform.position - p).sqrMagnitude > reach * reach) return float.MaxValue;
            for (float g = 0f; g <= look; g += 1f) if (o.Hits(p + d * g, clear)) return g;
            return float.MaxValue;
        }

        protected void FindWheels()
        {
            var list = new List<Transform>();
            foreach (Transform c in transform) if (c.name == "Wheel" || c.name == "BusWheel") list.Add(c);
            wheels = list.ToArray();
            // gercek araba modelinin tekerlekleri (CarBake ayirir): aks x ekseninde
            var sp = new List<Transform>();
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "WheelSpin") sp.Add(t);
            spinWheels = sp.ToArray();
            sp.Clear(); foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "WheelSteer") sp.Add(t);
            steerParts = sp.ToArray();
        }

        protected float TargetSpeed(float cruise)
        {
            float target = cruise;
            Vector3 pos = transform.position;
            float front = pos.x + dir * halfLen;
            // vehicle ahead in the same lane
            foreach (var o in All)
            {
                if (o == this || o.dir != dir || Mathf.Abs(o.transform.position.z - pos.z) > 1.6f) continue;
                float gap = (o.transform.position.x - pos.x) * dir - halfLen - o.halfLen;
                if (gap > -1f && gap < 40f) target = Mathf.Min(target, Mathf.Max(0f, (gap - 2.5f) * 0.9f));
            }
            // red / amber light: stop before the crossing
            if (TrafficSignals.CarState != 0)
                foreach (float cx in dir > 0 ? StopsEast : StopsWest)
                {
                    float dist = (cx - dir * 4.5f - front) * dir;
                    if (TrafficSignals.CarState == 1 && dist < 6f) continue;   // too close to stop on amber: go
                    if (dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
                }
            // yayalar (oyuncular) icin DURMAZ: yesilde yola cikan ezilir, karsiya isikta gecmek gerekir
            return target;
        }

        /// <summary>Bu nokta aracin govdesinin icinde mi? (arac x ekseninde gider; kucuk bir pay eklenir)</summary>
        public bool Hits(Vector3 p, float margin)
        {
            Vector3 rel = Quaternion.Inverse(transform.rotation) * (p - transform.position);   // aracin kendi eksenlerinde (donen otobus icin)
            if (rel.y < -0.5f || rel.y > (longX ? 3.4f : 2.5f)) return false;
            float along = longX ? rel.x : rel.z, across = longX ? rel.z : rel.x;
            return Mathf.Abs(along) < halfLen + margin && Mathf.Abs(across) < halfWid + margin;
        }

        protected void Drive(float target)
        {
            speed = Mathf.MoveTowards(speed, target, Time.deltaTime * (target < speed ? 9f : 3f));
            var p = transform.position;
            p.x += dir * speed * Time.deltaTime;
            transform.position = p;
            RollWheels(speed * Time.deltaTime);
        }
    }

    // ------------------------------------------------------------------ cars on the main avenue (straight, wrapping)

    /// <summary>
    /// Caddedeki araba. Otobus filosu gibi ORTAK AG SAATINE (NetGame.Clock) gore sabit adimlarla (0.02 sn) surulur:
    /// her bilgisayar ayni arabayi ayni anda ayni yerde gorur, aga veri gitmez. Arabalar sadece birbirine ve
    /// isiklara (saate bagli) bakar. Oyuna sonradan katilan, saati yakalayana kadar hizlica ileri sarar.
    /// </summary>
    public class AvenueCar : RoadVehicle
    {
        public float crossingX, range = 320f;
        /// <summary>Doluysa araba duz cadde yerine bu yolu izler (Ismail Erez Blv.); startS: baslangictaki yeri.</summary>
        [System.NonSerialized] public CarRoute route;
        [System.NonSerialized] public float startS;
        float simS, lastS;          // yol uzerindeki yer
        bool onAve = true;          // caddenin seridinde mi (cadde arabalari ancak o zaman gorur)
        float x0, z0, y0, simX, lastX;
        Quaternion rot0;
        bool ready;

        static readonly List<AvenueCar> Fleet = new List<AvenueCar>();
        static double simT;
        static int tickedFrame = -1;
        const float Dt = 0.02f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Fleet.Clear(); simT = 0; tickedFrame = -1; }

        /// <summary>Her bilgisayarda ayni sira (calinan araba bu numarayla aga yazilir).</summary>
        public static List<AvenueCar> FleetList => Fleet;
        public int Index => Fleet.IndexOf(this);
        /// <summary>Calindi: artik ortak saatle surulmez; ya bir oyuncu suruyor ya da bir yerde park edilmis.</summary>
        [System.NonSerialized] public bool Stolen;
        /// <summary>Toplam hasar (CarDamage). 1.5 ustu: motordan duman. Kaput/bagaj kapagi bir kere kopar.</summary>
        [System.NonSerialized] public float Damage;
        /// <summary>Benzin (0..1). Ilk bakista arabanin numarasina gore %15-%75 arasi (her bilgisayarda ayni).
        /// Surerken azalir, bitince araba gitmez; petrol istasyonunda pompanin yaninda E basili tutarak doldurulur.</summary>
        [System.NonSerialized] float fuel = -1f;
        public float Fuel
        {
            get { if (fuel < 0f) fuel = 0.15f + 0.6f * Mathf.Repeat(Mathf.Max(0, Index) * 0.618034f, 1f); return fuel; }
            set => fuel = Mathf.Clamp01(value);
        }
        [System.NonSerialized] public bool HoodGone, TrunkGone;
        /// <summary>Patladi (CarExplosion): yanik enkaz, calinamaz.</summary>
        [System.NonSerialized] public bool Exploded;
        (MeshFilter mf, Mesh mesh)[] originalMeshes;

        /// <summary>Trafikteki enkaz cekildi (CarWreck): gocuklar ve kopan parcalar duzelir, yolun obur ucundan trafige doner.</summary>
        public void Tow()
        {
            if (originalMeshes != null)
                foreach (var (mf, orig) in originalMeshes)
                    if (mf && mf.sharedMesh != orig) { var d = mf.sharedMesh; mf.sharedMesh = orig; if (d && d.name.EndsWith("(dent)")) Destroy(d); }
            Damage = 0f; HoodGone = TrunkGone = false; Exploded = false;
            Stolen = false;
            if (route != null) { simS = Mathf.Repeat(route.Total - 5f, route.Total); lastS = simS; onAve = false; }
            else simX += range;   // gozden uzakta yeniden belirsin (Step yolun ucunda sarar)
            if (cabin) cabin.ShowPlayer(-1, false);
            ShowDriver(true);
        }
        GameObject driver;
        CarCabin cabin;
        /// <summary>Arabanin ici (direksiyon, koltuk, oturan karakter; CarCabin.cs).</summary>
        public CarCabin Cabin => cabin ? cabin : cabin = CarCabin.Of(transform);
        /// <summary>Koltuktaki oyuncu karakteri (-1: kimse). Yaya sofor gizlenir.</summary>
        public void ShowPlayer(int index, bool hideHead)
        {
            if (index >= 0) ShowDriver(false);
            if (index >= 0 || cabin) Cabin.ShowPlayer(index, hideHead);
        }
        public int DriverSeed => 4099 + Mathf.RoundToInt(x0 * 10f) * 31 + Mathf.RoundToInt(z0 * 10f);
        Vector3 followLast; bool followInit;

        public void ShowDriver(bool on) { if (driver && driver.activeSelf != on) driver.SetActive(on); }

        /// <summary>Park edilmis calinti araba.</summary>
        public void Park(Vector3 pos, float yaw)
        {
            transform.SetPositionAndRotation(pos, Settle(pos, yaw, 1.3f, 0.75f, Time.deltaTime));
            speed = 0f; followInit = false;
        }

        /// <summary>Baska bir oyuncunun surdugu araba: onun konumunda; hizi olculur (carpma ve motor sesi icin).</summary>
        public void Follow(Vector3 pos, float yaw)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float v = followInit ? Vector3.Distance(pos, followLast) / dt : 0f;
            followLast = pos; followInit = true;
            speed = v > 40f ? 0f : Mathf.Lerp(speed, v, 1f - Mathf.Exp(-8f * dt));
            float st = steerSm = Mathf.Lerp(steerSm, SteerFromTurn(Mathf.DeltaAngle(transform.eulerAngles.y, yaw), speed * dt), 1f - Mathf.Exp(-6f * dt));
            RollWheels(speed * dt, st);
            Cabin.Steer(st, dt);
            transform.SetPositionAndRotation(pos, Settle(pos, yaw, 1.3f, 0.75f, Time.deltaTime));
        }

        /// <summary>Yerel oyuncu suruyor (PlayerController.Drive).</summary>
        public void Drive(Vector3 pos, float yaw, float signedSpeed, float dt, float steer = 0f)
        {
            speed = Mathf.Abs(signedSpeed);
            RollWheels(signedSpeed * dt, steer);
            Cabin.Steer(steer, dt);
            transform.SetPositionAndRotation(pos, Settle(pos, yaw, 1.3f, 0.75f, Time.deltaTime));
        }

        /// <summary>Gidilen yolda kac derece dondugunden on tekerleklerin acisi (bisiklet modeli).</summary>
        float steerSm;   // yumusatilmis: ag ve kare farklarindan gelen titreme on tekerleklere yansimasin
        static float SteerFromTurn(float turnDeg, float dist) =>
            dist < 0.004f ? 0f : Mathf.Clamp(Mathf.Atan(turnDeg * Mathf.Deg2Rad / dist * 2.55f) * Mathf.Rad2Deg, -34f, 34f);



        void Start()
        {
            FindWheels();
            x0 = transform.position.x; y0 = transform.position.y; z0 = transform.position.z; rot0 = transform.rotation;
            ResetState(); lastX = x0; ready = true;
            driver = CarTheft.BuildSeated(transform, DriverSeed);
            cabin = CarCabin.Of(transform);
            var mfs = GetComponentsInChildren<MeshFilter>(true);
            originalMeshes = new (MeshFilter, Mesh)[mfs.Length];
            for (int i = 0; i < mfs.Length; i++) originalMeshes[i] = (mfs[i], mfs[i].sharedMesh);
            Fleet.Add(this);
            // her bilgisayarda ayni sira: once caddedekiler, sonra yan yoldakiler; baslangic x'i, sonra serit
            Fleet.Sort((a, b) => (a.route != null) != (b.route != null) ? (a.route != null ? 1 : -1) : a.x0 != b.x0 ? a.x0.CompareTo(b.x0) : a.z0.CompareTo(b.z0));
            simT = 0; foreach (var c in Fleet) c.ResetState();   // yeni araba eklendi: hepsi bastan (sadece dunya kurulurken olur)
        }

        void OnDestroy()
        {
            Fleet.Remove(this);
            // carpma gocuklari (CarDamage.Dent) arabaya ozel mesh kopyalari: bellekte kalmasin
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && mf.sharedMesh.name.EndsWith("(dent)")) Destroy(mf.sharedMesh);
        }

        void ResetState()
        {
            simX = x0; speed = maxSpeed;
            if (route != null) { simS = lastS = startS; Locate(); }
        }

        float LaneZ => route != null ? route.laneZ : z0;

        /// <summary>Yoldaki yerinden: caddenin seridinde mi, x'i ne.</summary>
        void Locate()
        {
            route.Sample(simS, out var p, out _, out bool hidden);
            simX = p.x;
            onAve = !hidden && !float.IsNaN(route.laneZ) && p.z > 0f && Mathf.Abs(p.z - route.laneZ) < 1.6f;
            dir = onAve ? 1f : 0f;   // otobus ve kamyonlar ayni yondeki araclara 'dir' ile bakar
        }

        protected override bool IsBlocker => Stolen;

        void Update()
        {
            if (!ready || tickedFrame == Time.frameCount) return;
            tickedFrame = Time.frameCount;
            Tick();
        }

        static void Tick()
        {
            double target = NetGame.Clock;
            if (target < simT - 1.0) { simT = 0; foreach (var c in Fleet) c.ResetState(); }   // saat geri gitti (yeni oyun)
            int n = 0;
            while (simT + Dt <= target)
            {
                int cs = TrafficSignals.CarStateAt(simT), ss = TrafficSignals.SideStateAt(simT);
                foreach (var c in Fleet) if (c.route != null) c.StepRoute(cs, ss); else c.Step(cs);
                simT += Dt;
                if (++n > 2000000) { simT = target; break; }
            }
            float ahead = (float)(target - simT);
            foreach (var c in Fleet) c.Present(ahead);
            CarTheft.Apply(Fleet);   // calinan arabalar (sunucunun listesi)
        }

        void Step(int cs)
        {
            if (Stolen) return;
            float target = maxSpeed, z = z0;
            float front = simX + dir * halfLen;
            foreach (var o in Fleet)
            {
                // calinti arabalar her bilgisayarda farkli anda calinmis olabilir: ortak benzetimi bozmasin diye bakilmaz
                if (o == this || o.Stolen || o.dir != dir || !o.onAve || Mathf.Abs(o.LaneZ - z) > 1.6f) continue;
                float gap = (o.simX - simX) * dir - halfLen - o.halfLen;
                if (gap > -1f && gap < 40f) target = Mathf.Min(target, Mathf.Max(0f, (gap - 2.5f) * 0.9f));
            }
            // calinti araba / kacirilmis tir yolda duruyorsa icinden gecme, arkasinda dur
            float bg = BlockGap(new Vector3(front, y0 + 0.8f, z), new Vector3(dir, 0, 0), 40f, halfWid + 0.2f, this);
            if (bg < 40f) target = Mathf.Min(target, Mathf.Max(0f, (bg - 2.5f) * 0.9f));
            if (cs != 0)
                foreach (float cx in dir > 0 ? StopsEast : StopsWest)
                {
                    float dist = (cx - dir * 4.5f - front) * dir;
                    if (cs == 1 && dist < 6f) continue;   // sari: durmaya cok yakinsa gec
                    if (dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
                }
            speed = Mathf.MoveTowards(speed, target, Dt * (target < speed ? 9f : 3f));
            simX += dir * speed * Dt;
            if (simX > range) simX -= 2f * range;
            if (simX < -range) simX += 2f * range;
        }

        /// <summary>Yol izleyen arabanin bir adimi. Sadece benzetim degerlerine bakar (transform'a degil): her bilgisayarda ayni sonuc.</summary>
        void StepRoute(int cs, int side)
        {
            if (Stolen) return;
            float target = Mathf.Min(maxSpeed, route.Limit(simS));
            foreach (var o in Fleet)
            {
                if (o == this || o.Stolen) continue;
                float gap;
                if (o.route == route) { gap = Mathf.Repeat(o.simS - simS, route.Total) - halfLen - o.halfLen; }
                else if (onAve && o.onAve && o.dir > 0f && Mathf.Abs(o.LaneZ - route.laneZ) < 1.6f) gap = o.simX - simX - halfLen - o.halfLen;
                else continue;
                if (gap > -1f && gap < 40f) target = Mathf.Min(target, Mathf.Max(0f, (gap - 2.5f) * 0.9f));
            }
            route.Sample(simS + halfLen, out var nose, out var fwd, out bool hidden);
            if (!hidden)
            {
                float bg = BlockGap(nose + Vector3.up * 0.8f, fwd, 25f, halfWid + 0.2f, this);
                if (bg < 25f) target = Mathf.Min(target, Mathf.Max(0f, (bg - 2.5f) * 0.9f));
            }
            if (onAve && cs != 0)
                foreach (float cx in StopsEast)
                {
                    float dist = cx - 4.5f - simX - halfLen;
                    if (cs == 1 && dist < 6f) continue;
                    if (dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
                }
            foreach (float ls in route.Lights)   // yukaridaki kavsak: caddenin isigiyla ayni anda
            {
                float dist = ls - 0.6f - simS - halfLen;
                if ((cs == 2 || (cs == 1 && dist > 7f)) && dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
            }
            if (!float.IsNaN(route.StopS))
            {
                float dist = route.StopS - 0.6f - simS - halfLen;
                bool hold = side == 2 || (side == 1 && dist > 5f);
                if (!hold && dist > -0.5f && dist < 12f)   // yesil: seritten gelen varsa once o gecsin
                    foreach (var o in Fleet)
                        if (o != this && !o.Stolen && o.route != route && o.onAve && o.dir > 0f && Mathf.Abs(o.LaneZ - route.laneZ) < 1.6f && o.simX > route.mergeX - 34f && o.simX < route.mergeX + 5f && o.speed > 1f) { hold = true; break; }
                if (hold && dist > -0.5f && dist < 45f) target = Mathf.Min(target, Mathf.Max(0f, dist * 0.7f));
            }
            speed = Mathf.MoveTowards(speed, target, Dt * (target < speed ? 9f : 3f));
            simS = Mathf.Repeat(simS + speed * Dt, route.Total);
            Locate();
        }

        void PresentRoute(float ahead)
        {
            float s = simS + speed * ahead, moved = Mathf.Repeat(s - lastS + 50f, route.Total) - 50f; lastS = Mathf.Repeat(s, route.Total);
            route.Sample(s, out var p, out var d, out bool hidden);
            if (hidden) { transform.position = new Vector3(p.x, -60f, p.z); return; }
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(d));
            if (Mathf.Abs(moved) > 5f) return;
            // direksiyon acisi kare farkindan degil yolun kendi kavisinden: titremez
            route.Sample(s - 2f, out _, out var d0, out bool h0); route.Sample(s + 4f, out _, out var d1, out bool h1);
            float turn = h0 || h1 ? 0f : Mathf.DeltaAngle(Mathf.Atan2(d0.x, d0.z) * Mathf.Rad2Deg, Mathf.Atan2(d1.x, d1.z) * Mathf.Rad2Deg);
            float st = steerSm = Mathf.Lerp(steerSm, SteerFromTurn(turn, 6f), 1f - Mathf.Exp(-6f * Time.deltaTime));
            RollWheels(moved, st);
            if (cabin) cabin.Steer(st, Time.deltaTime);
        }

        void Present(float ahead)
        {
            if (Stolen) return;
            if (route != null) { PresentRoute(ahead); return; }
            var p = new Vector3(0, y0, z0);   // enkaz cekilip donen araba da kendi seridine oturur
            if (transform.rotation != rot0) transform.rotation = rot0;
            float x = simX + dir * speed * ahead;
            if (x > range) x -= 2f * range;
            if (x < -range) x += 2f * range;
            p.x = x;
            transform.position = p;
            float moved = Mathf.Abs(x - lastX); lastX = x;
            if (moved < 5f) RollWheels(moved);
        }
    }

    /// <summary>The 93T: drives along the park-side kerb lane stopping at the bus stop, turns round at the end of the
    /// avenue and comes back along the mall-side kerb lane, then turns again — endlessly.</summary>
    public class BusDriver : RoadVehicle
    {
        public float laneFar, laneNear, range = 300f;
        public float[] stopsWest = new float[0], stopsEast = new float[0];
        float dwell, lastStop = float.NaN;

        void Start() { halfLen = 6f; halfWid = 1.25f; longX = true; speed = maxSpeed * 0.5f; FindWheels(); Face(); }

        void Face()
        {
            // the bus model's front is at local -x
            transform.rotation = Quaternion.Euler(0, dir < 0 ? 0f : 180f, 0);
            var p = transform.position; p.z = dir < 0 ? laneFar : laneNear; transform.position = p;
        }

        void Update()
        {
            var p = transform.position;
            if (dwell > 0f) { dwell -= Time.deltaTime; speed = 0; return; }
            float target = TargetSpeed(maxSpeed);
            foreach (float sx in dir < 0 ? stopsWest : stopsEast)
            {
                if (sx == lastStop) continue;
                float dist = (sx - p.x) * dir;
                if (dist > -0.3f && dist < 30f) target = Mathf.Min(target, Mathf.Max(0.6f, dist * 0.6f));
                if (dist <= 0.2f && dist > -0.3f) { dwell = 8f; lastStop = sx; speed = 0; return; }
            }
            Drive(target);
            p = transform.position;
            if ((dir < 0 && p.x < -range) || (dir > 0 && p.x > range)) { dir = -dir; lastStop = float.NaN; Face(); }
        }
    }

    // ------------------------------------------------------------------ zones + HUD

    public struct Zone
    {
        public string name; public Rect rect; public int level;
    }

    public class MallHUD : MonoBehaviour
    {
        public static readonly List<Zone> Zones = new List<Zone>();
        public static System.Func<Vector3, string> Fallback;
        Text loc, help, center;

        void Start()
        {
            var cv = gameObject.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.pixelPerfect = true;
            cv.sortingOrder = 100;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            loc = MakeText("Location", new Vector2(0, 1), new Vector2(20, -20), new Vector2(560, 60), 30, TextAnchor.UpperLeft, true);
            help = MakeText("Help", new Vector2(0, 0), new Vector2(20, 20), new Vector2(1200, 40), 20, TextAnchor.LowerLeft, false);
            help.text = "WASD: yürü  •  Shift: koş  •  Space: zıpla  •  Ctrl: eğil  •  K: yetenekler  •  Sol tık: kullan/vur/ateş  •  E: al / araba çal  •  G: at  •  R: şarjör  •  1-5: yuva  •  TAB: envanter  •  B: inşa  •  F: fener  •  V: kamera  •  C: arkaya bak  •  F3: test paneli  •  ESC: menü";
            center = MakeText("Center", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 200), 40, TextAnchor.MiddleCenter, true);
            center.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var cross = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            cross.transform.SetParent(transform, false);
            var cr = (RectTransform)cross.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(6, 6);
            cross.GetComponent<Image>().color = new Color(1, 1, 1, 0.8f);
        }

        Text MakeText(string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var t = go.GetComponent<Text>();
            t.font = B.Font; t.fontSize = fontSize; t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = Color.white;
            t.raycastTarget = false;
            go.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
            return t;
        }

        void Update()
        {
            var p = PlayerController.Instance;
            if (!p) return;
            Vector3 pos = p.transform.position;
            int lv = pos.y > 3 ? 1 : 0;
            string name = null;
            foreach (var z in Zones)
                if (z.level == lv && z.rect.Contains(new Vector2(pos.x, pos.z))) { name = z.name; break; }
            if (name == null && Fallback != null) name = Fallback(pos);
            loc.text = "";
            bool menu = PlayerController.InMenu;
            help.enabled = !menu;
            if (menu) { center.text = ""; return; }
            center.text = p.Locked ? "" : "Oynamak için tıkla";
        }
    }
}
