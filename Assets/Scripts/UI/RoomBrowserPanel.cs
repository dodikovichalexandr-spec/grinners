// ============================================================================
// GRINNERS — онлайн-комнаты: создание (хост на устройстве игрока), поиск
// через мастер-сервер, вход по коду или напрямую по IP. Без «фейковых»
// игроков: всё соединение — настоящий UDP-сеть (см. Assets/Scripts/Net).
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Grinner.Net;
using Grinner.World;
using static UnityEngine.Object;

namespace Grinner.UI
{
    public static class RoomBrowserPanel
    {
        static GameObject overlay;
        static Text statusText;

        // ------------------------------------------------------------------
        public static void OpenCreate(Transform parent, MapDef map, string modeId)
        {
            Cleanup();
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = BuildOverlay(parent, cw, ch, "СОЗДАТЬ КОМНАТУ", out var rt);

            var nameIn = NickInput.Create(rt, "Комната " + (SaveSystem.Profile != null ? SaveSystem.Profile.nick : ""),
                new Vector2(0, 120), new Vector2(620, 90), v => roomName = v, "Название комнаты");
            nameIn.Button.RT.SetParent(rt, false);

            ToggleWidget.Create(rt, "Приватная (только по коду)", new Vector2(0, -20), new Vector2(620, 84), false,
                v => isPrivate = v).RT.SetParent(rt, false);

            var info = UiText.Make(rt, $"Карта: {map.title}   •   Режим: {modeId}", 26,
                new Color(0.8f, 0.85f, 1f));
            var irt = (RectTransform)info.transform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(800, 44);
            irt.anchoredPosition = new Vector2(0, -130);

            var note = UiText.Make(rt,
                "Хостом становится твоё устройство. Другие игроки подключаются по коду\nили через мастер-сервер (адрес настраивается в профиле/настройках).",
                21, new Color(0.65f, 0.72f, 0.9f));
            var nrt = (RectTransform)note.transform;
            nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f);
            nrt.sizeDelta = new Vector2(1000, 70);
            nrt.anchoredPosition = new Vector2(0, -210);

            ButtonWidget.Create(rt, "СОЗДАТЬ", new Vector2(0, -320), new Vector2(460, 96),
                new Color(0.2f, 0.5f, 0.32f),
                () =>
                {
                    var setup = new RoomSetup
                    {
                        AsHost = true,
                        RoomName = string.IsNullOrEmpty(roomName) ? "Комната" : roomName,
                        MapId = map.id,
                        ModeId = modeId,
                        IsPrivate = isPrivate,
                        Port = 7778 + UnityEngine.Random.Range(0, 500),
                    };
                    statusText.text = "Создаём комнату...";
                    NetManager.HostBegin(setup, ok =>
                    {
                        if (!ok) { statusText.text = "Не удалось создать комнату (порт занят?)"; AudioManager.I?.Play2D("sfx_error"); return; }
                        ShowWaiting(parent, map, modeId, true);
                    });
                }, 36);
            ButtonWidget.Create(rt, "НАЗАД", new Vector2(0, -440), new Vector2(300, 76),
                new Color(0.35f, 0.2f, 0.22f), Cleanup, 26);

            statusText = MakeStatus(rt, ch);
        }

        static string roomName = "";
        static bool isPrivate;

        // ------------------------------------------------------------------
        public static void OpenJoin(Transform parent)
        {
            Cleanup();
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = BuildOverlay(parent, cw, ch, "ПОДКЛЮЧИТЬСЯ", out var rt);

            ButtonWidget.Create(rt, "НАЙТИ ПУБЛИЧНЫЕ КОМНАТЫ", new Vector2(0, 200), new Vector2(640, 92),
                new Color(0.24f, 0.32f, 0.6f), () => RefreshList(rt), 30);

            var codeIn = NickInput.Create(rt, "", new Vector2(0, 60), new Vector2(420, 88),
                v => { if (!string.IsNullOrWhiteSpace(v)) JoinByCode(v.Trim()); }, "Код комнаты");
            codeIn.Button.RT.SetParent(rt, false);

            var ipIn = NickInput.Create(rt, "", new Vector2(0, -70), new Vector2(420, 88),
                v => { if (!string.IsNullOrWhiteSpace(v)) JoinAddress(v.Trim()); }, "IP хоста (прямой вход)");
            ipIn.Button.RT.SetParent(rt, false);

            statusText = MakeStatus(rt, ch);
            ButtonWidget.Create(rt, "НАЗАД", new Vector2(0, -430), new Vector2(300, 76),
                new Color(0.35f, 0.2f, 0.22f), Cleanup, 26);
        }

        static void JoinByCode(string code)
        {
            statusText.text = "Ищем комнату по коду " + code + "...";
            NetManager.JoinByCode(code, ok =>
            {
                if (!ok) { statusText.text = "Комната не найдена или мастер-сервер недоступен."; AudioManager.I?.Play2D("sfx_error"); return; }
                statusText.text = "Подключено. Ждём старта игры от хоста...";
                WaitForStart(null);
            });
        }

        static void JoinAddress(string ip)
        {
            statusText.text = "Подключаемся к " + ip + "...";
            NetManager.JoinAddress(ip, 7778, ok =>
            {
                if (!ok) { statusText.text = "Не удалось подключиться."; AudioManager.I?.Play2D("sfx_error"); return; }
                statusText.text = "Подключено. Ждём старта игры от хоста...";
                WaitForStart(null);
            });
        }

        static void RefreshList(RectTransform rt)
        {
            statusText.text = "Запрашиваем список комнат...";
            NetManager.RefreshRoomList(list =>
            {
                // чистим старые строки
                foreach (Transform c in rt)
                    if (c.name.StartsWith("RoomRow")) Destroy(c.gameObject);
                if (list == null || list.Count == 0)
                {
                    statusText.text = "Публичных комнат нет. Создай свою или войди по коду.";
                    return;
                }
                statusText.text = "Найдено комнат: " + list.Count;
                float y = -160;
                foreach (var room in list)
                {
                    var captured = room;
                    var row = ButtonWidget.Create(rt,
                        $"{room.name}   •   {room.hostNick}   •   {room.players}/{room.max}   •   карта: {MapDatabase.TitleOf(room.mapId)}",
                        new Vector2(0, y), new Vector2(1050, 78), new Color(0.22f, 0.26f, 0.42f),
                        () =>
                        {
                            statusText.text = "Подключаемся к «" + room.name + "»...";
                            NetManager.JoinRoom(captured, ok =>
                            {
                                if (!ok) { statusText.text = "Не удалось подключиться."; AudioManager.I?.Play2D("sfx_error"); return; }
                                statusText.text = "Подключено. Ждём старта игры...";
                                WaitForStart(null);
                            });
                        }, 24);
                    row.RT.SetParent(rt, false);
                    row.name = "RoomRow_" + room.code;
                    y -= 88;
                    if (y < -420) break;
                }
            });
        }

        // ------------------------------------------------------------------
        static void ShowWaiting(Transform parent, MapDef map, string modeId, bool isHost)
        {
            Cleanup();
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            BuildOverlay(parent, cw, ch, isHost ? "КОМНАТА СОЗДАНА" : "ПОДКЛЮЧЕНИЕ", out var rt);

            var code = UiText.Make(rt, "Код комнаты:  " + NetManager.RoomCode, 44, new Color(1f, 0.9f, 0.4f));
            var crt = (RectTransform)code.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(1000, 70);
            crt.anchoredPosition = new Vector2(0, 220);

            playersLabel = UiText.Make(rt, "Игроков: " + NetManager.PlayerCount, 28, new Color(0.85f, 0.9f, 1f));
            var prt = (RectTransform)playersLabel.transform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(900, 50);
            prt.anchoredPosition = new Vector2(0, 130);

            statusText = MakeStatus(rt, ch);
            statusText.text = isHost
                ? "Приглашай друзей по коду. Когда все будут — начинай!"
                : "Ждём, пока хост начнёт игру...";

            if (isHost)
            {
                ButtonWidget.Create(rt, "НАЧАТЬ ИГРУ", new Vector2(0, -60), new Vector2(520, 100),
                    new Color(0.2f, 0.55f, 0.32f),
                    () =>
                    {
                        NetManager.HostStartGame(map.id, modeId);
                        var m = MapDatabase.Find(map.id) ?? map;
                        Cleanup();
                        GrinnerGame.I.StartGame(m, modeId, true, null);
                    }, 36);
            }
            else
            {
                WaitForStart(map);
            }

            ButtonWidget.Create(rt, "ВЫЙТИ ИЗ КОМНАТЫ", new Vector2(0, -220), new Vector2(460, 84),
                new Color(0.4f, 0.2f, 0.22f),
                () => { NetManager.Stop(); Cleanup(); }, 28);
        }

        static Text playersLabel;
        static Action<string, string> startHandler;

        static void WaitForStart(MapDef fallback)
        {
            NetManager.RoomStarted -= startHandler;
            startHandler = (mapId, modeId) =>
            {
                var map = MapDatabase.Find(mapId) ?? fallback;
                if (map == null) { if (statusText != null) statusText.text = "Ошибка: карта " + mapId + " не найдена"; return; }
                Cleanup();
                GrinnerGame.I.StartGame(map, modeId, true, null);
            };
            NetManager.RoomStarted += startHandler;
        }

        // ------------------------------------------------------------------
        static GameObject BuildOverlay(Transform parent, float cw, float ch, string title, out RectTransform rt)
        {
            var go = new GameObject("RoomOverlay");
            go.transform.SetParent(parent, false);
            overlay = go;
            rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.92f);
            var t = UiText.Make(rt, title, 46, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)t.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 84);
            trt.anchoredPosition = new Vector2(0, -18);
            return go;
        }

        static Text MakeStatus(RectTransform rt, float ch)
        {
            var st = UiText.Make(rt, "", 25, new Color(0.7f, 0.95f, 0.75f), TextAnchor.MiddleCenter);
            var srt = (RectTransform)st.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(cw_status, 60);
            srt.anchoredPosition = new Vector2(0, 90);
            return st;
        }
        const float cw_status = 1400f;

        public static void Cleanup()
        {
            NetManager.RoomStarted -= startHandler;
            startHandler = null;
            if (overlay != null) { Destroy(overlay); overlay = null; }
            statusText = null;
        }
    }
}
