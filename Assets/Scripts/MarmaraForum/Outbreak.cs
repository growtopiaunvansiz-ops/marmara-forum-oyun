namespace MarmaraForum
{
    /// <summary>
    /// MARMARA FORUM: OUTBREAK — oyun modu ayarlari (tek yerden ac/kapat).
    ///
    /// Enabled = true  : kiyamet modu. Sivil yayalar ve bankta oturanlar gizlenir, arabalar ve otobusler yollarda
    ///                   terk edilmis halde durur, trafik isiklari sari yanip soner, zombiler dogar.
    /// Enabled = false : eski "AVM simulatoru" (yayalar, trafik, zombi yok). Hicbir kod silinmedi; sadece bu bayrak.
    /// </summary>
    public static class Outbreak
    {
        public static readonly bool Enabled = true;   // readonly (const degil): derleyici "erisilemeyen kod" uyarisi vermesin

        /// <summary>Kiyamette de cadde trafigi akar ve isiklar calisir. Arabalar yayalar icin durmaz: carpan araba oldurur.
        /// false yapilirsa eski hal: arabalar terk edilmis durur, isiklar sari yanip soner.</summary>
        public static readonly bool Traffic = true;

        // ---- zombi nufusu (sunucu tarafi, ZombieDirector kullanir)
        /// <summary>Ayni anda dunyadaki en fazla zombi: taban + oyuncu basina ek.</summary>
        public const int ZombiesBase = 18, ZombiesPerPlayer = 6;
        /// <summary>Zombiler oyuncularin bu mesafe araliginda dogar (m): ne cok yakin (aniden belirmesin) ne cok uzak.</summary>
        public const float SpawnMin = 28f, SpawnMax = 60f;
        /// <summary>Tum oyunculardan bu kadar uzaktaki zombi silinir (yerine oyuncularin yakininda yenisi dogar).</summary>
        public const float DespawnDistance = 110f;
    }
}
