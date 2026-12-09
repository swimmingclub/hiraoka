using System;
using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>Builds every object in the game out of simple shapes.</summary>
    public static class Factory
    {
        public static Tuning T;

        // ---------- palette ----------
        static Color H(string h) => Mats.Hex(h);
        public static readonly Color Black = H("#1b1b1b"), White = H("#f4f4f0"), Skin = H("#f2c9a0"), Shoe = H("#2a2a2a"),
            Mouth = H("#7a1f1f"), Navy = H("#1e2a55"), PoliceBlue = H("#2a3d7a"), Gold = H("#e8c34a"), Silver = H("#c9c9c9"),
            Brown = H("#8b5a2b"), DarkBrown = H("#5c3a19"), LightWood = H("#c89a62"), Green = H("#3f8f45"), Green2 = H("#4ea353"),
            Terracotta = H("#b65a3a"), Orange = H("#ff9a1f"), Red = H("#d63a2f"), Gray = H("#8a8a8a"), LightGray = H("#cfcfcf"),
            Steel = H("#a7adb3"), Glass = H("#2c3e50"), Concrete = H("#b9b5aa"), Asphalt = H("#55565b"), Grass = H("#7fbf5a"),
            Screen = H("#3f6fa3"), Water = H("#5fb0e0"), Tan = H("#c9a46a"), Cream = H("#efe4cf"), Dirt = H("#c8a878");

        static readonly Color[] Shirts = { H("#4a7bd0"), H("#e57aa6"), H("#f2c14e"), H("#3c9d6d"), H("#f0f0f0"), H("#c0392b"), H("#8e6bc7"), H("#5ab0c8"), H("#ff8c42") };
        static readonly Color[] Pants = { H("#33384a"), H("#2c6fbb"), H("#5a4a3a"), H("#3a3a3a"), H("#6b5b7b"), H("#2b4a3a") };
        static readonly Color[] Hairs = { H("#2b2018"), H("#3b2414"), H("#6b3a2a"), H("#1a1a1a"), H("#8a5a2a") };
        static readonly Color[] Bright = { H("#c0392b"), H("#2980b9"), H("#27ae60"), H("#f1c40f"), H("#8e44ad"), H("#e67e22") };
        static readonly Color[] CarColors = { H("#d94c4c"), H("#4c7bd9"), H("#f2f2f2"), H("#f2c14e"), H("#2b2b2b"), H("#9aa3ad"), H("#3c9d6d") };
        static readonly Color[] WallColors = { H("#efe4cf"), H("#f2d9c4"), H("#dfe8d0"), H("#e8e0f0"), H("#f5ecc8"), H("#d8e4ee"), H("#ffffff") };
        static readonly Color[] RoofColors = { H("#4d5a75"), H("#8c3b2f"), H("#3d5a40"), H("#5a4630"), H("#333a45") };
        static readonly Color[] TowerColors = { H("#e8d9c0"), H("#c9d8e6"), H("#f0c9a8"), H("#d6e6c9"), H("#e6c9d6"), H("#bfc8d6"), H("#f2e2a0"), H("#9fb3c8") };

        static readonly string[] PeopleNames = { "サラリーマン", "学生", "おじいさん", "おばあさん", "OL", "配達員", "小学生", "主婦", "ランナー", "観光客" };

        static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        static T Pick<T>(System.Random r, T[] a) => a[r.Next(a.Length)];

        static GameObject Fin(PB pb, string name, Transform parent, Vector3 pos, float rotY, float bulk, PropKind kind,
            string key = null, int breakRpm = 0, Color? debris = null, bool trigger = false, float scale = 1f, bool swallowable = true)
        {
            var go = pb.Make(name, parent, pos, rotY, key, true, trigger);
            go.transform.localScale = Vector3.one * scale;
            var p = Prop.Setup(go, name, bulk, kind, breakRpm, swallowable);
            if (debris.HasValue) p.debrisColor = debris.Value;
            return go;
        }

        static PB Wheel(PB pb, float x, float y, float z, float d, float w)
            => pb.Add(MeshKit.Prism(10, 1f), new Vector3(x, y, z), new Vector3(d, w, d), Black, new Vector3(0, 0, 90));

        // ================= PEOPLE =================

        /// <summary>style: 0 normal, 1 police, 2 mom. item: 0 none, 1 frying pan, 2 ladle, 3 baton.</summary>
        static void PersonParts(PB pb, Color shirt, Color pants, Color hair, int style, int item, bool armsUp)
        {
            pb.Box(-0.09f, 0, 0, 0.15f, 0.7f, 0.17f, pants).Box(0.09f, 0, 0, 0.15f, 0.7f, 0.17f, pants);
            pb.Box(-0.09f, 0, 0.03f, 0.16f, 0.08f, 0.24f, Shoe).Box(0.09f, 0, 0.03f, 0.16f, 0.08f, 0.24f, Shoe);
            if (style == 2)
            {
                pb.Prism(6, 0.68f, 0, 0.32f, 0, 0.62f, 0.5f, 0.5f, pants);
                pb.Box(0, 0.7f, 0, 0.44f, 0.54f, 0.26f, shirt);
                pb.Box(0, 0.42f, 0.15f, 0.36f, 0.66f, 0.04f, White);
            }
            else
            {
                pb.Box(0, 0.68f, 0, 0.44f, 0.58f, 0.26f, shirt);
                if (style == 1) pb.Box(0, 0.7f, 0, 0.46f, 0.06f, 0.28f, White);
            }
            pb.Box(0, 1.26f, 0, 0.34f, 0.34f, 0.32f, Skin);
            pb.Box(-0.07f, 1.42f, 0.16f, 0.05f, 0.07f, 0.02f, Black).Box(0.07f, 1.42f, 0.16f, 0.05f, 0.07f, 0.02f, Black);
            pb.Box(0, 1.3f, 0.16f, 0.1f, 0.08f, 0.02f, Mouth);
            if (style == 1)
            {
                pb.Prism(8, 0.95f, 0, 1.57f, 0, 0.4f, 0.14f, 0.4f, Navy);
                pb.Box(0, 1.57f, 0.2f, 0.3f, 0.03f, 0.14f, Black);
                pb.Box(0, 1.63f, 0.2f, 0.06f, 0.06f, 0.02f, Gold);
            }
            else if (style == 2)
            {
                float[] px = { -0.13f, 0f, 0.13f, -0.1f, 0.1f, 0f, -0.15f, 0.15f };
                float[] pz = { 0f, 0.05f, 0f, -0.12f, -0.12f, -0.16f, -0.08f, -0.08f };
                for (int i = 0; i < px.Length; i++) pb.Ball(px[i], 1.64f + (i % 3) * 0.03f, pz[i], 0.2f, hair);
            }
            else
            {
                pb.Box(0, 1.58f, -0.01f, 0.36f, 0.1f, 0.34f, hair).Box(0, 1.34f, -0.15f, 0.36f, 0.26f, 0.08f, hair);
            }
            if (armsUp)
            {
                pb.Box(-0.34f, 1.18f, 0, 0.12f, 0.5f, 0.14f, shirt, new Vector3(0, 0, -20));
                pb.Box(0.34f, 1.18f, 0, 0.12f, 0.5f, 0.14f, shirt, new Vector3(0, 0, 20));
                pb.Box(-0.43f, 1.64f, 0, 0.11f, 0.1f, 0.12f, Skin).Box(0.43f, 1.64f, 0, 0.11f, 0.1f, 0.12f, Skin);
            }
            else
            {
                pb.Box(-0.29f, 0.72f, 0, 0.12f, 0.5f, 0.14f, shirt).Box(0.29f, 0.72f, 0, 0.12f, 0.5f, 0.14f, shirt);
                pb.Box(-0.29f, 0.62f, 0, 0.11f, 0.1f, 0.12f, Skin).Box(0.29f, 0.62f, 0, 0.11f, 0.1f, 0.12f, Skin);
            }
            if (item == 1)
            {
                pb.Box(0.43f, 1.6f, 0, 0.04f, 0.35f, 0.04f, Black);
                pb.Add(MeshKit.Prism(10, 0.85f), new Vector3(0.43f, 2.05f, 0), new Vector3(0.42f, 0.06f, 0.42f), H("#2b2b2b"), new Vector3(90, 0, 0));
            }
            else if (item == 2)
            {
                pb.Box(0.43f, 1.6f, 0, 0.03f, 0.45f, 0.03f, Silver).Ball(0.43f, 2.08f, 0, 0.18f, Silver);
            }
            else if (item == 3)
            {
                pb.Box(0.43f, 1.62f, 0.03f, 0.05f, 0.5f, 0.05f, Black);
            }
        }

        public static GameObject Person(Transform parent, Vector3 pos, float rotY, int seed, string name = null,
            float scale = -1f, Color? shirt = null, Color? hair = null, bool mom = false)
        {
            var r = new System.Random(seed);
            if (scale < 0f) scale = r.NextDouble() < 0.25 ? 0.72f : 1f;
            var sh = shirt ?? Pick(r, Shirts);
            var pa = Pick(r, Pants);
            var ha = hair ?? Pick(r, Hairs);
            var pb = new PB();
            PersonParts(pb, sh, pa, ha, mom ? 2 : 0, 0, true);
            name = name ?? (scale < 0.8f ? "子ども" : Pick(r, PeopleNames));
            var go = Fin(pb, name, parent, pos, rotY, 1.1f, PropKind.Person, scale: scale);
            var pp = go.GetComponent<Prop>();
            pp.pantsColor = pa; pp.shirtColor = sh; pp.hairColor = ha;
            go.AddComponent<Wanderer>().speed = 1.1f + (float)r.NextDouble() * 0.5f;
            return go;
        }

        public static GameObject EnemyPerson(Transform parent, Vector3 pos, bool mom, float scale, int seed)
        {
            var r = new System.Random(seed);
            var pb = new PB();
            Color pants;
            if (mom)
            {
                var sh = Pick(r, new[] { H("#e57aa6"), H("#79b8d9"), H("#f2c14e"), H("#9bd17a"), H("#c58ad9") });
                pants = Pick(r, new[] { H("#6b4a6b"), H("#3b5b7a"), H("#7a5a3a"), H("#4a6b3a") });
                PersonParts(pb, sh, pants, Pick(r, new[] { H("#4a2c2a"), H("#6b3a2a"), H("#5a3a5a"), H("#2b2018") }), 2, 1 + r.Next(2), true);
            }
            else
            {
                pants = Navy;
                PersonParts(pb, PoliceBlue, Navy, Black, 1, 3, true);
            }
            var go = Fin(pb, mom ? "全国のお母さん" : "おまわりさん", parent, pos, 0f, 1.1f, PropKind.Enemy,
                key: null, trigger: true, scale: scale, swallowable: false);
            go.GetComponent<Prop>().pantsColor = pants;
            return go;
        }

        /// <summary>
        /// A named character used as an enemy (family, police). style: 0 normal, 1 police, 2 apron.
        /// item: 0 none, 1 frying pan, 2 ladle, 3 baton. Add an <see cref="Enemy"/> to make it move.
        /// </summary>
        public static GameObject Character(Transform parent, Vector3 pos, float rotY, string name, float scale,
            Color shirt, Color pants, Color hair, int style = 0, int item = 0)
        {
            var pb = new PB();
            PersonParts(pb, shirt, pants, hair, style, item, item != 0);
            var go = Fin(pb, name, parent, pos, rotY, 1.1f, PropKind.Enemy,
                "chr" + ColorUtility.ToHtmlStringRGB(shirt) + ColorUtility.ToHtmlStringRGB(pants) + ColorUtility.ToHtmlStringRGB(hair) + style + item,
                trigger: true, scale: scale, swallowable: false);
            var p = go.GetComponent<Prop>();
            p.pantsColor = pants; p.shirtColor = shirt; p.hairColor = hair;
            return go;
        }

        public static GameObject Cat(Transform parent, Vector3 pos, float rotY, int seed, bool dog = false)
        {
            var r = new System.Random(seed);
            var c = dog ? Pick(r, new[] { H("#c8a070"), H("#f0f0f0"), H("#5a4030") }) : Pick(r, new[] { H("#e0913a"), H("#444444"), H("#f0f0f0"), H("#b0b0b0") });
            float s = dog ? 1.4f : 1f;
            var pb = new PB();
            pb.Box(0, 0.15f * s, 0, 0.22f * s, 0.22f * s, 0.48f * s, c);
            pb.Box(0, 0.28f * s, 0.3f * s, 0.22f * s, 0.2f * s, 0.22f * s, c);
            pb.Box(-0.07f * s, 0.48f * s, 0.27f * s, 0.05f * s, 0.08f * s, 0.05f * s, c).Box(0.07f * s, 0.48f * s, 0.27f * s, 0.05f * s, 0.08f * s, 0.05f * s, c);
            pb.Box(-0.05f * s, 0.34f * s, 0.41f * s, 0.04f * s, 0.05f * s, 0.01f * s, Black).Box(0.05f * s, 0.34f * s, 0.41f * s, 0.04f * s, 0.05f * s, 0.01f * s, Black);
            foreach (var lx in new[] { -0.08f, 0.08f })
                foreach (var lz in new[] { -0.17f, 0.17f })
                    pb.Box(lx * s, 0, lz * s, 0.06f * s, 0.15f * s, 0.06f * s, c);
            pb.Box(0, 0.32f * s, -0.32f * s, 0.05f * s, 0.05f * s, 0.25f * s, c, new Vector3(-40, 0, 0));
            var go = Fin(pb, dog ? "イヌ" : "ネコ", parent, pos, rotY, dog ? 0.6f : 0.4f, PropKind.Animal, "pet" + dog + ColorUtility.ToHtmlStringRGB(c));
            go.AddComponent<Wanderer>().speed = dog ? 2f : 1.6f;
            return go;
        }

        // ================= ITEMS & FURNITURE =================

        class Def
        {
            public string name;
            public float bulk;
            public PropKind kind;
            public int variants = 1;
            public Action<PB, int> build;
        }

        static Dictionary<string, Def> defs;

        static void D(string id, string name, float bulk, PropKind kind, int variants, Action<PB, int> build)
            => defs[id] = new Def { name = name, bulk = bulk, kind = kind, variants = variants, build = build };

        static void InitDefs()
        {
            defs = new Dictionary<string, Def>();
            var I = PropKind.Item;
            var F = PropKind.Furniture;
            D("mikan", "みかん", 0.09f, I, 1, (p, v) => p.Ball(0, 0.045f, 0, 0.09f, Orange));
            D("book", "本", 0.25f, I, 6, (p, v) => p.Box(0, 0, 0, 0.2f, 0.05f, 0.28f, Bright[v]).Box(0.005f, 0.005f, 0, 0.2f, 0.04f, 0.27f, White));
            D("zabuton", "座布団", 0.55f, I, 3, (p, v) => p.Box(0, 0, 0, 0.6f, 0.1f, 0.6f, new[] { H("#7b3a8c"), H("#2f6f8c"), H("#a83232") }[v]).Box(0, 0.1f, 0, 0.08f, 0.02f, 0.08f, Gold));
            D("cup", "湯呑み", 0.1f, I, 1, (p, v) => p.Prism(7, 0.85f, 0, 0, 0, 0.09f, 0.1f, 0.09f, H("#3d6b55")));
            D("remote", "リモコン", 0.15f, I, 1, (p, v) => p.Box(0, 0, 0, 0.06f, 0.025f, 0.18f, Black).Box(0, 0.025f, 0.05f, 0.03f, 0.005f, 0.03f, Red));
            D("newspaper", "新聞", 0.4f, I, 1, (p, v) => p.Box(0, 0, 0, 0.5f, 0.02f, 0.36f, White).Box(0, 0.02f, 0.1f, 0.4f, 0.002f, 0.06f, Gray));
            D("slippers", "スリッパ", 0.25f, I, 3, (p, v) => p.Box(-0.07f, 0, 0, 0.11f, 0.04f, 0.26f, Bright[v]).Box(0.07f, 0, 0, 0.11f, 0.04f, 0.26f, Bright[v]));
            D("tv", "テレビ", 1.0f, F, 1, (p, v) => p.Box(0, 0, 0, 0.3f, 0.05f, 0.2f, Black).Box(0, 0.05f, 0, 0.08f, 0.12f, 0.06f, Black)
                .Box(0, 0.15f, 0, 1.2f, 0.7f, 0.07f, Black).Box(0, 0.2f, 0.035f, 1.1f, 0.6f, 0.01f, Screen));
            D("tvstand", "テレビ台", 1.3f, F, 1, (p, v) => p.Box(0, 0, 0, 1.8f, 0.45f, 0.45f, Brown).Box(0, 0.1f, 0.225f, 1.6f, 0.02f, 0.01f, DarkBrown));
            D("tansu", "タンス", 1.2f, F, 1, (p, v) =>
            {
                p.Box(0, 0, 0, 1.1f, 1.3f, 0.5f, Brown);
                for (int i = 0; i < 4; i++) p.Box(0, 0.3f + i * 0.32f, 0.25f, 1.0f, 0.02f, 0.01f, DarkBrown).Box(0, 0.15f + i * 0.32f, 0.26f, 0.12f, 0.04f, 0.03f, Gold);
            });
            D("shelf", "本棚", 1.3f, F, 1, (p, v) =>
            {
                p.Box(0, 0, 0, 0.9f, 1.5f, 0.32f, LightWood);
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 7; i++) p.Box(-0.33f + i * 0.11f, 0.1f + row * 0.48f, 0.08f, 0.09f, 0.3f, 0.18f, Bright[(i + row) % Bright.Length]);
            });
            D("plant", "観葉植物", 0.7f, F, 1, (p, v) => p.Prism(7, 1f, 0, 0, 0, 0.35f, 0.4f, 0.35f, Terracotta)
                .Prism(6, 0f, 0, 0.35f, 0, 0.7f, 1.1f, 0.7f, Green).Prism(6, 0f, 0, 0.8f, 0, 0.5f, 0.7f, 0.5f, Green2));
            D("lowtable", "ちゃぶ台", 0.8f, F, 1, (p, v) =>
            {
                p.Prism(10, 1f, 0, 0.28f, 0, 0.9f, 0.05f, 0.9f, Brown);
                foreach (var x in new[] { -0.25f, 0.25f }) foreach (var z in new[] { -0.25f, 0.25f }) p.Box(x, 0, z, 0.05f, 0.28f, 0.05f, DarkBrown);
            });
            D("fridge", "冷蔵庫", 1.5f, F, 1, (p, v) => p.Box(0, 0, 0, 0.7f, 1.75f, 0.65f, White).Box(0, 1.1f, 0.33f, 0.66f, 0.02f, 0.01f, Gray)
                .Box(0.28f, 1.2f, 0.34f, 0.03f, 0.3f, 0.03f, Gray).Box(0.28f, 0.6f, 0.34f, 0.03f, 0.3f, 0.03f, Gray));
            D("dtable", "テーブル", 1.3f, F, 1, (p, v) =>
            {
                p.Box(0, 0.68f, 0, 1.4f, 0.05f, 0.8f, LightWood);
                foreach (var x in new[] { -0.62f, 0.62f }) foreach (var z in new[] { -0.32f, 0.32f }) p.Box(x, 0, z, 0.06f, 0.68f, 0.06f, LightWood);
            });
            D("chair", "イス", 0.6f, F, 1, (p, v) =>
            {
                p.Box(0, 0.42f, 0, 0.42f, 0.05f, 0.42f, LightWood).Box(0, 0.47f, -0.19f, 0.42f, 0.45f, 0.04f, LightWood);
                foreach (var x in new[] { -0.18f, 0.18f }) foreach (var z in new[] { -0.18f, 0.18f }) p.Box(x, 0, z, 0.04f, 0.42f, 0.04f, LightWood);
            });
            D("sink", "流し台", 2.0f, F, 1, (p, v) => p.Box(0, 0, 0, 2.4f, 0.88f, 0.62f, LightGray).Box(-0.4f, 0.88f, 0, 0.6f, 0.02f, 0.4f, Steel)
                .Box(0.6f, 0.88f, 0, 0.6f, 0.04f, 0.4f, Black).Box(-0.4f, 0.88f, -0.22f, 0.04f, 0.3f, 0.04f, Steel).Box(0, 0.3f, 0.31f, 2.3f, 0.02f, 0.01f, Gray));
            D("microwave", "電子レンジ", 0.45f, I, 1, (p, v) => p.Box(0, 0, 0, 0.5f, 0.3f, 0.36f, White).Box(-0.06f, 0.05f, 0.18f, 0.3f, 0.2f, 0.01f, Glass));
            D("ricecooker", "炊飯器", 0.3f, I, 1, (p, v) => p.Prism(10, 0.9f, 0, 0, 0, 0.3f, 0.25f, 0.3f, White).Box(0, 0.25f, 0, 0.12f, 0.03f, 0.05f, Gray));
            D("pot", "鍋", 0.3f, I, 1, (p, v) => p.Prism(10, 1f, 0, 0, 0, 0.3f, 0.18f, 0.3f, Steel).Box(-0.19f, 0.14f, 0, 0.08f, 0.02f, 0.04f, Black).Box(0.19f, 0.14f, 0, 0.08f, 0.02f, 0.04f, Black));
            D("plate", "お皿", 0.2f, I, 1, (p, v) => p.Prism(12, 1f, 0, 0, 0, 0.24f, 0.02f, 0.24f, White));
            D("bed", "ベッド", 1.8f, F, 1, (p, v) => p.Box(0, 0, 0, 1.0f, 0.35f, 2.0f, LightWood).Box(0, 0.35f, 0, 0.95f, 0.12f, 1.95f, White)
                .Box(0, 0.47f, 0.7f, 0.5f, 0.1f, 0.35f, H("#9cc7e6")).Box(0, 0.47f, -0.25f, 0.97f, 0.06f, 1.3f, H("#e8a0a0")));
            D("futon", "布団", 1.5f, F, 3, (p, v) => p.Box(0, 0, 0, 1.0f, 0.1f, 2.0f, White).Box(0, 0.1f, -0.2f, 1.0f, 0.08f, 1.4f, new[] { H("#9cc7e6"), H("#e8a0a0"), H("#b8d89a") }[v])
                .Box(0, 0.1f, 0.75f, 0.5f, 0.08f, 0.3f, White));
            D("desk", "勉強机", 1.1f, F, 1, (p, v) => p.Box(0, 0.7f, 0, 1.1f, 0.04f, 0.6f, LightWood).Box(0.4f, 0, 0, 0.3f, 0.7f, 0.58f, LightWood)
                .Box(-0.52f, 0, 0, 0.04f, 0.7f, 0.58f, LightWood).Box(-0.3f, 0.74f, -0.2f, 0.05f, 0.35f, 0.05f, White).Box(-0.25f, 1.05f, -0.1f, 0.2f, 0.06f, 0.12f, White));
            D("randoseru", "ランドセル", 0.35f, I, 1, (p, v) => p.Box(0, 0, 0, 0.3f, 0.32f, 0.2f, Red).Box(0, 0.18f, 0.1f, 0.3f, 0.14f, 0.02f, H("#8a1f1f")));
            D("toyblock", "積み木", 0.12f, I, 4, (p, v) => p.Box(0, 0, 0, 0.12f, 0.12f, 0.12f, Bright[v]));
            D("ball", "ボール", 0.22f, I, 4, (p, v) => p.Ball(0, 0.11f, 0, 0.22f, Bright[v + 1]));
            D("plush", "ぬいぐるみ", 0.35f, I, 1, (p, v) => p.Ball(0, 0.15f, 0, 0.3f, H("#a0703a")).Ball(0, 0.38f, 0, 0.22f, H("#a0703a"))
                .Ball(-0.08f, 0.48f, 0, 0.08f, H("#a0703a")).Ball(0.08f, 0.48f, 0, 0.08f, H("#a0703a")));
            D("game", "ゲーム機", 0.2f, I, 1, (p, v) => p.Box(0, 0, 0, 0.25f, 0.05f, 0.18f, Black).Box(0.2f, 0, 0.1f, 0.12f, 0.03f, 0.07f, White));
            D("toilet", "トイレ", 0.8f, F, 1, (p, v) => p.Box(0, 0, 0.1f, 0.38f, 0.4f, 0.5f, White).Box(0, 0, -0.25f, 0.4f, 0.75f, 0.2f, White).Box(0, 0.4f, 0.1f, 0.4f, 0.04f, 0.5f, H("#e8e8f0")));
            D("bathtub", "浴槽", 1.4f, F, 1, (p, v) => p.Box(0, 0, 0, 0.8f, 0.55f, 1.5f, H("#cfe6f0")).Box(0, 0.4f, 0, 0.66f, 0.12f, 1.36f, Water));
            D("washer", "洗濯機", 0.9f, F, 1, (p, v) => p.Box(0, 0, 0, 0.62f, 0.95f, 0.6f, White).Box(0, 0.95f, 0, 0.62f, 0.02f, 0.6f, Gray).Box(0, 0.97f, -0.25f, 0.5f, 0.12f, 0.06f, LightGray));
            D("washbasin", "洗面台", 1.0f, F, 1, (p, v) => p.Box(0, 0, 0, 0.75f, 0.82f, 0.5f, White).Box(0, 0.95f, -0.22f, 0.6f, 0.7f, 0.03f, H("#bfe0f0")));
            D("shoes", "くつ", 0.25f, I, 4, (p, v) => p.Box(-0.06f, 0, 0, 0.09f, 0.08f, 0.24f, Bright[v]).Box(0.06f, 0, 0.02f, 0.09f, 0.08f, 0.24f, Bright[v]));
            D("umbrella", "かさ", 0.4f, I, 3, (p, v) => p.Box(0, 0, 0, 0.03f, 0.85f, 0.03f, Black).Prism(8, 0.3f, 0, 0.4f, 0, 0.14f, 0.45f, 0.14f, Bright[v + 2]));
            D("shoerack", "げた箱", 0.9f, F, 1, (p, v) => p.Box(0, 0, 0, 1.0f, 0.9f, 0.35f, LightWood).Box(0, 0.45f, 0.18f, 0.02f, 0.85f, 0.01f, DarkBrown));
            D("vacuum", "掃除機", 0.45f, I, 1, (p, v) => p.Box(0, 0, 0, 0.3f, 0.25f, 0.35f, Red).Box(0, 0.2f, 0.3f, 0.04f, 0.8f, 0.04f, Gray, new Vector3(30, 0, 0)));
            D("trash", "ゴミ箱", 0.35f, I, 1, (p, v) => p.Prism(8, 1f, 0, 0, 0, 0.3f, 0.38f, 0.3f, Gray).Ball(0, 0.38f, 0, 0.15f, White));
            D("butsudan", "仏壇", 1.0f, F, 1, (p, v) => p.Box(0, 0, 0, 0.8f, 1.2f, 0.5f, Black).Box(0, 0.5f, 0.25f, 0.6f, 0.5f, 0.01f, Gold));
            D("basket", "洗濯かご", 0.45f, I, 1, (p, v) => p.Prism(8, 1f, 0, 0, 0, 0.5f, 0.3f, 0.4f, Tan).Box(0, 0.25f, 0, 0.35f, 0.1f, 0.25f, H("#9cc7e6")));
            D("bicycle", "自転車", 1.2f, PropKind.Vehicle, 3, (p, v) =>
            {
                Wheel(p, 0, 0.33f, 0.55f, 0.66f, 0.05f);
                Wheel(p, 0, 0.33f, -0.55f, 0.66f, 0.05f);
                var c = Bright[v + 1];
                p.Box(0, 0.45f, 0, 0.05f, 0.05f, 1.0f, c).Box(0, 0.33f, -0.2f, 0.05f, 0.55f, 0.05f, c).Box(0, 0.85f, -0.25f, 0.14f, 0.05f, 0.24f, Black)
                 .Box(0, 0.33f, 0.5f, 0.05f, 0.65f, 0.05f, c).Box(0, 0.95f, 0.5f, 0.5f, 0.04f, 0.04f, Black).Box(0, 0.7f, 0.68f, 0.3f, 0.2f, 0.25f, Silver);
            });
            D("flowerpot", "植木鉢", 0.35f, I, 3, (p, v) => p.Prism(7, 1f, 0, 0, 0, 0.28f, 0.25f, 0.28f, Terracotta).Ball(0, 0.32f, 0, 0.22f, Green)
                .Ball(0.05f, 0.42f, 0.03f, 0.08f, Bright[v]).Ball(-0.06f, 0.4f, -0.02f, 0.08f, Bright[v]));
            D("tree", "庭木", 2.4f, PropKind.Nature, 2, (p, v) => p.Prism(6, 0.8f, 0, 0, 0, 0.25f, 1.2f, 0.25f, Brown)
                .Prism(7, 0f, 0, 1.0f, 0, 1.8f, 2.2f, 1.8f, v == 0 ? Green : H("#2f7a3f")).Prism(7, 0f, 0, 2.2f, 0, 1.3f, 1.6f, 1.3f, Green2));
            D("roundtree", "木", 2.6f, PropKind.Nature, 2, (p, v) => p.Prism(6, 0.8f, 0, 0, 0, 0.3f, 1.4f, 0.3f, Brown)
                .Ball(0, 2.0f, 0, 1.9f, v == 0 ? Green2 : H("#6aa84f")).Ball(0.4f, 2.5f, 0.2f, 1.2f, Green));
            D("pole", "電柱", 3.0f, F, 1, (p, v) => p.Prism(8, 0.85f, 0, 0, 0, 0.28f, 8f, 0.28f, Concrete).Box(0, 7.2f, 0, 1.4f, 0.12f, 0.12f, Gray)
                .Prism(8, 1f, 0.3f, 5.8f, 0, 0.35f, 0.6f, 0.35f, Gray));
            D("vending", "自販機", 1.6f, F, 3, (p, v) =>
            {
                p.Box(0, 0, 0, 1.0f, 1.8f, 0.75f, new[] { Red, H("#2a6fd0"), White }[v]).Box(0, 0.95f, 0.38f, 0.82f, 0.65f, 0.01f, H("#dff2ff"));
                for (int i = 0; i < 6; i++) p.Box(-0.33f + i * 0.13f, 1.1f, 0.385f, 0.08f, 0.2f, 0.01f, Bright[i]);
                p.Box(0, 0.25f, 0.38f, 0.5f, 0.15f, 0.02f, Black);
            });
            D("cone", "カラーコーン", 0.45f, I, 1, (p, v) => p.Box(0, 0, 0, 0.36f, 0.04f, 0.36f, Orange).Prism(8, 0.15f, 0, 0.04f, 0, 0.3f, 0.66f, 0.3f, Orange)
                .Prism(8, 0.75f, 0, 0.3f, 0, 0.21f, 0.12f, 0.21f, White));
            D("postbox", "ポスト", 0.9f, F, 1, (p, v) => p.Prism(10, 1f, 0, 0, 0, 0.5f, 1.25f, 0.5f, Red).Box(0, 0.9f, 0.25f, 0.3f, 0.04f, 0.02f, Black).Prism(10, 1f, 0, 1.25f, 0, 0.55f, 0.06f, 0.55f, Red));
            D("mailbox", "郵便受け", 0.5f, I, 1, (p, v) => p.Box(0, 0, 0, 0.08f, 1.0f, 0.08f, Gray).Box(0, 1.0f, 0, 0.35f, 0.25f, 0.2f, Silver));
            D("bench", "ベンチ", 1.4f, F, 1, (p, v) => p.Box(0, 0.42f, 0, 1.6f, 0.06f, 0.45f, LightWood).Box(0, 0.5f, -0.2f, 1.6f, 0.35f, 0.05f, LightWood)
                .Box(-0.7f, 0, 0, 0.06f, 0.42f, 0.4f, Gray).Box(0.7f, 0, 0, 0.06f, 0.42f, 0.4f, Gray));
            D("slide", "すべり台", 2.6f, F, 1, (p, v) => p.Box(-1f, 0, 0, 0.6f, 1.6f, 0.6f, H("#2a6fd0")).Box(-1f, 1.6f, 0, 0.7f, 0.08f, 0.7f, H("#f1c40f"))
                .BoxC(new Vector3(0.1f, 0.85f, 0), new Vector3(2.0f, 0.06f, 0.55f), Red, new Vector3(0, 0, -38)));
            D("swing", "ブランコ", 2.4f, F, 1, (p, v) =>
            {
                foreach (var x in new[] { -1.2f, 1.2f }) p.Box(x, 0, 0, 0.1f, 2.2f, 0.1f, Red);
                p.Box(0, 2.2f, 0, 2.5f, 0.1f, 0.1f, Red);
                foreach (var x in new[] { -0.5f, 0.5f }) p.Box(x, 0.4f, 0, 0.03f, 1.8f, 0.03f, Gray).Box(x, 0.4f, 0, 0.45f, 0.05f, 0.25f, H("#f1c40f"));
            });
            D("kennel", "犬小屋", 1.0f, F, 1, (p, v) => p.Box(0, 0, 0, 0.8f, 0.6f, 0.9f, H("#c88a4a")).Prism(4, 0f, 0, 0.6f, 0, 1.0f, 0.4f, 1.1f, Red)
                .Box(0, 0.05f, 0.455f, 0.3f, 0.35f, 0.01f, Black));
            D("laundry", "物干し", 2.0f, F, 1, (p, v) =>
            {
                p.Box(-1.2f, 0, 0, 0.06f, 1.8f, 0.06f, Silver).Box(1.2f, 0, 0, 0.06f, 1.8f, 0.06f, Silver).Box(0, 1.75f, 0, 2.5f, 0.04f, 0.04f, Silver);
                for (int i = 0; i < 5; i++) p.Box(-0.9f + i * 0.45f, 1.1f, 0, 0.35f, 0.62f, 0.03f, Bright[i]);
            });
            D("scarecrow", "かかし", 1.3f, F, 1, (p, v) => p.Box(0, 0, 0, 0.08f, 1.6f, 0.08f, Brown).Box(0, 1.1f, 0, 1.3f, 0.08f, 0.08f, Brown)
                .Box(0, 0.8f, 0, 0.5f, 0.55f, 0.2f, H("#3a6fa0")).Ball(0, 1.55f, 0, 0.32f, H("#f0e0c0")).Prism(10, 0.3f, 0, 1.68f, 0, 0.6f, 0.18f, 0.6f, H("#e0c070")));
            D("busstop", "バス停", 1.0f, F, 1, (p, v) => p.Prism(8, 1f, 0, 0, 0, 0.36f, 0.1f, 0.36f, Gray).Box(0, 0, 0, 0.06f, 2.2f, 0.06f, Silver)
                .Add(MeshKit.Prism(12, 1f), new Vector3(0, 2.3f, 0), new Vector3(0.5f, 0.04f, 0.5f), H("#2a6fd0"), new Vector3(90, 0, 0)));
            D("torii", "鳥居", 5f, PropKind.Building, 1, (p, v) => p.Prism(8, 0.9f, -1.6f, 0, 0, 0.35f, 4.5f, 0.35f, Red).Prism(8, 0.9f, 1.6f, 0, 0, 0.35f, 4.5f, 0.35f, Red)
                .Box(0, 4.5f, 0, 4.8f, 0.3f, 0.45f, Black).Box(0, 3.8f, 0, 4.0f, 0.22f, 0.3f, Red));
            D("goal", "サッカーゴール", 3.0f, F, 1, (p, v) => p.Box(-3.6f, 0, 0, 0.12f, 2.4f, 0.12f, White).Box(3.6f, 0, 0, 0.12f, 2.4f, 0.12f, White)
                .Box(0, 2.4f, 0, 7.3f, 0.12f, 0.12f, White).Box(0, 0, -1.5f, 7.3f, 0.08f, 0.08f, White).Box(0, 0.2f, -0.75f, 7.2f, 2.0f, 0.02f, H("#e0e0e0"), new Vector3(-35, 0, 0)));
            D("car", "自動車", 3.0f, PropKind.Vehicle, 7, (p, v) => CarParts(p, CarColors[v]));
            D("truck", "トラック", 5.0f, PropKind.Vehicle, 3, (p, v) =>
            {
                p.Box(0, 0.4f, 2.2f, 2.1f, 1.9f, 1.6f, new[] { White, H("#2a6fd0"), H("#3c9d6d") }[v]).Box(0, 1.4f, 3.01f, 1.9f, 0.7f, 0.01f, Glass)
                 .Box(0, 0.4f, -0.9f, 2.3f, 2.4f, 4.6f, LightGray);
                foreach (var z in new[] { 2.2f, -0.4f, -2.2f }) { Wheel(p, -1f, 0.45f, z, 0.9f, 0.3f); Wheel(p, 1f, 0.45f, z, 0.9f, 0.3f); }
            });
            D("bus", "バス", 7.0f, PropKind.Vehicle, 2, (p, v) =>
            {
                var c = v == 0 ? H("#3c9d6d") : H("#2a6fd0");
                p.Box(0, 0.35f, 0, 2.5f, 2.6f, 10f, White).Box(0, 0.35f, 0, 2.52f, 0.8f, 10.02f, c).Box(0, 1.5f, 0, 2.54f, 0.9f, 9.4f, Glass);
                foreach (var z in new[] { 3.4f, -3.4f }) { Wheel(p, -1.15f, 0.5f, z, 1.0f, 0.3f); Wheel(p, 1.15f, 0.5f, z, 1.0f, 0.3f); }
            });
        }

        static void CarParts(PB p, Color c)
        {
            p.Box(0, 0.25f, 0, 1.7f, 0.6f, 4.1f, c).Box(0, 0.85f, -0.2f, 1.5f, 0.6f, 2.2f, c).Box(0, 0.92f, -0.2f, 1.52f, 0.4f, 2.0f, Glass)
             .Box(-0.55f, 0.55f, 2.05f, 0.3f, 0.12f, 0.02f, White).Box(0.55f, 0.55f, 2.05f, 0.3f, 0.12f, 0.02f, White);
            foreach (var z in new[] { 1.3f, -1.3f }) { Wheel(p, -0.82f, 0.33f, z, 0.66f, 0.22f); Wheel(p, 0.82f, 0.33f, z, 0.66f, 0.22f); }
        }

        public static float Bulk(string id)
        {
            if (defs == null) InitDefs();
            return defs[id].bulk;
        }

        public static GameObject Item(string id, Transform parent, Vector3 pos, float rotY, int seed, float scale = 1f)
        {
            if (defs == null) InitDefs();
            var d = defs[id];
            int v = Mathf.Abs(seed) % d.variants;
            var pb = new PB();
            d.build(pb, v);
            var go = Fin(pb, d.name, parent, pos, rotY, d.bulk, d.kind, id + v, scale: scale);
            var prop = go.GetComponent<Prop>();
            prop.itemId = id;
            if (d.kind == PropKind.Vehicle || d.kind == PropKind.Furniture) prop.debrisColor = Gray;
            return go;
        }

        public static GameObject PoliceCar(Transform parent, Vector3 pos, float rotY, float scale)
        {
            var pb = new PB();
            CarParts(pb, White);
            pb.Box(0, 0.25f, 0, 1.72f, 0.35f, 4.12f, Black).Box(0, 1.45f, -0.2f, 1.1f, 0.14f, 0.3f, Gray)
              .Box(-0.3f, 1.59f, -0.2f, 0.45f, 0.16f, 0.26f, H("#ff2a2a")).Box(0.3f, 1.59f, -0.2f, 0.45f, 0.16f, 0.26f, H("#ff2a2a"));
            var go = Fin(pb, "パトカー", parent, pos, rotY, 3.5f, PropKind.Enemy, "policecar", trigger: true, scale: scale, swallowable: false);
            go.GetComponent<Prop>().pantsColor = Black;
            return go;
        }

        // ================= WALLS & FENCES =================

        public enum WallType { Exterior, Interior, Fusuma, Glass, Door }

        /// <summary>A straight wall from a to b, split into ~1.5 m panels so you can punch holes in it.</summary>
        public static void Wall(Transform parent, Vector2 a, Vector2 b, WallType type, List<Transform> registry = null, float height = 2.5f, bool solid = false)
        {
            float len = Vector2.Distance(a, b);
            if (len < 0.05f) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 1.5f));
            var dir = (b - a) / len;
            float rot = -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float seg = len / n;
            Color main, trim;
            string name;
            int rpm;
            switch (type)
            {
                case WallType.Exterior: main = H("#f0e6d2"); trim = H("#8a5f36"); name = "外壁"; rpm = T.rpmOuterWall; break;
                case WallType.Interior: main = Cream; trim = H("#8a5f36"); name = "壁"; rpm = T.rpmInnerWall; break;
                case WallType.Fusuma: main = H("#f6efdc"); trim = H("#5c3a19"); name = "ふすま"; rpm = T.rpmFusuma; break;
                case WallType.Glass: main = H("#bfe3f2"); trim = H("#d0d0d0"); name = "窓ガラス"; rpm = T.rpmGlass; break;
                default: main = H("#7a4e2b"); trim = H("#c9a46a"); name = "ドア"; rpm = T.rpmGlass; break;
            }
            if (solid) rpm = 0; // a stage boundary: never breaks
            for (int i = 0; i < n; i++)
            {
                var mid = a + dir * (seg * (i + 0.5f));
                var pb = new PB();
                pb.Box(0, 0, 0, seg, height, 0.15f, main);
                if (type == WallType.Fusuma || type == WallType.Glass)
                {
                    pb.Box(-seg * 0.5f + 0.03f, 0, 0, 0.06f, height, 0.17f, trim).Box(0, height - 0.05f, 0, seg, 0.05f, 0.17f, trim).Box(0, 0, 0, seg, 0.05f, 0.17f, trim);
                    if (type == WallType.Glass) pb.Box(0, 1.1f, 0, seg, 0.04f, 0.17f, trim);
                }
                else pb.Box(0, 0, 0, seg + 0.01f, 0.1f, 0.18f, trim);
                if (type == WallType.Door) pb.Box(seg * 0.3f, 1.0f, 0, 0.06f, 0.06f, 0.22f, Gold);
                var go = Fin(pb, name, parent, new Vector3(mid.x, 0, mid.y), rot, seg, PropKind.Wall,
                    "wall" + type + seg.ToString("F2") + height.ToString("F1"), rpm, main, swallowable: false);
                // thicker than it looks, so nothing slips through
                var bc = go.GetComponent<BoxCollider>();
                if (bc) bc.size = new Vector3(bc.size.x, bc.size.y, 0.4f);
                registry?.Add(go.transform);
            }
        }

        public static void Fence(Transform parent, Vector2 a, Vector2 b, long baseId, ref int idx, HashSet<long> gone, float minBulk)
        {
            float len = Vector2.Distance(a, b);
            if (len < 0.1f) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
            var dir = (b - a) / len;
            float rot = -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float seg = len / n;
            for (int i = 0; i < n; i++)
            {
                long id = baseId + idx++;
                if (1.6f < minBulk || gone.Contains(id)) continue;
                var mid = a + dir * (seg * (i + 0.5f));
                var pb = new PB().Box(0, 0, 0, seg, 1.2f, 0.15f, Concrete).Box(0, 1.2f, 0, seg, 0.08f, 0.2f, H("#a09c92"))
                    .Box(0, 0.4f, 0, seg, 0.02f, 0.16f, H("#a5a195")).Box(0, 0.8f, 0, seg, 0.02f, 0.16f, H("#a5a195"));
                var go = Fin(pb, "ブロック塀", parent, new Vector3(mid.x, 0, mid.y), rot, 1.6f, PropKind.Wall, "fence" + seg.ToString("F2"), T.rpmFence, Concrete);
                go.GetComponent<Prop>().id = id;
            }
        }

        /// <summary>Flat coloured slab with no collider (floors, roads, lawns).</summary>
        public static void Plate(Transform parent, Rect r, float y, Color c, float thick = 0.02f)
        {
            var pb = new PB().Box(r.center.x, y - thick, r.center.y, r.width, thick, r.height, c);
            var go = pb.Make("plate", parent, Vector3.zero, 0f, null, false);
            go.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ================= BUILDINGS =================

        static void Windows(PB pb, float w, float d, float h, float floorH, float spacing, Color win, Color frame)
        {
            int floors = Mathf.Max(1, Mathf.FloorToInt(h / floorH));
            int nx = Mathf.Max(1, Mathf.FloorToInt(w / spacing));
            int nz = Mathf.Max(1, Mathf.FloorToInt(d / spacing));
            float ww = Mathf.Min(1.2f, spacing * 0.5f) * Mathf.Max(1f, floorH / 3f), wh = floorH * 0.45f;
            for (int f = 0; f < floors; f++)
            {
                float y = f * floorH + floorH * 0.3f;
                for (int i = 0; i < nx; i++)
                {
                    float x = -w / 2 + spacing * (i + 0.5f) * (w / (nx * spacing));
                    pb.Box(x, y, d / 2, ww, wh, 0.08f, win).Box(x, y, -d / 2, ww, wh, 0.08f, win);
                }
                for (int i = 0; i < nz; i++)
                {
                    float z = -d / 2 + spacing * (i + 0.5f) * (d / (nz * spacing));
                    pb.Box(w / 2, y, z, 0.08f, wh, ww, win).Box(-w / 2, y, z, 0.08f, wh, ww, win);
                }
                if (f > 0 && floorH >= 2.5f) pb.Box(0, f * floorH - 0.1f, 0, w + 0.1f, 0.2f, d + 0.1f, frame);
            }
        }

        public static GameObject House(Transform parent, Vector3 pos, float rotY, int seed, float w, float d, float h)
        {
            var r = new System.Random(seed);
            var wall = Pick(r, WallColors);
            var roof = Pick(r, RoofColors);
            var pb = new PB().Box(0, 0, 0, w, h, d, wall);
            pb.Prism(4, 0f, 0, h, 0, w + 0.8f, Mathf.Min(w, d) * 0.35f, d + 0.8f, roof);
            Windows(pb, w, d, h, h > 4.5f ? h / 2f : h, 2.6f, H("#9cc7e6"), H("#d8d0c0"));
            pb.Box(w * 0.2f, 0, d / 2, 0.9f, 1.9f, 0.1f, H("#7a4e2b"));
            var go = Fin(pb, Pick(r, new[] { "家", "一軒家", "民家", "お隣さんの家" }), parent, pos, rotY, Mathf.Max(w, d) * 0.85f, PropKind.Building,
                null, T.rpmHouse, wall);
            return go;
        }

        public static GameObject Apartment(Transform parent, Vector3 pos, float rotY, int seed, float w, float d)
        {
            var r = new System.Random(seed);
            var wall = Pick(r, WallColors);
            float h = 6f;
            var pb = new PB().Box(0, 0, 0, w, h, d, wall).Box(0, h, 0, w + 0.3f, 0.3f, d + 0.3f, Pick(r, RoofColors));
            pb.Box(0, 2.9f, d / 2 + 0.6f, w, 0.15f, 1.2f, Gray).Box(0, 3.05f, d / 2 + 1.15f, w, 1.0f, 0.08f, LightGray);
            int doors = Mathf.Max(2, Mathf.FloorToInt(w / 3.5f));
            for (int f = 0; f < 2; f++)
                for (int i = 0; i < doors; i++)
                    pb.Box(-w / 2 + (i + 0.5f) * w / doors, f * 3f, d / 2, 0.8f, 1.9f, 0.08f, H("#5a6a7a"));
            pb.BoxC(new Vector3(w / 2 + 0.6f, 1.5f, d / 2), new Vector3(1f, 0.15f, 4f), Gray, new Vector3(40, 90, 0));
            return Fin(pb, "アパート", parent, pos, rotY, Mathf.Max(w, d) * 0.85f, PropKind.Building, null, T.rpmHouse, wall);
        }

        static readonly string[] ShopNames = { "八百屋", "本屋", "ラーメン屋", "パン屋", "床屋", "薬局", "花屋", "喫茶店", "お弁当屋", "クリーニング屋" };

        public static GameObject Shop(Transform parent, Vector3 pos, float rotY, int seed, float w, float d)
        {
            var r = new System.Random(seed);
            float h = Rf(r, 5f, 9f);
            var wall = Pick(r, WallColors);
            var awn = Pick(r, Bright);
            var pb = new PB().Box(0, 0, 0, w, h, d, wall).Box(0, 0, d / 2, w * 0.8f, 2.2f, 0.06f, H("#dff2ff"))
                .BoxC(new Vector3(0, 2.6f, d / 2 + 0.6f), new Vector3(w, 0.1f, 1.4f), awn, new Vector3(-20, 0, 0))
                .Box(0, 3.2f, d / 2, w * 0.7f, 0.8f, 0.1f, White).Box(0, h, 0, w, 0.25f, d, Gray);
            Windows(pb, w, d, h, 3f, 2.5f, H("#9cc7e6"), wall);
            return Fin(pb, Pick(r, ShopNames), parent, pos, rotY, Mathf.Max(w, d, h) * 0.85f, PropKind.Building, null, T.rpmHouse, wall);
        }

        public static GameObject Store(Transform parent, Vector3 pos, float rotY, int seed, float w, float d, string name, float h = 4.2f)
        {
            var r = new System.Random(seed);
            var band = Pick(r, Bright);
            var pb = new PB().Box(0, 0, 0, w, h, d, White).Box(0, h - 1.2f, 0, w + 0.05f, 0.7f, d + 0.05f, band)
                .Box(0, 0, d / 2, w * 0.7f, 2.4f, 0.06f, H("#dff2ff")).Box(0, h, 0, w, 0.2f, d, Gray);
            return Fin(pb, name, parent, pos, rotY, Mathf.Max(w, d) * 0.85f, PropKind.Building, null, T.rpmHouse, White);
        }

        public static GameObject School(Transform parent, Vector3 pos, float rotY, int seed)
        {
            float w = 56f, d = 14f, h = 13f;
            var pb = new PB().Box(0, 0, 0, w, h, d, H("#efe8da")).Box(0, h, 0, w + 0.4f, 0.4f, d + 0.4f, Gray);
            Windows(pb, w, d, h, 3.25f, 3.2f, H("#9cc7e6"), H("#d8d0c0"));
            pb.Box(0, h, 0, 5f, 4f, 5f, H("#efe8da")).Prism(12, 1f, 0, h + 1.2f, 2.55f, 2.2f, 0.1f, 2.2f, White, new Vector3(90, 0, 0));
            return Fin(pb, "学校", parent, pos, rotY, 45f, PropKind.Building, "school", T.rpmBuilding, H("#efe8da"));
        }

        public static GameObject Gym(Transform parent, Vector3 pos, float rotY)
        {
            var pb = new PB().Box(0, 0, 0, 30f, 9f, 22f, H("#e0dccf")).Prism(4, 0.6f, 0, 9f, 0, 31f, 4f, 23f, H("#4d6a8a"));
            Windows(pb, 30f, 22f, 6f, 6f, 4f, H("#9cc7e6"), H("#d0d0d0"));
            return Fin(pb, "体育館", parent, pos, rotY, 28f, PropKind.Building, "gym", T.rpmBuilding, H("#e0dccf"));
        }

        public static GameObject Danchi(Transform parent, Vector3 pos, float rotY, int seed)
        {
            var r = new System.Random(seed);
            float w = Rf(r, 38f, 50f), d = 10f, h = 15f;
            var c = Pick(r, new[] { H("#e8e2d0"), H("#d8dee6"), H("#e6d8c8") });
            var pb = new PB().Box(0, 0, 0, w, h, d, c);
            for (int f = 1; f < 5; f++) pb.Box(0, f * 3f, d / 2 + 0.5f, w, 0.15f, 1f, LightGray).Box(0, f * 3f + 0.15f, d / 2 + 1f, w, 0.9f, 0.08f, White);
            Windows(pb, w, d, h, 3f, 3.5f, H("#9cc7e6"), c);
            pb.Box(-w / 2 + 3f, h, 0, 3f, 1.5f, 3f, Gray);
            return Fin(pb, "団地", parent, pos, rotY, w * 0.8f, PropKind.Building, null, T.rpmBuilding, c);
        }

        static readonly string[] TowerNames = { "オフィスビル", "雑居ビル", "タワーマンション", "ホテル", "病院", "デパート", "銀行", "テレビ局" };

        public static GameObject Tower(Transform parent, Vector3 pos, float rotY, int seed, float w, float d, float h)
        {
            var r = new System.Random(seed);
            var c = Pick(r, TowerColors);
            var pb = new PB().Box(0, 0, 0, w, h, d, c);
            float floorH = h > 120f ? 8f : 4f;
            var glass = H("#6f8aa8");
            for (float y = floorH; y < h - 1f; y += floorH) pb.Box(0, y, 0, w + 0.1f, floorH * 0.35f, d + 0.1f, glass);
            if (r.NextDouble() < 0.5) pb.Box(0, h, 0, w * 0.4f, Mathf.Min(6f, h * 0.05f), d * 0.4f, Gray);
            if (r.NextDouble() < 0.3) pb.Box(0, h, 0, w * 0.7f, h * 0.15f, d * 0.7f, c);
            return Fin(pb, Pick(r, TowerNames), parent, pos, rotY, Mathf.Max(w, d, h * 0.7f), PropKind.Building, null, T.rpmBuilding, c);
        }

        public static GameObject Stadium(Transform parent, Vector3 pos, float rotY)
        {
            var pb = new PB().Prism(16, 0.9f, 0, 0, 0, 150f, 30f, 120f, H("#d8d8d8")).Prism(16, 1f, 0, 0, 0, 110f, 30.5f, 80f, H("#5aa84a"));
            return Fin(pb, "スタジアム", parent, pos, rotY, 120f, PropKind.Building, "stadium", T.rpmBuilding, H("#d8d8d8"));
        }

        public static GameObject RadioTower(Transform parent, Vector3 pos, float rotY)
        {
            var pb = new PB();
            float y = 0f, w = 60f;
            for (int i = 0; i < 12; i++)
            {
                float h = 26f;
                pb.Prism(4, 0.82f, 0, y, 0, w, h, w, i % 2 == 0 ? H("#e8452c") : White);
                y += h;
                w *= 0.82f;
                if (i == 5) pb.Box(0, y, 0, w * 1.6f, 10f, w * 1.6f, LightGray);
            }
            pb.Prism(6, 0.3f, 0, y, 0, 3f, 30f, 3f, White);
            return Fin(pb, "電波塔", parent, pos, rotY, 280f, PropKind.Building, "radiotower", T.rpmBuilding, H("#e8452c"));
        }

        public static GameObject Mountain(Transform parent, Vector3 pos, float rotY, int seed, float h, float baseW)
        {
            var r = new System.Random(seed);
            var g = Pick(r, new[] { H("#4f8a4a"), H("#5d9a55"), H("#6b8f4a"), H("#7a7a5a") });
            int sides = 6 + r.Next(3);
            var pb = new PB().Prism(sides, 0f, 0, 0, 0, baseW, h, baseW * Rf(r, 0.8f, 1.1f), g);
            if (h > 900f) pb.Prism(sides, 0f, 0, h * 0.72f, 0, baseW * 0.29f, h * 0.29f, baseW * 0.29f * 0.95f, White);
            return Fin(pb, Pick(r, new[] { "山", "裏山", "名もなき山", "高い山" }), parent, pos, rotY, Mathf.Max(h, baseW * 0.5f), PropKind.Nature, null, 0, g);
        }

        public static GameObject Castle(Transform parent, Vector3 pos, float rotY)
        {
            var stone = H("#9a9488");
            var roof = H("#3d4a55");
            var pb = new PB().Prism(4, 0.8f, 0, 0, 0, 80f, 20f, 70f, stone);
            float y = 20f, w = 50f, d = 42f;
            for (int i = 0; i < 4; i++)
            {
                pb.Box(0, y, 0, w, 10f, d, White).Prism(4, 0.55f, 0, y + 10f, 0, w + 8f, 5f, d + 8f, roof);
                y += 15f;
                w *= 0.75f;
                d *= 0.75f;
            }
            return Fin(pb, "お城", parent, pos, rotY, 80f, PropKind.Building, "castle", T.rpmBuilding, stone);
        }

        public static GameObject Windmill(Transform parent, Vector3 pos, float rotY)
        {
            var pb = new PB().Prism(10, 0.55f, 0, 0, 0, 8f, 120f, 8f, White).Box(0, 118f, 2f, 5f, 5f, 10f, White);
            for (int i = 0; i < 3; i++)
                pb.BoxC(new Vector3(0, 120.5f, 7.6f) + Quaternion.Euler(0, 0, i * 120f) * new Vector3(0, 28f, 0), new Vector3(3f, 56f, 0.8f), White, new Vector3(0, 0, i * 120f));
            return Fin(pb, "風車", parent, pos, rotY, 130f, PropKind.Building, "windmill", T.rpmBuilding, White);
        }

        public static GameObject Shrine(Transform parent, Vector3 pos, float rotY)
        {
            var pb = new PB().Box(0, 0, 0, 10f, 1f, 8f, Gray).Box(0, 1f, 0, 8f, 4f, 6f, H("#c0703a"))
                .Prism(4, 0.3f, 0, 5f, 0, 11f, 3f, 9f, H("#3d4a55")).Box(0, 1f, 3.01f, 3f, 3f, 0.1f, H("#5c3a19"));
            return Fin(pb, "お社", parent, pos, rotY, 9f, PropKind.Building, "shrine", T.rpmHouse, H("#c0703a"));
        }
    }
}
