// ============================================================================
// GRINNERS — каталог аксессуаров. ВСЁ БЕСПЛАТНО: предметы зарабатываются
// игрой (задания, секреты, время, паркур) или покупаются за бананы 🍌,
// которую нельзя купить за реальные деньги. Модели строятся процедурно
// в рантайме (редактируемые исходники Blender — в Assets/Characters/Source).
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Object;

namespace Grinner.Character
{
    public enum UnlockKind { Default, Bananas, Achievement, Secret, Playtime }
    public enum Rarity { Common, Rare, Epic, Legendary }

    public class AccessoryDef
    {
        public string id;
        public string title;
        public string slot;        // head / face / back / neck / wings / hand / effect
        public Rarity rarity;
        public UnlockKind unlockKind;
        public int bananaPrice;
        public string unlockRef;   // id задания / "mapId:spotId"
        public string howTo;
        public Color color;
        public string builder;

        public Color RarityColor => rarity switch
        {
            Rarity.Common => new Color(0.6f, 0.65f, 0.7f),
            Rarity.Rare => new Color(0.35f, 0.6f, 0.95f),
            Rarity.Epic => new Color(0.7f, 0.4f, 0.95f),
            _ => new Color(1f, 0.75f, 0.25f)
        };

        public string RarityRu => rarity switch
        {
            Rarity.Common => "обычный",
            Rarity.Rare => "редкий",
            Rarity.Epic => "эпический",
            _ => "легендарный"
        };
    }

    public static class AccessoryCatalog
    {
        static List<AccessoryDef> all;

        public static List<AccessoryDef> All()
        {
            if (all != null) return all;
            all = new List<AccessoryDef>();

            void Add(string id, string title, string slot, Rarity r, UnlockKind uk, int price,
                      string unlockRef, string howTo, Color c, string builder)
                => all.Add(new AccessoryDef
                {
                    id = id, title = title, slot = slot, rarity = r, unlockKind = uk,
                    bananaPrice = price, unlockRef = unlockRef, howTo = howTo, color = c, builder = builder
                });

            // ---- головные уборы ----
            Add("acc_cap_red", "Кепка", "head", Rarity.Common, UnlockKind.Default, 0, null, "Выдаётся всем с первого запуска",
                new Color(0.85f, 0.2f, 0.2f), "cap");
            Add("acc_cap_blue", "Кепка (синяя)", "head", Rarity.Common, UnlockKind.Bananas, 40, null, "Купить за бананы",
                new Color(0.25f, 0.45f, 0.9f), "cap");
            Add("acc_beanie", "Шапка", "head", Rarity.Common, UnlockKind.Bananas, 60, null, "Купить за бананы",
                new Color(0.3f, 0.6f, 0.9f), "beanie");
            Add("acc_tophat", "Цилиндр", "head", Rarity.Rare, UnlockKind.Bananas, 150, null, "Купить за бананы",
                new Color(0.12f, 0.12f, 0.15f), "tophat");
            Add("acc_party", "Колпак", "head", Rarity.Common, UnlockKind.Bananas, 50, null, "Купить за бананы",
                new Color(0.65f, 0.35f, 0.9f), "partyhat");
            Add("acc_crown", "Корона", "head", Rarity.Legendary, UnlockKind.Achievement, 0, "secret20",
                "Задание «Искатель»: найди 20 секретов", new Color(0.95f, 0.78f, 0.25f), "crown");
            Add("acc_halo", "Нимб", "head", Rarity.Legendary, UnlockKind.Achievement, 0, "secret50",
                "Задание «Легенда тайн»: найди 50 секретов", new Color(1f, 0.9f, 0.4f), "halo");
            Add("acc_antenna", "Антенна", "head", Rarity.Rare, UnlockKind.Bananas, 120, null, "Купить за бананы",
                new Color(0.6f, 0.62f, 0.68f), "antenna");
            Add("acc_bananahat", "Банана-шляпа", "head", Rarity.Epic, UnlockKind.Achievement, 0, "maps10",
                "Задание «Коллекционер миров»: посети все 10 карт", new Color(0.95f, 0.82f, 0.25f), "bananahat");
            Add("acc_horns", "Рожки", "head", Rarity.Epic, UnlockKind.Achievement, 0, "climb500",
                "Задание «Паук»: взберись на 500 метров", new Color(0.7f, 0.15f, 0.2f), "horns");
            Add("acc_santa", "Новогодний колпак", "head", Rarity.Rare, UnlockKind.Secret, 0, "backrooms:santa",
                "Секрет на карте Backrooms", new Color(0.9f, 0.2f, 0.2f), "santa");
            Add("acc_chef", "Шапок шефа", "head", Rarity.Rare, UnlockKind.Bananas, 140, null, "Купить за бананы",
                new Color(0.95f, 0.95f, 0.92f), "chef");
            Add("acc_propeller", "Пропеллер-шапка", "head", Rarity.Epic, UnlockKind.Bananas, 220, null, "Купить за бананы",
                new Color(0.95f, 0.6f, 0.2f), "propeller");
            Add("acc_flowercrown", "Веерок из цветов", "head", Rarity.Rare, UnlockKind.Bananas, 110, null, "Купить за бананы",
                new Color(0.95f, 0.55f, 0.75f), "flowercrown");

            // ---- лицо ----
            Add("acc_glasses", "Очки", "face", Rarity.Common, UnlockKind.Default, 0, null, "Выдаётся всем",
                new Color(0.15f, 0.15f, 0.18f), "glasses");
            Add("acc_shades", "Тёмные очки", "face", Rarity.Rare, UnlockKind.Bananas, 90, null, "Купить за бананы",
                new Color(0.05f, 0.05f, 0.07f), "sunglasses");
            Add("acc_mask", "Маска", "face", Rarity.Rare, UnlockKind.Bananas, 100, null, "Купить за бананы",
                new Color(0.2f, 0.2f, 0.28f), "mask");

            // ---- шея / спина / крылья ----
            Add("acc_scarf", "Шарф", "neck", Rarity.Common, UnlockKind.Bananas, 45, null, "Купить за бананы",
                new Color(0.85f, 0.35f, 0.3f), "scarf");
            Add("acc_bowtie", "Бабочка", "neck", Rarity.Rare, UnlockKind.Bananas, 80, null, "Купить за бананы",
                new Color(0.75f, 0.15f, 0.55f), "bowtie");
            Add("acc_backpack", "Рюкзак", "back", Rarity.Common, UnlockKind.Bananas, 70, null, "Купить за бананы",
                new Color(0.35f, 0.45f, 0.35f), "backpack");
            Add("acc_wings_white", "Белые крылья", "wings", Rarity.Epic, UnlockKind.Achievement, 0, "play120",
                "Задание «Свой в доске»: наиграй 2 часа", new Color(0.95f, 0.95f, 1f), "wings");
            Add("acc_wings_gold", "Золотые крылья", "wings", Rarity.Legendary, UnlockKind.Bananas, 400, null, "Купить за бананы (заработанные!)",
                new Color(0.95f, 0.8f, 0.3f), "wings");
            Add("acc_headphones", "Наушники", "head", Rarity.Rare, UnlockKind.Bananas, 130, null, "Купить за бананы",
                new Color(0.12f, 0.12f, 0.14f), "headphones");

            // ---- руки / эффекты ----
            Add("acc_glow_stick", "Светящийся меч", "hand", Rarity.Epic, UnlockKind.Achievement, 0, "push1000",
                "Задание «Мастер отталкивания»: толкнись 1000 раз", new Color(0.3f, 1f, 0.9f), "glowstick");
            Add("acc_trail_blue", "След (синий)", "effect", Rarity.Rare, UnlockKind.Bananas, 160, null, "Купить за бананы",
                new Color(0.4f, 0.7f, 1f), "trail");
            Add("acc_trail_rainbow", "След (радуга)", "effect", Rarity.Legendary, UnlockKind.Secret, 0, "dream:rainbow",
                "Секрет на карте Dream World", new Color(1f, 0.5f, 0.8f), "trailrainbow");
            return all;
        }

        public static AccessoryDef Find(string id)
        {
            foreach (var d in All()) if (d.id == id) return d;
            return null;
        }

        public static List<AccessoryDef> BySlot(string slot)
        {
            var res = new List<AccessoryDef>();
            foreach (var d in All()) if (d.slot == slot) res.Add(d);
            return res;
        }

        // ------------------------------------------------------------------
        // Процедурная сборка аксессуара под якорь (anchor)
        // ------------------------------------------------------------------
        public static GameObject Build(AccessoryDef def, Transform anchor)
        {
            if (def == null || anchor == null) return null;
            var go = new GameObject("ACC_" + def.id);
            go.transform.SetParent(anchor, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            Color c = def.color;
            switch (def.builder)
            {
                case "cap": Cap(go.transform, c, true); break;
                case "beanie": Beanie(go.transform, c); break;
                case "tophat": TopHat(go.transform, c); break;
                case "partyhat": PartyHat(go.transform, c); break;
                case "crown": Crown(go.transform, c); break;
                case "halo": Halo(go.transform, c); break;
                case "antenna": Antenna(go.transform, c); break;
                case "bananahat": BananaHat(go.transform, c); break;
                case "horns": Horns(go.transform, c); break;
                case "santa": Santa(go.transform); break;
                case "chef": Chef(go.transform); break;
                case "propeller": Propeller(go.transform, c); break;
                case "flowercrown": Flowers(go.transform); break;
                case "glasses": Glasses(go.transform, c, false); break;
                case "sunglasses": Glasses(go.transform, c, true); break;
                case "mask": Mask(go.transform, c); break;
                case "headphones": Headphones(go.transform, c); break;
                case "scarf": Scarf(go.transform, c); break;
                case "bowtie": Bowtie(go.transform, c); break;
                case "backpack": Backpack(go.transform, c); break;
                case "wings": Wings(go.transform, c); break;
                case "glowstick": GlowStick(go.transform, c); break;
                case "trail": Trail(go.transform, c, false); break;
                case "trailrainbow": Trail(go.transform, c, true); break;
                default: return go;
            }
            return go;
        }

        // ---------- построители (примитивы, якорь: макушка головы для head) ----------
        static GameObject Prim(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Color c, bool glow = false, float metal = 0f)
        {
            var go = GameObject.CreatePrimitive(t);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Util.GetMat("acc_" + t + c.GetHashCode() + glow + metal, c, null, null,
                glow ? c * 0.9f : (Color?)null, metal, glow ? 0.9f : 0.5f);
            return go;
        }

        static void Cap(Transform p, Color c, bool brimFront)
        {
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.02f, 0), new Vector3(0.66f, 0.42f, 0.66f), c);
            var brim = Prim(p, PrimitiveType.Cylinder, new Vector3(0, -0.02f, brimFront ? 0.3f : -0.3f), new Vector3(0.5f, 0.05f, 0.42f), c * 0.85f);
            brim.transform.localRotation = Quaternion.Euler(6f, 0, 0);
        }

        static void Beanie(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.03f, 0), new Vector3(0.64f, 0.5f, 0.64f), c);
            var cuff = Prim(p, PrimitiveType.Cylinder, new Vector3(0, -0.03f, 0), new Vector3(0.68f, 0.09f, 0.68f), c * 0.8f);
            cuff.transform.localRotation = Quaternion.identity;
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.3f, 0), Vector3.one * 0.16f, Color.white);
        }

        static void TopHat(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.22f, 0), new Vector3(0.42f, 0.34f, 0.42f), c);
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(0.66f, 0.04f, 0.66f), c);
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.44f, 0.06f, 0.44f), new Color(0.8f, 0.2f, 0.2f));
        }

        static void PartyHat(Transform p, Color c)
        {
            var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cone.transform.SetParent(p, false);
            cone.transform.localPosition = new Vector3(0, 0.2f, 0);
            cone.transform.localScale = new Vector3(0.4f, 0.3f, 0.4f);
            // конус через масштаб cylinder: делаем "сужение" визууально — оставляем цилиндр + шар
            Destroy(cone.GetComponent<Collider>());
            cone.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("party" + c.GetHashCode(), c, null, null, c * 0.2f, 0f, 0.6f);
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.42f, 0), Vector3.one * 0.12f, new Color(0.95f, 0.85f, 0.2f));
        }

        static void Crown(Transform p, Color c)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(p, false);
            ring.transform.localPosition = new Vector3(0, 0.08f, 0);
            ring.transform.localScale = new Vector3(0.56f, 0.09f, 0.56f);
            Destroy(ring.GetComponent<Collider>());
            ring.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("crown" + c.GetHashCode(), c, null, null, c * 0.25f, 0.7f, 0.4f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                var spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                spike.transform.SetParent(p, false);
                spike.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.26f, 0.2f, Mathf.Sin(a) * 0.26f);
                spike.transform.localScale = new Vector3(0.07f, 0.12f, 0.07f);
                Destroy(spike.GetComponent<Collider>());
                spike.GetComponent<MeshRenderer>().sharedMaterial = ring.GetComponent<MeshRenderer>().sharedMaterial;
            }
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.1f, 0.28f), Vector3.one * 0.09f, new Color(0.2f, 0.7f, 0.95f), true);
        }

        static void Halo(Transform p, Color c)
        {
            var halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            halo.transform.SetParent(p, false);
            halo.transform.localPosition = new Vector3(0, 0.42f, 0);
            halo.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
            Destroy(halo.GetComponent<Collider>());
            halo.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("halo" + c.GetHashCode(), c, null, null, c, 0f, 0.9f);
        }

        static void Antenna(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.03f, 0.3f, 0.03f), c * 0.8f, false, 0.6f);
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.4f, 0), Vector3.one * 0.11f, c, true);
        }

        static void BananaHat(Transform p, Color c)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            b.transform.SetParent(p, false);
            b.transform.localPosition = Vector3.zero;
            b.transform.localScale = new Vector3(0.72f, 0.14f, 0.72f);
            Destroy(b.GetComponent<Collider>());
            b.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("banana" + c.GetHashCode(), c, null, null, null, 0f, 0.5f);
            Prim(p, PrimitiveType.Sphere, new Vector3(0.3f, 0.12f, 0), new Vector3(0.08f, 0.14f, 0.08f), new Color(0.4f, 0.3f, 0.1f));
        }

        static void Horns(Transform p, Color c)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var h = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                h.transform.SetParent(p, false);
                h.transform.localPosition = new Vector3(s * 0.22f, 0.16f, 0);
                h.transform.localRotation = Quaternion.Euler(0, 0, s * -25f);
                h.transform.localScale = new Vector3(0.08f, 0.16f, 0.08f);
                Destroy(h.GetComponent<Collider>());
                h.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("horn" + c.GetHashCode(), c, null, null, null, 0f, 0.45f);
            }
        }

        static void Santa(Transform p)
        {
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.05f, 0), new Vector3(0.62f, 0.45f, 0.62f), new Color(0.85f, 0.15f, 0.15f));
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trim.transform.SetParent(p, false);
            trim.transform.localPosition = new Vector3(0, -0.05f, 0);
            trim.transform.localScale = new Vector3(0.66f, 0.08f, 0.66f);
            Destroy(trim.GetComponent<Collider>());
            trim.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("santawhite", Color.white, null, null, null, 0f, 0.8f);
            Prim(p, PrimitiveType.Sphere, new Vector3(0, 0.32f, 0), Vector3.one * 0.15f, Color.white);
        }

        static void Chef(Transform p)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.5f, 0.2f, 0.5f), new Color(0.95f, 0.95f, 0.92f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                Prim(p, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.12f, 0.28f, Mathf.Sin(a) * 0.12f), Vector3.one * 0.22f, new Color(0.97f, 0.97f, 0.95f));
            }
        }

        static void Propeller(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.3f, 0.16f, 0.3f), c);
            var b1 = Prim(p, PrimitiveType.Cube, new Vector3(0.18f, 0.2f, 0), new Vector3(0.34f, 0.02f, 0.08f), new Color(0.9f, 0.9f, 0.95f));
            var b2 = Prim(p, PrimitiveType.Cube, new Vector3(-0.18f, 0.2f, 0), new Vector3(0.34f, 0.02f, 0.08f), new Color(0.9f, 0.9f, 0.95f));
        }

        static void Flowers(Transform p)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                var col = new Color(0.9f, 0.4f + 0.4f * Mathf.Sin(i * 2.4f), 0.6f + 0.3f * Mathf.Cos(i * 1.7f));
                Prim(p, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.27f, 0.06f, Mathf.Sin(a) * 0.27f), Vector3.one * 0.1f, col);
            }
        }

        static void Glasses(Transform p, Color c, bool dark)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var lens = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lens.transform.SetParent(p, false);
                lens.transform.localPosition = new Vector3(s * 0.13f, -0.1f, 0.3f);
                lens.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                lens.transform.localScale = new Vector3(0.16f, 0.02f, 0.16f);
                Destroy(lens.GetComponent<Collider>());
                lens.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat(
                    dark ? "shade" + c.GetHashCode() : "lens", dark ? c : new Color(0.55f, 0.8f, 0.95f),
                    null, null, dark ? null : (Color?)new Color(0.1f, 0.2f, 0.3f), 0f, 0.95f);
                var frame = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                frame.transform.SetParent(p, false);
                frame.transform.localPosition = new Vector3(s * 0.13f, -0.1f, 0.295f);
                frame.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                frame.transform.localScale = new Vector3(0.19f, 0.015f, 0.19f);
                Destroy(frame.GetComponent<Collider>());
                frame.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("gframe", new Color(0.12f, 0.12f, 0.14f), null, null, null, 0f, 0.5f);
            }
            Prim(p, PrimitiveType.Cube, new Vector3(0, -0.08f, 0.31f), new Vector3(0.1f, 0.02f, 0.02f), new Color(0.12f, 0.12f, 0.14f));
        }

        static void Mask(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Sphere, new Vector3(0, -0.08f, 0.18f), new Vector3(0.56f, 0.24f, 0.3f), c);
        }

        static void Headphones(Transform p, Color c)
        {
            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.transform.SetParent(p, false);
            band.transform.localPosition = new Vector3(0, 0.05f, 0);
            band.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            band.transform.localScale = new Vector3(0.68f, 0.03f, 0.68f);
            Destroy(band.GetComponent<Collider>());
            band.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("hp" + c.GetHashCode(), c, null, null, null, 0f, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cup.transform.SetParent(p, false);
                cup.transform.localPosition = new Vector3(s * 0.33f, -0.05f, 0);
                cup.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                cup.transform.localScale = new Vector3(0.18f, 0.05f, 0.18f);
                Destroy(cup.GetComponent<Collider>());
                cup.GetComponent<MeshRenderer>().sharedMaterial = band.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }

        static void Scarf(Transform p, Color c)
        {
            var loop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            loop.transform.SetParent(p, false);
            loop.transform.localPosition = new Vector3(0, -0.52f, 0);
            loop.transform.localScale = new Vector3(0.5f, 0.07f, 0.5f);
            Destroy(loop.GetComponent<Collider>());
            loop.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("scarf" + c.GetHashCode(), c, null, null, null, 0f, 0.85f);
            var tail = Prim(p, PrimitiveType.Cube, new Vector3(0.12f, -0.72f, 0.16f), new Vector3(0.12f, 0.3f, 0.05f), c * 0.9f);
            tail.transform.localRotation = Quaternion.Euler(15f, 0, 10f);
        }

        static void Bowtie(Transform p, Color c)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.transform.SetParent(p, false);
                w.transform.localPosition = new Vector3(s * 0.09f, -0.5f, 0.22f);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                w.transform.localScale = new Vector3(0.14f, 0.06f, 0.14f);
                Destroy(w.GetComponent<Collider>());
                w.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("bow" + c.GetHashCode(), c, null, null, null, 0f, 0.6f);
            }
            Prim(p, PrimitiveType.Sphere, new Vector3(0, -0.5f, 0.24f), Vector3.one * 0.06f, c * 0.8f);
        }

        static void Backpack(Transform p, Color c)
        {
            Prim(p, PrimitiveType.Cube, new Vector3(0, -0.35f, -0.32f), new Vector3(0.34f, 0.4f, 0.18f), c);
            Prim(p, PrimitiveType.Cube, new Vector3(0, -0.45f, -0.42f), new Vector3(0.24f, 0.18f, 0.08f), c * 0.8f);
            for (int s = -1; s <= 1; s += 2)
                Prim(p, PrimitiveType.Cube, new Vector3(s * 0.12f, -0.25f, -0.15f), new Vector3(0.05f, 0.3f, 0.04f), c * 0.7f);
        }

        static void Wings(Transform p, Color c)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 3; i++)
                {
                    var f = Prim(p, PrimitiveType.Sphere,
                        new Vector3(s * (0.2f + i * 0.03f), -0.3f - i * 0.06f, -0.3f),
                        new Vector3(0.08f, 0.34f - i * 0.06f, 0.16f), c);
                    f.transform.localRotation = Quaternion.Euler(-20f - i * 12f, 0, s * (25f + i * 8f));
                }
        }

        static void GlowStick(Transform p, Color c)
        {
            // крепится к кисти (якорь hand)
            var stick = Prim(p, PrimitiveType.Cylinder, new Vector3(0, 0.16f, 0.05f), new Vector3(0.05f, 0.24f, 0.05f), c, true);
            stick.transform.localRotation = Quaternion.Euler(20f, 0, 0);
            Prim(p, PrimitiveType.Cylinder, new Vector3(0, -0.06f, 0), new Vector3(0.06f, 0.07f, 0.06f), new Color(0.4f, 0.4f, 0.45f), false, 0.5f);
        }

        static Trail _trailRef;
        static void Trail(Transform p, Color c, bool rainbow)
        {
            // «след» — компактный ParticleSystem-эмулятор на пульсирующих кольцах
            var go = new GameObject("Trail");
            go.transform.SetParent(p, false);
            _trailRef = go.AddComponent<Trail>();
            _trailRef.color = c;
            _trailRef.rainbow = rainbow;
            if (GrinnerGame.I != null) go.transform.position = GrinnerGame.I.transform.position;
        }
    }

    /// <summary>Лёгкий визуальный «след»: пульсирующее кольцо за персонажем.</summary>
    public class Trail : MonoBehaviour
    {
        public Color color = Color.cyan;
        public bool rainbow;
        float t;
        GameObject ring;

        void Start()
        {
            ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(transform, true);
            ring.transform.localPosition = Vector3.zero;
            Destroy(ring.GetComponent<Collider>());
            var src = ring.AddComponent<MeshRenderer>();
            src.sharedMaterial = Util.GetMat("trailring" + color.GetHashCode(), color, null, null, color, 0f, 1f);
            ring.transform.localScale = new Vector3(0.5f, 0.02f, 0.5f);
        }

        void Update()
        {
            t += Time.deltaTime;
            if (ring == null) return;
            var p = transform.parent != null ? transform.parent.position : transform.position;
            ring.transform.position = new Vector3(p.x, p.y - 0.35f, p.z);
            float s = 0.5f + 0.1f * Mathf.Sin(t * 6f);
            ring.transform.localScale = new Vector3(s, 0.02f, s);
            if (rainbow)
            {
                var mr = ring.GetComponent<MeshRenderer>();
                mr.sharedMaterial = Util.GetMat("trailrain" + (int)(t * 4f) % 6,
                    Color.HSVToRGB(Mathf.Repeat(t * 0.25f, 1f), 0.8f, 1f), null, null, Color.HSVToRGB(Mathf.Repeat(t * 0.25f, 1f), 0.8f, 1f) * 0.6f, 0f, 1f);
            }
        }
    }
}
