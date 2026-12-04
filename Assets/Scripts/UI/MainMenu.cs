// ============================================================================
// GRINNERS — главное меню: 3D-превью персонажа на фоне, кнопки разделов,
// создание профиля при первом запуске, выбор режима → карты → игра/комната.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Object;
using UnityEngine.UI;
using Grinner.World;

namespace Grinner.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        Canvas canvas;
        GameObject mainLayout, panelHost;
        Text statusLine;

        public void Show()
        {
            if (canvas == null) Build();
            canvas.gameObject.SetActive(true);
            RefreshNickChip();
            var p = SaveSystem.Profile;
            if (p == null || string.IsNullOrEmpty(p.nick)) OpenNickCreate();
            else ClosePanel();
        }

        public void Hide()
        {
            if (canvas != null) canvas.gameObject.SetActive(false);
        }

        void Build()
        {
            var go = new GameObject("MenuCanvas");
            go.transform.SetParent(GrinnerGame.I.UiRoot, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = CanvasFactory.RectOf(go);

            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);

            // панель-хост для дочерних окон
            var ph = new GameObject("PanelHost");
            ph.transform.SetParent(root, false);
            var phr = ph.AddComponent<RectTransform>();
            phr.anchorMin = phr.anchorMax = phr.pivot = new Vector2(0.5f, 0.5f);
            phr.sizeDelta = new Vector2(cw, ch);
            panelHost = ph;

            // ---------- главный layout ----------
            mainLayout = new GameObject("MainLayout");
            mainLayout.transform.SetParent(root, false);
            var lr = CanvasFactory.RectOf(mainLayout);
            lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f);
            lr.sizeDelta = new Vector2(cw, ch);

            var logo = UiText.Make(lr, "GRINNERS", 120, new Color(1f, 0.87f, 0.35f), TextAnchor.UpperCenter);
            var lrt = (RectTransform)logo.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.sizeDelta = new Vector2(cw, 180);
            lrt.anchoredPosition = new Vector2(0, -60);

            var sub = UiText.Make(lr, "физические руки  •  10 карт  •  онлайн  •  100% бесплатно", 34,
                new Color(0.85f, 0.88f, 1f), TextAnchor.UpperCenter);
            var srt = (RectTransform)sub.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.sizeDelta = new Vector2(cw, 60);
            srt.anchoredPosition = new Vector2(0, -235);

            // колонка кнопок слева
            float bx = -cw * 0.5f + 300f;
            var entries = new (string label, Action act)[]
            {
                ("ИГРАТЬ", OpenModes),
                ("КАРТЫ", () => OpenMaps("free")),
                ("ПЕРСОНАЖ", () => CharacterEditorPanel.Open(panelHost.transform, null)),
                ("МАГАЗИН", () => ShopPanel.Open(panelHost.transform, null)),
                ("ПРОФИЛЬ", () => ProfilePanel.Open(panelHost.transform, null)),
                ("НАСТРОЙКИ", () => SettingsPanel.Open(panelHost.transform, null)),
                ("ВЫЙТИ", GrinnerGame.QuitGame),
            };
            for (int i = 0; i < entries.Length; i++)
            {
                var (label, act) = entries[i];
                var action = act;
                var b = ButtonWidget.Create(lr.transform, label, new Vector2(bx, 170 - i * 118), new Vector2(430, 96),
                    new Color(0.18f, 0.22f, 0.38f), () => action(), 38);
                b.RT.localScale = Vector3.one * 0.01f;
                Tweens.Scale(b.RT, new Vector2(0.01f, 0.01f), Vector2.one, 0.4f + i * 0.05f);
            }

            // чип профиля справа сверху
            var chipGo = new GameObject("NickChip");
            chipGo.transform.SetParent(lr, false);
            var chip = ButtonWidget.Create(chipGo.transform, "Профиль", new Vector2(cw * 0.5f - 250, ch * 0.5f - 70),
                new Vector2(440, 84), new Color(0.2f, 0.24f, 0.4f), () => ProfilePanel.Open(panelHost.transform, null), 28);
            nickChip = chip;
            RefreshNickChip();

            // статус-строка (нижняя)
            var st = UiText.Make(lr, "", 26, new Color(0.7f, 0.75f, 0.9f), TextAnchor.LowerCenter);
            var strt = (RectTransform)st.transform;
            strt.anchorMin = strt.anchorMax = new Vector2(0.5f, 0f);
            strt.pivot = new Vector2(0.5f, 0f);
            strt.sizeDelta = new Vector2(cw, 50);
            strt.anchoredPosition = new Vector2(0, 14);
            statusLine = st;

            var ver = UiText.Make(lr, "v0.1.0 • открытые исходники • без донатов и IAP", 22,
                new Color(0.5f, 0.55f, 0.7f), TextAnchor.LowerRight);
            var vrt = (RectTransform)ver.transform;
            vrt.anchorMin = vrt.anchorMax = new Vector2(1f, 0f);
            vrt.pivot = new Vector2(1f, 0f);
            vrt.sizeDelta = new Vector2(cw * 0.6f, 40);
            vrt.anchoredPosition = new Vector2(-16, 10);
        }

        ButtonWidget nickChip;

        public void RefreshNickChip()
        {
            var p = SaveSystem.Profile;
            if (nickChip == null) return;
            nickChip.SetText((p != null && !string.IsNullOrEmpty(p.nick) ? p.nick : "Гость") + "   🍌 " + (p != null ? p.bananas : 0));
        }

        public void SetStatus(string s) { if (statusLine != null) statusLine.text = s; }

        // ------------------------------------------------------------------
        // Панели
        // ------------------------------------------------------------------
        public void OpenNickCreate()
        {
            var panel = NewPanel("СОЗДАЙ ПРОФИЛЬ");
            var desc = UiText.Make(panel, "Придумай ник — его увидят другие игроки.\nВсё в игре бесплатно, донатов нет.", 30,
                new Color(0.85f, 0.88f, 1f));
            var drt = (RectTransform)desc.transform;
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(900, 140);
            drt.anchoredPosition = new Vector2(0, 120);

            var nick = "";
            var input = NickInput.Create(panel, "", new Vector2(0, -20), new Vector2(560, 90), v => nick = v);
            input.Open();

            ButtonWidget.Create(panel, "СОЗДАТЬ", new Vector2(0, -170), new Vector2(420, 96),
                new Color(0.2f, 0.55f, 0.32f), () =>
                {
                    string v = (input.Value ?? "").Trim();
                    if (v.Length < 3 || v.Length > 16)
                    {
                        SetStatus("Ник должен быть от 3 до 16 символов");
                        AudioManager.I?.Play2D("sfx_error");
                        return;
                    }
                    SaveSystem.CreateProfile(v);
                    var av = GrinnerGame.I.PreviewAvatar;
                    if (av != null) av.SetNick(v);
                    RefreshNickChip();
                    ClosePanel();
                    SetStatus("Добро пожаловать, " + v + "!");
                    AudioManager.I?.Play2D("sfx_achieve");
                }, 36);
        }

        public void OpenModes()
        {
            var panel = NewPanel("ВЫБЕРИ РЕЖИМ");
            AddModeRow(panel, 0, "СВОБОДНЫЙ РЕЖИМ", "исследуй карты, секреты, физика", "free");
            AddModeRow(panel, 1, "ПАРКУР-ГОНКА", "кольца на время — трассы на картах с паркуром", "parkour");
            AddModeRow(panel, 2, "ПРЯТКИ", "нужен онлайн: 1 ищет, остальные прячутся", "hide");
            AddModeRow(panel, 3, "СБОР БАНАНОВ", "собери максимум бананов за 90 секунд", "collect");
        }

        void AddModeRow(Transform panel, int idx, string title, string desc, string modeId)
        {
            var b = ButtonWidget.Create(panel, title, new Vector2(0, 210 - idx * 150), new Vector2(760, 116),
                new Color(0.2f, 0.26f, 0.44f), () => OpenMaps(modeId), 34);
            var d = UiText.Make(b.gameObject.transform, desc, 22, new Color(0.75f, 0.8f, 0.95f), TextAnchor.MiddleCenter);
            var drt = (RectTransform)d.transform;
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(740, 40);
            drt.anchoredPosition = new Vector2(0, -66);
        }

        public void OpenMaps(string modeId)
        {
            var panel = NewPanel("ВЫБЕРИ КАРТУ  •  режим: " + ModeTitle(modeId));
            var maps = MapDatabase.All;
            var sa = ScrollArea.Create(panel, "MapScroll", new Vector2(0, -40), new Vector2(1560, 900),
                grid: true, cell: new Vector2(720, 210));
            for (int i = 0; i < maps.Count; i++)
            {
                var map = maps[i];
                var row = sa.NewItemRow("MapCell_" + map.id, new Vector2(720, 210));
                var captured = map;
                var b = row.gameObject.AddComponent<ButtonWidget>();
                b.RT = row;
                b.BaseColor = new Color(map.accent.r * 0.35f + 0.08f, map.accent.g * 0.35f + 0.08f, map.accent.b * 0.35f + 0.1f);
                b.OnClick = () => OpenPlayPanel(captured, modeId);
                var bg = row.gameObject.AddComponent<Image>();
                bg.sprite = Sprites.RoundRect(720, 210, 26, b.BaseColor);
                TouchInputManager.I?.Register(b);

                var t = UiText.Make(row, map.title, 34, Color.white, TextAnchor.UpperLeft);
                var trt = (RectTransform)t.transform;
                trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0, 1);
                trt.sizeDelta = new Vector2(680, 60);
                trt.anchoredPosition = new Vector2(24, -18);
                var d = UiText.Make(row,
                    map.descRu + "\nсекреты: " + map.secretsPlanned + (map.parkour ? "  •  паркур-трасса" : ""),
                    21, new Color(0.85f, 0.88f, 1f), TextAnchor.UpperLeft);
                var drt = (RectTransform)d.transform;
                drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0, 1);
                drt.sizeDelta = new Vector2(680, 110);
                drt.anchoredPosition = new Vector2(24, -80);
            }
            sa.RefreshScroll();
        }

        string ModeTitle(string modeId)
        {
            switch (modeId)
            {
                case "parkour": return "Паркур-гонка";
                case "hide": return "Прятки";
                case "collect": return "Сбор бананов";
                default: return "Свободный режим";
            }
        }

        public void OpenPlayPanel(MapDef map, string modeId)
        {
            var panel = NewPanel(map.title);
            var d = UiText.Make(panel.transform, "Режим: " + ModeTitle(modeId), 28, new Color(0.8f, 0.85f, 1f));
            var drt = (RectTransform)d.transform;
            drt.anchorMin = drt.anchorMax = drt.pivot = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(800, 50);
            drt.anchoredPosition = new Vector2(0, 210);

            ButtonWidget.Create(panel, "ИГРАТЬ ЛОКАЛЬНО", new Vector2(0, 90), new Vector2(640, 96),
                new Color(0.2f, 0.52f, 0.32f),
                () => { ClosePanel(); GrinnerGame.I.StartGame(map, modeId, false); }, 34);
            ButtonWidget.Create(panel.transform, "СОЗДАТЬ КОМНАТУ", new Vector2(0, -30), new Vector2(640, 96),
                new Color(0.24f, 0.32f, 0.6f),
                () => { ClosePanel(); RoomBrowserPanel.OpenCreate(panelHost.transform, map, modeId); }, 34);
            ButtonWidget.Create(panel.transform, "ПРИСОЕДИНИТЬСЯ", new Vector2(0, -150), new Vector2(640, 96),
                new Color(0.45f, 0.3f, 0.55f),
                () => { ClosePanel(); RoomBrowserPanel.OpenJoin(panelHost.transform); }, 34);
            var note = UiText.Make(panel.transform, "Онлайн: хост-сервер на твоём телефоне или выделенном сервере.\nМастер-сероп для поиска комнат — см. Server/README.", 21,
                new Color(0.65f, 0.7f, 0.85f));
            var nrt = (RectTransform)note.transform;
            nrt.anchorMin = nrt.anchorMax = nrt.pivot = new Vector2(0.5f, 0.5f);
            nrt.sizeDelta = new Vector2(900, 80);
            nrt.anchoredPosition = new Vector2(0, -280);
        }

        /// <summary>Создаёт затемняющую панель с заголовком и кнопкой «Назад». Возвращает контейнер контента.</summary>
        public Transform NewPanel(string title)
        {
            ClosePanel();
            mainLayout.SetActive(false);
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var panel = new GameObject("Panel_" + title);
            panel.transform.SetParent(panelHost.transform, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = panel.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.82f);

            var t = UiText.Make(panel.transform, title.ToUpper(), 52, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)t.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 100);
            trt.anchoredPosition = new Vector2(0, -40);

            ButtonWidget.Create(panel.transform, "НАЗАД", new Vector2(-cw * 0.5f + 160, ch * 0.5f - 70), new Vector2(240, 80),
                new Color(0.35f, 0.2f, 0.22f), ClosePanel, 28);
            return panel.transform;
        }

        public void ClosePanel()
        {
            if (panelHost != null)
            {
                foreach (Transform c in panelHost.transform) Destroy(c.gameObject);
            }
            if (mainLayout != null) mainLayout.SetActive(true);
            if (GrinnerGame.I != null && GrinnerGame.I.Menu != null) GrinnerGame.I.Menu.RefreshNickChip();
        }
    }
}
