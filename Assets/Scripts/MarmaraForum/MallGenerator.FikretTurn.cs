using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Ana caddeden Fikret Yuzatli Cd.'ye sola donus (Referans/106 cizimi, OSM 83204123): serit refujun AVM tarafindaki kenarindan
    /// ayrilir, yayla kivrilip karsi seridi keser ve sokagin giris yarisina (x 232..238) baglanir. Isik yok, yol ver cizgisi var.
    /// </summary>
    public partial class MallGenerator
    {
        const float TurnW = 4.4f, TurnR = 24f, TurnXe = 235f;            // serit genisligi, yayin orta yaricapi, sokaga giris orta cizgisi
        const float TurnXc = TurnXe - TurnR;                               // yay buradan baslar
        const float TurnZc = AV1 + TurnW / 2 + TurnR;                      // yayin merkezi
        const float TurnX0 = 166f, TurnTaper = 14f, TurnX1 = 236f;         // seridin acildigi yer, acilma boyu, kesintisiz refujun yeniden basladigi yer

        /// <summary>Seridin sol (ic) kenari; serit yoksa AV1.</summary>
        static float TurnL(float x)
        {
            if (x <= TurnXc) return Mathf.Lerp(AV1, AV1 + TurnW, Mathf.SmoothStep(0f, 1f, (x - TurnX0) / TurnTaper));
            float r = TurnR - TurnW / 2, d = x - TurnXc;
            return d >= r ? 1000f : TurnZc - Mathf.Sqrt(r * r - d * d);
        }

        /// <summary>Seridin sag (dis) kenari.</summary>
        static float TurnRt(float x)
        {
            if (x <= TurnXc) return AV1;
            float r = TurnR + TurnW / 2, d = x - TurnXc;
            return d >= r ? 1000f : TurnZc - Mathf.Sqrt(r * r - d * d);
        }

        /// <summary>Refuj agaci donus seridine denk gelirse refujun dogudaki bos kismina kayar (sayi ve sira ayni kalir).</summary>
        static Vector3 OffFikretTurn(Vector3 p)
        {
            if (p.z > AV1 && p.z < AV2 && p.x > TurnX0 - 2f && p.x < TurnX1 + 1f && p.z > TurnRt(p.x) - 1.8f && p.z < TurnL(p.x) + 1.8f) p.x += 74f;
            return p;
        }

        void BuildFikretTurn(Material grassTop, Material kerb)
        {
            void Piece(float a, float b, float za0, float zb0, float za1, float zb1)
            {
                if (za1 - za0 < 0.02f && zb1 - zb0 < 0.02f) return;
                var poly = new List<Vector2> { new Vector2(a, za0), new Vector2(b, zb0) };
                if (zb1 - zb0 > 0.02f) poly.Add(new Vector2(b, zb1));
                if (za1 - za0 > 0.02f) poly.Add(new Vector2(a, za1));
                B.Prism(stat, "Median", poly, -0.3f, 0.32f, grassTop, kerb, 0.2f);
            }
            for (float a = TurnX0; a < TurnX1 - 0.01f; a += 1f)
            {
                float b = a + 1f;
                Piece(a, b, Mathf.Min(TurnL(a), AV2), Mathf.Min(TurnL(b), AV2), AV2, AV2);         // seridin solu
                Piece(a, b, AV1, AV1, Mathf.Min(TurnRt(a), AV2), Mathf.Min(TurnRt(b), AV2));       // seridin sagi (yayin disi)
            }
            // ---- cizgiler
            void Seg(Vector2 p, Vector2 q, float w)
            {
                var d = q - p; if (d.sqrMagnitude < 1e-4f) return;
                B.Box(stat, new Vector3((p.x + q.x) / 2, 0.052f, (p.y + q.y) / 2), new Vector3(w, 0.01f, d.magnitude + 0.02f), mLine, false, Quaternion.LookRotation(new Vector3(d.x, 0, d.y)), "TurnLine", false);
            }
            Vector2 Arc(float r, float deg) => new Vector2(TurnXc + r * Mathf.Sin(deg * Mathf.Deg2Rad), TurnZc - r * Mathf.Cos(deg * Mathf.Deg2Rad));
            for (float x = TurnX0; x < TurnXc - 0.1f; x += 3f)
            {
                Seg(new Vector2(x, TurnL(x) - 0.3f), new Vector2(Mathf.Min(x + 3f, TurnXc), TurnL(Mathf.Min(x + 3f, TurnXc)) - 0.3f), 0.15f);
                if (x > TurnX0 + 4f) Seg(new Vector2(x, AV1), new Vector2(x + 1.6f, AV1), 0.15f);   // caddeyle arasinda kesik cizgi
            }
            for (float g = 0f; g < 89f; g += 4f)
            {
                bool cross = TurnZc - TurnR * Mathf.Cos(g * Mathf.Deg2Rad) > AV2 - 0.4f;            // karsi seridin uzerinde: kesik kilavuz cizgi
                if (cross && Mathf.RoundToInt(g / 4f) % 2 == 0) continue;
                foreach (float r in new[] { TurnR - TurnW / 2 + 0.3f, TurnR + TurnW / 2 - 0.3f }) Seg(Arc(r, g), Arc(r, g + 4f), 0.15f);
            }
            // yol ver: karsi seride cikmadan once kesik kalin cizgi
            const float yg = 56f;
            for (float r = TurnR - TurnW / 2 + 0.6f; r < TurnR + TurnW / 2 - 0.6f; r += 0.9f)
                Seg(Arc(r, yg), Arc(r + 0.55f, yg), 0.4f);
            // sola donus oklari
            foreach (float x in new[] { 186f, 200f })
            {
                float z = AV1 + TurnW / 2 - 0.4f;
                Seg(new Vector2(x, z), new Vector2(x + 2.6f, z), 0.18f); Seg(new Vector2(x + 2.6f, z - 0.09f), new Vector2(x + 2.6f, z + 0.8f), 0.18f);
                for (int i = 0; i < 4; i++) Seg(new Vector2(x + 2.6f - 0.45f + i * 0.11f, z + 0.8f + i * 0.17f), new Vector2(x + 2.6f + 0.45f - i * 0.11f, z + 0.8f + i * 0.17f), 0.18f);
            }
        }
    }
}
