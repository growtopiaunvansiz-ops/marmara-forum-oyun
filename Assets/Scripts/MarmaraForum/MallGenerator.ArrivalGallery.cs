using System.Collections.Generic;
using UnityEngine;

namespace MarmaraForum
{
    public partial class MallGenerator
    {
        /// <summary>
        /// First reconstruction pass: a full-height arrival gallery and triangular roof rhythm.
        /// Dimensions are a game-design interpretation of the research, not surveyed building dimensions.
        /// Existing plan coordinates, player scale and escalator mechanics are retained.
        /// </summary>
        void BuildArrivalGallery()
        {
            var stone = B.Lit(new Color(0.37f, 0.4f, 0.38f), 0.32f);
            var warmStone = B.Lit(new Color(0.83f, 0.8f, 0.72f), 0.4f);
            var column = B.Lit(new Color(0.22f, 0.25f, 0.25f), 0.36f, 0.15f);
            var bronze = B.Lit(new Color(0.52f, 0.39f, 0.24f), 0.45f, 0.55f);
            var white = B.Lit(new Color(0.94f, 0.93f, 0.88f), 0.22f);
            var glow = B.Unlit(new Color(1f, 0.94f, 0.79f));
            float roof = 4f * FH;

            // Stone inlays give the entrance a clear axis without adding collision obstacles.
            foreach (float x in new[] { 81f, 103f })
                B.Box(stat, W(x, 0.012f, 96f), new Vector3(0.32f, 0.018f, 27f), stone, false, null, "GalleryStoneInlay", false);
            foreach (float z in new[] { 83f, 102f })
                B.Box(stat, W(92f, 0.014f, z), new Vector3(22.3f, 0.018f, 0.32f), warmStone, false, null, "GalleryStoneInlay", false);

            // Structural piers stand outside the clear opening and away from the entrance escalator.
            foreach (float x in new[] { 80f, 104f })
                foreach (float z in new[] { 84f, 103f })
                {
                    var p = W(x, 0f, z);
                    B.Cyl(stat, p + Vector3.up * (roof / 2), 0.32f, roof, column, true, null, "GalleryColumn");
                    B.Cyl(stat, p + Vector3.up * 0.08f, 0.43f, 0.16f, stone, false, null, "GalleryColumnBase");
                    for (int lv = 1; lv <= 3; lv++)
                        B.Cyl(stat, p + Vector3.up * (lv * FH - 0.12f), 0.4f, 0.1f, bronze, false, null, "GalleryColumnCollar");
                }

            // Recessed triangular cassettes alternate with the glass roof. No new point lights per tile.
            float x0 = ArrivalGallery.xMin, x1 = ArrivalGallery.xMax;
            float z0 = ArrivalGallery.yMin, z1 = ArrivalGallery.yMax;
            const int bays = 5;
            for (int i = 0; i < bays; i++)
            {
                float a = Mathf.Lerp(z0, z1, i / (float)bays), b = Mathf.Lerp(z0, z1, (i + 1f) / bays);
                var centre = new Vector2((x0 + x1) / 2f, (a + b) / 2f);
                var corners = new[] { new Vector2(x0, a), new Vector2(x1, a), new Vector2(x1, b), new Vector2(x0, b) };
                for (int k = 0; k < 4; k++)
                {
                    var u = corners[k]; var v = corners[(k + 1) % 4];
                    // Keep a glass aperture around each white triangular panel.
                    if (k == (i % 2 == 0 ? 0 : 2))
                        B.Prism(stat, "GalleryTriangleCeiling", new List<Vector2>
                        {
                            W2(Mathf.Lerp(u.x, centre.x, 0.08f), Mathf.Lerp(u.y, centre.y, 0.08f)),
                            W2(Mathf.Lerp(v.x, centre.x, 0.08f), Mathf.Lerp(v.y, centre.y, 0.08f)),
                            W2(centre.x, centre.y)
                        }, roof - 0.45f, roof - 0.29f, white, white, 0.15f, false);
                    GalleryBeam(W(u.x, roof - 0.2f, u.y), W(centre.x, roof - 0.62f, centre.y), white, 0.16f, "GalleryRoofRib");
                    GalleryBeam(W(u.x, roof - 0.31f, u.y), W(centre.x, roof - 0.73f, centre.y), glow, 0.045f, "GalleryRoofLight");
                }
                GalleryBeam(W(x0, roof - 0.2f, a), W(x1, roof - 0.2f, a), white, 0.18f, "GalleryRoofCrossBeam");
            }
            GalleryBeam(W(x0, roof - 0.2f, z1), W(x1, roof - 0.2f, z1), white, 0.18f, "GalleryRoofCrossBeam");
            foreach (float x in new[] { x0, x1 })
                GalleryBeam(W(x, roof - 0.2f, z0), W(x, roof - 0.2f, z1), white, 0.24f, "GalleryRoofEdge");

            // Low fixtures stay on the sides; the approach to both escalator landings is clear.
            foreach (float x in new[] { 79.8f, 104.2f })
            {
                Planter(stat, W(x, 0.02f, 106f), 0.85f);
                Bench(stat, W(x, 0.02f, 100.5f), Quaternion.Euler(0f, 90f, 0f));
            }
            foreach (int lv in new[] { 1, 2, 3 })
            {
                B.Sign(stat, FloorName[lv].ToUpperInvariant(), W(96f, lv * FH - 0.75f, 101.12f), Vector3.back,
                    4f, 0.65f, new Color(0.18f, 0.23f, 0.23f), new Color(0.95f, 0.86f, 0.67f));
                PLight(W(92f, lv * FH + 3.2f, 97f), 19f, 3.5f, new Color(0.92f, 0.95f, 1f));
            }
            B.Sign(stat, "MARMARA FORUM", W(92f, 4.4f, 81.9f), Vector3.back,
                7f, 0.85f, new Color(0.18f, 0.23f, 0.23f), new Color(0.95f, 0.86f, 0.67f));
        }

        void GalleryBeam(Vector3 a, Vector3 b, Material material, float thickness, string name)
        {
            var delta = b - a;
            B.Box(stat, (a + b) / 2f, new Vector3(thickness, thickness, delta.magnitude), material,
                false, Quaternion.LookRotation(delta), name, false);
        }
    }
}
