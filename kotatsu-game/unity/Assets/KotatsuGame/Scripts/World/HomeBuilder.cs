using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>
    /// Stage 1 "デカい家": a big family house (26 x 18 m, 9 rooms). Everything is placed by hand below.
    ///
    ///   z=9  +----------+-----------+-------------+
    ///        |  寝室     |  和室     |  台所        |
    ///   z=3  +---  -----+==ふすま===+---    ------+
    ///        |              廊下                   |
    ///   z=1  +---  --+=====ふすま======+-- -+-- -+
    ///        | 子供  ‖                 | トイレ|洗面 |
    ///        | 部屋  ‖     居間 ★      +----+-  -+
    ///        |      ‖                  ┆玄関 | 風呂 |
    ///   z=-9 +-窓---+---ガラス戸(縁側)--+-ドア-+----+
    ///       x=-13  -6                  5    9    13
    ///
    /// Fusuma break at 250 RPM, inner walls 600, glass 700. The outer walls are the stage boundary and never break.
    /// Enemies (family): 弟 居間, お姉ちゃん 子供部屋, おばあちゃん・おじいちゃん 和室, お父さん 寝室, お母さん 台所.
    /// Police come in through the 玄関 halfway through (GameManager).
    /// </summary>
    public static class HomeBuilder
    {
        public static readonly Rect HouseRect = new Rect(-13f, -9f, 26f, 18f);
        public static readonly Vector3 StartPos = new Vector3(-0.5f, 0f, -4.5f);
        public static readonly Vector3 PoliceDoor = new Vector3(7f, 0f, -7.6f);

        static readonly Color Tatami = Mats.Hex("#cfc57c"), Tatami2 = Mats.Hex("#c4bb70"), Wood = Mats.Hex("#c8955c"),
            Wood2 = Mats.Hex("#b98450"), Tile = Mats.Hex("#e8e0cc"), Stone = Mats.Hex("#a8a49a"), BathTile = Mats.Hex("#cfe6f0");

        /// <summary>Places things one by one. The seed only picks colour variants, so the layout is always the same.</summary>
        class Placer
        {
            public Transform root;
            public Tuning T;
            int n;

            public void Item(string id, float x, float z, float rot, float y = 0f, float scale = 1f)
                => Factory.Item(id, root, new Vector3(x, y, z), rot, n++ * 7919, scale);

            public void Items(string id, float rot, params float[] xz)
            {
                for (int i = 0; i + 1 < xz.Length; i += 2) Item(id, xz[i], xz[i + 1], rot + i * 37f);
            }

            public void Pet(float x, float z, bool dog) => Factory.Cat(root, new Vector3(x, 0f, z), n * 53f, n++ * 7919, dog);

            public void Enemy(string name, float x, float z, float rot, float scale, string shirt, string pants, string hair,
                int style, int item, int power, int dmg, float speed, string hit)
            {
                var go = Factory.Character(root, new Vector3(x, 0f, z), rot, name, scale,
                    Mats.Hex(shirt), Mats.Hex(pants), Mats.Hex(hair), style, item);
                KotatsuGame.Enemy.Make(go, power, dmg, speed, hit, T);
            }
        }

        public static void Build(Stage stage)
        {
            var root = stage.Root;
            var c = new Placer { root = root, T = Factory.T };
            Outside(root);
            Floors(root);
            Walls(root, stage.walls);
            Living(c);
            KidsRoom(c);
            Entrance(c);
            Bath(c);
            Corridor(c);
            Bedroom(c);
            Washitsu(c);
            Kitchen(c);
        }

        /// <summary>Police officers that burst in through the front door.</summary>
        public static void SpawnPolice(Transform root, int i)
        {
            var c = new Placer { root = root, T = Factory.T };
            c.Enemy("おまわりさん", PoliceDoor.x - 0.6f + i * 1.2f, PoliceDoor.z, 0f, 1f, "#3b5ba8", "#1f2a44", "#1b1b1b",
                1, 3, Factory.T.powerPolice, 120, 3.4f, "警棒でゴンッ！");
        }

        static void Outside(Transform root)
        {
            // garden seen through the windows: just coloured slabs, nothing to collide with
            Factory.Plate(root, new Rect(-40f, -35f, 80f, 70f), -0.01f, Factory.Grass);
            Factory.Plate(root, new Rect(-20f, -16f, 36f, 3f), 0.0f, Mats.Hex("#b8a886"));
            Factory.Plate(root, new Rect(11f, -18f, 6f, 8f), 0.0f, Factory.Concrete);
        }

        static void Floors(Transform root)
        {
            var pb = new PB();
            void F(float x0, float z0, float x1, float z1, Color col) => pb.Box((x0 + x1) / 2f, 0f, (z0 + z1) / 2f, x1 - x0, 0.03f, z1 - z0, col);
            void TatamiRoom(float x0, float z0, float x1, float z1)
            {
                F(x0, z0, x1, z1, Mats.Hex("#4a3b22"));
                int k = 0;
                for (float x = x0; x < x1 - 0.1f; x += 1.8f)
                    for (float z = z0; z < z1 - 0.1f; z += 0.9f)
                    {
                        float w = Mathf.Min(1.8f, x1 - x), d = Mathf.Min(0.9f, z1 - z);
                        pb.Box(x + w / 2f, 0.03f, z + d / 2f, w - 0.04f, 0.02f, d - 0.04f, (k++ % 3) == 0 ? Tatami2 : Tatami);
                    }
            }
            TatamiRoom(-6f, -9f, 5f, 1f);            // 居間
            TatamiRoom(-5f, 3f, 3f, 9f);             // 和室
            F(-13f, -9f, -6f, 1f, Wood);             // 子供部屋
            F(-13f, 1f, 13f, 3f, Wood2);             // 廊下
            F(-13f, 3f, -5f, 9f, Wood);              // 寝室
            F(3f, 3f, 13f, 9f, Tile);                // 台所
            F(5f, -9f, 9f, -4f, Stone);              // 玄関
            F(5f, -4f, 9f, 1f, Tile);                // トイレ
            F(9f, -9f, 13f, 1f, BathTile);           // 洗面・風呂
            F(-13.3f, -9.3f, 13.3f, 9.3f, Mats.Hex("#6b5a40")); // foundation edge
            pb.Box(-1f, 0f, -10f, 8f, 0.35f, 1f, Mats.Hex("#a07446")); // 縁側
            for (float z = -15f; z < -9.5f; z += 1.2f) pb.Box(7f, 0f, z, 1.2f, 0.04f, 0.9f, Stone); // 飛び石
            var go = pb.Make("floors", root, Vector3.zero, 0f, null, false);
            go.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Walls(Transform root, List<Transform> reg)
        {
            var E = Factory.WallType.Exterior; var I = Factory.WallType.Interior; var Fu = Factory.WallType.Fusuma;
            var G = Factory.WallType.Glass; var D = Factory.WallType.Door;
            void W(float ax, float az, float bx, float bz, Factory.WallType t) => Factory.Wall(root, new Vector2(ax, az), new Vector2(bx, bz), t, reg);
            void Out(float ax, float az, float bx, float bz, Factory.WallType t) => Factory.Wall(root, new Vector2(ax, az), new Vector2(bx, bz), t, reg, solid: true);

            // exterior (stage boundary, unbreakable): south
            Out(-13, -9, -11, -9, E); Out(-11, -9, -8, -9, G); Out(-8, -9, -5, -9, E);
            Out(-5, -9, 3, -9, G); Out(3, -9, 6, -9, E); Out(6, -9, 8, -9, D); Out(8, -9, 13, -9, E);
            // north
            Out(-13, 9, -10, 9, E); Out(-10, 9, -8, 9, G); Out(-8, 9, 0, 9, E); Out(0, 9, 2, 9, G); Out(2, 9, 7, 9, E); Out(7, 9, 9, 9, G); Out(9, 9, 13, 9, E);
            // west / east
            Out(-13, -9, -13, -6, E); Out(-13, -6, -13, -4, G); Out(-13, -4, -13, 5, E); Out(-13, 5, -13, 7, G); Out(-13, 7, -13, 9, E);
            Out(13, -9, 13, 5, E); Out(13, 5, 13, 7, G); Out(13, 7, 13, 9, E);

            // interior: south rooms / corridor (z = 1)
            W(-13, 1, -8, 1, I); W(-7, 1, -6, 1, I); W(-6, 1, 5, 1, Fu);
            W(5, 1, 6.5f, 1, I); W(7.5f, 1, 9, 1, I); W(9, 1, 10.5f, 1, I); W(11.5f, 1, 13, 1, I);
            W(-6, -9, -6, 1, Fu);                    // 子供部屋 | 居間
            W(5, -9, 5, -7, I); W(5, -6, 5, 1, I);   // 居間 | 玄関・トイレ
            W(5, -4, 9, -4, I);                      // 玄関 | トイレ
            W(9, -9, 9, 1, I);                       // | 洗面・風呂
            W(9, -4, 10, -4, I); W(11, -4, 13, -4, I);
            // north rooms / corridor (z = 3)
            W(-13, 3, -9, 3, I); W(-8, 3, -5, 3, I); W(-5, 3, 3, 3, Fu); W(3, 3, 5, 3, I); W(7, 3, 13, 3, I);
            W(-5, 3, -5, 9, I); W(3, 3, 3, 9, I);
        }

        // ---------------- rooms ----------------

        static void Living(Placer c)
        {
            var k = StartPos;
            c.Item("zabuton", k.x - 1.5f, k.z, 10f);
            c.Item("zabuton", k.x + 1.5f, k.z, -5f);
            c.Item("zabuton", k.x, k.z + 1.5f, 3f);
            c.Item("zabuton", k.x, k.z - 1.5f, 20f);
            c.Items("mikan", 0f, -2.6f, -4.2f, 1.6f, -4.8f, -0.2f, -2.9f, -1.1f, -6.3f, 0.9f, -6.0f,
                -4.3f, -1.5f, 3.2f, -2.0f, -3.4f, -7.8f, 2.2f, -8.3f, -4.8f, -4.9f, 3.7f, -6.8f, 0.4f, -0.4f);
            c.Item("tvstand", 4.45f, -4.5f, -90f);
            c.Item("tv", 4.45f, -4.5f, -90f, 0.45f);
            c.Item("remote", 1.5f, -3.2f, 30f);
            c.Item("newspaper", -2.6f, -2.6f, 20f);
            c.Item("cup", -2f, -6f, 0f);
            c.Item("cup", 1.3f, -6.3f, 0f);
            c.Item("tansu", -5.65f, -0.6f, 90f);
            c.Item("shelf", -5.75f, -7.2f, 90f);
            c.Item("plant", 4.4f, -8.4f, 0f);
            c.Item("plant", 4.4f, 0.4f, 0f);
            c.Items("book", 0f, -4.6f, -7.6f, -3.8f, -6.5f, -2.5f, -7.9f, -4.9f, -6.2f, -3.1f, -7.1f);
            c.Items("toyblock", 0f, 1.2f, -8.0f, 1.7f, -7.4f, 2.6f, -8.5f, 3.3f, -7.6f);
            c.Item("ball", 3f, -2.5f, 0f);
            c.Item("slippers", -4.5f, 0.3f, 0f);
            c.Pet(-3.5f, -7.5f, false);
            // 弟: weak from the start (250 RPM). Runs away — the first one to catch.
            c.Enemy("弟", 2.5f, -7.5f, -30f, 0.72f, "#f2a541", "#3b5b7a", "#2b2018", 0, 0, c.T.powerBrother, 40, 2.6f, "パンチ！");
        }

        static void KidsRoom(Placer c)
        {
            c.Item("desk", -12.4f, -2f, 90f);
            c.Item("bed", -11.5f, -7f, 0f);
            c.Item("randoseru", -10f, -3f, 40f);
            c.Item("shelf", -9.5f, 0.6f, 180f);
            c.Items("toyblock", 0f, -11.6f, -4.4f, -10.8f, -1.6f, -8.4f, -2.6f, -7.6f, -4.7f, -9.9f, -0.9f, -11.2f, -3.3f);
            c.Item("ball", -8f, -6f, 0f);
            c.Item("ball", -7.2f, -2f, 0f);
            c.Item("plush", -12.3f, -4.5f, 90f);
            c.Item("plush", -9f, -8.2f, 0f);
            c.Item("game", -8.5f, -4f, 0f);
            c.Items("book", 0f, -11.8f, -1.2f, -9.4f, -6.4f, -7.4f, -7.6f, -10.6f, -5.2f);
            c.Enemy("お姉ちゃん", -9f, -5f, 60f, 0.85f, "#e57aa6", "#4a4a6a", "#4a2c2a", 0, 0, c.T.powerSister, 60, 3.0f, "キック！");
        }

        static void Entrance(Placer c)
        {
            c.Items("shoes", 0f, 6f, -8.2f, 6.6f, -8.3f, 7.2f, -8.1f, 7.8f, -8.25f);
            c.Item("shoerack", 8.6f, -6.2f, -90f);
            c.Item("umbrella", 8.7f, -4.6f, 0f);
            c.Item("umbrella", 8.5f, -4.8f, 0f);
            c.Pet(6.2f, -5.2f, true);
            // トイレ
            c.Item("toilet", 8.5f, -1.5f, -90f);
            c.Item("slippers", 7f, -1.5f, -90f);
        }

        static void Bath(Placer c)
        {
            c.Item("bathtub", 12f, -6.5f, 0f);
            c.Item("washer", 12.5f, -1.5f, -90f);
            c.Item("washbasin", 9.6f, -0.6f, 90f);
            c.Item("basket", 11f, -2.5f, 0f);
        }

        static void Corridor(Placer c)
        {
            c.Item("vacuum", -3f, 2f, 90f);
            c.Item("slippers", 3f, 2f, 0f);
            c.Item("slippers", -10f, 2.2f, 0f);
            c.Item("plant", 12.4f, 2.4f, 0f);
        }

        static void Bedroom(Placer c)
        {
            c.Item("futon", -11f, 6f, 0f);
            c.Item("futon", -9.6f, 6f, 0f);
            c.Item("tansu", -5.65f, 6f, -90f);
            c.Item("plant", -12.4f, 8.4f, 0f);
            c.Item("book", -8f, 4f, 20f);
            c.Item("newspaper", -7.4f, 7.6f, 70f);
            c.Enemy("お父さん", -8f, 6f, 90f, 1f, "#8c8c8c", "#3a3a3a", "#3a3a3a", 0, 0, c.T.powerFather, 110, 3.2f, "新聞でバシッ！");
        }

        static void Washitsu(Placer c)
        {
            c.Item("butsudan", -1f, 8.6f, 180f);
            c.Item("lowtable", -1f, 5.5f, 0f);
            c.Item("zabuton", -2.3f, 5.5f, 0f);
            c.Item("zabuton", 0.3f, 5.5f, 10f);
            c.Item("zabuton", -1f, 4.2f, 0f);
            c.Item("cup", -1.2f, 5.5f, 0f, 0.33f);
            c.Item("cup", -0.8f, 5.6f, 0f, 0.33f);
            c.Items("mikan", 0f, -3.6f, 7.4f, 1.4f, 4.6f, -2.8f, 3.9f, 0.6f, 7.9f);
            c.Enemy("おばあちゃん", 1.2f, 6.5f, -90f, 0.9f, "#a77bca", "#5a4a6a", "#d9d9d9", 2, 0, c.T.powerGrandma, 70, 2.2f, "杖でポカッ！");
            c.Enemy("おじいちゃん", -3.6f, 6.6f, 90f, 0.92f, "#6b7b5b", "#4a4a3a", "#cfcfcf", 0, 0, c.T.powerGrandpa, 80, 2.4f, "げんこつ！");
        }

        static void Kitchen(Placer c)
        {
            c.Item("fridge", 12.4f, 8.5f, 180f);
            c.Item("sink", 8f, 8.6f, 180f);
            c.Item("ricecooker", 9f, 8.6f, 0f, 0.88f);
            c.Item("microwave", 10.6f, 8.6f, 180f);
            c.Item("dtable", 7f, 5.6f, 0f);
            c.Item("chair", 6.4f, 4.8f, 0f);
            c.Item("chair", 7.6f, 4.8f, 0f);
            c.Item("chair", 6.4f, 6.4f, 180f);
            c.Item("chair", 7.6f, 6.4f, 180f);
            for (int i = 0; i < 3; i++) c.Item("plate", 6.5f + i * 0.5f, 5.6f, 0f, 0.73f);
            c.Item("pot", 9.6f, 8.6f, 0f, 0.92f);
            c.Item("trash", 3.6f, 8.5f, 0f);
            c.Items("mikan", 0f, 10.4f, 4.2f, 11.2f, 5.0f);
            // お母さん: the strongest in the house. Get to 1800 RPM before going into the kitchen.
            c.Enemy("お母さん", 5f, 7f, 180f, 1f, "#e8a0a0", "#6b4a6b", "#4a2c2a", 2, 2, c.T.powerMother, 160, 3.6f, "おたまでバシッ！");
        }
    }
}
