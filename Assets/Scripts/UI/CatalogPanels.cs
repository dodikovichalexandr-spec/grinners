// ============================================================================
// GRINNERS — общий UI каталога аксессуаров, редактор персонажа и магазин.
// МАГАЗИН БЕСПЛАТНЫЙ: бананы 🍌 зарабатываются только игрой (секреты,
// задания, время, гонки). Покупок за реальные деньги в игре нет и не будет.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Grinner.Character;
using static UnityEngine.Object;

namespace Grinner.UI
{
    public static class CatalogUI
    {
        public static readonly Color[] Palette16 =
        {
            new Color(0.93f, 0.92f, 0.96f), new Color(0.62f, 0.63f, 0.70f), new Color(0.30f, 0.31f, 0.38f),
            new Color(0.10f, 0.10f, 0.13f), new Color(0.88f, 0.25f, 0.22f), new Color(0.95f, 0.55f, 0.15f),
            new Color(0.96f, 0.83f, 0.20f), new Color(0.35f, 0.75f, 0.30f), new Color(0.20f, 0.75f, 0.65f),
            new Color(0.25f, 0.50f, 0.92f), new Color(0.16f, 0.22f, 0.55f), new Color(0.55f, 0.32f, 0.85f),
            new Color(0.85f, 0.30f, 0.75f), new Color(0.95f, 0.55f, 0.70f), new Color(0.55f, 0.38f, 0.24f),
            new Color(0.90f, 0.72f, 0.58f),
        };

        public static string StateText(AccessoryDef def)
        {
            var p = SaveSystem.Profile;
            if (p == null) return "?";
            bool unlocked = Progression.I != null && Progression.I.IsUnlocked(def.id);
            bool equipped = p.equipped.Contains(def.id);
            if (equipped) return "✅ НАДЕТО";
            if (unlocked) return "НАДЕТЬ";
            switch (def.unlockKind)
            {
                case UnlockKind.Bananas: return "🍌 " + def.bananaPrice;
                case UnlockKind.Secret: return "🔒 Секрет";
                case UnlockKind.Achievement: return "🔒 Задание";
                case UnlockKind.Playtime: return "🔒 Время";
                default: return "?";
            }
        }

        /// <summary>Ячейка каталога. Родитель — строка/ячейка скролла (с LayoutElement).</summary>
        public static RectTransform MakeCell(Transform parent, AccessoryDef def, Vector2 size, Action<AccessoryDef> onClick)
        {
            var go = new GameObject("Cell_" + def.id);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = size.y;
            le.preferredWidth = size.x;
            le.minHeight = size.y;
            le.minWidth = size.x;

            var bg = go.AddComponent<Image>();
            Color rarity = def.RarityColor;
            bg.sprite = Sprites.RoundRect((int)size.x, (int)size.y, 20,
                new Color(rarity.r * 0.30f + 0.06f, rarity.g * 0.30f + 0.06f, rarity.b * 0.30f + 0.09f, 0.96f));
            bg.type = Image.Type.Sliced;

            var b = go.AddComponent<ButtonWidget>();
            b.RT = rt;
            b.BaseColor = Color.white;
            b.OnClick = () => onClick?.Invoke(def);
            TouchInputManager.I?.Register(b);

            var title = UiText.Make(rt, def.title, 26, Color.white, TextAnchor.UpperLeft);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0, 1);
            trt.sizeDelta = new Vector2(size.x - 24, 44);
            trt.anchoredPosition = new Vector2(14, -8);

            var rar = UiText.Make(rt, def.RarityRu, 19, rarity, TextAnchor.UpperLeft);
            var rart = (RectTransform)rar.transform;
            rart.anchorMin = rart.anchorMax = rart.pivot = new Vector2(0, 1);
            rart.sizeDelta = new Vector2(size.x - 24, 30);
            rart.anchoredPosition = new Vector2(14, -52);

            var st = UiText.Make(rt, StateText(def), 22, new Color(1f, 0.9f, 0.5f), TextAnchor.LowerLeft);
            st.name = "State";
            var stt = (RectTransform)st.transform;
            stt.anchorMin = stt.anchorMax = stt.pivot = new Vector2(0, 0);
            stt.sizeDelta = new Vector2(size.x - 24, 40);
            stt.anchoredPosition = new Vector2(14, 8);

            var how = UiText.Make(rt, def.howTo, 17, new Color(0.7f, 0.75f, 0.9f), TextAnchor.LowerRight);
            var howt = (RectTransform)how.transform;
            howt.anchorMin = howt.anchorMax = howt.pivot = new Vector2(1, 0);
            howt.sizeDelta = new Vector2(size.x * 0.55f, 56);
            howt.anchoredPosition = new Vector2(-10, 6);
            return rt;
        }

        public static void UpdateCellStates(Transform scrollContent)
        {
            if (scrollContent == null) return;
            // ячейки могут лежать и прямо в контенте, и внутри строк Wrap_* —
            // ищем рекурсивно по имени Cell_*
            var all = scrollContent.GetComponentsInChildren<Transform>(true);
            foreach (var child in all)
            {
                if (child == null || !child.name.StartsWith("Cell_")) continue;
                var st = child.Find("State");
                if (st == null) continue;
                string id = child.name.Substring(5);
                var def = AccessoryCatalog.Find(id);
                if (def != null) st.GetComponent<Text>().text = StateText(def);
            }
        }

        /// <summary>Общая логика клика: надеть / снять / купить за заработанные бананы / подсказка.</summary>
        public static void HandleItemClick(AccessoryDef def, Action onEquippedChanged)
        {
            var p = SaveSystem.Profile;
            if (p == null) return;
            bool unlocked = Progression.I != null && Progression.I.IsUnlocked(def.id);
            if (p.equipped.Contains(def.id))
            {
                p.equipped.Remove(def.id);
                AudioManager.I?.Play2D("sfx_pop");
            }
            else if (unlocked)
            {
                if (p.equipped.Count >= 8)
                {
                    Toast("Можно надеть не больше 8 аксессуаров");
                    return;
                }
                p.equipped.Add(def.id);
                AudioManager.I?.Play2D("sfx_pickup");
            }
            else if (def.unlockKind == UnlockKind.Bananas)
            {
                if (Progression.I.HasBananas(def.bananaPrice))
                {
                    if (Progression.I.SpendBananas(def.bananaPrice))
                    {
                        Progression.I.Unlock(def.id);
                        if (p.equipped.Count < 8) p.equipped.Add(def.id);
                        AudioManager.I?.Play2D("sfx_win");
                        Toast("Куплено за заработанные бананы: " + def.title);
                    }
                }
                else
                {
                    Toast("Не хватает бананов. Нужно ещё " + (def.bananaPrice - p.bananas) + " 🍌 — зарабатывай их в игре!");
                    AudioManager.I?.Play2D("sfx_error");
                }
            }
            else
            {
                Toast("🔒 Как получить: " + def.howTo);
                AudioManager.I?.Play2D("sfx_error");
            }
            SaveSystem.Save();
            onEquippedChanged?.Invoke();
        }

        static void Toast(string msg) => Progression.I?.Toast(msg);
    }

    // ======================================================================
    public static class CharacterEditorPanel
    {
        static GameObject overlay;
        static Action onCloseRef;

        public static void Open(Transform parent, Action onClose)
        {
            if (overlay != null) return;
            onCloseRef = onClose;
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = new GameObject("EditorOverlay");
            go.transform.SetParent(parent, false);
            overlay = go;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.06f, 0.45f);

            var title = UiText.Make(rt, "РЕДАКТОР ПЕРСОНАЖА", 46, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 90);
            trt.anchoredPosition = new Vector2(0, -20);

            var hint = UiText.Make(rt, "Примерка — на персонаже слева. Всё бесплатно!", 24,
                new Color(0.8f, 0.85f, 1f), TextAnchor.UpperCenter);
            var hintt = (RectTransform)hint.transform;
            hintt.anchorMin = hintt.anchorMax = new Vector2(0.3f, 1f);
            hintt.pivot = new Vector2(0.5f, 1f);
            hintt.sizeDelta = new Vector2(700, 44);
            hintt.anchoredPosition = new Vector2(0, -84);

            ButtonWidget.Create(rt, "ЗАКРЫТЬ", new Vector2(-cw * 0.5f + 140, ch * 0.5f - 60), new Vector2(220, 74),
                new Color(0.35f, 0.2f, 0.22f), Close, 26);

            var p = SaveSystem.Profile;
            if (p == null) return;

            // ---- правая колонка с прокруткой ----
            var sa = ScrollArea.Create(rt, "EditorScroll", new Vector2(cw * 0.27f, -40), new Vector2(cw * 0.44f, 940));
            float y = -20;
            Func<float> next = () => { y -= 100; return y; };

            AddSection(sa, "ЦВЕТ ТЕЛА", ref y);
            AddSwatches(sa, ref y, p.bodyColor, c => { p.bodyColor = ColorUtility.ToHtmlStringRGB(c); Changed(); });
            AddSection(sa, "ЦВЕТ ГОЛОВЫ", ref y);
            AddSwatches(sa, ref y, p.headColor, c => { p.headColor = ColorUtility.ToHtmlStringRGB(c); Changed(); });
            AddSection(sa, "ЦВЕТ РУК", ref y);
            AddSwatches(sa, ref y, p.handColor, c => { p.handColor = ColorUtility.ToHtmlStringRGB(c); Changed(); });
            AddSection(sa, "ЦВЕТ ЛИЦА", ref y);
            AddSwatches(sa, ref y, p.faceColor, c => { p.faceColor = ColorUtility.ToHtmlStringRGB(c); Changed(); }, 8);

            y -= 30;
            CycleWidget.Create(sa.ContentRT, "Глаза", new[] { "Классика", "Весёлые", "Большие", "Хитрые" }, p.eyeStyle,
                new Vector2(-140, y), new Vector2(560, 80), i => { p.eyeStyle = i; Changed(); }).RT.SetParent(sa.ContentRT, false);
            y -= 100;
            CycleWidget.Create(sa.ContentRT, "Улыбка", new[] { "Широкая", "Обычная", "Хитрая" }, p.grinStyle,
                new Vector2(-140, y), new Vector2(560, 80), i => { p.grinStyle = i; Changed(); }).RT.SetParent(sa.ContentRT, false);

            y -= 130;
            var accTitle = UiText.Make(sa.ContentRT, "АКСЕССУАРЫ  (надето " + p.equipped.Count + "/8)", 30,
                new Color(1f, 0.87f, 0.4f), TextAnchor.MiddleLeft);
            accTitle.GetComponent<RectTransform>().SetParent(sa.ContentRT, false);
            accTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140, y);
            var accLe = accTitle.gameObject.AddComponent<LayoutElement>();
            accLe.preferredHeight = 50;

            var grid = ScrollArea.Create(sa.ContentRT, "AccGrid", new Vector2(-140, y - 60 - 900), new Vector2(760, 900),
                grid: true, cell: new Vector2(360, 150));
            foreach (var def in AccessoryCatalog.All())
            {
                var row = grid.NewItemRow("Wrap_" + def.id, new Vector2(360, 150));
                CatalogUI.MakeCell(row, def, new Vector2(360, 150), d =>
                {
                    CatalogUI.HandleItemClick(d, () =>
                    {
                        RefreshPreview();
                        CatalogUI.UpdateCellStates(grid.ContentRT);
                    });
                });
            }
            grid.RefreshScroll();

            y -= 1100;
            ButtonWidget.Create(sa.ContentRT, "Сбросить внешний вид", new Vector2(-140, y), new Vector2(560, 80),
                new Color(0.4f, 0.25f, 0.25f), () =>
                {
                    p.equipped.Clear();
                    p.bodyColor = "#ECEAF4"; p.headColor = "#ECEAF4"; p.handColor = "#DCD9E8"; p.faceColor = "#14141C";
                    p.eyeStyle = 0; p.grinStyle = 0;
                    SaveSystem.Save();
                    RefreshPreview();
                }, 26).RT.SetParent(sa.ContentRT, false);

            sa.RefreshScroll();

            void AddSection(ScrollArea area, string text, ref float yy)
            {
                var t = UiText.Make(area.ContentRT, text, 27, new Color(0.85f, 0.9f, 1f), TextAnchor.MiddleLeft);
                t.GetComponent<RectTransform>().SetParent(area.ContentRT, false);
                t.GetComponent<RectTransform>().anchoredPosition = new Vector2(-140, yy);
                var le = t.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 46;
                yy -= 52;
            }

            void AddSwatches(ScrollArea area, ref float yy, string current, Action<Color> onPick, int count = 16)
            {
                float sw = 82;
                for (int i = 0; i < count; i++)
                {
                    int idx = i;
                    var col = CatalogUI.Palette16[idx];
                    var pos = new Vector2(-140 - 330 + (idx % 8) * (sw + 8), yy - (idx / 8) * (sw + 8));
                    var b = ButtonWidget.Create(area.ContentRT, "", pos, new Vector2(sw, sw), col,
                        () => onPick(col), 1);
                    b.RT.SetParent(area.ContentRT, false);
                    if (current == ColorUtility.ToHtmlStringRGB(col))
                    {
                        // метка — обычный текст, НЕ блокирует нажатие на свотч
                        var mark = UiText.Make(area.ContentRT, "✓", 34, Color.black);
                        var mrt = (RectTransform)mark.transform;
                        mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0.5f, 0.5f);
                        mrt.sizeDelta = new Vector2(sw, sw);
                        mrt.anchoredPosition = pos;
                    }
                }
                var le = new GameObject("SwatchRow").AddComponent<LayoutElement>();
                le.transform.SetParent(area.ContentRT, false);
                le.preferredHeight = (count > 8 ? 2 : 1) * (sw + 10);
                yy -= (count > 8 ? 2 : 1) * (sw + 12) + 8;
            }

            void Changed()
            {
                SaveSystem.Save();
                RefreshPreview();
                CatalogUI.UpdateCellStates(sa.ContentRT);
            }
        }

        static void RefreshPreview()
        {
            var av = GrinnerGame.I != null ? GrinnerGame.I.PreviewAvatar : null;
            if (av != null) av.ApplyAppearance(SaveSystem.Profile);
        }

        static void Close()
        {
            if (overlay != null) Destroy(overlay);
            overlay = null;
            var cb = onCloseRef;
            onCloseRef = null;
            cb?.Invoke();
            if (GrinnerGame.I != null && GrinnerGame.I.Menu != null)
            {
                GrinnerGame.I.Menu.RefreshNickChip();
                // переоткрыть меню если нужно
            }
        }
    }

    // ======================================================================
    public static class ShopPanel
    {
        static GameObject overlay;
        static Action onCloseRef;
        static ScrollArea gridScroll;

        public static void Open(Transform parent, Action onClose)
        {
            if (overlay != null) return;
            onCloseRef = onClose;
            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);
            var go = new GameObject("ShopOverlay");
            go.transform.SetParent(parent, false);
            overlay = go;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.9f);

            var title = UiText.Make(rt, "МАГАЗИН КОСМЕТИКИ", 46, new Color(1f, 0.87f, 0.4f), TextAnchor.UpperCenter);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(cw, 80);
            trt.anchoredPosition = new Vector2(0, -16);

            var banner = UiText.Make(rt,
                "ИГРА И ВЕСЬ КОНТЕНТ БЕСПЛАТНЫ. Бананы 🍌 — единственная валюта, и она только ЗАРАБАТЫВАЕТСЯ игрой:\nсекреты, задания, паркур, время в игре. Донатов, платных аксессуаров и IAP нет.",
                22, new Color(0.6f, 0.95f, 0.7f), TextAnchor.UpperCenter);
            var bnt = (RectTransform)banner.transform;
            bnt.anchorMin = bnt.anchorMax = new Vector2(0.5f, 1f);
            bnt.pivot = new Vector2(0.5f, 1f);
            bnt.sizeDelta = new Vector2(cw * 0.9f, 90);
            bnt.anchoredPosition = new Vector2(0, -96);

            var bal = UiText.Make(rt, "Твой баланс: 🍌 " + (SaveSystem.Profile != null ? SaveSystem.Profile.bananas : 0),
                28, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperRight);
            bal.name = "Balance";
            var valt = (RectTransform)bal.transform;
            valt.anchorMin = valt.anchorMax = new Vector2(1f, 1f);
            valt.pivot = new Vector2(1f, 1f);
            valt.sizeDelta = new Vector2(500, 50);
            valt.anchoredPosition = new Vector2(-30, -110);

            ButtonWidget.Create(rt, "ЗАКРЫТЬ", new Vector2(-cw * 0.5f + 140, ch * 0.5f - 60), new Vector2(220, 74),
                new Color(0.35f, 0.2f, 0.22f), Close, 26);

            var cats = new[] { "Все", "Голова", "Лицо", "Шея", "Спина", "Крылья", "Руки", "Эффекты" };
            var catMap = new[] { "all", "head", "face", "neck", "back", "wings", "hand", "effect" };
            CycleWidget.Create(rt, "Категория", cats, 0, new Vector2(0, ch * 0.5f - 70), new Vector2(420, 76),
                i => Rebuild(catMap[i])).RT.SetParent(rt, false);

            gridScroll = ScrollArea.Create(rt, "ShopScroll", new Vector2(0, -80), new Vector2(cw * 0.86f, 830),
                grid: true, cell: new Vector2(400, 165));
            Rebuild("all");

            void Rebuild(string slot)
            {
                foreach (Transform c in gridScroll.ContentRT) Destroy(c.gameObject);
                foreach (var def in AccessoryCatalog.All())
                {
                    if (slot != "all" && def.slot != slot) continue;
                    var row = gridScroll.NewItemRow("Wrap_" + def.id, new Vector2(400, 165));
                    CatalogUI.MakeCell(row, def, new Vector2(400, 165), d =>
                    {
                        CatalogUI.HandleItemClick(d, () =>
                        {
                            CatalogUI.UpdateCellStates(gridScroll.ContentRT);
                            var p = SaveSystem.Profile;
                            var b = rt.Find("Balance");
                            if (b != null) b.GetComponent<Text>().text = "Твой баланс: 🍌 " + (p != null ? p.bananas : 0);
                        });
                    });
                }
                gridScroll.RefreshScroll();
            }
        }

        static void Close()
        {
            if (overlay != null) Destroy(overlay);
            overlay = null;
            var cb = onCloseRef;
            onCloseRef = null;
            cb?.Invoke();
        }
    }
}
