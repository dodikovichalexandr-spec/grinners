// ============================================================================
// GRINNERS — игровой HUD: два джойстика, кнопки (лазание/захват/прыжок/
// действие), колесо эмоций, пауза, тосты уведомлений, счётчик бананов.
// Расположение джойстиков настраивается (размер/прозрачность/позиция).
// ============================================================================
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Grinner.Character;

namespace Grinner.UI
{
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        Canvas canvas;
        RectTransform rootRt;
        JoystickWidget stickL, stickR;
        ButtonWidget btnClimb, btnGrab, btnJump, btnInteract, btnEmote, btnMenu, btnBody;
        GameObject emoteWheel, pausePanel, bodyPanel;
        Text toastText, hudInfo;
        Image toastRenderer;
        float toastT;

        public void Awake()
        {
            Instance = this;
        }

        // ------------------------------------------------------------------
        public void Show()
        {
            if (canvas == null) Build();
            gameObject.SetActive(true);
            canvas.gameObject.SetActive(true);
            ApplySettings();
            Progression.I.OnToast += Toast;
            Progression.I.OnUnlocked += id => { };
            UpdateInfo();
        }

        public void Hide()
        {
            Progression.I.OnToast -= Toast;
            if (canvas != null) canvas.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        void Build()
        {
            var go = new GameObject("HUDCanvas");
            go.transform.SetParent(GrinnerGame.I.UiRoot, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            rootRt = CanvasFactory.RectOf(go);

            float cw, ch;
            CanvasFactory.CanvasUnits(out cw, out ch);

            // --- джойстики ---
            var stickParent = new GameObject("Sticks").transform;
            stickParent.SetParent(rootRt, false);
            stickL = JoystickWidget.Create(stickParent, true);
            stickR = JoystickWidget.Create(stickParent, false);
            TouchInputManager.I.StickLWidget = stickL;
            TouchInputManager.I.StickRWidget = stickR;

            // --- кнопки действий (правый край, колонкой) ---
            float bx = cw * 0.5f - 120f;
            btnClimb = ButtonWidget.Create(rootRt, "ЛАЗАНИЕ", new Vector2(bx, 260), new Vector2(190, 92),
                new Color(0.24f, 0.42f, 0.7f), OnClimb, 30);
            btnGrab = ButtonWidget.Create(rootRt, "ХВАТ", new Vector2(bx, 150), new Vector2(190, 92),
                new Color(0.35f, 0.55f, 0.35f), OnGrab, 30);
            btnJump = ButtonWidget.Create(rootRt, "ПРЫЖОК", new Vector2(bx, 40), new Vector2(190, 92),
                new Color(0.65f, 0.5f, 0.2f), OnJump, 30);
            btnInteract = ButtonWidget.Create(rootRt, "ДЕЙСТВИЕ", new Vector2(bx, -70), new Vector2(190, 92),
                new Color(0.5f, 0.35f, 0.6f), OnInteract, 28);

            btnEmote = ButtonWidget.Create(rootRt, "ЭМОДЖИ", new Vector2(cw * 0.5f - 120, ch * 0.5f - 70),
                new Vector2(170, 80), new Color(0.55f, 0.3f, 0.55f), ToggleEmotes, 26);
            btnMenu = ButtonWidget.Create(rootRt, "МЕНЮ", new Vector2(cw * 0.5f - 320, ch * 0.5f - 70),
                new Vector2(150, 80), new Color(0.3f, 0.32f, 0.4f), TogglePause, 26);
            btnBody = ButtonWidget.Create(rootRt, "ТЕЛО", new Vector2(cw * 0.5f - 500, ch * 0.5f - 70),
                new Vector2(150, 80), new Color(0.5f, 0.3f, 0.22f), ToggleBodyPanel, 26);

            BuildEmoteWheel(rootRt, cw, ch);
            BuildBodyPanel(rootRt, cw, ch);
            BuildPause(rootRt, cw, ch);

            // --- инфо-бар слева сверху ---
            var infoGo = new GameObject("Info");
            infoGo.transform.SetParent(rootRt, false);
            hudInfo = UiText.Make(infoGo.transform, "", 28, new Color(1f, 0.9f, 0.4f), TextAnchor.UpperLeft);
            var irt = CanvasFactory.RectOf(infoGo);
            irt.anchorMin = new Vector2(0, 1); irt.anchorMax = new Vector2(0, 1);
            irt.pivot = new Vector2(0, 1);
            irt.sizeDelta = new Vector2(700, 60);
            irt.anchoredPosition = new Vector2(24, -16);

            // --- тост по центру сверху ---
            var tGo = new GameObject("Toast");
            tGo.transform.SetParent(rootRt, false);
            var tImg = tGo.AddComponent<Image>();
            tImg.sprite = Sprites.RoundRect(60, 10, 20, new Color(0.05f, 0.06f, 0.12f, 0.85f));
            toastRenderer = tImg;
            toastText = UiText.Make(tGo.transform, "", 30, Color.white);
            var trt = (RectTransform)tGo.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(900, 64);
            trt.anchoredPosition = new Vector2(0, -110);
            toastText.resizeTextForBestFit = false;
        }

        void BuildEmoteWheel(RectTransform root, float cw, float ch)
        {
            emoteWheel = new GameObject("EmoteWheel");
            emoteWheel.transform.SetParent(root, false);
            emoteWheel.SetActive(false);
            var rt = CanvasFactory.RectOf(emoteWheel);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = new Vector2(cw * 0.5f - 420, -40);
            var emojis = new (string id, string label)[]
            {
                ("wave", "МАШАТЬ"), ("dance", "ТАНЦЫ"), ("headpop", "ГОЛОВА!"),
                ("handpop", "РУКИ!"), ("spin", "ВЕРТУШКА"), ("shout", "КЛИЧ")
            };
            float R = 210;
            for (int i = 0; i < emojis.Length; i++)
            {
                float a = Mathf.PI * (0.15f + 0.7f * i / (emojis.Length - 1));
                var pos = new Vector2(-Mathf.Cos(a) * R, Mathf.Sin(a) * R - 60);
                string id = emojis[i].id, label = emojis[i].label;
                var b = ButtonWidget.Create(rt, label, pos, new Vector2(170, 74),
                    new Color(0.4f, 0.28f, 0.5f), () => { PlayEmote(id); emoteWheel.SetActive(false); }, 22);
            }
        }

        void BuildBodyPanel(RectTransform root, float cw, float ch)
        {
            bodyPanel = new GameObject("BodyPanel");
            bodyPanel.transform.SetParent(root, false);
            bodyPanel.SetActive(false);
            var rt = CanvasFactory.RectOf(bodyPanel);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(700, 580);
            rt.anchoredPosition = new Vector2(0, 20);
            var img = bodyPanel.AddComponent<Image>();
            img.sprite = Sprites.RoundRect(700, 580, 36, new Color(0.07f, 0.08f, 0.14f, 0.96f));

            var title = UiText.Make(bodyPanel.transform, "ФИЗИКА ТЕЛА", 42, new Color(1f, 0.85f, 0.55f));
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(640, 70);
            trt.anchoredPosition = new Vector2(0, -26);

            var cArm = new Color(0.3f, 0.45f, 0.7f);
            var cGag = new Color(0.55f, 0.3f, 0.4f);
            var cFix = new Color(0.22f, 0.5f, 0.35f);

            ButtonWidget.Create(bodyPanel.transform, "ЛЕВАЯ РУКА", new Vector2(-160, 105), new Vector2(290, 78), cArm,
                () => Player?.TearArm(true), 26);
            ButtonWidget.Create(bodyPanel.transform, "ПРАВАЯ РУКА", new Vector2(160, 105), new Vector2(290, 78), cArm,
                () => Player?.TearArm(false), 26);
            ButtonWidget.Create(bodyPanel.transform, "ОТОРВАТЬ ГОЛОВУ", new Vector2(-160, 15), new Vector2(290, 78), cGag,
                () => Player?.TearHead(), 24);
            ButtonWidget.Create(bodyPanel.transform, "РАЗДЕЛИТЬ ТЕЛО", new Vector2(160, 15), new Vector2(290, 78), cGag,
                () => Player?.SplitBody(), 24);
            ButtonWidget.Create(bodyPanel.transform, "ТРЯПКА (RAGDOLL)", new Vector2(-160, -75), new Vector2(290, 78), cGag,
                () => Player?.Ragdoll(), 22);
            ButtonWidget.Create(bodyPanel.transform, "СОБРАТЬ ОБРАТНО", new Vector2(160, -75), new Vector2(290, 78), cFix,
                () => Player?.Reassemble(), 22);
            ButtonWidget.Create(bodyPanel.transform, "ЗАКРЫТЬ", new Vector2(0, -185), new Vector2(360, 64),
                new Color(0.28f, 0.3f, 0.4f), ToggleBodyPanel, 26);
        }

        void BuildPause(RectTransform root, float cw, float ch)
        {
            pausePanel = new GameObject("PausePanel");
            pausePanel.transform.SetParent(root, false);
            pausePanel.SetActive(false);
            var rt = CanvasFactory.RectOf(pausePanel);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(cw, ch);
            var dim = pausePanel.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, 0.55f);
            var panelGo = new GameObject("Panel");
            panelGo.transform.SetParent(rt, false);
            var pr = panelGo.AddComponent<RectTransform>();
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(640, 560);
            var pimg = panelGo.AddComponent<Image>();
            pimg.sprite = Sprites.RoundRect(640, 560, 34, new Color(0.12f, 0.13f, 0.2f, 0.98f));
            var title = UiText.Make(panelGo.transform, "ПАУЗА", 46, Color.white);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(600, 80);
            trt.anchoredPosition = new Vector2(0, -40);

            ButtonWidget.Create(panelGo.transform, "ПРОДОЛЖИТЬ", new Vector2(0, -140), new Vector2(420, 88),
                new Color(0.2f, 0.5f, 0.3f), TogglePause, 32);
            ButtonWidget.Create(panelGo.transform, "НАСТРОЙКИ", new Vector2(0, -245), new Vector2(420, 88),
                new Color(0.25f, 0.3f, 0.5f), () => { SettingsPanel.Open(panelGo.transform, ClosePauseOnly); }, 32);
            ButtonWidget.Create(panelGo.transform, "ГЛАВНОЕ МЕНЮ", new Vector2(0, -350), new Vector2(420, 88),
                new Color(0.5f, 0.25f, 0.25f), () => { Time.timeScale = 1; GrinnerGame.I.ReturnToMenu(); }, 30);
            ButtonWidget.Create(panelGo.transform, "ВЫЙТИ ИЗ ИГРЫ", new Vector2(0, -455), new Vector2(420, 88),
                new Color(0.35f, 0.15f, 0.15f), GrinnerGame.QuitGame, 30);
        }

        // ------------------------------------------------------------------
        // Обработчики
        // ------------------------------------------------------------------
        static PlayerController Player => GrinnerGame.I != null ? GrinnerGame.I.LocalPlayer : null;

        void OnClimb()
        {
            var p = Player; if (p == null) return;
            p.ClimbToggle();
        }

        void OnGrab()
        {
            var p = Player; if (p == null) return;
            p.GrabToggle();
        }

        void OnJump()
        {
            var p = Player; if (p == null) return;
            p.Jump();
        }

        void OnInteract()
        {
            var p = Player; if (p == null) return;
            p.Interact();
        }

        void PlayEmote(string id)
        {
            var p = Player; if (p == null) return;
            p.PlayEmote(id);
        }

        void ToggleEmotes()
        {
            if (emoteWheel != null) emoteWheel.SetActive(!emoteWheel.activeSelf);
        }

        void ToggleBodyPanel()
        {
            if (bodyPanel != null) bodyPanel.SetActive(!bodyPanel.activeSelf);
        }

        void TogglePause()
        {
            if (pausePanel == null) return;
            bool open = !pausePanel.activeSelf;
            pausePanel.SetActive(open);
            TouchInputManager.I.LookEnabled = !open;
            if (open && !GrinnerGame.I.IsOnline) Time.timeScale = 0f;
        }

        void ClosePauseOnly()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            Time.timeScale = 1f;
            TouchInputManager.I.LookEnabled = true;
        }

        public void SetClimbActive(bool on)
        {
            if (btnClimb != null) btnClimb.SetColor(on ? new Color(0.2f, 0.75f, 0.4f) : new Color(0.24f, 0.42f, 0.7f));
        }

        public void SetGrabActive(bool on)
        {
            if (btnGrab != null) btnGrab.SetColor(on ? new Color(0.75f, 0.6f, 0.2f) : new Color(0.35f, 0.55f, 0.35f));
        }

        public void UpdateInfo()
        {
            if (hudInfo == null) return;
            var p = SaveSystem.Profile;
            string s = "🍌 " + (p != null ? p.bananas : 0);
            if (GrinnerGame.I != null && GrinnerGame.I.IsOnline)
                s += "   •   Онлайн: " + Net.NetManager.PlayerCount + " игрок(ов)";
            hudInfo.text = s;
        }

        // ------------------------------------------------------------------
        public void Toast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastT = 3.2f;
            if (toastRenderer != null)
            {
                var c = toastRenderer.color; c.a = 1f; toastRenderer.color = c;
            }
            StopCoroutine(nameof(ToastRoutine));
            StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            while (toastT > 0)
            {
                toastT -= Time.unscaledDeltaTime;
                if (toastT < 0.7f && toastRenderer != null)
                {
                    var c = toastRenderer.color;
                    c.a = Mathf.Clamp01(toastT / 0.7f);
                    toastRenderer.color = c;
                }
                yield return null;
            }
        }

        // ------------------------------------------------------------------
        public void ApplySettings()
        {
            var p = SaveSystem.Profile;
            if (p == null) return;
            stickL?.ApplySettings(p.settings);
            stickR?.ApplySettings(p.settings);
        }
    }
}
