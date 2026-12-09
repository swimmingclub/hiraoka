using System.Collections.Generic;
using UnityEngine;

namespace KotatsuGame
{
    /// <summary>Procedural content for each world cell. Deterministic: the same cell always looks the same.</summary>
    public static class CellGen
    {
        public class Ctx
        {
            public Transform root;
            public System.Random rng;
            public long baseId;
            public int idx;
            public HashSet<long> gone;
            public float minBulk, x0, z0, cell;
            public int ring;

            public float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            public bool Chance(float p) => rng.NextDouble() < p;

            /// <summary>Always uses up one id and one seed (so the layout never shifts), then builds unless filtered.</summary>
            public GameObject Put(float bulk, System.Func<int, GameObject> make)
            {
                long id = baseId + idx++;
                int seed = rng.Next();
                if (bulk < minBulk || gone.Contains(id)) return null;
                var go = make(seed);
                var p = go.GetComponent<Prop>();
                if (p) p.id = id;
                return go;
            }

            public GameObject Item(string id, float x, float z, float rot, float y = 0f, float scale = 1f)
                => Put(Factory.Bulk(id) * scale, s => Factory.Item(id, root, new Vector3(x, y, z), rot, s, scale));

            public GameObject Person(float x, float z, string name = null, float scale = -1f)
            {
                float rot = R(0f, 360f);
                return Put(scale > 0f ? 1.1f * scale : 0.8f, s => Factory.Person(root, new Vector3(x, 0, z), rot, s, name, scale));
            }

            public GameObject Pet(float x, float z, bool dog)
            {
                float rot = R(0f, 360f);
                return Put(dog ? 0.6f : 0.4f, s => Factory.Cat(root, new Vector3(x, 0, z), rot, s, dog));
            }

            public void Fence(Vector2 a, Vector2 b) => Factory.Fence(root, a, b, baseId, ref idx, gone, minBulk);

            public void Plate(Rect r, float y, Color c) => Factory.Plate(root, r, y, c);
        }

        public static void Generate(Ctx c)
        {
            switch (c.ring)
            {
                case 0: Ring1(c); break;
                case 1: Ring2(c); break;
                case 2: Ring3(c); break;
                default: Ring4(c); break;
            }
        }

        // ---------------- helpers ----------------

        static void Roads(Ctx c, float width, float scale)
        {
            float x0 = c.x0, z0 = c.z0, s = c.cell;
            float y = 0.02f * scale;
            c.Plate(new Rect(x0, z0, width, s), y, Factory.Asphalt);
            c.Plate(new Rect(x0 + width, z0, s - width, width), y, Factory.Asphalt);
            float lw = Mathf.Max(0.15f, width * 0.025f);
            for (float t = width + 2f * scale; t < s - 2f * scale; t += 6f * scale)
            {
                c.Plate(new Rect(x0 + width * 0.5f - lw * 0.5f, z0 + t, lw, 3f * scale), y + 0.01f * scale, Factory.White);
                c.Plate(new Rect(x0 + t, z0 + width * 0.5f - lw * 0.5f, 3f * scale, lw), y + 0.01f * scale, Factory.White);
            }
        }

        static void RoadTraffic(Ctx c, float width, int cars, int people, bool big)
        {
            for (int i = 0; i < cars; i++)
            {
                bool alongZ = c.Chance(0.5f);
                float t = c.R(width + 3f, c.cell - 3f);
                float lane = c.R(width * 0.2f, width * 0.8f);
                float x = alongZ ? c.x0 + lane : c.x0 + t;
                float z = alongZ ? c.z0 + t : c.z0 + lane;
                float rot = (alongZ ? 0f : 90f) + (c.Chance(0.5f) ? 180f : 0f);
                float roll = c.R(0f, 1f);
                string id = big && roll < 0.15f ? "bus" : big && roll < 0.3f ? "truck" : "car";
                c.Item(id, x, z, rot);
            }
            for (int i = 0; i < people; i++)
            {
                float t = c.R(2f, c.cell - 2f);
                bool alongZ = c.Chance(0.5f);
                c.Person(alongZ ? c.x0 + c.R(0.5f, width - 0.5f) : c.x0 + t, alongZ ? c.z0 + t : c.z0 + c.R(0.5f, width - 0.5f));
            }
        }

        static readonly string[] StreetBits = { "vending", "cone", "postbox", "busstop", "trash", "bicycle" };

        // ---------------- ring 1: 30 m residential lots ----------------

        static void Ring1(Ctx c)
        {
            Roads(c, 6f, 1f);
            var lot = new Rect(c.x0 + 6f, c.z0 + 6f, 24f, 24f);
            if (c.Chance(0.6f)) c.Item("pole", c.x0 + 6.4f, c.z0 + 6.4f, 0f);
            if (c.Chance(0.3f)) c.Item(StreetBits[c.rng.Next(StreetBits.Length)], c.x0 + 6.6f, c.z0 + c.R(8f, 28f), 90f);
            RoadTraffic(c, 6f, c.Chance(0.4f) ? 1 : 0, c.Chance(0.5f) ? 1 : 0, false);

            float roll = c.R(0f, 1f);
            if (roll < 0.55f) HouseLot(c, lot);
            else if (roll < 0.65f) ApartmentLot(c, lot);
            else if (roll < 0.75f) ParkLot(c, lot);
            else if (roll < 0.83f) KonbiniLot(c, lot);
            else if (roll < 0.91f) FieldLot(c, lot);
            else ParkingLot(c, lot);
        }

        public static void HouseLot(Ctx c, Rect lot)
        {
            float gate = lot.xMin + lot.width * 0.55f;
            c.Fence(new Vector2(lot.xMin + 0.3f, lot.yMin + 0.3f), new Vector2(gate, lot.yMin + 0.3f));
            c.Fence(new Vector2(gate + 4f, lot.yMin + 0.3f), new Vector2(lot.xMax - 0.3f, lot.yMin + 0.3f));
            c.Fence(new Vector2(lot.xMax - 0.3f, lot.yMin + 0.3f), new Vector2(lot.xMax - 0.3f, lot.yMax - 0.3f));
            c.Fence(new Vector2(lot.xMin + 0.3f, lot.yMin + 0.3f), new Vector2(lot.xMin + 0.3f, lot.yMax - 0.3f));
            if (c.Chance(0.5f)) c.Fence(new Vector2(lot.xMin + 0.3f, lot.yMax - 0.3f), new Vector2(lot.xMax - 0.3f, lot.yMax - 0.3f));

            float w = c.R(8f, Mathf.Min(12f, lot.width - 6f));
            float d = c.R(7f, Mathf.Min(10f, lot.height - 10f));
            float h = c.Chance(0.6f) ? 6.2f : 3.4f;
            var hp = new Vector3(lot.center.x + c.R(-1f, 1f), 0f, lot.yMax - 1.5f - d * 0.5f);
            c.Put(Mathf.Max(w, d) * 0.85f, s => Factory.House(c.root, hp, 180f, s, w, d, h));

            float frontZ = hp.z - d * 0.5f;
            if (c.Chance(0.5f)) c.Item("car", gate + 2f, lot.yMin + 3.2f, 0f);
            if (c.Chance(0.4f)) c.Item("bicycle", lot.xMin + 2f, frontZ - 1.5f, 90f);
            c.Item("tree", lot.xMin + 2f, lot.yMin + 2f, c.R(0f, 360f));
            if (c.Chance(0.5f)) c.Item("roundtree", lot.xMax - 2f, lot.yMax - 2f, 0f);
            int pots = c.rng.Next(1, 5);
            for (int i = 0; i < pots; i++) c.Item("flowerpot", hp.x - w * 0.4f + i * 0.6f, frontZ - 0.6f, 0f);
            c.Item("mailbox", gate - 0.6f, lot.yMin + 0.9f, 180f);
            if (c.Chance(0.5f)) c.Person(c.R(lot.xMin + 2f, lot.xMax - 2f), c.R(lot.yMin + 2f, frontZ - 1f));
            if (c.Chance(0.3f)) c.Pet(c.R(lot.xMin + 2f, lot.xMax - 2f), c.R(lot.yMin + 2f, frontZ - 1f), c.Chance(0.5f));
            if (c.Chance(0.2f)) c.Item("laundry", lot.xMin + 4f, frontZ - 2.5f, 0f);
            if (c.Chance(0.15f)) c.Item("kennel", lot.xMax - 2f, frontZ - 1f, 0f);
            if (c.Chance(0.3f)) c.Item("ball", c.R(lot.xMin + 2f, lot.xMax - 2f), lot.yMin + 2.5f, 0f);
        }

        static void ApartmentLot(Ctx c, Rect lot)
        {
            float w = c.R(16f, 20f);
            var p = new Vector3(lot.center.x, 0f, lot.yMax - 6f);
            c.Put(w * 0.85f, s => Factory.Apartment(c.root, p, 180f, s, w, 8f));
            for (int i = 0; i < 4; i++) c.Item("bicycle", lot.xMin + 3f + i * 1f, lot.yMin + 8f, 0f);
            for (int i = 0; i < 2; i++) c.Item("car", lot.xMin + 13f + i * 3f, lot.yMin + 4f, 0f);
            c.Item("trash", lot.xMax - 1.5f, lot.yMin + 2f, 0f);
            c.Person(lot.center.x, lot.yMin + 6f);
            c.Person(lot.center.x + 4f, lot.yMin + 9f);
        }

        static void ParkLot(Ctx c, Rect lot)
        {
            c.Plate(new Rect(lot.xMin + 9f, lot.yMin + 3f, 6f, 5f), 0.01f, Factory.Dirt);
            for (int i = 0; i < 6; i++) c.Item("roundtree", lot.xMin + c.R(1.5f, 22.5f), c.R(lot.yMin + 15f, lot.yMax - 1.5f), 0f);
            c.Item("bench", lot.xMin + 4f, lot.yMin + 10f, 0f);
            c.Item("bench", lot.xMin + 18f, lot.yMin + 10f, 0f);
            c.Item("slide", lot.xMin + 6f, lot.yMin + 5f, 0f);
            c.Item("swing", lot.xMin + 18f, lot.yMin + 5f, 0f);
            for (int i = 0; i < 3; i++) c.Person(c.R(lot.xMin + 4f, lot.xMax - 4f), c.R(lot.yMin + 3f, lot.yMin + 12f), "子ども", 0.72f);
            c.Item("vending", lot.xMax - 1.5f, lot.yMin + 1.5f, 180f);
            if (c.Chance(0.5f)) c.Pet(lot.center.x, lot.center.y, false);
        }

        static void KonbiniLot(Ctx c, Rect lot)
        {
            c.Plate(new Rect(lot.xMin, lot.yMin, lot.width, 11f), 0.01f, Factory.Concrete);
            var p = new Vector3(lot.center.x, 0f, lot.yMax - 6.5f);
            c.Put(12f * 0.85f, s => Factory.Store(c.root, p, 180f, s, 14f, 10f, "コンビニ"));
            int cars = c.rng.Next(1, 4);
            for (int i = 0; i < cars; i++) c.Item("car", lot.xMin + 3f + i * 3f, lot.yMin + 5f, 0f);
            for (int i = 0; i < 3; i++) c.Person(c.R(lot.xMin + 2f, lot.xMax - 2f), c.R(lot.yMin + 2f, lot.yMin + 10f));
            c.Item("vending", lot.xMax - 1.5f, lot.yMin + 10f, 180f);
            c.Item("trash", lot.xMax - 3f, lot.yMin + 10f, 0f);
            c.Item("bicycle", lot.xMin + 1.5f, lot.yMin + 9f, 90f);
        }

        static void FieldLot(Ctx c, Rect lot)
        {
            c.Plate(lot, 0.01f, Mats.Hex("#8a6a4a"));
            for (float x = lot.xMin + 1f; x < lot.xMax - 1f; x += 2f)
                c.Plate(new Rect(x, lot.yMin + 1f, 0.8f, lot.height - 2f), 0.12f, Factory.Green2);
            c.Item("scarecrow", lot.center.x, lot.center.y, 0f);
            c.Person(lot.xMin + 3f, lot.yMin + 3f, "農家さん", 1f);
            if (c.Chance(0.5f)) c.Item("truck", lot.xMax - 3f, lot.yMin + 5f, 0f);
        }

        static void ParkingLot(Ctx c, Rect lot)
        {
            c.Plate(lot, 0.01f, Factory.Asphalt);
            for (int i = 0; i < 8; i++)
            {
                float x = lot.xMin + 1.5f + i * 2.8f;
                c.Plate(new Rect(x - 0.05f, lot.yMin + 1f, 0.1f, 5f), 0.02f, Factory.White);
                c.Plate(new Rect(x - 0.05f, lot.yMax - 6f, 0.1f, 5f), 0.02f, Factory.White);
                if (c.Chance(0.65f)) c.Item("car", x + 1.4f, lot.yMin + 3.5f, 0f);
                if (c.Chance(0.65f)) c.Item("car", x + 1.4f, lot.yMax - 3.5f, 180f);
            }
            c.Person(lot.center.x, lot.center.y);
        }

        // ---------------- ring 2: 100 m town blocks ----------------

        static void Ring2(Ctx c)
        {
            const float road = 12f;
            Roads(c, road, 1.5f);
            c.Plate(new Rect(c.x0 + road, c.z0 + road, 2f, c.cell - road), 0.04f, Factory.Concrete);
            c.Plate(new Rect(c.x0 + road + 2f, c.z0 + road, c.cell - road - 2f, 2f), 0.04f, Factory.Concrete);
            for (float t = road + 5f; t < c.cell; t += 25f)
            {
                c.Item("pole", c.x0 + road + 1f, c.z0 + t, 0f);
                c.Item("pole", c.x0 + t, c.z0 + road + 1f, 0f);
            }
            RoadTraffic(c, road, c.rng.Next(2, 6), c.rng.Next(1, 4), true);
            if (c.Chance(0.5f)) c.Item("vending", c.x0 + road + 2.6f, c.z0 + c.R(20f, 90f), 90f);
            if (c.Chance(0.4f)) c.Item("busstop", c.x0 + road + 0.8f, c.z0 + c.R(20f, 90f), 90f);

            var inner = new Rect(c.x0 + road + 2f, c.z0 + road + 2f, c.cell - road - 2f, c.cell - road - 2f);
            float roll = c.R(0f, 1f);
            if (roll < 0.38f)
            {
                float lw = inner.width / 3f, lh = inner.height / 3f;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        HouseLot(c, new Rect(inner.xMin + i * lw, inner.yMin + j * lh, lw, lh));
            }
            else if (roll < 0.5f) SchoolBlock(c, inner);
            else if (roll < 0.65f) ShopStreet(c, inner);
            else if (roll < 0.75f) SuperBlock(c, inner);
            else if (roll < 0.88f) DanchiBlock(c, inner);
            else if (roll < 0.94f) ShrineBlock(c, inner);
            else BigPark(c, inner, 1f);
        }

        static void SchoolBlock(Ctx c, Rect r)
        {
            c.Plate(new Rect(r.xMin + 2f, r.yMin + 2f, r.width - 4f, r.height * 0.6f), 0.03f, Factory.Dirt);
            var sp = new Vector3(r.center.x + 8f, 0f, r.yMax - 10f);
            c.Put(45f, s => Factory.School(c.root, sp, 180f, s));
            var gp = new Vector3(r.xMin + 17f, 0f, r.yMax - 14f);
            c.Put(28f, s => Factory.Gym(c.root, gp, 90f));
            c.Item("goal", r.xMin + 10f, r.yMin + 25f, 90f);
            c.Item("goal", r.xMax - 10f, r.yMin + 25f, -90f);
            for (int i = 0; i < 14; i++) c.Person(c.R(r.xMin + 6f, r.xMax - 6f), c.R(r.yMin + 6f, r.yMin + r.height * 0.55f), "生徒", 0.75f);
            c.Person(r.center.x, r.yMin + 30f, "先生", 1f);
            c.Fence(new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), new Vector2(r.center.x - 4f, r.yMin + 0.5f));
            c.Fence(new Vector2(r.center.x + 4f, r.yMin + 0.5f), new Vector2(r.xMax - 0.5f, r.yMin + 0.5f));
            c.Fence(new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), new Vector2(r.xMin + 0.5f, r.yMax - 0.5f));
            for (int i = 0; i < 6; i++) c.Item("bicycle", r.xMax - 4f - i, r.yMin + 4f, 0f);
        }

        static readonly string[] ShopIds = { "vending", "bicycle", "cone", "trash", "flowerpot" };

        static void ShopStreet(Ctx c, Rect r)
        {
            c.Plate(new Rect(r.center.x - 4f, r.yMin, 8f, r.height), 0.03f, Mats.Hex("#b0a898"));
            foreach (int side in new[] { -1, 1 })
            {
                float z = r.yMin + 1f;
                while (z < r.yMax - 8f)
                {
                    float w = c.R(7f, 10f), d = c.R(8f, 12f);
                    var p = new Vector3(r.center.x + side * (4.5f + d * 0.5f), 0f, z + w * 0.5f);
                    float rot = side < 0 ? 90f : -90f;
                    c.Put(Mathf.Max(w, d, 9f) * 0.85f, s => Factory.Shop(c.root, p, rot, s, w, d));
                    z += w + 0.5f;
                }
            }
            for (int i = 0; i < 10; i++) c.Person(r.center.x + c.R(-3.5f, 3.5f), c.R(r.yMin + 2f, r.yMax - 2f));
            for (int i = 0; i < 6; i++) c.Item(ShopIds[c.rng.Next(ShopIds.Length)], r.center.x + c.R(-3.5f, 3.5f), c.R(r.yMin + 2f, r.yMax - 2f), c.R(0f, 360f));
            if (c.Chance(0.6f)) c.Pet(r.center.x, r.center.y, false);
        }

        static void SuperBlock(Ctx c, Rect r)
        {
            c.Plate(new Rect(r.xMin, r.yMin, r.width, r.height * 0.55f), 0.03f, Factory.Asphalt);
            var p = new Vector3(r.center.x, 0f, r.yMax - 17f);
            c.Put(34f, s => Factory.Store(c.root, p, 180f, s, 40f, 28f, "スーパー", 7f));
            for (int i = 0; i < 12; i++) if (c.Chance(0.75f)) c.Item("car", r.xMin + 5f + i * 3f, r.yMin + 8f + (i % 2) * 14f, 0f);
            for (int i = 0; i < 6; i++) c.Person(c.R(r.xMin + 4f, r.xMax - 4f), c.R(r.yMin + 4f, r.yMin + 40f), null, 1f);
            c.Item("vending", r.xMax - 4f, r.yMax - 32f, 180f);
            c.Item("vending", r.xMax - 5.2f, r.yMax - 32f, 180f);
        }

        static void DanchiBlock(Ctx c, Rect r)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(r.center.x + (i == 1 ? 8f : -4f), 0f, r.yMin + 14f + i * 26f);
                c.Put(38f, s => Factory.Danchi(c.root, p, 180f, s));
            }
            c.Item("slide", r.xMax - 8f, r.yMin + 26f, 0f);
            c.Item("swing", r.xMax - 8f, r.yMin + 34f, 0f);
            for (int i = 0; i < 4; i++) c.Item("car", r.xMin + 4f + i * 3f, r.yMin + 3f, 0f);
            for (int i = 0; i < 4; i++) c.Item("bicycle", r.xMin + 4f + i, r.yMin + 26f, 90f);
            for (int i = 0; i < 5; i++) c.Person(c.R(r.xMin + 3f, r.xMax - 3f), c.R(r.yMin + 3f, r.yMax - 3f));
        }

        static void ShrineBlock(Ctx c, Rect r)
        {
            c.Plate(new Rect(r.center.x - 2.5f, r.yMin, 5f, r.height - 20f), 0.03f, Mats.Hex("#d8d0c0"));
            c.Item("torii", r.center.x, r.yMin + 8f, 0f);
            var p = new Vector3(r.center.x, 0f, r.yMax - 16f);
            c.Put(9f, s => Factory.Shrine(c.root, p, 180f));
            for (int i = 0; i < 14; i++)
            {
                float x = c.R(r.xMin + 3f, r.xMax - 3f);
                if (Mathf.Abs(x - r.center.x) < 7f) x += 14f * Mathf.Sign(x - r.center.x + 0.01f);
                c.Item("tree", x, c.R(r.yMin + 3f, r.yMax - 3f), c.R(0f, 360f), 0f, c.R(1.5f, 2.4f));
            }
            c.Person(r.center.x + 2f, r.yMin + 20f, "神主さん", 1f);
            c.Pet(r.center.x - 3f, r.yMin + 25f, false);
        }

        static void BigPark(Ctx c, Rect r, float scale)
        {
            var pond = new Rect(r.center.x - r.width * 0.15f, r.center.y - r.height * 0.1f, r.width * 0.3f, r.height * 0.2f);
            c.Plate(pond, 0.05f * scale, Factory.Water);
            for (int i = 0; i < 12; i++)
            {
                float x = c.R(r.xMin + 3f * scale, r.xMax - 3f * scale), z = c.R(r.yMin + 3f * scale, r.yMax - 3f * scale);
                if (pond.Contains(new Vector2(x, z))) continue;
                c.Item("roundtree", x, z, 0f, 0f, scale * c.R(1.2f, 2f));
            }
            for (int i = 0; i < 4; i++) c.Item("bench", c.R(r.xMin + 5f, r.xMax - 5f), c.R(r.yMin + 5f, r.yMax - 5f), c.R(0f, 360f), 0f, scale);
            for (int i = 0; i < 6; i++) c.Person(c.R(r.xMin + 5f, r.xMax - 5f), c.R(r.yMin + 5f, r.yMax - 5f));
            for (int i = 0; i < 2; i++) c.Pet(c.R(r.xMin + 5f, r.xMax - 5f), c.R(r.yMin + 5f, r.yMax - 5f), c.Chance(0.5f));
        }

        // ---------------- ring 3: 500 m city blocks ----------------

        static void Ring3(Ctx c)
        {
            const float road = 40f;
            Roads(c, road, 6f);
            for (float t = road + 20f; t < c.cell; t += 60f)
            {
                c.Item("pole", c.x0 + road + 2f, c.z0 + t, 0f, 0f, 2f);
                c.Item("pole", c.x0 + t, c.z0 + road + 2f, 0f, 0f, 2f);
            }
            RoadTraffic(c, road, c.rng.Next(6, 12), 3, true);
            float sub = (c.cell - road) / 3f;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var r = new Rect(c.x0 + road + i * sub + 7f, c.z0 + road + j * sub + 7f, sub - 14f, sub - 14f);
                    c.Plate(new Rect(r.xMin - 7f, r.yMin - 7f, sub, 7f), 0.05f * 6f, Factory.Asphalt);
                    c.Plate(r, 0.04f * 6f, Mats.Hex("#a9a8a2"));
                    float roll = c.R(0f, 1f);
                    if (roll < 0.62f) Towers(c, r);
                    else if (roll < 0.7f)
                    {
                        var p = new Vector3(r.center.x, 0f, r.center.y);
                        c.Put(120f, s => Factory.Stadium(c.root, p, 0f));
                    }
                    else if (roll < 0.8f) BigPark(c, r, 3f);
                    else if (roll < 0.95f)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            var p = new Vector3(r.xMin + 25f + k * 45f, 0f, r.center.y + (k % 2) * 30f - 15f);
                            c.Put(38f, s => Factory.Danchi(c.root, p, 90f, s));
                        }
                    }
                    else
                    {
                        var p = new Vector3(r.center.x, 0f, r.center.y);
                        c.Put(280f, s => Factory.RadioTower(c.root, p, 0f));
                    }
                }
        }

        static void Towers(Ctx c, Rect r)
        {
            int n = c.rng.Next(1, 5);
            float half = r.width / 2f;
            for (int k = 0; k < n; k++)
            {
                float w = c.R(25f, 55f), d = c.R(25f, 55f), h = c.R(40f, 230f);
                float qx = (k % 2 == 0 ? -1f : 1f) * half * 0.5f, qz = (k < 2 ? -1f : 1f) * half * 0.5f;
                if (n == 1) { qx = 0f; qz = 0f; w *= 1.4f; d *= 1.4f; }
                var p = new Vector3(r.center.x + qx, 0f, r.center.y + qz);
                c.Put(Mathf.Max(w, d, h * 0.7f), s => Factory.Tower(c.root, p, 0f, s, w, d, h));
            }
        }

        // ---------------- ring 4: 2.5 km countryside, forever ----------------

        static void Ring4(Ctx c)
        {
            float s = c.cell;
            c.Plate(new Rect(c.x0, c.z0, 60f, s), 0.5f, Factory.Asphalt);
            c.Plate(new Rect(c.x0 + 60f, c.z0, s - 60f, 60f), 0.5f, Factory.Asphalt);
            for (int i = 0; i < 6; i++)
            {
                float rot = c.Chance(0.5f) ? 0f : 180f;
                c.Item(c.Chance(0.5f) ? "truck" : "bus", c.x0 + c.R(10f, 50f), c.z0 + c.R(80f, s - 80f), rot, 0f, c.R(1f, 6f));
            }
            var r = new Rect(c.x0 + 100f, c.z0 + 100f, s - 160f, s - 160f);
            float roll = c.R(0f, 1f);
            if (roll < 0.4f)
            {
                int n = c.rng.Next(1, 4);
                for (int i = 0; i < n; i++)
                {
                    float h = c.R(300f, 1800f);
                    float bw = Mathf.Min(h * c.R(1.4f, 2.4f), r.width * 0.8f);
                    var p = new Vector3(c.R(r.xMin + bw * 0.5f, r.xMax - bw * 0.5f), 0f, c.R(r.yMin + bw * 0.5f, r.yMax - bw * 0.5f));
                    c.Put(Mathf.Max(h, bw * 0.5f), sd => Factory.Mountain(c.root, p, 0f, sd, h, bw));
                }
            }
            else if (roll < 0.6f)
            {
                for (int i = 0; i < 40; i++)
                    c.Item(c.Chance(0.5f) ? "tree" : "roundtree", c.R(r.xMin, r.xMax), c.R(r.yMin, r.yMax), c.R(0f, 360f), 0f, c.R(12f, 40f));
                c.Person(r.center.x, r.center.y, "きこりさん", 1f);
            }
            else if (roll < 0.8f)
            {
                for (int i = 0; i < 28; i++)
                {
                    float w = c.R(20f, 50f), d = c.R(20f, 50f), h = c.R(15f, 80f);
                    var p = new Vector3(r.center.x + c.R(-500f, 500f), 0f, r.center.y + c.R(-500f, 500f));
                    c.Put(Mathf.Max(w, d, h * 0.7f), sd => Factory.Tower(c.root, p, 0f, sd, w, d, h));
                }
                if (c.Chance(0.5f))
                {
                    var p = new Vector3(r.center.x + 700f, 0f, r.center.y + 700f);
                    c.Put(80f, sd => Factory.Castle(c.root, p, 0f));
                }
            }
            else if (roll < 0.9f)
            {
                var lake = new Rect(r.center.x - 600f, r.center.y - 400f, 1200f, 800f);
                c.Plate(lake, 0.8f, Factory.Water);
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(lake.xMin + i * 400f, 0f, lake.yMax + 150f);
                    c.Put(130f, sd => Factory.Windmill(c.root, p, 0f));
                }
            }
            else
            {
                var p = new Vector3(r.center.x, 0f, r.center.y);
                c.Put(80f, sd => Factory.Castle(c.root, p, 0f));
                for (int i = 0; i < 8; i++)
                {
                    var q = new Vector3(r.center.x + c.R(-800f, 800f), 0f, r.center.y + c.R(-800f, 800f));
                    c.Put(130f, sd => Factory.Windmill(c.root, q, 0f));
                }
            }
        }
    }
}
