// ============================================================================
// GRINNERS — РЕЕСТР КАРТ (10 карт): данные, поиск, названия.
// Геометрия каждой карты строится в MapBuildersA / MapBuildersB.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Grinner.World
{
    public static class MapDatabase
    {
        public static List<MapDef> All { get; } = new List<MapDef>();

        static MapDef Reg(string id, string title, string descRu, Color accent, string music,
            bool parkour = false, int secrets = 2)
        {
            var m = new MapDef
            {
                id = id,
                title = title,
                descRu = descRu,
                accent = accent,
                music = music,
                parkour = parkour,
                secretsPlanned = secrets
            };
            All.Add(m);
            return m;
        }

        static MapDatabase()
        {
            var br = Reg("backrooms", "Задние комнаты",
                "Жёлтые стены, гул ламп. Знакомо и тревожно.",
                new Color(0.85f, 0.75f, 0.25f), "mus_backrooms");
            br.Build = BuildersA.Backrooms;

            var city = Reg("city", "Ночной город",
                "Неон, крыши и мокрые улицы.",
                new Color(0.55f, 0.3f, 0.9f), "mus_city");
            city.Build = BuildersA.City;

            var forest = Reg("forest", "Хвойный лес",
                "Ели, туман и старые лестницы в кронах.",
                new Color(0.25f, 0.6f, 0.35f), "mus_forest");
            forest.Build = BuildersA.Forest;
            forest.parkour = true;

            var pool = Reg("pool", "Бассейн",
                "Плитка, вода и скользкие бортики.",
                new Color(0.3f, 0.7f, 0.95f), "mus_pool");
            pool.Build = BuildersA.Pool;

            var space = Reg("space", "Космостанция",
                "Низкая гравитация. Осторожнее — щели в полу.",
                new Color(0.35f, 0.4f, 0.85f), "mus_space");
            space.Build = BuildersA.Space;

            var dream = Reg("dream", "Сон",
                "Плавные острова и радужные трещины.",
                new Color(0.95f, 0.55f, 0.85f), "mus_dream");
            dream.Build = BuildersB.Dream;

            var roof = Reg("roof", "Крыши",
                "Прыжки между домами. Не смотри вниз.",
                new Color(0.9f, 0.5f, 0.25f), "mus_city");
            roof.Build = BuildersB.Roof;
            roof.parkour = true;

            var factory = Reg("factory", "Фабрика",
                "Конвейеры, прессы и ржавые балки.",
                new Color(0.7f, 0.55f, 0.3f), "mus_backrooms");
            factory.Build = BuildersB.Factory;

            var mall = Reg("mall", "Торговый центр",
                "Эскалаторы, фонтан и закрытые витрины.",
                new Color(0.9f, 0.35f, 0.55f), "mus_menu");
            mall.Build = BuildersB.Mall;

            var dungeon = Reg("dungeon", "Подземелье",
                "Катакомбы, лифты и скрытые проходы.",
                new Color(0.5f, 0.55f, 0.6f), "mus_backrooms");
            dungeon.Build = BuildersB.Dungeon;
        }

        public static MapDef Find(string id)
        {
            foreach (var m in All) if (m.id == id) return m;
            return null;
        }

        public static string TitleOf(string id)
        {
            var m = Find(id);
            return m != null ? m.title : id;
        }
    }

    // Делегаты построения — частичные классы BuildersA / BuildersB
    public static partial class BuildersA { }
    public static partial class BuildersB { }
}
