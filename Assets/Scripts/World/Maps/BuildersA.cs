// ============================================================================
// GRINNERS — КАРТЫ (часть A): Задние комнаты, Ночной город, Хвойный лес,
// Бассейн, Космостанция. Каждая карта: геометрия, climbable-поверхности,
// скользкие зоны, батуты/кнопки/двери, вода, 2 секрета, бананы, чекпойнты.
// ============================================================================
using UnityEngine;
using Grinner.Character;

namespace Grinner.World
{
    public static partial class BuildersA
    {
        // ==================================================================
        // 1. ЗАДНИЕ КОМНАТЫ — жёлтый лабиринт комнат и колонн
        // ==================================================================
        public static void Backrooms(MapBuilderCtx ctx)
        {
            var wall = MapKit.Mat("tex_wallpaper_yellow", new Color(0.88f, 0.80f, 0.45f), 3f);
            var carpet = MapKit.Mat("tex_carpet_moss", new Color(0.75f, 0.70f, 0.42f), 6f);
            var ceil = MapKit.Mat("tex_ceiling_tile", new Color(0.92f, 0.90f, 0.82f), 4f);
            var damp = MapKit.Mat("tex_concrete", new Color(0.55f, 0.55f, 0.52f), 3f);

            const float cell = 8f, wallH = 3.4f, t = 0.3f;
            var rng = new System.Random(777);

            // пол и потолок арены
            ctx.Box("Floor", new Vector3(16, -0.25f, 16), new Vector3(48, 0.5f, 48), carpet);
            ctx.Box("Ceiling", new Vector3(16, wallH + 0.15f, 16), new Vector3(48, 0.3f, 48), ceil, collider: false);

            // сетка стен: Cell(x,z) -> проходы случайны, но карта связна
            bool[,] wallX = new bool[7, 6], wallZ = new bool[6, 7]; // стены между ячейками
            for (int i = 0; i < 7; i++)
                for (int j = 0; j < 6; j++)
                {
                    wallX[i, j] = rng.Next(100) < 55; // вертикальная стена (вдоль Z)
                    wallZ[i, j] = rng.Next(100) < 55;
                }
            // гарантируем коридор от спавна к центру
            wallX[2, 2] = false; wallZ[2, 2] = false; wallX[3, 2] = false;

            for (int i = 0; i <= 6; i++)
                for (int j = 0; j < 6; j++)
                    if (wallX[i, j])
                        ctx.Box("WallX", new Vector3(i * cell, wallH / 2f, j * cell + cell / 2f),
                            new Vector3(t, wallH, cell), wall, climb: true, grip: 0.9f);

            for (int i = 0; i < 6; i++)
                for (int j = 0; j <= 6; j++)
                    if (wallZ[i, j])
                        ctx.Box("WallZ", new Vector3(i * cell + cell / 2f, wallH / 2f, j * cell),
                            new Vector3(cell, wallH, t), wall, climb: true, grip: 0.9f);

            // внешние стены
            ctx.Box("W0", new Vector3(16, wallH / 2f, -0.15f), new Vector3(48.6f, wallH, t), wall, climb: true);
            ctx.Box("W1", new Vector3(16, wallH / 2f, 48.15f), new Vector3(48.6f, wallH, t), wall, climb: true);
            ctx.Box("W2", new Vector3(-0.15f, wallH / 2f, 16), new Vector3(t, wallH, 48.6f), wall, climb: true);
            ctx.Box("W3", new Vector3(48.15f, wallH / 2f, 16), new Vector3(t, wallH, 48.6f), wall, climb: true);

            // колонны в «плохих» комнатах
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 6; j++)
                    if (rng.Next(100) < 30)
                        ctx.Box("Pillar", new Vector3(i * cell + cell / 2f + (float)rng.NextDouble() * 2 - 1,
                            wallH / 2f, j * cell + cell / 2f + (float)rng.NextDouble() * 2 - 1),
                            new Vector3(0.8f, wallH, 0.8f), wall, climb: true);

            // люминесцентные панели (свет)
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 6; j++)
                    ctx.Panel(new Vector3(i * cell + cell / 2f, wallH - 0.02f, j * cell + cell / 2f),
                        new Vector3(1.6f, 0.05f, 0.5f), new Color(1f, 0.97f, 0.75f));

            // влажные пятна — тёмный бетон (скользко лазаться нельзя, просто декор)
            for (int k = 0; k < 5; k++)
                ctx.Box("Damp", new Vector3((float)rng.NextDouble() * 40 + 4, 0.011f, (float)rng.NextDouble() * 40 + 4),
                    new Vector3(2.2f, 0.02f, 1.6f), damp, collider: false);

            // лужа «миндальной воды» + секрет-водоём
            var puddle = ctx.Box("Almond", new Vector3(36, 0.02f, 8), new Vector3(5, 0.04f, 4),
                MapKit.Mat("tex_water", new Color(0.9f, 0.88f, 0.7f, 0.5f), 2f), collider: false);
            puddle.transform.parent.Find("Almond").gameObject.AddComponent<WaterVolume>();
            puddle.AddComponent<BoxCollider>();
            puddle.GetComponent<BoxCollider>().isTrigger = true;
            puddle.GetComponent<WaterVolume>().Buoy = 1.2f;

            // комната-сейф с секретом «Санता» — за ломаемой панелью
            var sx = 44f; var sz = 44f;
            ctx.Box("SafeW1", new Vector3(sx - 3, wallH / 2f, sz), new Vector3(t, wallH, 6), wall, climb: true);
            ctx.Box("SafeW2", new Vector3(sx, wallH / 2f, sz + 3), new Vector3(6, wallH, t), wall, climb: true);
            var panel = ctx.Box("FakeWall", new Vector3(sx, wallH / 2f, sz - 3), new Vector3(6, wallH, t), wall);
            panel.AddComponent<BreakablePanel>();
            ctx.Secret(new Vector3(sx, 1f, sz), "santa", "Новогодний колпак в тайной комнате", 10, "acc_santa");
            ctx.Banana(new Vector3(sx - 1.5f, 0.8f, sz + 1f));

            // двери между некоторыми комнатами
            for (int k = 0; k < 4; k++)
            {
                int i = rng.Next(1, 6), j = rng.Next(1, 6);
                var d = ctx.Box("Door", new Vector3(i * cell, 1.1f, j * cell), new Vector3(0.15f, 2.2f, 1.2f),
                    MapKit.Mat("tex_wood", new Color(0.6f, 0.5f, 0.35f), 1f));
                d.AddComponent<Door>();
            }

            // бананы по коридорам
            Vector3[] spots = {
                new Vector3(4, 0.8f, 12), new Vector3(20, 0.8f, 4), new Vector3(28, 0.8f, 20),
                new Vector3(12, 0.8f, 36), new Vector3(40, 0.8f, 28), new Vector3(4, 0.8f, 44),
                new Vector3(24, 0.8f, 44), new Vector3(44, 0.8f, 12) };
            foreach (var s in spots) ctx.Banana(s);

            // чекпойнты для заездов
            ctx.ParkourNode(new Vector3(12, 1, 12));
            ctx.ParkourNode(new Vector3(28, 1, 28));
            ctx.ParkourNode(new Vector3(40, 1, 16));

            ctx.SpawnAt(new Vector3(4, 1.5f, 4));
        }

        // ==================================================================
        // 2. НОЧНОЙ ГОРОД — улица, здания, неон, пожарная лестница
        // ==================================================================
        public static void City(MapBuilderCtx ctx)
        {
            var road = MapKit.Mat("tex_asphalt", new Color(0.35f, 0.35f, 0.38f), 8f);
            var walk = MapKit.Mat("tex_concrete", new Color(0.6f, 0.6f, 0.62f), 6f);
            var facade = MapKit.Mat("tex_facade_windows", new Color(0.5f, 0.52f, 0.6f), 2f);
            var brick = MapKit.Mat("tex_rock", new Color(0.55f, 0.4f, 0.35f), 2f);

            ctx.Box("Road", new Vector3(20, -0.25f, 10), new Vector3(52, 0.5f, 26), road);
            ctx.Box("Walk1", new Vector3(20, -0.1f, -2), new Vector3(52, 0.4f, 4), walk);
            ctx.Box("Walk2", new Vector3(20, -0.1f, 22), new Vector3(52, 0.4f, 4), walk);

            // здания вдоль улицы (лазаемые фасады, разная высота)
            float[] xs = { 0, 8, 16, 26, 34, 42 };
            float[] hs = { 9f, 13f, 7.5f, 15f, 11f, 8.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                ctx.Box("BldgA", new Vector3(xs[i] + 3.5f, hs[i] / 2f, -8f), new Vector3(7f, hs[i], 8f),
                    i % 2 == 0 ? facade : brick, climb: true, grip: 0.85f);
                ctx.Box("BldgB", new Vector3(xs[i] + 3.5f, hs[i] * 0.35f, 28f), new Vector3(7f, hs[i] * 0.7f, 8f),
                    i % 2 == 0 ? brick : facade, climb: true, grip: 0.85f);
            }

            // неоновые вывески
            var neons = new[]
            {
                new Color(1f, 0.2f, 0.6f), new Color(0.2f, 0.9f, 1f), new Color(1f, 0.85f, 0.2f),
                new Color(0.6f, 0.3f, 1f), new Color(0.3f, 1f, 0.5f), new Color(1f, 0.5f, 0.2f) };
            for (int i = 0; i < xs.Length; i++)
            {
                ctx.Panel(new Vector3(xs[i] + 3.5f, hs[i] * 0.55f, -3.9f), new Vector3(3.2f, 1.1f, 0.12f), neons[i]);
                ctx.Lamp(new Vector3(xs[i] + 3.5f, hs[i] * 0.55f, -2f), neons[i], 1.6f, 10f);
            }

            // фонарные столбы
            for (int x = 4; x < 44; x += 10)
            {
                ctx.Cyl("LampPost", new Vector3(x, 2.2f, 0.6f), new Vector3(0.18f, 2.2f, 0.18f),
                    MapKit.Mat("tex_metal", new Color(0.3f, 0.3f, 0.32f), 1f));
                ctx.Lamp(new Vector3(x, 4.5f, 0.6f), new Color(1f, 0.9f, 0.7f), 2.2f, 12f);
            }

            // пожарная лестница на здание B (стук-ступени + перила-хват)
            for (int k = 0; k < 7; k++)
            {
                var st = ctx.Box("Stair", new Vector3(30.5f + k * 0.5f, 0.6f + k * 0.55f, 24f),
                    new Vector3(1.4f, 0.1f, 0.5f), MapKit.Mat("tex_metal", new Color(0.45f, 0.45f, 0.48f), 1f),
                    grab: true);
            }
            ctx.Box("Railing", new Vector3(32, 2.8f, 24.4f), new Vector3(4f, 0.08f, 0.08f),
                MapKit.Mat("tex_metal", new Color(0.5f, 0.5f, 0.52f), 1f), grab: true);

            // автобусная остановка
            ctx.Box("StopRoof", new Vector3(14, 2.4f, 0.8f), new Vector3(3f, 0.12f, 1.6f),
                MapKit.Mat("tex_metal", new Color(0.4f, 0.55f, 0.6f), 1f));
            ctx.Box("StopGlass", new Vector3(14, 1.2f, 0.1f), new Vector3(3f, 2.2f, 0.06f),
                MapKit.Mat("tex_water", new Color(0.7f, 0.85f, 0.95f, 0.35f), 1f), climb: true, grip: 0.25f);

            // dumpsters (grabbable crates)
            PropFactory.SpawnCrate(ctx.Root, new Vector3(21, 0.6f, 1.5f), new Vector3(1.8f, 1.2f, 1f), 14f);
            PropFactory.SpawnCrate(ctx.Root, new Vector3(36, 0.6f, 19f), new Vector3(1.8f, 1.2f, 1f), 14f);

            // мокрая разметка (скользкая плитка у люка)
            ctx.Box("WetTile", new Vector3(24, 0.012f, 10), new Vector3(3, 0.02f, 3),
                MapKit.Mat("tex_tile_white", new Color(0.8f, 0.85f, 0.9f), 2f), climb: true, grip: 0.3f, collider: false);

            // секрет: за стройзабором (ноуклип-дыра в заборе) → тайный двор
            ctx.Box("Fence", new Vector3(44, 1f, -6), new Vector3(0.2f, 2f, 8f),
                MapKit.Mat("tex_metal", new Color(0.8f, 0.6f, 0.2f), 1f));
            ctx.Secret(new Vector3(46.5f, 1.2f, -6), "alley", "Тайный двор за стройкой", 6);
            var gate = ctx.Box("Gate", new Vector3(44, 1f, -6), new Vector3(0.3f, 2f, 1.6f),
                MapKit.Mat("tex_metal", new Color(0.75f, 0.55f, 0.2f), 1f));
            var gateDoor = gate.AddComponent<Door>();
            gateDoor.Vertical = false;

            // бананы и чекпойнты
            ctx.Banana(new Vector3(6, 0.8f, 10));
            ctx.Banana(new Vector3(18, 0.8f, 14));
            ctx.Banana(new Vector3(30, 0.8f, 8));
            ctx.Banana(new Vector3(40, 0.8f, 16));
            ctx.Banana(new Vector3(14, 3f, 0.8f));
            ctx.ParkourNode(new Vector3(10, 1, 10));
            ctx.ParkourNode(new Vector3(24, 1, 16));
            ctx.ParkourNode(new Vector3(38, 1, 10));

            ctx.SpawnAt(new Vector3(20, 1.5f, 10));
        }

        // ==================================================================
        // 3. ХВОЙНЫЙ ЛЕС — ели, мосты, ручей, домик на дереве
        // ==================================================================
        public static void Forest(MapBuilderCtx ctx)
        {
            var grass = MapKit.Mat("tex_grass", new Color(0.35f, 0.55f, 0.3f), 10f);
            var bark = MapKit.Mat("tex_bark", new Color(0.45f, 0.32f, 0.22f), 2f);
            var leaves = MapKit.Mat("tex_leaves", new Color(0.2f, 0.45f, 0.22f), 2f);
            var rock = MapKit.Mat("tex_rock", new Color(0.5f, 0.5f, 0.52f), 2f);

            ctx.Box("Ground", new Vector3(16, -0.25f, 16), new Vector3(56, 0.5f, 56), grass);

            // ручей (вода) + камни
            ctx.Water(new Vector3(16, 0.05f, 24), new Vector3(52, 0.5f, 4f));
            for (int k = 0; k < 8; k++)
                ctx.Sphere("Rock", new Vector3(4f + k * 6.5f, 0.25f, 24f + (float)ctx.RR(-1.4f, 1.4f)),
                    new Vector3(1.2f, 0.8f, 1.1f), rock, climb: true, grip: 0.9f);

            // ели: ствол (лазкий!) + кроны
            var treeSpots = new[]
            {
                new Vector3(6, 0, 6), new Vector3(16, 0, 9), new Vector3(28, 0, 5),
                new Vector3(9, 0, 16), new Vector3(36, 0, 14), new Vector3(22, 0, 18),
                new Vector3(5, 0, 36), new Vector3(15, 0, 42), new Vector3(30, 0, 40),
                new Vector3(42, 0, 30), new Vector3(44, 0, 8), new Vector3(38, 0, 46) };
            foreach (var t in treeSpots)
            {
                float h = ctx.RR(6.5f, 9f);
                ctx.Cyl("Trunk", t + new Vector3(0, h / 2f, 0), new Vector3(0.55f, h / 2f, 0.55f), bark,
                    climb: true, grip: 0.95f);
                ctx.Sphere("Crown1", t + new Vector3(0, h * 0.72f, 0), new Vector3(3.4f, 3f, 3.4f), leaves,
                    collider: false);
                ctx.Sphere("Crown2", t + new Vector3(0, h * 0.95f, 0), new Vector3(2.4f, 2.4f, 2.4f), leaves,
                    collider: false);
            }

            // мост из брёвен через ручей
            for (int k = 0; k < 7; k++)
                ctx.Cyl("Log", new Vector3(12 + k * 1.4f, 0.55f, 24), new Vector3(0.3f, 0.7f, 0.3f), bark,
                    grab: true, rot: Quaternion.Euler(90, 0, 0));

            // домик на дереве + лестница-ствол
            var house = new Vector3(28, 5.2f, 5);
            ctx.Box("TreeHouse", house, new Vector3(3f, 0.25f, 3f), MapKit.Mat("tex_wood", new Color(0.6f, 0.45f, 0.3f), 2f));
            ctx.Box("HouseWall1", house + new Vector3(0, 1f, 1.4f), new Vector3(3f, 2f, 0.15f), MapKit.Mat("tex_wood", new Color(0.62f, 0.47f, 0.32f), 2f), climb: true);
            ctx.Box("HouseWall2", house + new Vector3(1.4f, 1f, 0), new Vector3(0.15f, 2f, 3f), MapKit.Mat("tex_wood", new Color(0.62f, 0.47f, 0.32f), 2f), climb: true);
            for (int k = 0; k < 6; k++)
                ctx.Cyl("Step", new Vector3(26.4f, 0.5f + k * 0.85f, 6.5f - k * 0.25f), new Vector3(0.4f, 0.06f, 0.4f), bark, grab: true);

            // верёвочный мост между деревьями (хват-точки)
            for (int k = 0; k < 8; k++)
                ctx.Box("Rope", new Vector3(6 + k * 1.4f, 4.6f - Mathf.Sin(k * 0.4f) * 0.3f, 6),
                    new Vector3(1.5f, 0.05f, 0.05f), MapKit.Mat("tex_wood", new Color(0.7f, 0.6f, 0.4f), 1f), grab: true);

            // костёр
            ctx.Cyl("Campfire", new Vector3(20, 0.25f, 12), new Vector3(0.5f, 0.25f, 0.5f), rock);
            ctx.Lamp(new Vector3(20, 0.9f, 12), new Color(1f, 0.55f, 0.2f), 2.6f, 9f);
            ctx.Panel(new Vector3(20, 0.55f, 12), new Vector3(0.35f, 0.3f, 0.35f), new Color(1f, 0.5f, 0.15f));

            // секрет 1: дупло в старой ели (нокклип внутрь ствола)
            ctx.Secret(new Vector3(44, 1f, 8), "hollow", "Дупло старой ели", 6, null);
            ctx.Box("HollowMark", new Vector3(44, 0.5f, 7.4f), new Vector3(0.6f, 0.8f, 0.1f),
                MapKit.Mat("", new Color(0.15f, 0.1f, 0.08f), 1f), collider: false);

            // секрет 2: сундук на мосту ( BAT — открывает дверь к тайнику)
            var chest = PropFactory.SpawnCrate(ctx.Root, new Vector3(20, 0.8f, 24), new Vector3(1.2f, 0.8f, 0.8f), 6f);
            var btn = new GameObject("ChestButton").transform;
            btn.SetParent(ctx.Root, false);
            btn.position = new Vector3(20, 1.3f, 24);
            var pb = btn.gameObject.AddComponent<PressureButton>();
            pb.HoldTime = 0f;
            var doorGO = new GameObject("SecretDoor");
            doorGO.transform.SetParent(ctx.Root, false);
            doorGO.transform.position = new Vector3(50, 1.1f, 50);
            var dbox = MapKit.Box(ctx.Root, "Door", Vector3.zero, new Vector3(0.2f, 2.2f, 1.4f),
                MapKit.Mat("tex_wood", new Color(0.5f, 0.4f, 0.3f), 1f));
            dbox.transform.SetParent(doorGO.transform, true);
            var sd = doorGO.AddComponent<Door>();
            pb.OnChanged = v => { if (v) sd.SetOpen(true); };
            ctx.Secret(new Vector3(50, 1.2f, 52), "glade", "Поляна за дверью", 8, null);

            // бананы: у дерева, на мосту, в кронах (через прыжок с верёвки)
            ctx.Banana(new Vector3(6, 0.8f, 8));
            ctx.Banana(new Vector3(19, 1f, 24));
            ctx.Banana(new Vector3(28, 5.8f, 5));
            ctx.Banana(new Vector3(36, 0.8f, 14));
            ctx.Banana(new Vector3(15, 0.8f, 42));
            ctx.Banana(new Vector3(42, 0.8f, 30));

            ctx.ParkourNode(new Vector3(10, 1, 10));
            ctx.ParkourNode(new Vector3(24, 1, 20));
            ctx.ParkourNode(new Vector3(36, 1, 40));

            ctx.SpawnAt(new Vector3(20, 1.5f, 32));
        }

        // ==================================================================
        // 4. БАССЕЙН — плитка, вода, вышка, горка, скользко
        // ==================================================================
        public static void Pool(MapBuilderCtx ctx)
        {
            var tile = MapKit.Mat("tex_tile_blue", new Color(0.65f, 0.85f, 0.95f), 4f);
            var tileW = MapKit.Mat("tex_tile_white", new Color(0.9f, 0.93f, 0.95f), 4f);
            var wet = MapKit.Mat("tex_tile_white", new Color(0.75f, 0.85f, 0.92f), 6f);

            ctx.Box("Floor", new Vector3(16, -0.25f, 12), new Vector3(44, 0.5f, 34), tileW);
            ctx.Box("WallN", new Vector3(16, 2.5f, -5), new Vector3(44, 5, 0.4f), tile, climb: true, grip: 0.3f);
            ctx.Box("WallS", new Vector3(16, 2.5f, 29), new Vector3(44, 5, 0.4f), tile, climb: true, grip: 0.3f);
            ctx.Box("WallW", new Vector3(-6, 2.5f, 12), new Vector3(0.4f, 5, 34), tile, climb: true, grip: 0.3f);
            ctx.Box("WallE", new Vector3(38, 2.5f, 12), new Vector3(0.4f, 5, 34), tile, climb: true, grip: 0.3f);

            // чаша бассейна
            ctx.Box("PoolBottom", new Vector3(14, -1.4f, 12), new Vector3(16, 0.4f, 10), tile);
            ctx.Water(new Vector3(14, -0.45f, 12), new Vector3(15.6f, 1.7f, 9.6f));
            ctx.Box("EdgeN", new Vector3(14, 0.1f, 6.6f), new Vector3(17, 0.3f, 0.8f), wet, climb: true, grip: 0.2f);
            ctx.Box("EdgeS", new Vector3(14, 0.1f, 17.4f), new Vector3(17, 0.3f, 0.8f), wet, climb: true, grip: 0.2f);

            // вышка спасателя + лестница
            ctx.Cyl("TowerLeg", new Vector3(26, 1.6f, 8), new Vector3(0.25f, 1.6f, 0.25f),
                MapKit.Mat("tex_metal", new Color(0.7f, 0.72f, 0.75f), 1f));
            ctx.Box("TowerTop", new Vector3(26, 3.3f, 8), new Vector3(2.2f, 0.2f, 2.2f),
                MapKit.Mat("tex_metal", new Color(0.75f, 0.77f, 0.8f), 1f), grab: true);
            ctx.Box("TowerBack", new Vector3(26, 4.2f, 8.9f), new Vector3(2.2f, 1.8f, 0.15f),
                MapKit.Mat("", new Color(0.9f, 0.3f, 0.25f), 1f), climb: true, grip: 0.9f);
            for (int k = 0; k < 5; k++)
                ctx.Box("TowerStep", new Vector3(24.6f, 0.5f + k * 0.6f, 8 - k * 0.3f),
                    new Vector3(1.2f, 0.08f, 0.4f), MapKit.Mat("tex_metal", new Color(0.7f, 0.72f, 0.75f), 1f), grab: true);

            // горка (скользкий наклон)
            var slide = ctx.Box("Slide", new Vector3(33, 1.6f, 16), new Vector3(1.6f, 0.2f, 5.5f),
                MapKit.Mat("", new Color(0.95f, 0.75f, 0.2f), 1f), climb: true, grip: 0.12f,
                rot: Quaternion.Euler(-24f, 0, 0));
            ctx.Box("SlideTop", new Vector3(33, 2.9f, 13.4f), new Vector3(1.8f, 0.3f, 1.8f),
                MapKit.Mat("tex_metal", new Color(0.7f, 0.72f, 0.75f), 1f));

            // батут-мат у бортика
            ctx.Box("Trampoline", new Vector3(4, 0.25f, 20), new Vector3(2.4f, 0.35f, 2.4f),
                MapKit.Mat("", new Color(0.2f, 0.4f, 0.9f), 1f));
            ctx.Root.Find("Trampoline").gameObject.AddComponent<BouncySurface>();

            // раздевалки (комнаты с дверью)
            ctx.Box("RoomW", new Vector3(-2, 1.5f, 24), new Vector3(6, 3, 6), tileW, climb: true, grip: 0.5f);
            var rd = ctx.Box("RoomDoor", new Vector3(-2, 1.1f, 20.9f), new Vector3(1.2f, 2.2f, 0.15f),
                MapKit.Mat("tex_wood", new Color(0.55f, 0.6f, 0.65f), 1f));
            rd.AddComponent<Door>();

            // мокрые следы (пол — скользко: отдельная зона с grip 0)
            ctx.Box("WetFloor", new Vector3(14, 0.012f, 4.5f), new Vector3(16, 0.02f, 2f), wet, collider: false);

            // секрет: под водой — люк в тех-туннель (нокклип)
            var drain = new GameObject("Drain");
            drain.transform.SetParent(ctx.Root, false);
            drain.transform.position = new Vector3(18, -1.1f, 14);
            var dc = drain.AddComponent<SphereCollider>();
            dc.isTrigger = true;
            dc.radius = 1.1f;
            var dz = drain.AddComponent<NoClipZone>();
            dz.Dest = new Vector3(44, 1.5f, 44);
            dz.ToastText = "Ты провалился в тех-туннель под бассейном...";
            ctx.Secret(new Vector3(44, 1.2f, 46), "tunnel", "Тех-туннель под бассейном", 7);

            // секрет 2: за горкой — сундук
            ctx.Secret(new Vector3(36, 0.8f, 20), "behind_slide", "За горкой", 5);

            // бананы
            ctx.Banana(new Vector3(6, 0.8f, 12));
            ctx.Banana(new Vector3(14, -0.5f, 12));
            ctx.Banana(new Vector3(26, 3.9f, 8));
            ctx.Banana(new Vector3(33, 3.4f, 13.4f));
            ctx.Banana(new Vector3(-2, 1.9f, 24));
            ctx.Banana(new Vector3(4, 1f, 20));

            ctx.ParkourNode(new Vector3(8, 1, 8));
            ctx.ParkourNode(new Vector3(20, 1, 20));
            ctx.ParkourNode(new Vector3(32, 1, 8));

            ctx.SpawnAt(new Vector3(14, 1.5f, 24));
        }

        // ==================================================================
        // 5. КОСМОСТАНЦИЯ — модули, низкая гравитация, звёзды
        // ==================================================================
        public static void Space(MapBuilderCtx ctx)
        {
            var hull = MapKit.Mat("tex_metal", new Color(0.72f, 0.75f, 0.8f), 3f);
            var dark = MapKit.Mat("tex_metal", new Color(0.35f, 0.37f, 0.42f), 3f);
            var star = MapKit.Mat("tex_stars", new Color(0.05f, 0.05f, 0.12f), 2f);

            // фон-космос
            ctx.Box("Sky", new Vector3(16, 8, 16), new Vector3(90, 40, 90), star, collider: false);

            // центральный модуль (коридор)
            ctx.Box("CorridorFloor", new Vector3(16, 0, 8), new Vector3(36, 0.4f, 5), dark);
            ctx.Box("CorridorRoof", new Vector3(16, 3.4f, 8), new Vector3(36, 0.3f, 5), hull, collider: false);
            ctx.Box("CorridorWallA", new Vector3(16, 1.7f, 5.6f), new Vector3(36, 3.4f, 0.3f), hull, climb: true, grip: 0.9f);
            ctx.Box("CorridorWallB", new Vector3(16, 1.7f, 10.4f), new Vector3(36, 3.4f, 0.3f), hull, climb: true, grip: 0.9f);

            // иллюминаторы (окна — эмиссия + космос за ними)
            for (int x = 2; x < 34; x += 6)
            {
                ctx.Panel(new Vector3(x, 2f, 5.42f), new Vector3(1.6f, 1f, 0.06f), new Color(0.4f, 0.6f, 1f));
                ctx.Lamp(new Vector3(x, 2f, 6f), new Color(0.5f, 0.7f, 1f), 0.8f, 5f);
            }

            // купол (сфера-остров) с низкой гравитацией — зона LowG
            ctx.Box("DomeFloor", new Vector3(34, 0.5f, 20), new Vector3(14, 0.4f, 14), dark);
            ctx.Sphere("Dome", new Vector3(34, 0.7f, 20), new Vector3(15, 12, 15), hull, collider: true, climb: true, grip: 0.6f);
            var lowg = new GameObject("LowGZone");
            lowg.transform.SetParent(ctx.Root, false);
            lowg.transform.position = new Vector3(34, 3f, 20);
            var lc = lowg.AddComponent<SphereCollider>();
            lc.isTrigger = true;
            lc.radius = 6.5f;
            lowg.AddComponent<LowGravity>();

            // парящие ящики (low-g + grab)
            PropFactory.SpawnCrate(ctx.Root, new Vector3(31, 2.5f, 17), new Vector3(1f, 1f, 1f), 4f);
            PropFactory.SpawnCrate(ctx.Root, new Vector3(36, 3.5f, 22), new Vector3(0.8f, 0.8f, 0.8f), 3f);
            PropFactory.SpawnBall(ctx.Root, new Vector3(33, 4f, 20), new Color(0.8f, 0.4f, 0.3f), 2f, 0.35f);

            // шлюз с дверью + кнопка
            ctx.Box("Airlock", new Vector3(-2, 1.7f, 8), new Vector3(4, 3.4f, 4.4f), dark, climb: true, grip: 0.8f);
            var ad = ctx.Box("AirlockDoor", new Vector3(0, 1.1f, 8), new Vector3(0.25f, 2.2f, 1.8f), hull);
            var adoor = ad.AddComponent<Door>();
            var abtnGO = new GameObject("AirlockButton");
            abtnGO.transform.SetParent(ctx.Root, false);
            abtnGO.transform.position = new Vector3(-1.5f, 0.1f, 5f);
            var abtn = abtnGO.AddComponent<PressureButton>();
            abtn.OnChanged = v => { if (v) adoor.SetOpen(true); };

            // щели в полу (hazard): красные панели, проваливаешься в космос → респавн
            for (int k = 0; k < 3; k++)
            {
                var gap = ctx.Box("Gap", new Vector3(8 + k * 9, 0.21f, 8), new Vector3(1.4f, 0.02f, 1.6f),
                    MapKit.Mat("", new Color(1f, 0.25f, 0.2f), 1f, new Color(0.8f, 0.1f, 0.05f)), collider: false);
            }
            var voidGO = new GameObject("Void");
            voidGO.transform.SetParent(ctx.Root, false);
            voidGO.transform.position = new Vector3(16, -6f, 8);
            var vc = voidGO.AddComponent<BoxCollider>();
            vc.isTrigger = true;
            vc.size = new Vector3(36, 2f, 6);
            voidGO.AddComponent<VoidZone>();

            // вращающееся кольцо-платформа
            var ring = new GameObject("RingPlatform");
            ring.transform.SetParent(ctx.Root, false);
            ring.transform.position = new Vector3(52, 2f, 20);
            var ringMesh = MapKit.Cyl(ctx.Root, "Ring", Vector3.zero, new Vector3(5, 0.3f, 5), dark, climb: true, grip: 0.7f);
            ringMesh.transform.SetParent(ring.transform, true);
            ring.AddComponent<RotatingPlatform>();

            // секрет 1: за куполом — астероид-обломок
            ctx.Secret(new Vector3(48, 2f, 32), "asteroid", "Обломок астероида у купола", 8, null);
            ctx.Sphere("Asteroid", new Vector3(48, 1f, 32), new Vector3(3f, 2.4f, 2.6f),
                MapKit.Mat("tex_rock", new Color(0.45f, 0.42f, 0.4f), 2f), climb: true, grip: 0.85f);

            // секрет 2: в техническом отсеке (ломается панель)
            ctx.Box("TechBox", new Vector3(-6, 1.5f, 20), new Vector3(6, 3, 6), dark, climb: true, grip: 0.8f);
            var tp = ctx.Box("TechPanel", new Vector3(-6, 1.5f, 17), new Vector3(2.4f, 2.4f, 0.2f), hull);
            tp.AddComponent<BreakablePanel>();
            ctx.Secret(new Vector3(-6, 1.2f, 21), "techbay", "Технический отсек", 7, null);

            ctx.Banana(new Vector3(4, 0.8f, 8));
            ctx.Banana(new Vector3(12, 0.8f, 8));
            ctx.Banana(new Vector3(22, 0.8f, 8));
            ctx.Banana(new Vector3(31, 3f, 18));
            ctx.Banana(new Vector3(36, 4.5f, 23));
            ctx.Banana(new Vector3(52, 3f, 20));
            ctx.Banana(new Vector3(-6, 2f, 21));

            ctx.ParkourNode(new Vector3(8, 1, 8));
            ctx.ParkourNode(new Vector3(24, 1, 8));
            ctx.ParkourNode(new Vector3(34, 2, 20));

            ctx.SpawnAt(new Vector3(2, 1.5f, 8));
        }
    }
}
