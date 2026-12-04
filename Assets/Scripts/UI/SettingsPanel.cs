// ============================================================================
// GRINNERS — панель настроек: чувствительность джойстиков, их размер/
// прозрачность/позиция, камера, графика, FPS, звук, вибрация, сброс.
// Все изменения применяются сразу и сохраняются в профиль.
// ============================================================================
using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;

namespace Grinner.UI
{
    public static class SettingsPanel
    {
        static GameObject overlay;

        public static void Open(Transform parent, Action onClose)
        {
            if (overlay != null) return;
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = new GameObject("SettingsOverlay");
            go.transform.SetParent(parent, false);
            overlay = go;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.88f);

            var title = UiText.Make(rt, "НАСТРОЙКИ", 48, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 90);
            trt.anchoredPosition = new Vector2(0, -26);

            var close = new Action(() =>
            {
                Destroy(overlay);
                overlay = null;
                SetSticksEdit(false);
                GrinnerGame.I?.ApplySettings();
                onClose?.Invoke();
            });
            ButtonWidget.Create(rt, "ЗАКРЫТЬ", new Vector2(-cw * 0.5f + 150, ch * 0.5f - 60), new Vector2(230, 76),
                new Color(0.35f, 0.2f, 0.22f), close, 26);

            var p = SaveSystem.Profile;
            if (p == null) return;
            var s = p.settings;

            var sa = ScrollArea.Create(rt, "SettingsScroll", new Vector2(0, -60), new Vector2(1250, 880));
            float y = 0;
            float Row() { y -= 96; return y; }

            AddSlider(sa, "Чувств. лев. джойстика", 0.3f, 2f, s.sensL, v => { s.sensL = v; Apply(); }, Row());
            AddSlider(sa, "Чувств. прав. джойстика", 0.3f, 2f, s.sensR, v => { s.sensR = v; Apply(); }, Row());
            AddSlider(sa, "Размер джойстиков", 0.6f, 1.6f, s.stickScale, v => { s.stickScale = v; Apply(); }, Row());
            AddSlider(sa, "Прозрачность джойстиков", 0.2f, 1f, s.stickOpacity, v => { s.stickOpacity = v; Apply(); }, Row());
            AddSlider(sa, "Чувствительность камеры", 0.3f, 2.5f, s.camSens, v => { s.camSens = v; }, Row());
            AddSlider(sa, "Общая громкость", 0f, 1f, s.masterVol, v => { s.masterVol = v; Apply(); }, Row());
            AddSlider(sa, "Громкость музыки", 0f, 1f, s.musicVol, v => { s.musicVol = v; Apply(); }, Row());
            AddSlider(sa, "Громкость эффектов", 0f, 1f, s.sfxVol, v => { s.sfxVol = v; Apply(); }, Row());

            // камера инверть
            AddToggleRow(sa, "Инверсия камеры Y", s.camInvert, v => { s.camInvert = v; SaveSystem.Save(); }, Row());

            // графика
            var gq = QualitySettings.names;
            string[] qualityLabels = { "Низкая", "Средняя", "Высокая", "Максимум" };
            int[] qualityMap = { 1, 2, 3, 6 };
            int curQ = 1;
            for (int i = 0; i < qualityMap.Length; i++) if (qualityMap[i] == s.qualityIndex) curQ = i;
            if (qualityMap[curQ] != s.qualityIndex) curQ = s.qualityIndex >= 4 ? 3 : (s.qualityIndex == 3 ? 2 : 0);
            CycleWidget.Create(sa.ContentRT, "Графика", qualityLabels, curQ, new Vector2(0, Row()), new Vector2(560, 80),
                i => { s.qualityIndex = qualityMap[i]; Apply(); }).RT.SetParent(sa.ContentRT, false);

            string[] fpsLabels = { "30 FPS", "60 FPS", "Без лимита" };
            int curF = s.fpsCap == 30 ? 0 : (s.fpsCap == 60 ? 1 : 2);
            CycleWidget.Create(sa.ContentRT, "Частота кадров", fpsLabels, curF, new Vector2(0, Row()), new Vector2(560, 80),
                i => { s.fpsCap = i == 0 ? 30 : (i == 1 ? 60 : 0); Apply(); }).RT.SetParent(sa.ContentRT, false);

            AddToggleRow(sa, "Вибрация", s.vibration, v => { s.vibration = v; SaveSystem.Save(); }, Row());

            // перемещение джойстиков
            ButtonWidget editBtn = null;
            Action toggleSticks = null;
            toggleSticks = () => { SetSticksEdit(!sticksEditing); editBtn.SetText(sticksEditing ? "Готово — сохранить" : "Переместить джойстики"); };
            editBtn = ButtonWidget.Create(sa.ContentRT, "Переместить джойстики", new Vector2(0, Row()),
                new Vector2(560, 80), new Color(0.3f, 0.35f, 0.55f), () => toggleSticks(), 26);
            editBtn.RT.SetParent(sa.ContentRT, false);

            ButtonWidget.Create(sa.ContentRT, "Сбросить настройки", new Vector2(0, Row() - 30), new Vector2(560, 80),
                new Color(0.5f, 0.22f, 0.22f), () =>
                {
                    p.settings = new GameSettings();
                    GrinnerGame.I?.ApplySettings();
                    SaveSystem.Save();
                    AudioManager.I?.Play2D("sfx_error");
                    CloseAndReopen(parent, onClose);
                }, 26).RT.SetParent(sa.ContentRT, false);

            sa.RefreshScroll();

            void AddSlider(ScrollArea area, string label, float min, float max, float val, Action<float> cb, float yPos)
            {
                var w = SliderWidget.Create(area.ContentRT, label, min, max, val, new Vector2(0, yPos), 460, cb);
                w.RT.SetParent(area.ContentRT, false);
            }
            void AddToggleRow(ScrollArea area, string label, bool val, Action<bool> cb, float yPos)
            {
                var t = ToggleWidget.Create(area.ContentRT, label, new Vector2(0, yPos), new Vector2(560, 80), val, cb);
                t.RT.SetParent(area.ContentRT, false);
            }
            void Apply()
            {
                GrinnerGame.I?.ApplySettings();
                SaveSystem.Save();
            }
        }

        static bool sticksEditing;
        static void SetSticksEdit(bool on)
        {
            sticksEditing = on;
            var hud = GrinnerGame.I != null ? GrinnerGame.I.Hud : null;
            if (hud == null) return;
            // джойстики существуют только при собранном HUD; в меню — нет
        }

        public static bool SticksEditing => sticksEditing;

        static void CloseAndReopen(Transform parent, Action onClose)
        {
            var o = overlay;
            overlay = null;
            if (o != null) Destroy(o);
            Open(parent, onClose);
        }
    }
}
