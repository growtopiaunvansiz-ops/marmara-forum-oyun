using UnityEngine;

namespace MarmaraForum
{
    /// <summary>
    /// Esyalarin 3D gorunusleri (ilkel sekillerden, harici model dosyasi yok).
    /// World(): yerde duran hali. Gun(): elde tutulan silah (namlu +Z yonunde, kabza merkezde).
    /// </summary>
    public static class ItemModels
    {
        static Material M(Color c, float s = 0.3f, float m = 0f) => B.Lit(c, s, m);

        public static Transform World(ItemId id, Transform parent)
        {
            var t = new GameObject("Item_" + id).transform;
            t.SetParent(parent, false);
            switch (id)
            {
                case ItemId.Bat: case ItemId.Axe: case ItemId.Crowbar: case ItemId.SpikedBat: case ItemId.Cleaver: case ItemId.Sledgehammer:
                    var bat = BatModel.BuildMelee(id, t); bat.localRotation = Quaternion.Euler(0, 0, 90f); bat.localPosition = new Vector3(0.4f, 0.04f, 0); break;
                case ItemId.Pistol:
                case ItemId.Shotgun:
                    var g = Gun(id, t); g.localRotation = Quaternion.Euler(0, 0, 90f); g.localPosition = new Vector3(0, 0.05f, 0); break;
                case ItemId.Ammo9mm:
                    B.Box(t, new Vector3(0, 0.04f, 0), new Vector3(0.12f, 0.08f, 0.08f), M(new Color(0.55f, 0.42f, 0.15f)), false, null, "AmmoBox");
                    B.Box(t, new Vector3(0, 0.081f, 0), new Vector3(0.1f, 0.004f, 0.06f), M(new Color(0.9f, 0.75f, 0.3f), 0.6f, 0.8f), false, null, "AmmoLabel", false); break;
                case ItemId.Shells:
                    B.Box(t, new Vector3(0, 0.045f, 0), new Vector3(0.14f, 0.09f, 0.08f), M(new Color(0.7f, 0.12f, 0.1f)), false, null, "ShellBox");
                    B.Box(t, new Vector3(0, 0.091f, 0), new Vector3(0.12f, 0.004f, 0.06f), M(new Color(0.95f, 0.85f, 0.3f)), false, null, "ShellLabel", false); break;
                case ItemId.CannedFood:
                    B.Cyl(t, new Vector3(0, 0.06f, 0), 0.04f, 0.12f, M(new Color(0.75f, 0.77f, 0.8f), 0.7f, 0.9f), false, null, "Can");
                    B.Cyl(t, new Vector3(0, 0.06f, 0), 0.0405f, 0.07f, M(new Color(0.85f, 0.25f, 0.15f)), false, null, "CanLabel", false); break;
                case ItemId.Simit:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        B.Sphere(t, new Vector3(Mathf.Cos(a) * 0.07f, 0.025f, Mathf.Sin(a) * 0.07f), new Vector3(0.055f, 0.045f, 0.055f), M(new Color(0.72f, 0.45f, 0.2f), 0.35f), false, "SimitPart");
                    }
                    break;
                case ItemId.Water:
                    B.Cyl(t, new Vector3(0, 0.1f, 0), 0.035f, 0.2f, B.Glass(new Color(0.55f, 0.8f, 0.95f), 0.5f), false, null, "Bottle");
                    B.Cyl(t, new Vector3(0, 0.215f, 0), 0.016f, 0.03f, M(new Color(0.15f, 0.35f, 0.85f)), false, null, "Cap", false); break;
                case ItemId.Medkit:
                    B.Box(t, new Vector3(0, 0.07f, 0), new Vector3(0.3f, 0.14f, 0.2f), M(new Color(0.85f, 0.12f, 0.12f)), false, null, "Medkit");
                    B.Box(t, new Vector3(0, 0.1405f, 0), new Vector3(0.12f, 0.002f, 0.035f), M(Color.white), false, null, "Cross", false);
                    B.Box(t, new Vector3(0, 0.1405f, 0), new Vector3(0.035f, 0.002f, 0.12f), M(Color.white), false, null, "Cross", false);
                    B.Box(t, new Vector3(0, 0.16f, 0), new Vector3(0.12f, 0.02f, 0.02f), M(new Color(0.2f, 0.2f, 0.2f)), false, null, "Handle", false); break;
                case ItemId.Bandage:
                    B.Cyl(t, new Vector3(0, 0.04f, 0), 0.04f, 0.08f, M(new Color(0.96f, 0.95f, 0.9f), 0.1f), false, Quaternion.Euler(0, 0, 90f), "Bandage"); break;
                case ItemId.Wood:
                    for (int i = 0; i < 3; i++)
                        B.Box(t, new Vector3((i - 1) * 0.05f, 0.025f + (i % 2) * 0.05f, 0), new Vector3(0.12f, 0.04f, 1.0f), M(new Color(0.62f, 0.45f, 0.28f) * (0.9f + i * 0.05f), 0.15f), false, Quaternion.Euler(0, i * 7f, 0), "Plank");
                    break;
                case ItemId.Nails:
                    B.Box(t, new Vector3(0, 0.035f, 0), new Vector3(0.1f, 0.07f, 0.06f), M(new Color(0.55f, 0.45f, 0.3f), 0.1f), false, null, "NailBox");
                    B.Box(t, new Vector3(0, 0.071f, 0), new Vector3(0.08f, 0.003f, 0.04f), M(new Color(0.7f, 0.72f, 0.75f), 0.7f, 0.9f), false, null, "NailLabel", false); break;
                case ItemId.Metal:   // pasli sac parcalari
                    B.Box(t, new Vector3(0, 0.02f, 0), new Vector3(0.34f, 0.03f, 0.26f), M(new Color(0.48f, 0.33f, 0.22f), 0.6f, 0.4f), false, Quaternion.Euler(0, 15f, 4f), "Scrap");
                    B.Box(t, new Vector3(0.04f, 0.06f, -0.02f), new Vector3(0.22f, 0.03f, 0.18f), M(new Color(0.38f, 0.38f, 0.4f), 0.6f, 0.6f), false, Quaternion.Euler(8f, -25f, 0), "Scrap"); break;
                case ItemId.HotSoup:   // kase + turuncu corba
                    B.Cyl(t, new Vector3(0, 0.04f, 0), 0.08f, 0.08f, M(new Color(0.92f, 0.9f, 0.85f), 0.4f), false, null, "Bowl");
                    B.Cyl(t, new Vector3(0, 0.075f, 0), 0.07f, 0.01f, M(new Color(0.85f, 0.45f, 0.15f), 0.6f), false, null, "Soup", false);
                    break;
                case ItemId.TursuSuyu:   // kirmizi turşu suyu sisesi
                    B.Cyl(t, new Vector3(0, 0.1f, 0), 0.035f, 0.2f, B.Glass(new Color(0.85f, 0.2f, 0.25f), 0.7f), false, null, "Bottle");
                    B.Cyl(t, new Vector3(0, 0.215f, 0), 0.016f, 0.03f, M(new Color(0.15f, 0.55f, 0.2f)), false, null, "Cap", false);
                    B.Cyl(t, new Vector3(0, 0.1f, 0), 0.0355f, 0.07f, M(new Color(0.95f, 0.9f, 0.75f)), false, null, "Label", false); break;
                case ItemId.Jelibon:     // renkli seker paketi
                    B.Box(t, new Vector3(0, 0.02f, 0), new Vector3(0.16f, 0.04f, 0.2f), M(new Color(0.95f, 0.4f, 0.6f), 0.6f), false, null, "Pack");
                    for (int i = 0; i < 5; i++)
                        B.Sphere(t, new Vector3(-0.05f + i * 0.025f, 0.045f, 0.03f * ((i % 2) * 2 - 1)), Vector3.one * 0.022f,
                                 M(Color.HSVToRGB(i / 5f, 0.8f, 0.95f), 0.7f), false, "Bean", false);
                    break;
                case ItemId.RedBull:     // ince uzun mavi-gumus kutu
                    B.Cyl(t, new Vector3(0, 0.07f, 0), 0.027f, 0.14f, M(new Color(0.75f, 0.77f, 0.82f), 0.7f, 0.9f), false, null, "Can");
                    B.Cyl(t, new Vector3(0, 0.07f, 0), 0.0275f, 0.06f, M(new Color(0.15f, 0.25f, 0.65f), 0.6f, 0.5f), false, null, "CanLabel", false); break;
                case ItemId.Cola:        // kirmizi kutu
                    B.Cyl(t, new Vector3(0, 0.06f, 0), 0.033f, 0.12f, M(new Color(0.8f, 0.06f, 0.06f), 0.6f, 0.5f), false, null, "Can");
                    B.Cyl(t, new Vector3(0, 0.121f, 0), 0.03f, 0.004f, M(new Color(0.8f, 0.8f, 0.82f), 0.7f, 0.9f), false, null, "CanTop", false); break;
                case ItemId.IceTea:      // sari etiketli sise
                    B.Cyl(t, new Vector3(0, 0.1f, 0), 0.035f, 0.2f, B.Glass(new Color(0.85f, 0.55f, 0.2f), 0.6f), false, null, "Bottle");
                    B.Cyl(t, new Vector3(0, 0.215f, 0), 0.016f, 0.03f, M(new Color(0.95f, 0.8f, 0.1f)), false, null, "Cap", false);
                    B.Cyl(t, new Vector3(0, 0.11f, 0), 0.0355f, 0.08f, M(new Color(0.98f, 0.82f, 0.1f)), false, null, "Label", false); break;
                case ItemId.Sushi:       // tabakta 6 maki
                    B.Box(t, new Vector3(0, 0.01f, 0), new Vector3(0.24f, 0.02f, 0.14f), M(new Color(0.12f, 0.12f, 0.12f), 0.6f), false, null, "Tray");
                    for (int i = 0; i < 6; i++)
                    {
                        var mp = new Vector3(-0.08f + (i % 3) * 0.08f, 0.04f, i < 3 ? -0.035f : 0.035f);
                        B.Cyl(t, mp, 0.03f, 0.04f, M(new Color(0.08f, 0.15f, 0.08f)), false, null, "Nori", false);
                        B.Cyl(t, mp + Vector3.up * 0.002f, 0.024f, 0.04f, M(new Color(0.96f, 0.96f, 0.92f), 0.2f), false, null, "Rice", false);
                        B.Cyl(t, mp + Vector3.up * 0.004f, 0.01f, 0.04f, M(new Color(0.95f, 0.45f, 0.3f), 0.5f), false, null, "Fish", false);
                    }
                    break;
                case ItemId.CigKofte:    // marul yapragi uzerinde sikilmis cig kofteler + limon
                    B.Box(t, new Vector3(0, 0.008f, 0), new Vector3(0.22f, 0.012f, 0.14f), M(new Color(0.4f, 0.75f, 0.25f), 0.4f), false, Quaternion.Euler(0, 10f, 0), "Lettuce");
                    for (int i = 0; i < 4; i++)
                        B.Sphere(t, new Vector3(-0.06f + i * 0.04f, 0.03f, 0.01f * (i % 2)), new Vector3(0.035f, 0.03f, 0.065f), M(new Color(0.55f, 0.16f, 0.1f), 0.25f), false, "Kofte", false);
                    B.Sphere(t, new Vector3(0.09f, 0.025f, 0.04f), new Vector3(0.04f, 0.03f, 0.03f), M(new Color(0.98f, 0.9f, 0.2f), 0.5f), false, "Lemon", false);
                    break;
                case ItemId.HeavyChain:   // yere serilmis kalin halkalar
                    for (int i = 0; i < 7; i++)
                        B.Cyl(t, new Vector3((i - 3) * 0.07f, 0.02f, Mathf.Sin(i * 0.9f) * 0.04f), 0.03f, 0.018f, M(new Color(0.4f, 0.4f, 0.43f), 0.6f, 0.8f), false,
                              Quaternion.Euler(i % 2 == 0 ? 0f : 90f, 0, 90f), "Link");
                    break;
                default:
                    B.Box(t, new Vector3(0, 0.05f, 0), Vector3.one * 0.1f, M(Color.magenta), false, null, "Unknown"); break;
            }
            return t;
        }

        /// <summary>Olunce dusen sirt cantasi.</summary>
        public static Transform Bag(Transform parent)
        {
            var t = new GameObject("Bag").transform;
            t.SetParent(parent, false);
            var cloth = M(new Color(0.22f, 0.28f, 0.18f), 0.15f);
            B.Box(t, new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.4f, 0.22f), cloth, false, null, "BagBody");
            B.Sphere(t, new Vector3(0, 0.4f, 0), new Vector3(0.38f, 0.12f, 0.22f), cloth, false, "BagTop");
            B.Box(t, new Vector3(0, 0.15f, 0.12f), new Vector3(0.28f, 0.18f, 0.04f), M(new Color(0.18f, 0.22f, 0.14f), 0.15f), false, null, "BagPocket", false);
            B.Box(t, new Vector3(0, 0.3f, 0.141f), new Vector3(0.2f, 0.01f, 0.005f), M(new Color(0.85f, 0.75f, 0.2f)), false, null, "Zip", false);
            return t;
        }

        /// <summary>Elde tutulan silah: namlu +Z yonunde, kabza (tutulan yer) yerel orijinde.</summary>
        public static Transform Gun(ItemId id, Transform parent, bool shadows = true)
        {
            var t = new GameObject("Gun_" + id).transform;
            t.SetParent(parent, false);
            var metal = B.Lit(new Color(0.16f, 0.16f, 0.18f), 0.55f, 0.7f);
            var dark = B.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f);
            if (id == ItemId.Pistol)
            {
                B.Box(t, new Vector3(0, 0.06f, 0.07f), new Vector3(0.035f, 0.04f, 0.2f), metal, false, null, "Slide", shadows);
                B.Box(t, new Vector3(0, 0.0f, 0.0f), new Vector3(0.032f, 0.11f, 0.05f), dark, false, Quaternion.Euler(-15f, 0, 0), "Grip", shadows);
                B.Box(t, new Vector3(0, 0.025f, 0.045f), new Vector3(0.012f, 0.02f, 0.04f), dark, false, null, "TriggerGuard", shadows);
            }
            else
            {
                var wood = B.Lit(new Color(0.42f, 0.27f, 0.15f), 0.35f);
                B.Cyl(t, new Vector3(0, 0.05f, 0.42f), 0.016f, 0.62f, metal, false, Quaternion.Euler(90f, 0, 0), "Barrel", shadows);
                B.Cyl(t, new Vector3(0, 0.02f, 0.36f), 0.017f, 0.45f, dark, false, Quaternion.Euler(90f, 0, 0), "Tube", shadows);
                B.Box(t, new Vector3(0, 0.015f, 0.3f), new Vector3(0.05f, 0.05f, 0.18f), wood, false, null, "Pump", shadows);
                B.Box(t, new Vector3(0, 0.035f, 0.07f), new Vector3(0.05f, 0.07f, 0.2f), metal, false, null, "Receiver", shadows);
                B.Box(t, new Vector3(0, -0.01f, -0.18f), new Vector3(0.045f, 0.08f, 0.32f), wood, false, Quaternion.Euler(8f, 0, 0), "Stock", shadows);
            }
            return t;
        }
    }
}
