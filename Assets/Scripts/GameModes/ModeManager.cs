// ============================================================================
// GRINNERS — МЕНЕДЖЕР ИГРОВЫХ РЕЖИМОВ:
//  • free    — свободная песочница (всё открыто, просто веселимся);
//  • race    — заезд по чекпойнтам паркур-трассы на время;
//  • collect — собери все бананы карты.
// Чекпойнты спавнятся из точек Parkour, построенных картой.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using Grinner.World;

namespace Grinner
{
    public class ModeManager
    {
        public class Modes : MonoBehaviour
        {
            public static Modes I { get; private set; }

            public string ModeId = "free";
            public MapDef Map;
            public bool Online;

            // race
            int nextCheckpoint;
            long raceStartMs = -1;
            List<GameObject> rings = new List<GameObject>();

            // collect
            int collectedCount, totalCount;

            void Awake() { I = this; }
            void OnDestroy() { if (I == this) I = null; }

            // --------------------------------------------------------------
            public void Start(MapDef map, string modeId, bool online, RoomSetup setup)
            {
                StopMode();
                Map = map;
                ModeId = string.IsNullOrEmpty(modeId) ? "free" : modeId;
                Online = online;

                switch (ModeId)
                {
                    case "race": StartRace(); break;
                    case "collect": StartCollect(); break;
                    default:
                        Toast("Свободная игра. Исследуй карту и найди секреты!");
                        break;
                }
            }

            public void StopMode()
            {
                foreach (var r in rings) if (r != null) Destroy(r);
                rings.Clear();
                BananaPickup.OnCollected -= OnBananaCollected;
                nextCheckpoint = 0;
                raceStartMs = -1;
                collectedCount = 0;
                totalCount = 0;
            }

            // ---------------- гонка ----------------
            void StartRace()
            {
                var loader = GrinnerGame.I != null ? GrinnerGame.I.Loader : null;
                var pts = loader != null && loader.Ctx != null ? loader.Ctx.Parkour : new List<Vector3>();
                if (pts.Count < 2)
                {
                    Toast("Для этой карты нет трассы — свободный режим.");
                    ModeId = "free";
                    return;
                }

                for (int i = 0; i < pts.Count; i++)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Checkpoint_" + i;
                    go.transform.SetParent(loader != null ? loader.transform : transform, false);
                    go.transform.position = pts[i] + Vector3.up * 1.2f;
                    go.transform.localScale = new Vector3(1.6f, 1.2f, 1.6f);
                    var r = go.GetComponent<MeshRenderer>();
                    if (r != null) r.sharedMaterial = Util.GetMat("cp_ring", new Color(0.2f, 0.9f, 1f, 0.5f), null, null, new Color(0.1f, 0.7f, 1f), 0f, 1f);
                    var col = go.GetComponent<CapsuleCollider>();
                    if (col != null) { col.isTrigger = true; }
                    var ring = go.AddComponent<CheckpointRing>();
                    ring.Index = i;
                    rings.Add(go);
                }

                raceStartMs = NowMs();
                nextCheckpoint = 0;
                Toast("ГОНКА! Пройди все чекпойнты по порядку. Вперёд!");
            }

            public void HandleCheckpoint(Transform playerRoot, int index)
            {
                if (ModeId != "race") return;
                if (index != nextCheckpoint) return;
                nextCheckpoint++;
                AudioManager.I?.Play2D("sfx_chime", 0.7f, 1f + nextCheckpoint * 0.06f);

                int total = rings.Count;
                if (nextCheckpoint >= total) FinishRace();
                else Toast("Чекпойнт " + nextCheckpoint + "/" + total);
            }

            void FinishRace()
            {
                long ms = NowMs() - raceStartMs;
                raceStartMs = -1;
                AudioManager.I?.Play2D("sfx_win", 1f);
                var p = SaveSystem.Profile;
                if (p != null)
                {
                    var stat = SaveSystem.GetMapStat(Map != null ? Map.id : "");
                    stat.races++;
                    if (stat.bestRaceMs < 0 || ms < stat.bestRaceMs) stat.bestRaceMs = ms;
                    p.wins++;
                    SaveSystem.Save();
                }
                Progression.I?.OnGameFinished(true);
                Toast("ФИНИШ! Время: " + FormatMs(ms));
                if (GrinnerGame.I != null && GrinnerGame.I.Hud != null)
                    GrinnerGame.I.Hud.Toast("🏁 " + FormatMs(ms));
            }

            // ---------------- сбор бананов ----------------
            void StartCollect()
            {
                var loader = GrinnerGame.I != null ? GrinnerGame.I.Loader : null;
                var root = loader != null ? loader.MapGO : null;
                int n = 0;
                if (root != null) n = root.GetComponentsInChildren<BananaPickup>(true).Length;
                totalCount = n;
                collectedCount = 0;
                BananaPickup.OnCollected += OnBananaCollected;
                Toast("СОБЕРИ ВСЕ БАНАНЫ: 0/" + n);
            }

            void OnBananaCollected()
            {
                if (ModeId != "collect") return;
                collectedCount++;
                if (totalCount > 0)
                {
                    Toast("Бананы: " + collectedCount + "/" + totalCount);
                    if (collectedCount >= totalCount)
                    {
                        AudioManager.I?.Play2D("sfx_win", 1f);
                        Progression.I?.OnGameFinished(true);
                        var p = SaveSystem.Profile;
                        if (p != null) { p.wins++; SaveSystem.Save(); }
                        Toast("Все бананы собраны! Ты победил!");
                    }
                }
            }

            // ---------------- утилиты ----------------
            static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            public static string FormatMs(long ms)
            {
                if (ms < 0) return "—";
                TimeSpan t = TimeSpan.FromMilliseconds(ms);
                return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00") + "." + t.Milliseconds / 100;
            }

            void Toast(string msg)
            {
                if (GrinnerGame.I != null && GrinnerGame.I.Hud != null) GrinnerGame.I.Hud.Toast(msg);
            }
        }
    }
}
