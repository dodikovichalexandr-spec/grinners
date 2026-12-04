// ============================================================================
// GRINNERS — панель профиля: ник, ID, статистика, задания-достижения, друзья.
// ============================================================================
using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;

namespace Grinner.UI
{
    public static class ProfilePanel
    {
        static GameObject overlay;

        public static void Open(Transform parent, Action onClose)
        {
            if (overlay != null) return;
            var p = SaveSystem.Profile;
            if (p == null) return;

            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = new GameObject("ProfileOverlay");
            go.transform.SetParent(parent, false);
            overlay = go;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.9f);

            var title = UiText.Make(rt, "ПРОФИЛЬ", 46, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 84);
            trt.anchoredPosition = new Vector2(0, -18);

            Action close = () => { Destroy(overlay); overlay = null; onClose?.Invoke(); };
            ButtonWidget.Create(rt, "ЗАКРЫТЬ", new Vector2(-cw * 0.5f + 140, ch * 0.5f - 60), new Vector2(220, 74),
                new Color(0.35f, 0.2f, 0.22f), close, 26);

            var sa = ScrollArea.Create(rt, "ProfileScroll", new Vector2(0, -60), new Vector2(1250, 900));
            float y = -30;

            float F() { y -= 92; return y; }

            // --- ник ---
            var nickIn = NickInput.Create(sa.ContentRT, p.nick, new Vector2(-160, F()), new Vector2(520, 82),
                v =>
                {
                    v = (v ?? "").Trim();
                    if (v.Length < 3 || v.Length > 16) { Progression.I?.Toast("Ник: от 3 до 16 символов"); return; }
                    p.nick = v;
                    SaveSystem.Save();
                    if (GrinnerGame.I != null && GrinnerGame.I.LocalPlayer != null) GrinnerGame.I.LocalPlayer.Avatar.SetNick(v);
                    if (GrinnerGame.I != null && GrinnerGame.I.PreviewAvatar != null) GrinnerGame.I.PreviewAvatar.SetNick(v);
                    if (GrinnerGame.I != null && GrinnerGame.I.Menu != null) GrinnerGame.I.Menu.RefreshNickChip();
                    Progression.I?.Toast("Ник изменён: " + v);
                }, "Сменить ник");
            nickIn.Button.RT.SetParent(sa.ContentRT, false);

            // --- ID + копирование ---
            var idText = UiText.Make(sa.ContentRT, "Твой ID: " + p.id, 27, new Color(0.8f, 0.9f, 1f), TextAnchor.MiddleLeft);
            idText.GetComponent<RectTransform>().SetParent(sa.ContentRT, false);
            idText.GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, F());
            idText.gameObject.AddComponent<LayoutElement>().preferredHeight = 44;
            var copyBtn = ButtonWidget.Create(sa.ContentRT, "Копировать ID", new Vector2(330, idText.GetComponent<RectTransform>().anchoredPosition.y),
                new Vector2(260, 70), new Color(0.25f, 0.3f, 0.5f),
                () => { GUIUtility.systemCopyBuffer = p.id; Progression.I?.Toast("ID скопирован"); }, 22);
            copyBtn.RT.SetParent(sa.ContentRT, false);

            // --- статистика ---
            Section(sa, "СТАТИСТИКА", ref y);
            float timeH = p.playSeconds / 3600f;
            var stats =
                $"Время в игре: {timeH:0.0} ч ({p.playSeconds / 60f:0} мин)\n" +
                $"Прыжков: {p.jumps}    Отталкиваний: {p.pushes}\n" +
                $"Взобрано по поверхностям: {p.climbMeters:0} м    Пройдено: {p.distanceMeters:0} м\n" +
                $"Секретов найдено: {p.secretsFound}    Карт посещено: {p.mapsVisited.Count}/10\n" +
                $"Игр сыграно: {p.gamesPlayed}    Побед: {p.wins}\n" +
                $"Бананов заработано всего: {p.bananasEarnedTotal}    Баланс: {p.bananas} 🍌";
            var stText = UiText.Make(sa.ContentRT, stats, 25, new Color(0.9f, 0.92f, 1f), TextAnchor.MiddleLeft);
            stText.GetComponent<RectTransform>().SetParent(sa.ContentRT, false);
            stText.GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, y);
            var stLe = stText.gameObject.AddComponent<LayoutElement>();
            stLe.preferredHeight = 220;
            y -= 230;

            // --- задания ---
            Section(sa, "ЗАДАНИЯ И ДОСТИЖЕНИЯ", ref y);
            foreach (var chal in Progression.Challenges())
            {
                bool done = p.achievements.Contains(chal.id);
                float prog = Mathf.Clamp01(chal.progress(p));
                var line = (done ? "✅ " : "▫️ ") + chal.title + " — " + chal.desc +
                           (done ? "" : $"  ({prog:P0})") + "   награда: " + chal.rewardBananas + " 🍌" +
                           (string.IsNullOrEmpty(chal.rewardAcc) ? "" : " + аксессуар");
                var t = UiText.Make(sa.ContentRT, line, 23,
                    done ? new Color(0.55f, 0.95f, 0.6f) : new Color(0.85f, 0.87f, 0.95f), TextAnchor.MiddleLeft);
                t.GetComponent<RectTransform>().SetParent(sa.ContentRT, false);
                t.GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, y);
                t.GetComponent<RectTransform>().sizeDelta = new Vector2(980, 40);
                t.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
                y -= 46;
            }

            // --- друзья ---
            Section(sa, "ДРУЗЬЯ  (локальный список — по нику)", ref y);
            var addFriend = NickInput.Create(sa.ContentRT, "", new Vector2(-280, y - 40), new Vector2(420, 78),
                v =>
                {
                    v = (v ?? "").Trim();
                    if (v.Length < 2) { Progression.I?.Toast("Введи ник друга"); return; }
                    SaveSystem.AddFriend(v);
                    Progression.I?.Toast("Друг добавлен: " + v);
                    ReopenFriends(parent, onClose);
                }, "Добавить друга");
            addFriend.Button.RT.SetParent(sa.ContentRT, false);
            y -= 100;
            if (p.friends.Count == 0)
            {
                var nf = UiText.Make(sa.ContentRT, "Пока пусто. Добавляй друзей по нику — играйте вместе в комнатах!",
                    22, new Color(0.7f, 0.74f, 0.88f), TextAnchor.MiddleLeft);
                nf.GetComponent<RectTransform>().SetParent(sa.ContentRT, false);
                nf.GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, y);
                nf.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
                y -= 44;
            }
            foreach (var f in p.friends)
            {
                string captured = f;
                var row = ButtonWidget.Create(sa.ContentRT, f + "   ✕", new Vector2(-160, y), new Vector2(700, 66),
                    new Color(0.22f, 0.24f, 0.36f),
                    () => { SaveSystem.RemoveFriend(captured); ReopenFriends(parent, onClose); }, 24);
                row.RT.SetParent(sa.ContentRT, false);
                y -= 74;
            }

            y -= 40;
            bool resetArmed = false;
            ButtonWidget resetBtn = null;
            resetBtn = ButtonWidget.Create(sa.ContentRT, "Сбросить прогресс (осторожно!)", new Vector2(-160, y),
                new Vector2(560, 74), new Color(0.45f, 0.15f, 0.15f), () =>
                {
                    if (!resetArmed)
                    {
                        resetArmed = true;
                        resetBtn.SetText("Точно сбросить? Нажми ещё раз");
                        return;
                    }
                    p.achievements.Clear();
                    p.secretsFoundIds.Clear();
                    p.secretsFound = 0;
                    p.unlockedAccessories.Clear();
                    p.equipped.Clear();
                    p.bananas = 0;
                    p.bananasEarnedTotal = 0;
                    p.jumps = 0;
                    p.pushes = 0;
                    p.climbMeters = 0;
                    p.distanceMeters = 0;
                    p.playSeconds = 0;
                    p.gamesPlayed = 0;
                    p.wins = 0;
                    p.mapsVisited.Clear();
                    p.mapStats.Clear();
                    SaveSystem.Save();
                    Progression.I?.Toast("Прогресс сброшен (ник и друзья сохранены)");
                    ReopenAll(parent, onClose);
                }, 24);
            resetBtn.RT.SetParent(sa.ContentRT, false);

            sa.RefreshScroll();

            void Section(ScrollArea area, string text, ref float yy)
            {
                var t = UiText.Make(area.ContentRT, text, 28, new Color(1f, 0.87f, 0.4f), TextAnchor.MiddleLeft);
                t.GetComponent<RectTransform>().SetParent(area.ContentRT, false);
                t.GetComponent<RectTransform>().anchoredPosition = new Vector2(-160, yy);
                t.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;
                yy -= 56;
            }
        }

        static void ReopenFriends(Transform parent, Action onClose)
        {
            var o = overlay; overlay = null;
            if (o != null) Destroy(o);
            Open(parent, onClose);
        }

        static void ReopenAll(Transform parent, Action onClose) => ReopenFriends(parent, onClose);
    }
}
