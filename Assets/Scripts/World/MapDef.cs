// ============================================================================
// GRINNERS — определение карты и загрузчик: MapDef (данные + делегат
// построения), SecretSpot (секрет, выдаёт награду и может открыть дверь),
// MapLoader (короткий фрейм-билд, объединение статики, очистка).
// ============================================================================
using System;
using UnityEngine;

namespace Grinner.World
{
    public class MapDef
    {
        public string id;
        public string title;
        public string descRu;
        public Color accent;
        public int secretsPlanned = 2;
        public bool parkour;
        public string music;

        /// <summary>Точка появления (заполняется после построения).</summary>
        public Vector3 spawnPoint = new Vector3(0, 2, 0);

        /// <summary>Функция построения геометрии/объектов карты.</summary>
        public Action<MapBuilderCtx> Build;
    }

    /// <summary>Секретная точка: касание → награда + опционально дверь.</summary>
    public class SecretSpot : MonoBehaviour
    {
        public string mapId;
        public string spotId;
        public string hintRu;
        public int reward = 5;
        public string rewardAcc;      // id аксессуара или null
        public Door linkedDoor;
        public bool Opened;

        void OnTriggerEnter(Collider other)
        {
            if (Opened) return;
            var av = other.GetComponentInParent<Grinner.Character.GrinnerAvatar>();
            if (av == null || !av.IsLocal) return;
            Opened = true;
            Progression.I.SecretFound(mapId, spotId, reward, rewardAcc);
            if (linkedDoor != null) linkedDoor.SetOpen(true);
            AudioManager.I.PlayAt(transform.position, "sfx_chime", 1f, 1.1f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, 1.3f);
        }
    }

    /// <summary>Загрузчик карт: строит мир в WorldRoot, объединяет статику.</summary>
    public class MapLoader : MonoBehaviour
    {
        public MapDef Current;
        public GameObject MapGO;
        public MapBuilderCtx Ctx;

        public void Load(MapDef map, string modeId, bool online, Action<MapDef> cb)
        {
            Unload();
            Current = map;

            var game = GrinnerGame.I;
            var rootGO = new GameObject("Map_" + map.id);
            rootGO.transform.SetParent(game != null ? game.WorldRoot : transform, false);
            MapGO = rootGO;

            MapKit.ResetLights();
            MapKit.MapRoot = rootGO.transform;

            var ctx = new MapBuilderCtx(rootGO.transform, map);
            Ctx = ctx;
            try
            {
                map.Build?.Invoke(ctx);
            }
            catch (Exception e)
            {
                Debug.LogError("[MapLoader] ошибка построения карты " + map.id + ": " + e);
            }

            MapKit.BakeMerged(rootGO.transform);
            MapKit.MapRoot = null;

            map.spawnPoint = ctx.Spawns.Count > 0 ? ctx.Spawns[0] : new Vector3(0, 2f, 0);
            cb?.Invoke(map);
        }

        public void Unload()
        {
            MapKit.MapRoot = null;
            MapKit.ResetLights();
            if (MapGO != null) { Destroy(MapGO); MapGO = null; }
            var game = GrinnerGame.I;
            var root = game != null ? game.WorldRoot : null;
            if (root != null)
            {
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    var c = root.GetChild(i);
                    if (c.name.StartsWith("Map_")) Destroy(c.gameObject);
                }
            }
            Current = null;
            Ctx = null;
        }
    }
}
