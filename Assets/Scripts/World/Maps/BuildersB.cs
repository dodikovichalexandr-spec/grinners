// ============================================================================
// GRINNERS — КАРТЫ (часть B): Сон, Крыши, Фабрика, ТЦ, Подземелье.
// ============================================================================
using UnityEngine;
using Grinner.Character;
using static UnityEngine.Object;

namespace Grinner.World
{
    public static partial class BuildersB
    {
        // ==================================================================
        // 6. СОН — парящие пастельные острова, лестницы в никуда
        // ==================================================================
        public static void Dream(MapBuilderCtx ctx)
        {
            var pastel = MapKit.Mat("tex_dream_pastel", new Color(1f, 0.85f, 0.95f), 3f);
            var cloud = MapKit.Mat("", new Color(0.95f, 0.93f, 1f), 1f, new Color(0.35f, 0.3f, 0.4f));
            var starM = MapKit.Mat("tex_stars", new Color(0.25f, 0.2f, 0.4f), 2f);

            ctx.Box("DreamSky", new Vector3(12, 6, 12), new Vector3(120, 60, 120), starM, collider: false);

            // главный остров
            ctx.Cyl("IsleMain", new Vector3(0, 0, 0), new Vector3(7, 0.8f, 7), pastel, climb: true, grip: 0.9f);
            ctx.Cyl("IsleMainBottom", new Vector3(0, -1.4f, 0), new Vector3(4.5f, 1.2f, 4.5f), pastel, collider: false);

            // острова по спирали с платформами-ступенями
            float ang = 0;
            Vector3 prev = new Vector3(0, 0.8f, 0);
            for (int i = 0; i < 9; i++)
            {
                ang += 0.9f;
                float r = 10f + i * 2.2f;
                float y = 1.2f + i * 1.5f;
                var p = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                var isle = ctx.Cyl("Isle" + i, p, new Vector3(2.6f - i * 0.12f, 0.5f, 2.6f - i * 0.12f),
                    pastel, climb: true, grip: 0.9f);
                // мост-ступень к предыдущему
                var mid = (prev + p) * 0.5f;
                ctx.Box("Step" + i, mid + Vector3.up * 0.2f, new Vector3(2.2f, 0.2f, 1.2f),
                    MapKit.Mat("", Color.HSVToRGB(i * 0.11f % 1f, 0.5f, 1f), 1f), grab: true,
                    rot: Quaternion.LookRotation(p - prev));
                prev = p;
            }

            // облака (декор + парящие платформы)
            for (int k = 0; k < 10; k++)
            {
                var cp = new Vector3(ctx.RR(-18, 30), ctx.RR(2, 14), ctx.RR(-14, 26));
                ctx.Sphere("Cloud" + k, cp, new Vector3(ctx.RR(2.5f, 5f), ctx.RR(1.2f, 2f), ctx.RR(2.5f, 4.5f)),
                    cloud, collider: k < 4, climb: k < 4, grip: 0.8f);
            }

            // лестница в никуда (бесконечная) — вращающиеся ступени вокруг столба
            ctx.Cyl("SpiralPole", new Vector3(0, 8, 0), new Vector3(0.3f, 8f, 0.3f),
                MapKit.Mat("", new Color(0.9f, 0.8f, 1f), 1f), climb: true, grip: 0.95f);
            for (int k = 0; k < 14; k++)
            {
                float a = k * 0.9f;
                ctx.Box("SpiralStep", new Vector3(Mathf.Cos(a) * 1.6f, 1.2f + k * 0.85f, Mathf.Sin(a) * 1.6f),
                    new Vector3(1.6f, 0.15f, 0.8f), MapKit.Mat("", Color.HSVToRGB(k * 0.07f % 1f, 0.45f, 1f), 1f),
                    grab: true, rot: Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0));
            }

            // радужная трещина (секрет dream:rainbow)
            var crackGO = new GameObject("RainbowCrack");
            crackGO.transform.SetParent(ctx.Root, false);
            crackGO.transform.position = new Vector3(-14, 3f, 10);
            var cc = crackGO.AddComponent<BoxCollider>();
            cc.isTrigger = true;
            cc.size = new Vector3(1.2f, 3f, 1.2f);
            for (int k = 0; k < 7; k++)
                ctx.Panel(new Vector3(-14, 1.8f + k * 0.35f, 10), new Vector3(1.4f, 0.3f, 0.1f),
                    Color.HSVToRGB(k / 7f, 0.85f, 1f));
            var cs = crackGO.AddComponent<SecretSpot>();
            cs.mapId = "dream"; cs.spotId = "rainbow";
            cs.hintRu = "Радужная трещина сна";
            cs.reward = 10; cs.rewardAcc = "acc_trail_rainbow";

            // секрет 2: перевернутый остров над главным
            ctx.Cyl("FlipIsle", new Vector3(0, 16, 0), new Vector3(3f, 0.5f, 3f),
                MapKit.Mat("", new Color(0.7f, 0.9f, 1f), 1f), climb: true, grip: 0.9f);
            ctx.Secret(new Vector3(0, 17f, 0), "flipisle", "Перевёрнутый остров", 8, null);

            // двери в небе (сюрреализм): открывают мост к flipisle
            var skyDoor = ctx.Box("SkyDoor", new Vector3(6, 8, -6), new Vector3(1.4f, 2.4f, 0.2f),
                MapKit.Mat("tex_wood", new Color(0.9f, 0.75f, 0.85f), 1f));
            var sdoor = skyDoor.AddComponent<Door>();
            sdoor.Vertical = true; sdoor.Travel = 3f;
            var dbtn = new GameObject("DreamButton");
            dbtn.transform.SetParent(ctx.Root, false);
            dbtn.transform.position = new Vector3(4, 1f, -4);
            var pb = dbtn.AddComponent<PressureButton>();
            pb.OnChanged = v => { if (v) sdoor.SetOpen(true); };
            // мост появляется после открытия двери — статичный, но за "туманом"
            ctx.Box("SkyBridge", new Vector3(3, 12, -3), new Vector3(1.2f, 0.25f, 9f),
                MapKit.Mat("", new Color(1f, 0.9f, 0.6f, 0.85f), 1f), grab: true,
                rot: Quaternion.Euler(-38f, 20f, 0));

            ctx.Banana(new Vector3(0, 2f, 4));
            ctx.Banana(new Vector3(12, 3f, 6));
            ctx.Banana(new Vector3(20, 7f, -4));
            ctx.Banana(new Vector3(6, 9f, 16));
            ctx.Banana(new Vector3(-10, 5f, -8));
            ctx.Banana(new Vector3(0, 17f, 2));
            ctx.Banana(new Vector3(-14, 4f, 10));

            ctx.ParkourNode(new Vector3(10, 2, 5));
            ctx.ParkourNode(new Vector3(20, 8, -2));
            ctx.ParkourNode(new Vector3(-8, 6, 12));

            ctx.SpawnAt(new Vector3(0, 2f, 3));
        }

        // ==================================================================
        // 7. КРЫШИ — паркур между домами (parkour-трасса)
        // ==================================================================
        public static void Roof(MapBuilderCtx ctx)
        {
            var conc = MapKit.Mat("tex_concrete", new Color(0.62f, 0.62f, 0.65f), 3f);
            var brick = MapKit.Mat("tex_rock", new Color(0.6f, 0.45f, 0.4f), 2f);
            var metal = MapKit.Mat("tex_metal", new Color(0.55f, 0.58f, 0.62f), 1f);

            ctx.Box("Street", new Vector3(20, -8, 12), new Vector3(80, 0.5f, 60),
                MapKit.Mat("tex_asphalt", new Color(0.3f, 0.3f, 0.33f), 6f), collider: false);

            // дома-платформы разной высоты
            var roofs = new (Vector3 pos, Vector3 size, float h)[]
            {
                (new Vector3(0, 0, 0),      new Vector3(8, 0.5f, 8),   6f),
                (new Vector3(11, 1.5f, 2),  new Vector3(7, 0.5f, 7),   7.5f),
                (new Vector3(21, 0.5f, -1), new Vector3(9, 0.5f, 6),   6.5f),
                (new Vector3(32, 2.5f, 1),  new Vector3(7, 0.5f, 8),   8.5f),
                (new Vector3(42, 1f, 4),    new Vector3(8, 0.5f, 7),   7f),
                (new Vector3(8, 4f, 14),    new Vector3(6, 0.5f, 6),   10f),
                (new Vector3(19, 5.5f, 16), new Vector3(8, 0.5f, 6),   11.5f),
                (new Vector3(31, 3.5f, 15), new Vector3(7, 0.5f, 7),   9.5f),
                (new Vector3(43, 5f, 17),   new Vector3(6, 0.5f, 6),   11f),
            };
            foreach (var r in roofs)
            {
                ctx.Box("RoofSlab", r.pos, r.size, conc, climb: true, grip: 0.95f);
                ctx.Box("RoofBody", r.pos - new Vector3(0, r.h / 2f + 0.25f, 0),
                    new Vector3(r.size.x - 0.6f, r.h, r.size.z - 0.6f), brick, climb: true, grip: 0.85f);
                // парапет
                ctx.Box("Parapet", r.pos + new Vector3(0, 0.45f, r.size.z / 2f - 0.1f),
                    new Vector3(r.size.x, 0.9f, 0.2f), conc, climb: true, grip: 0.9f);
            }

            // мостки/доски между крышами (паркур)
            ctx.Box("Plank1", new Vector3(5.5f, 0.4f, 1), new Vector3(3.5f, 0.15f, 1.2f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);
            ctx.Box("Plank2", new Vector3(16f, 1.2f, 0.5f), new Vector3(3f, 0.15f, 1f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);
            ctx.Box("Plank3", new Vector3(26.5f, 1.8f, 0), new Vector3(4f, 0.15f, 1.2f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);
            ctx.Box("Plank4", new Vector3(37f, 2f, 2.5f), new Vector3(3.5f, 0.15f, 1f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);
            ctx.Box("Plank5", new Vector3(13f, 3f, 8), new Vector3(1.2f, 0.15f, 4f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);
            ctx.Box("Plank6", new Vector3(25f, 4.8f, 15.5f), new Vector3(4f, 0.15f, 1.2f),
                MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.35f), 1f), grab: true);

            // водонапорные баки (лазаемые)
            ctx.Cyl("Tank", new Vector3(32, 4.5f, 1), new Vector3(1.6f, 1.4f, 1.6f), metal, climb: true, grip: 0.9f);
            ctx.Cyl("Tank2", new Vector3(43, 6.8f, 17), new Vector3(1.3f, 1.2f, 1.3f), metal, climb: true, grip: 0.9f);

            // кондиционеры (grabbable)
            PropFactory.SpawnCrate(ctx.Root, new Vector3(2, 0.8f, 2), new Vector3(1f, 0.7f, 0.8f), 10f);
            PropFactory.SpawnCrate(ctx.Root, new Vector3(22, 1.3f, 0), new Vector3(1f, 0.7f, 0.8f), 10f);

            // антенны-хват
            ctx.Cyl("Antenna", new Vector3(19, 8f, 16), new Vector3(0.1f, 2.5f, 0.1f), metal, grab: true);
            ctx.Cyl("Antenna2", new Vector3(42, 8f, 4), new Vector3(0.1f, 3f, 0.1f), metal, grab: true);

            // неоновая вывеска «GRINNERS»
            ctx.Panel(new Vector3(21, 3.5f, -4.2f), new Vector3(6f, 1.6f, 0.15f), new Color(0.2f, 0.95f, 0.6f));
            ctx.Lamp(new Vector3(21, 3.5f, -2f), new Color(0.3f, 1f, 0.6f), 2.4f, 14f);

            // секрет: отдалённая крыша за провалом (только паркур/лазание)
            ctx.Box("LostRoof", new Vector3(56, 3f, 12), new Vector3(6, 0.5f, 6), conc, climb: true, grip: 0.95f);
            ctx.Box("LostBody", new Vector3(56, -1f, 12), new Vector3(5.4f, 8f, 5.4f), brick, climb: true, grip: 0.85f);
            ctx.Secret(new Vector3(56, 4f, 12), "loft", "Забытое чердачное крыло", 8, null);

            // секрет 2: под навесом — батут до тайного этажа
            var tramp = ctx.Box("Tramp", new Vector3(8, 0.4f, 14), new Vector3(2.2f, 0.3f, 2.2f),
                MapKit.Mat("", new Color(0.9f, 0.3f, 0.3f), 1f));
            tramp.AddComponent<BouncySurface>();
            ctx.Secret(new Vector3(8, 12f, 20), "neon", "Неоновый этаж", 7, null);
            ctx.Box("NeonFloor", new Vector3(8, 10.5f, 20), new Vector3(5, 0.4f, 5), conc, climb: true, grip: 0.9f);

            ctx.Banana(new Vector3(0, 1f, 0));
            ctx.Banana(new Vector3(11, 2.5f, 2));
            ctx.Banana(new Vector3(21, 1.5f, -1));
            ctx.Banana(new Vector3(32, 3.5f, 1));
            ctx.Banana(new Vector3(42, 2f, 4));
            ctx.Banana(new Vector3(19, 6.5f, 16));
            ctx.Banana(new Vector3(43, 6f, 17));
            ctx.Banana(new Vector3(56, 4f, 12));

            ctx.ParkourNode(new Vector3(5, 1, 1));
            ctx.ParkourNode(new Vector3(16, 2, 1));
            ctx.ParkourNode(new Vector3(27, 2.5f, 0));
            ctx.ParkourNode(new Vector3(38, 3, 2));

            ctx.SpawnAt(new Vector3(0, 1.5f, 2));
        }

        // ==================================================================
        // 8. ФАБРИКА — конвейеры, балки, прессы, котёл
        // ==================================================================
        public static void Factory(MapBuilderCtx ctx)
        {
            var floor = MapKit.Mat("tex_concrete", new Color(0.5f, 0.5f, 0.52f), 4f);
            var steel = MapKit.Mat("tex_metal", new Color(0.55f, 0.57f, 0.62f), 2f);
            var rust = MapKit.Mat("tex_metal", new Color(0.6f, 0.42f, 0.3f), 2f);

            ctx.Box("Floor", new Vector3(18, -0.25f, 12), new Vector3(48, 0.5f, 36), floor);
            ctx.Box("WallN", new Vector3(18, 4, -6), new Vector3(48, 8, 0.4f), rust, climb: true, grip: 0.8f);
            ctx.Box("WallS", new Vector3(18, 4, 30), new Vector3(48, 8, 0.4f), rust, climb: true, grip: 0.8f);
            ctx.Box("WallW", new Vector3(-6, 4, 12), new Vector3(0.4f, 8, 36), rust, climb: true, grip: 0.8f);
            ctx.Box("WallE", new Vector3(42, 4, 12), new Vector3(0.4f, 8, 36), rust, climb: true, grip: 0.8f);

            // конвейеры (движущиеся платформы)
            for (int k = 0; k < 3; k++)
            {
                var conv = MapKit.Box(ctx.Root, "Conveyor", new Vector3(6 + k * 10, 0.6f, 8),
                    new Vector3(7, 0.3f, 2.4f), steel, climb: false);
                var mp = conv.AddComponent<MovingPlatform>();
                mp.Points.Add(new Vector3(6 + k * 10, 0.6f, 8));
                mp.Points.Add(new Vector3(6 + k * 10, 0.6f, 22));
                mp.Speed = 1.8f;
                mp.Wait = 0.2f;
            }

            // котлы (лазаемые цилиндры) + горящие горелки
            for (int k = 0; k < 4; k++)
            {
                var bp = new Vector3(4 + k * 9, 2.2f, 24);
                ctx.Cyl("Boiler", bp, new Vector3(1.5f, 2.2f, 1.5f), rust, climb: true, grip: 0.75f);
                ctx.Lamp(bp + new Vector3(0, -1.6f, 0), new Color(1f, 0.5f, 0.15f), 1.8f, 7f);
                ctx.Panel(bp + new Vector3(0, -2f, 0), new Vector3(0.5f, 0.3f, 0.5f), new Color(1f, 0.45f, 0.1f));
            }

            // металлические балкиabove (хват + лазание)
            for (int k = 0; k < 4; k++)
            {
                ctx.Box("Beam", new Vector3(18, 6.5f, 2 + k * 7), new Vector3(44, 0.35f, 0.35f), steel,
                    climb: true, grip: 0.9f, grab: true);
            }
            // лестницы на балки
            for (int k = 0; k < 8; k++)
                ctx.Box("CatStair", new Vector3(-3 + k * 0.6f, 0.5f + k * 0.75f, 2 + k * 0.1f),
                    new Vector3(1.4f, 0.1f, 0.5f), steel, grab: true);

            // прессы (движущиеся блоки-платформы вниз-вверх)
            for (int k = 0; k < 2; k++)
            {
                var press = MapKit.Box(ctx.Root, "Press", new Vector3(12 + k * 14, 4f, 15),
                    new Vector3(2.6f, 1f, 2.6f), steel);
                var mp = press.AddComponent<MovingPlatform>();
                mp.Points.Add(new Vector3(12 + k * 14, 4.5f, 15));
                mp.Points.Add(new Vector3(12 + k * 14, 1.2f, 15));
                mp.Speed = 1.2f;
                mp.Wait = 1.2f;
            }

            // бочки и ящики
            PropFactory.SpawnBarrel(ctx.Root, new Vector3(2f, 0.6f, 18f), new Color(0.7f, 0.3f, 0.2f));
            PropFactory.SpawnBarrel(ctx.Root, new Vector3(3.2f, 0.6f, 19), new Color(0.3f, 0.5f, 0.7f));
            PropFactory.SpawnCrate(ctx.Root, new Vector3(38, 0.6f, 6), new Vector3(1.2f, 1.2f, 1.2f), 9f);
            PropFactory.SpawnBall(ctx.Root, new Vector3(30, 1f, 27), new Color(0.85f, 0.7f, 0.2f), 4f, 0.35f);

            // секрет 1: за ломаемой стеной — склад
            ctx.Box("StoreW1", new Vector3(46, 2f, 4), new Vector3(0.3f, 4f, 8f), rust, climb: true, grip: 0.8f);
            ctx.Box("StoreW2", new Vector3(50, 2f, 8), new Vector3(8, 4f, 0.3f), rust, climb: true, grip: 0.8f);
            var fw = ctx.Box("FakeStoreWall", new Vector3(46, 2f, 8), new Vector3(0.3f, 4f, 8f), rust);
            fw.AddComponent<BreakablePanel>();
            ctx.Secret(new Vector3(48, 1f, 4), "store", "Заброшенный склад", 7, null);
            ctx.Banana(new Vector3(48, 0.8f, 6));

            // секрет 2: наверху балок — тех-галерея
            ctx.Secret(new Vector3(36, 7.5f, 23), "gallery", "Тех-галерея под потолком", 6, null);

            // кнопка запускает конвейеры быстрее? — просто дверь в котельную
            var fdoor = ctx.Box("BoilerDoor", new Vector3(-5.7f, 1.1f, 20), new Vector3(0.2f, 2.2f, 1.4f), steel);
            var fdoorC = fdoor.AddComponent<Door>();
            var fbtn = new GameObject("FactoryButton");
            fbtn.transform.SetParent(ctx.Root, false);
            fbtn.transform.position = new Vector3(-3f, 0.1f, 20);
            var fb = fbtn.AddComponent<PressureButton>();
            fb.OnChanged = v => { if (v) fdoorC.SetOpen(true); };

            ctx.Banana(new Vector3(6, 1.2f, 8));
            ctx.Banana(new Vector3(16, 1.2f, 8));
            ctx.Banana(new Vector3(26, 1.2f, 8));
            ctx.Banana(new Vector3(13, 5f, 15));
            ctx.Banana(new Vector3(27, 7f, 16));
            ctx.Banana(new Vector3(-3, 1f, 24));
            ctx.Banana(new Vector3(36, 7f, 23));

            ctx.ParkourNode(new Vector3(6, 1, 12));
            ctx.ParkourNode(new Vector3(18, 1, 20));
            ctx.ParkourNode(new Vector3(30, 1, 8));

            ctx.SpawnAt(new Vector3(-2, 1.5f, 12));
        }

        // ==================================================================
        // 9. ТОРГОВЫЙ ЦЕНТР — атриум, эскалаторы, фонтан, витрины
        // ==================================================================
        public static void Mall(MapBuilderCtx ctx)
        {
            var tile = MapKit.Mat("tex_tile_white", new Color(0.9f, 0.9f, 0.92f), 5f);
            var glass = MapKit.Mat("tex_water", new Color(0.75f, 0.9f, 1f, 0.3f), 1f);
            var wood = MapKit.Mat("tex_wood", new Color(0.7f, 0.55f, 0.4f), 2f);

            ctx.Box("MallFloor", new Vector3(16, -0.25f, 10), new Vector3(44, 0.5f, 32), tile);
            ctx.Box("MallRoof", new Vector3(16, 7, 10), new Vector3(44, 0.3f, 32), tile, collider: false);
            ctx.Box("MW1", new Vector3(16, 3.5f, -6), new Vector3(44, 7, 0.4f), tile, climb: true, grip: 0.4f);
            ctx.Box("MW2", new Vector3(16, 3.5f, 26), new Vector3(44, 7, 0.4f), tile, climb: true, grip: 0.4f);
            ctx.Box("MW3", new Vector3(-6, 3.5f, 10), new Vector3(0.4f, 7, 32), tile, climb: true, grip: 0.4f);
            ctx.Box("MW4", new Vector3(38, 3.5f, 10), new Vector3(0.4f, 7, 32), tile, climb: true, grip: 0.4f);

            // второй этаж (галерея)
            ctx.Box("Gallery", new Vector3(16, 3.4f, -3), new Vector3(44, 0.4f, 6), tile);
            ctx.Box("GalleryRail", new Vector3(16, 4f, -0.2f), new Vector3(44, 1f, 0.15f), glass,
                climb: true, grip: 0.25f, grab: true);

            // эскалаторы (наклонные платформы)
            for (int k = 0; k < 2; k++)
            {
                var es = MapKit.Box(ctx.Root, "Escalator", new Vector3(6 + k * 20, 1.7f, 1.2f),
                    new Vector3(2, 0.3f, 6.5f), MapKit.Mat("tex_metal", new Color(0.6f, 0.62f, 0.66f), 1f),
                    rot: Quaternion.Euler(k == 0 ? -27f : 27f, 0, 0));
                var mp = es.AddComponent<MovingPlatform>();
                mp.Points.Add(new Vector3(6 + k * 20, 0.3f, 3.6f));
                mp.Points.Add(new Vector3(6 + k * 20, 3.2f, -1.2f));
                mp.Speed = 1.4f;
                mp.Wait = 0f;
            }

            // фонтан (вода) в центре атриума
            ctx.Cyl("FountainBase", new Vector3(16, 0.3f, 12), new Vector3(3f, 0.3f, 3f), tile, climb: true, grip: 0.5f);
            ctx.Water(new Vector3(16, 0.45f, 12), new Vector3(5.4f, 0.5f, 5.4f));
            ctx.Cyl("FountainJet", new Vector3(16, 0.9f, 12), new Vector3(0.4f, 0.6f, 0.4f), glass, collider: false);

            // витрины (стекло — скользко)
            for (int k = 0; k < 4; k++)
            {
                ctx.Box("ShopGlass" + k, new Vector3(2 + k * 9, 1.6f, 24), new Vector3(7, 3.2f, 0.15f), glass,
                    climb: true, grip: 0.2f);
                ctx.Box("ShopSign" + k, new Vector3(2 + k * 9, 3.6f, 23.8f), new Vector3(5, 0.8f, 0.1f),
                    MapKit.Mat("", Color.HSVToRGB(k * 0.24f % 1f, 0.7f, 1f), 1f,
                        Color.HSVToRGB(k * 0.24f % 1f, 0.7f, 1f) * 0.8f));
            }

            // фудкорт: столы и стулья
            for (int k = 0; k < 3; k++)
            {
                ctx.Cyl("Table", new Vector3(30 + (k % 2) * 3.4f, 0.5f, 20 + k * 1.2f),
                    new Vector3(0.9f, 0.5f, 0.9f), wood, grab: true);
            }

            // растения
            for (int k = 0; k < 4; k++)
                ctx.Sphere("Plant", new Vector3(-3 + k * 12, 0.9f, 20), new Vector3(1.2f, 1.4f, 1.2f),
                    MapKit.Mat("tex_leaves", new Color(0.3f, 0.6f, 0.3f), 1f), collider: false);

            // парковка (нижний уровень через нокклип-люк)
            var hatch = new GameObject("Hatch");
            hatch.transform.SetParent(ctx.Root, false);
            hatch.transform.position = new Vector3(34, 0.1f, 22);
            var hc = hatch.AddComponent<SphereCollider>();
            hc.isTrigger = true;
            hc.radius = 1.2f;
            var hz = hatch.AddComponent<NoClipZone>();
            hz.Dest = new Vector3(34, -5f, 34);
            hz.ToastText = "Люк в параллельную парковку...";
            ctx.Box("Parking", new Vector3(34, -6, 34), new Vector3(16, 0.4f, 12),
                MapKit.Mat("tex_asphalt", new Color(0.4f, 0.4f, 0.42f), 3f));
            ctx.Secret(new Vector3(34, -5f, 36), "parking", "Параллельная парковка", 6, null);

            // секрет 2: за фонтаном — сундук
            ctx.Secret(new Vector3(16, 0.8f, 16.5f), "fountain", "На дне фонтана", 5, null);

            ctx.Banana(new Vector3(6, 1f, 12));
            ctx.Banana(new Vector3(16, 4f, -3));
            ctx.Banana(new Vector3(26, 1f, 20));
            ctx.Banana(new Vector3(34, -5f, 34));
            ctx.Banana(new Vector3(2, 1f, 24));
            ctx.Banana(new Vector3(30, 4f, -3));

            ctx.ParkourNode(new Vector3(8, 1, 8));
            ctx.ParkourNode(new Vector3(16, 4, -3));
            ctx.ParkourNode(new Vector3(28, 1, 16));

            ctx.SpawnAt(new Vector3(16, 1.5f, 22));
        }

        // ==================================================================
        // 10. ПОДЗЕМЕЛЬЕ — катакомбы, решётка, лифт, водяной канал
        // ==================================================================
        public static void Dungeon(MapBuilderCtx ctx)
        {
            var rock = MapKit.Mat("tex_rock", new Color(0.45f, 0.44f, 0.46f), 3f);
            var dark = MapKit.Mat("tex_rock", new Color(0.3f, 0.3f, 0.33f), 3f);
            var wood = MapKit.Mat("tex_wood", new Color(0.5f, 0.38f, 0.26f), 1f);

            ctx.Box("DFloor", new Vector3(14, -0.25f, 14), new Vector3(40, 0.5f, 44), rock);
            ctx.Box("DRoof", new Vector3(14, 5, 14), new Vector3(40, 0.5f, 44), dark, collider: false);
            ctx.Box("DW1", new Vector3(14, 2.5f, -8), new Vector3(40, 5, 0.5f), rock, climb: true, grip: 0.85f);
            ctx.Box("DW2", new Vector3(14, 2.5f, 36), new Vector3(40, 5, 0.5f), rock, climb: true, grip: 0.85f);
            ctx.Box("DW3", new Vector3(-6, 2.5f, 14), new Vector3(0.5f, 5, 44), rock, climb: true, grip: 0.85f);
            ctx.Box("DW4", new Vector3(34, 2.5f, 14), new Vector3(0.5f, 5, 44), rock, climb: true, grip: 0.85f);

            // комнаты-камеры
            ctx.Box("CellW1", new Vector3(4, 2, 6), new Vector3(0.4f, 4, 8f), dark, climb: true, grip: 0.85f);
            ctx.Box("CellW2", new Vector3(10, 2, 10), new Vector3(8, 4, 0.4f), dark, climb: true, grip: 0.85f);
            ctx.Box("CellDoor", new Vector3(6.5f, 1.1f, 2), new Vector3(1.4f, 2.2f, 0.2f), wood);
            var cellDoor = ctx.Root.Find("CellDoor");
            if (cellDoor != null) cellDoor.gameObject.AddComponent<Door>();

            // факелы
            for (int k = 0; k < 6; k++)
            {
                var fp = new Vector3(-4 + (k % 3) * 14, 2.6f, 2 + (k / 3) * 20);
                ctx.Lamp(fp, new Color(1f, 0.6f, 0.25f), 1.6f, 9f);
                ctx.Panel(fp, new Vector3(0.2f, 0.3f, 0.2f), new Color(1f, 0.55f, 0.2f));
            }

            // водяной канал
            ctx.Water(new Vector3(24, -0.2f, 14), new Vector3(4, 0.6f, 36));
            ctx.Box("ChannelWall1", new Vector3(21.7f, 0.2f, 14), new Vector3(0.4f, 1f, 36), rock, climb: true, grip: 0.8f);
            ctx.Box("ChannelWall2", new Vector3(26.3f, 0.2f, 14), new Vector3(0.4f, 1f, 36), rock, climb: true, grip: 0.8f);

            // решётка (дверь-решётка) + рычаг
            var grate = MapKit.Box(ctx.Root, "Grate", new Vector3(14, 1.6f, -4), new Vector3(3, 3.2f, 0.3f),
                MapKit.Mat("tex_metal", new Color(0.4f, 0.42f, 0.45f), 1f));
            var grateDoor = grate.AddComponent<Door>();
            grateDoor.Travel = 3.2f;
            var leverGO = new GameObject("Lever");
            leverGO.transform.SetParent(ctx.Root, false);
            leverGO.transform.position = new Vector3(10, 1f, -2);
            var lever = leverGO.AddComponent<Lever>();
            lever.OnToggled = v => grateDoor.SetOpen(v);
            var lh = leverGO.transform.Find("Handle");
            if (lh == null)
            {
                var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                handle.transform.SetParent(leverGO.transform, false);
                handle.transform.localPosition = new Vector3(0, 0.5f, 0);
                handle.transform.localScale = new Vector3(0.08f, 0.5f, 0.08f);
                handle.GetComponent<MeshRenderer>().sharedMaterial = MapKit.Mat("tex_metal", new Color(0.6f, 0.5f, 0.3f), 1f);
                Destroy(handle.GetComponent<Collider>());
                handle.name = "Handle";
            }

            // лифт (платформа вверх)
            var lift = MapKit.Box(ctx.Root, "Lift", new Vector3(30, 0.3f, 30), new Vector3(3, 0.3f, 3),
                MapKit.Mat("tex_metal", new Color(0.5f, 0.52f, 0.55f), 1f));
            var liftMp = lift.AddComponent<MovingPlatform>();
            liftMp.Points.Add(new Vector3(30, 0.3f, 30));
            liftMp.Points.Add(new Vector3(30, 4.3f, 30));
            liftMp.Speed = 1.5f;
            ctx.Secret(new Vector3(30, 5f, 33), "crypt", "Склеп наверху", 7, null);
            ctx.Box("CryptFloor", new Vector3(30, 4.2f, 33), new Vector3(6, 0.4f, 6), rock, climb: true, grip: 0.85f);

            // трон из камней
            ctx.Box("Throne", new Vector3(14, 0.5f, 30), new Vector3(2, 1f, 1.4f), dark, climb: true, grip: 0.9f);
            ctx.Box("ThroneBack", new Vector3(14, 1.5f, 30.8f), new Vector3(2, 3f, 0.4f), dark, climb: true, grip: 0.9f);

            // секрет 1: за ломаемой стеной в камере
            var cw = ctx.Box("CellFakeWall", new Vector3(13.8f, 2, 6), new Vector3(0.4f, 4f, 3f), dark);
            cw.AddComponent<BreakablePanel>();
            ctx.Secret(new Vector3(16, 1f, 6), "hidden", "Скрытая камера", 6, null);

            // скелеты-декор (сферы/цилиндры)
            for (int k = 0; k < 5; k++)
                ctx.Sphere("Bone", new Vector3(2 + k * 7, 0.15f, 20 + (k % 2) * 4),
                    new Vector3(0.3f, 0.25f, 0.3f), MapKit.Mat("", new Color(0.85f, 0.83f, 0.75f), 1f), collider: false);

            ctx.Banana(new Vector3(4, 0.8f, 6));
            ctx.Banana(new Vector3(10, 0.8f, 10));
            ctx.Banana(new Vector3(24, 0.5f, 8));
            ctx.Banana(new Vector3(24, 0.5f, 20));
            ctx.Banana(new Vector3(30, 5f, 33));
            ctx.Banana(new Vector3(14, 1.5f, 30));
            ctx.Banana(new Vector3(16, 0.8f, 6));

            ctx.ParkourNode(new Vector3(4, 1, 14));
            ctx.ParkourNode(new Vector3(14, 1, 24));
            ctx.ParkourNode(new Vector3(24, 1, 4));

            ctx.SpawnAt(new Vector3(14, 1.5f, 0));
        }
    }
}
