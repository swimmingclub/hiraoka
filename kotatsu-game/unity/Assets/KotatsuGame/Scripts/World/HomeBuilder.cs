using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>
    /// The big family house where the game starts (26 x 18 m, 9 rooms) plus its yard.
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
    /// Fusuma break at 250 RPM, glass at 700, inner walls 600, outer walls 900, the yard fence 1200.
    /// </summary>
    public static class HomeBuilder
    {
        static readonly Color Tatami = Mats.Hex("#cfc57c"), Tatami2 = Mats.Hex("#c4bb70"), Wood = Mats.Hex("#c8955c"),
            Wood2 = Mats.Hex("#b98450"), Tile = Mats.Hex("#e8e0cc"), Stone = Mats.Hex("#a8a49a"), BathTile = Mats.Hex("#cfe6f0");

        public static void Build(Transform root, World world)
        {
            var c = new CellGen.Ctx
            {
                root = root,
                rng = new System.Random(20261209),
                baseId = World.Key(World.HomeRing, 0, 0) << 12,
                gone = new HashSet<long>(),
                minBulk = 0f,
                x0 = -World.HomeHalf,
                z0 = -World.HomeHalf,
                cell = World.HomeHalf * 2f,
                ring = World.HomeRing,
            };
            Floors(root);
            Walls(root, world.houseWalls);
            Living(c);
            Rooms(c);
            Yard(c);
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
            for (float z = -19.5f; z < -9.5f; z += 1.2f) pb.Box(7f, 0f, z, 1.2f, 0.04f, 0.9f, Stone); // 飛び石
            var go = pb.Make("floors", root, Vector3.zero, 0f, null, false);
            go.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Walls(Transform root, List<Transform> reg)
        {
            var E = Factory.WallType.Exterior; var I = Factory.WallType.Interior; var Fu = Factory.WallType.Fusuma;
            var G = Factory.WallType.Glass; var D = Factory.WallType.Door;
            void W(float ax, float az, float bx, float bz, Factory.WallType t) => Factory.Wall(root, new Vector2(ax, az), new Vector2(bx, bz), t, reg);

            // exterior: south
            W(-13, -9, -11, -9, E); W(-11, -9, -8, -9, G); W(-8, -9, -5, -9, E);
            W(-5, -9, 3, -9, G); W(3, -9, 6, -9, E); W(6, -9, 8, -9, D); W(8, -9, 13, -9, E);
            // north
            W(-13, 9, -10, 9, E); W(-10, 9, -8, 9, G); W(-8, 9, 0, 9, E); W(0, 9, 2, 9, G); W(2, 9, 7, 9, E); W(7, 9, 9, 9, G); W(9, 9, 13, 9, E);
            // west / east
            W(-13, -9, -13, -6, E); W(-13, -6, -13, -4, G); W(-13, -4, -13, 5, E); W(-13, 5, -13, 7, G); W(-13, 7, -13, 9, E);
            W(13, -9, 13, 5, E); W(13, 5, 13, 7, G); W(13, 7, 13, 9, E);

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

        static void Living(CellGen.Ctx c)
        {
            var k = World.StartPos;
            c.Item("zabuton", k.x - 1.5f, k.z, 10f);
            c.Item("zabuton", k.x + 1.5f, k.z, -5f);
            c.Item("zabuton", k.x, k.z + 1.5f, 3f);
            c.Item("zabuton", k.x, k.z - 1.5f, 20f);
            for (int i = 0; i < 10; i++) c.Item("mikan", c.R(-5f, 4f), c.R(-8.5f, 0.5f), 0f);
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
            for (int i = 0; i < 5; i++) c.Item("book", c.R(-5f, -2f), c.R(-8f, -6f), c.R(0f, 360f));
            for (int i = 0; i < 4; i++) c.Item("toyblock", c.R(1f, 3.5f), c.R(-8.5f, -7f), c.R(0f, 360f));
            c.Item("ball", 3f, -2.5f, 0f);
            c.Item("slippers", -4.5f, 0.3f, 0f);
            c.Put(1.1f, s => Factory.Person(c.root, new Vector3(-3f, 0, -3f), 120f, s, "お父さん", 1f, Mats.Hex("#8c8c8c"), Mats.Hex("#3a3a3a")));
            c.Put(0.8f, s => Factory.Person(c.root, new Vector3(2f, 0, -7f), -30f, s, "弟", 0.72f, Mats.Hex("#f2a541")));
            c.Put(1.0f, s => Factory.Person(c.root, new Vector3(2.5f, 0, -1.5f), -120f, s, "おばあちゃん", 0.9f, Mats.Hex("#a77bca"), Mats.Hex("#d9d9d9")));
            c.Pet(-3.5f, -7.5f, false);
        }

        static void Rooms(CellGen.Ctx c)
        {
            // 子供部屋
            c.Item("desk", -12.4f, -2f, 90f);
            c.Item("bed", -11.5f, -7f, 0f);
            c.Item("randoseru", -10f, -3f, 40f);
            c.Item("shelf", -9.5f, 0.6f, 180f);
            for (int i = 0; i < 6; i++) c.Item("toyblock", c.R(-12f, -7f), c.R(-5f, -1f), c.R(0f, 360f));
            c.Item("ball", -8f, -6f, 0f);
            c.Item("ball", -7.2f, -2f, 0f);
            c.Item("plush", -12.3f, -4.5f, 90f);
            c.Item("plush", -9f, -8.2f, 0f);
            c.Item("game", -8.5f, -4f, 0f);
            for (int i = 0; i < 4; i++) c.Item("book", c.R(-12f, -7f), c.R(-8f, -1f), c.R(0f, 360f));
            c.Put(0.9f, s => Factory.Person(c.root, new Vector3(-9f, 0, -5f), 60f, s, "お姉ちゃん", 0.85f, Mats.Hex("#e57aa6")));
            // 玄関
            for (int i = 0; i < 4; i++) c.Item("shoes", 6f + i * 0.6f, -8.2f, c.R(-20f, 20f));
            c.Item("shoerack", 8.6f, -6.2f, -90f);
            c.Item("umbrella", 8.7f, -4.6f, 0f);
            c.Item("umbrella", 8.5f, -4.8f, 0f);
            // トイレ
            c.Item("toilet", 8.5f, -1.5f, -90f);
            c.Item("slippers", 7f, -1.5f, -90f);
            // 洗面・風呂
            c.Item("bathtub", 12f, -6.5f, 0f);
            c.Item("washer", 12.5f, -1.5f, -90f);
            c.Item("washbasin", 9.6f, -0.6f, 90f);
            c.Item("basket", 11f, -2.5f, 0f);
            // 廊下
            c.Item("vacuum", -3f, 2f, 90f);
            c.Item("slippers", 3f, 2f, 0f);
            c.Item("slippers", -10f, 2.2f, 0f);
            // 寝室
            c.Item("futon", -11f, 6f, 0f);
            c.Item("futon", -9.6f, 6f, 0f);
            c.Item("tansu", -5.65f, 6f, -90f);
            c.Item("plant", -12.4f, 8.4f, 0f);
            c.Item("book", -8f, 4f, 20f);
            // 和室
            c.Item("butsudan", -1f, 8.6f, 180f);
            c.Item("lowtable", -1f, 5.5f, 0f);
            c.Item("zabuton", -2.3f, 5.5f, 0f);
            c.Item("zabuton", 0.3f, 5.5f, 10f);
            c.Item("zabuton", -1f, 4.2f, 0f);
            c.Item("cup", -1.2f, 5.5f, 0f, 0.33f);
            c.Item("cup", -0.8f, 5.6f, 0f, 0.33f);
            for (int i = 0; i < 4; i++) c.Item("mikan", c.R(-4f, 2f), c.R(4f, 8f), 0f);
            c.Put(1.0f, s => Factory.Person(c.root, new Vector3(1.2f, 0, 6.5f), -90f, s, "おじいちゃん", 0.92f, Mats.Hex("#6b7b5b"), Mats.Hex("#cfcfcf")));
            // 台所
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
            c.Put(1.1f, s => Factory.Person(c.root, new Vector3(5f, 0, 7f), 180f, s, "お母さん", 1f, Mats.Hex("#e8a0a0"), Mats.Hex("#4a2c2a"), true));
        }

        static void Yard(CellGen.Ctx c)
        {
            const float X0 = -22f, X1 = 22f, Z0 = -20f, Z1 = 16f;
            // fence with a gate (front path) and a carport gap
            c.Fence(new Vector2(X0, Z0), new Vector2(5.5f, Z0));
            c.Fence(new Vector2(9.5f, Z0), new Vector2(11f, Z0));
            c.Fence(new Vector2(17f, Z0), new Vector2(X1, Z0));
            c.Fence(new Vector2(X0, Z0), new Vector2(X0, Z1));
            c.Fence(new Vector2(X1, Z0), new Vector2(X1, Z1));
            c.Fence(new Vector2(X0, Z1), new Vector2(X1, Z1));

            c.Plate(new Rect(11f, -20f, 6f, 9f), 0.02f, Factory.Concrete);
            c.Item("car", 14f, -15f, 0f);
            c.Item("bicycle", 10f, -11.5f, 90f);
            c.Item("bicycle", 10.8f, -11.5f, 90f);
            c.Item("tree", -18f, -16f, 0f);
            c.Item("tree", -19f, 12f, 40f);
            c.Item("tree", 18.5f, 11f, 80f);
            c.Item("roundtree", -8f, -17f, 0f);
            c.Item("roundtree", 3f, 13f, 0f);
            for (int i = 0; i < 6; i++) c.Item("flowerpot", -4.5f + i * 1.3f, -10.9f, 0f);
            c.Item("laundry", -10f, -13f, 0f);
            c.Item("kennel", -17f, -6f, 90f);
            c.Pet(-15.5f, -7f, true);
            c.Item("mailbox", 9.9f, -19.4f, 180f);
            c.Item("ball", -2f, -15f, 0f);
            c.Item("plant", 9.5f, -10f, 0f);
            c.Item("cone", 17.5f, -19f, 0f);
            for (int i = 0; i < 3; i++) c.Item("flowerpot", -14f + i * 0.8f, 14.8f, 0f);
            c.Item("trash", 12.5f, -10.3f, 0f);

            // street south of the house (still inside the hand-made area)
            c.Plate(new Rect(-30f, -27f, 60f, 6f), 0.02f, Factory.Asphalt);
            c.Plate(new Rect(23f, -21f, 6f, 51f), 0.02f, Factory.Asphalt);
            for (float x = -28f; x < 28f; x += 6f) c.Plate(new Rect(x, -24.1f, 3f, 0.2f), 0.03f, Factory.White);
            c.Item("pole", -20f, -20.6f, 0f);
            c.Item("pole", 0f, -20.6f, 0f);
            c.Item("pole", 22.6f, -20.6f, 0f);
            c.Item("vending", 24f, -19.2f, 180f);
            c.Item("vending", 25.1f, -19.2f, 180f);
            c.Item("postbox", -12f, -20.8f, 0f);
            c.Item("car", -10f, -25.5f, 90f);
            c.Item("cone", 2f, -22f, 0f);
            c.Item("cone", 2.6f, -22f, 0f);
            c.Person(-4f, -23f);
            c.Person(5f, -25f);
            c.Person(26f, 0f, "ジョギングの人", 1f);
            c.Pet(20f, -24f, false);
            c.Item("roundtree", -26f, 5f, 0f);
            c.Item("roundtree", -26f, 20f, 0f);
            c.Item("tree", 0f, 25f, 0f);
            c.Item("tree", -12f, 26f, 0f);
            c.Item("scarecrow", 14f, 24f, 0f);
        }
    }
}
