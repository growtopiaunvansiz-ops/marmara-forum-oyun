using System;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>Yetenekler (Asama 13). Sira degismesin: kayit dosyasi bu siraya gore tutulur.</summary>
    public enum Skill { Run, Melee, Shooting, Building, Stealth, Toughness, Gathering }

    /// <summary>Her yetenegin toplam deneyim puani (XP). Aga tek parca gider.</summary>
    public struct SkillSet : INetworkSerializeByMemcpy, IEquatable<SkillSet>
    {
        public float run, melee, shooting, building, stealth, toughness, gathering;

        public const int Count = 7;

        public float this[Skill s]
        {
            get => s switch { Skill.Run => run, Skill.Melee => melee, Skill.Shooting => shooting, Skill.Building => building, Skill.Stealth => stealth, Skill.Toughness => toughness, _ => gathering };
            set
            {
                switch (s)
                {
                    case Skill.Run: run = value; break;
                    case Skill.Melee: melee = value; break;
                    case Skill.Shooting: shooting = value; break;
                    case Skill.Building: building = value; break;
                    case Skill.Stealth: stealth = value; break;
                    case Skill.Toughness: toughness = value; break;
                    default: gathering = value; break;
                }
            }
        }

        public bool Equals(SkillSet o) => run == o.run && melee == o.melee && shooting == o.shooting && building == o.building && stealth == o.stealth && toughness == o.toughness && gathering == o.gathering;
    }

    /// <summary>Seviye hesaplari ve yetenek bilgileri (isim, ne ise yarar).</summary>
    public static class Skills
    {
        public const int MaxLevel = 100;
        static readonly string[] Names = { "Koşu", "Yakın dövüş", "Atıcılık", "İnşa", "Gizlilik", "Dayanıklılık", "Toplama" };
        static readonly string[] How = { "koştukça", "sopa/yumrukla vurdukça", "silahla isabet ettirdikçe", "parça kurdukça ve eşya yaptıkça", "eğilip zombilerin yanından geçtikçe", "hasar aldıkça", "ağaç kesip hurda söktükçe" };

        public static string Name(Skill s) => Names[(int)s];
        public static string HowToTrain(Skill s) => How[(int)s];

        /// <summary>Bir seviyeye ulasmak icin gereken toplam XP: basta hizli, sonra yavas ilerler.
        /// Ornek (kosu, saniyede 1 XP): seviye 1 = 25 sn, seviye 5 = ~8 dk, seviye 10 = ~26 dk, seviye 25 = ~2 saat.</summary>
        public static float XpFor(int level) => XpScale * Mathf.Pow(level, XpPow);
        const float XpScale = 25f, XpPow = 1.8f;

        public static int Level(float xp)
        {
            int l = Mathf.FloorToInt(Mathf.Pow(Mathf.Max(0f, xp) / XpScale, 1f / XpPow));
            while (l < MaxLevel && XpFor(l + 1) <= xp) l++;   // yuvarlama hatasina karsi
            while (l > 0 && XpFor(l) > xp) l--;
            return Mathf.Clamp(l, 0, MaxLevel);
        }

        /// <summary>Bir sonraki seviyeye ne kadar kaldi (0..1).</summary>
        public static float Progress(float xp)
        {
            int l = Level(xp);
            if (l >= MaxLevel) return 1f;
            float a = XpFor(l), b = XpFor(l + 1);
            return Mathf.Clamp01((xp - a) / (b - a));
        }

        /// <summary>Seviye 0..100 -> 0..1 (bonuslar bununla carpilir).</summary>
        public static float Frac(float xp) => Level(xp) / (float)MaxLevel;

        /// <summary>Panelde gosterilecek bonus aciklamasi.</summary>
        public static string Bonus(Skill s, float xp)
        {
            float f = Frac(xp);
            return s switch
            {
                Skill.Run => $"koşu hızı +%{f * RunBonus * 100f:0.#}",
                Skill.Melee => $"yakın dövüş hasarı +%{f * MeleeBonus * 100f:0.#}",
                Skill.Shooting => $"silah hasarı +%{f * GunBonus * 100f:0.#}, sekme -%{f * SpreadBonus * 100f:0.#}",
                Skill.Building => $"malzeme -%{f * BuildBonus * 100f:0.#}",
                Skill.Stealth => $"eğilince fark edilme -%{f * StealthBonus * 100f:0.#}",
                Skill.Gathering => $"toplama hızı +%{f * GatherBonus * 100f:0.#}, ek kaynak şansı %{f * GatherExtra * 100f:0.#}",
                _ => $"alınan hasar -%{f * ToughBonus * 100f:0.#}",
            };
        }

        // seviye 100'deki en buyuk bonuslar
        public const float RunBonus = 0.2f, MeleeBonus = 0.6f, GunBonus = 0.5f, SpreadBonus = 0.5f, BuildBonus = 0.4f, StealthBonus = 0.5f, ToughBonus = 0.3f, GatherBonus = 1f, GatherExtra = 0.5f;
        /// <summary>Olunce her yetenek XP'sinin bu kadari gider.</summary>
        public const float DeathLoss = 0.05f;
    }

    /// <summary>
    /// Oyuncu yetenekleri (Asama 13): "kasildikca guclenen karakter". Bir seyi yaptikca o yetenek gelisir.
    ///  - XP'yi ve bonuslari SUNUCU hesaplar (kim ne kadar kostu, vurdu, kurdu) ve herkese yayar.
    ///  - Kendi bilgisayarinda kayitli tutulur (PlayerPrefs): bir sonraki oyuna guclu haliyle gelirsin.
    ///  - Sadece Hayatta kalma modunda XP kazanilir; olunce her yetenegin %5'i gider.
    /// </summary>
    public partial class NetPlayer
    {
        readonly NetworkVariable<SkillSet> skills = new NetworkVariable<SkillSet>(default);   // sadece sunucu yazar
        bool skillsLoaded;           // (sunucu) kayitli yetenekler bir kez kabul edilir
        float skillSaveAt;           // (sahip) kaydi seyreltmek icin
        const string SaveKey = "mf_skills_v1";

        public SkillSet SkillXp => skills.Value;
        public int SkillLevel(Skill s) => Skills.Level(skills.Value[s]);
        public float SkillFrac(Skill s) => Skills.Frac(skills.Value[s]);

        // ---- bonuslar (herkes okuyabilir)
        public float RunMultiplier => 1f + SkillFrac(Skill.Run) * Skills.RunBonus;
        public float MeleeMultiplier => 1f + SkillFrac(Skill.Melee) * Skills.MeleeBonus;
        public float GunMultiplier => 1f + SkillFrac(Skill.Shooting) * Skills.GunBonus;
        public float SpreadMultiplier => 1f - SkillFrac(Skill.Shooting) * Skills.SpreadBonus;
        public float StealthMultiplier => 1f - SkillFrac(Skill.Stealth) * Skills.StealthBonus;
        public float DamageTakenMultiplier => 1f - SkillFrac(Skill.Toughness) * Skills.ToughBonus;

        /// <summary>Insa malzemesi (Insa yetenegi indirimi dahil, en az 1). Gezintide ucretsiz.</summary>
        public void BuildCost(PieceDef def, out int wood, out int nails)
        {
            if (!Outbreak.Enabled || def == null) { wood = nails = 0; return; }
            float k = 1f - SkillFrac(Skill.Building) * Skills.BuildBonus;
            wood = def.wood > 0 ? Mathf.Max(1, Mathf.CeilToInt(def.wood * k)) : 0;
            nails = def.nails > 0 ? Mathf.Max(1, Mathf.CeilToInt(def.nails * k)) : 0;
        }

        SkillSet sentSaved;          // (sahip) sunucuya gonderilen kayit: geri geldiginde "seviye atladin" denmesin
        bool loadEchoDone;

        void SkillsSpawn()
        {
            if (!IsOwner) return;
            skills.OnValueChanged += OnSkillsChanged;
            sentSaved = LoadSaved();
            loadEchoDone = sentSaved.Equals(default(SkillSet));   // kayit yoksa geri donus olayi da olmaz
            LoadSkillsRpc(sentSaved);   // kayitli yetenekleri sunucuya bildir
        }

        void SkillsDespawn()
        {
            if (IsOwner) Save(skills.Value);
        }

        // =================================================================== sunucu

        [Rpc(SendTo.Server)]
        void LoadSkillsRpc(SkillSet saved)
        {
            if (skillsLoaded) return;
            skillsLoaded = true;
            for (int i = 0; i < SkillSet.Count; i++) saved[(Skill)i] = Mathf.Clamp(saved[(Skill)i], 0f, Skills.XpFor(Skills.MaxLevel));
            skills.Value = saved;
        }

        /// <summary>(Sunucu) Yetenege XP ekler. Sadece Hayatta kalma modunda.</summary>
        public void ServerAddXp(Skill s, float xp)
        {
            if (!IsServer || !Outbreak.Enabled || xp <= 0f || IsDead) return;
            var v = skills.Value;
            v[s] = Mathf.Min(v[s] + xp, Skills.XpFor(Skills.MaxLevel));
            skills.Value = v;
        }

        float stealthCheckAt;
        bool stealthNear;

        /// <summary>(Sunucu, her kare) Kosu ve gizlilik XP'si: surekli yapilan seyler.</summary>
        void SkillsServerUpdate()
        {
            if (!IsServer || IsDead || !Outbreak.Enabled) return;
            float dt = Time.deltaTime;
            if (Speed > 6f && !Crouching) ServerAddXpQuiet(Skill.Run, 1f * dt);

            // gizlilik: egilip hareket ederken 18 m icinde canli bir zombi varsa
            if (Crouching && Speed > 0.5f)
            {
                if (Time.time >= stealthCheckAt)
                {
                    stealthCheckAt = Time.time + 0.5f;
                    stealthNear = false;
                    foreach (var z in Zombie.All)
                        if (z && !z.IsDead && (z.transform.position - transform.position).sqrMagnitude < 18f * 18f) { stealthNear = true; break; }
                }
                if (stealthNear) ServerAddXpQuiet(Skill.Stealth, 1.5f * dt);
            }
        }

        // her kare kucuk XP: NetworkVariable'i her karede degil, biriktirip saniyede ~2 kez yaz (ag trafigi az olsun)
        readonly float[] pendingXp = new float[SkillSet.Count];
        float flushAt;
        void ServerAddXpQuiet(Skill s, float xp)
        {
            pendingXp[(int)s] += xp;
            if (Time.time < flushAt) return;
            flushAt = Time.time + 0.5f;
            for (int i = 0; i < pendingXp.Length; i++)
                if (pendingXp[i] > 0f) { ServerAddXp((Skill)i, pendingXp[i]); pendingXp[i] = 0f; }
        }

        /// <summary>(Sunucu) Olum cezasi: her yetenek XP'sinin %5'i gider.</summary>
        void ServerSkillDeathPenalty()
        {
            if (!Outbreak.Enabled) return;
            var v = skills.Value;
            for (int i = 0; i < SkillSet.Count; i++) v[(Skill)i] *= 1f - Skills.DeathLoss;
            skills.Value = v;
            ToastRpc("Öldün: yeteneklerin %5 azaldı");
        }

        // =================================================================== sahip: bildirim + kayit

        void OnSkillsChanged(SkillSet oldV, SkillSet newV)
        {
            if (!loadEchoDone && newV.Equals(sentSaved)) { loadEchoDone = true; return; }   // kayit yuklendi, seviye atlama degil
            for (int i = 0; i < SkillSet.Count; i++)
            {
                var s = (Skill)i;
                int a = Skills.Level(oldV[s]), b = Skills.Level(newV[s]);
                if (b > a)
                {
                    SkillsHUD.LevelUp(s, b, newV[s]);   // ekranin ustunde: hangi yetenek, neden gelisti, ne kazandin (+ses)
                }
            }
            if (Time.unscaledTime >= skillSaveAt) { skillSaveAt = Time.unscaledTime + 5f; Save(newV); }
        }

        static SkillSet LoadSaved()
        {
            var v = default(SkillSet);
            var parts = PlayerPrefs.GetString(SaveKey, "").Split(';');
            for (int i = 0; i < SkillSet.Count && i < parts.Length; i++)
                if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) v[(Skill)i] = x;
            return v;
        }

        static void Save(SkillSet v)
        {
            if (LaunchArgs.Bot) return;   // test botlari senin kaydini bozmasin
            var parts = new string[SkillSet.Count];
            for (int i = 0; i < SkillSet.Count; i++) parts[i] = v[(Skill)i].ToString("0.##", CultureInfo.InvariantCulture);
            PlayerPrefs.SetString(SaveKey, string.Join(";", parts));
            PlayerPrefs.Save();
        }
    }
}
