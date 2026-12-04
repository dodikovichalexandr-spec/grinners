// ============================================================================
// GRINNERS — библиотека UI-виджетов, полностью создаваемых кодом:
// процедурные спрайты, кнопки, переключатели, слайдеры, джойстики, скролл-
// области, ввод ника через системную клавиатуру. Мультитач — собственный
// диспетчер касаний (TouchInputManager), EventSystem не используется.
// ============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Grinner.UI
{
    // ----------------------------------------------------------------------
    // Процедурные спрайты
    // ----------------------------------------------------------------------
    public static class Sprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Make(string key, int w, int h, Func<float, float, Color> shade)
        {
            if (cache.TryGetValue(key, out var s)) return s;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = shade(x - cx, y - cy);
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }

        public static Sprite Circle(int px, Color c, float fill = 1f, float border = 0f)
        {
            float r = px * 0.5f - 1f;
            return Make($"circ_{px}_{c.GetHashCode()}_{fill}_{border}", px, px, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (d > r * fill && border <= 0) a = 0;
                if (border > 0 && d < r * fill - border && fill < 1f) a *= 0.25f;
                var col = c; col.a *= a;
                return col;
            });
        }

        public static Sprite Ring(int px, Color c, float thickness01)
        {
            float r = px * 0.5f - 1f;
            float th = r * thickness01;
            return Make($"ring_{px}_{c.GetHashCode()}_{thickness01}", px, px, (dx, dy) =>
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(Mathf.Min(d - (r - th), (r - d)) + 0.5f);
                var col = c; col.a *= a;
                return col;
            });
        }

        public static Sprite RoundRect(int w, int h, int radius, Color c)
        {
            float rx = radius, ry = radius;
            return Make($"rrect_{w}_{h}_{radius}_{c.GetHashCode()}", w, h, (dx, dy) =>
            {
                float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                float hw = w * 0.5f - 1f, hh = h * 0.5f - 1f;
                float qx = ax - (hw - rx), qy = ay - (hh - ry);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0));
                float inside = Mathf.Min(hw - ax, hh - ay) + 0.5f;
                float a = Mathf.Clamp01(Mathf.Min(inside, (Mathf.Min(qx, qy) < 0 ? 99 : rx - d) + 0.5f));
                var col = c; col.a *= a;
                return col;
            });
        }

        public static Sprite Bar(int w, int h, int radius, Color fillC, Color bgColor)
        {
            // горизонтальный прогресс-бар: фон + заполнение 100% (масштаб через Image.fillAmount)
            var s = RoundRect(w, h, radius, fillColor(bgColor));
            return s;
        }
        static Color fillColor(Color c) => c;
    }

    // ----------------------------------------------------------------------
    public static class CanvasFactory
    {
        /// <summary>Размер canvas в единицах для ScaleWithScreenSize(1920x1080, match 0.5).</summary>
        public static void CanvasUnits(out float cw, out float ch)
        {
            float s = Mathf.Lerp(Screen.width / 1920f, Screen.height / 1080f, 0.5f);
            if (s <= 0.0001f) s = 1f;
            cw = Screen.width / s;
            ch = Screen.height / s;
        }

        public static Canvas Create(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return cv;
        }

        /// <summary>RectTransform, гарантированно существующий на объекте.</summary>
        public static RectTransform RectOf(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            return rt;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchoredPos, Vector2 size,
            Vector2 anchorMin = default, Vector2 anchorMax = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = RectOf(go);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return rt;
        }
    }

    public static class UiText
    {
        public static Text Make(Transform parent, string content, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Util.Font();
            t.fontSize = size;
            t.color = color;
            t.text = content;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 1.08f;
            var rt = CanvasFactory.RectOf(go);
            rt.sizeDelta = new Vector2(600, size * 2.2f);
            return t;
        }
    }

    // ----------------------------------------------------------------------
    public class ButtonWidget : MonoBehaviour, IWidgetTouch
    {
        public RectTransform RT;
        public Image Bg;
        public Text Label;
        public Color BaseColor;
        public bool Interactable = true;

        bool pressed;
        int touchId = -1;
        Vector2 lastPos;
        public Action OnClick;
        public Action<bool> OnPressChanged;

        public static ButtonWidget Create(Transform parent, string label, Vector2 anchoredPos, Vector2 size,
            Color color, Action onClick, int fontSize = 34)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            var b = go.AddComponent<ButtonWidget>();
            b.RT = rt;
            b.BaseColor = color;
            b.OnClick = onClick;
            b.Bg = go.AddComponent<Image>();
            b.Bg.sprite = Sprites.RoundRect(Mathf.CeilToInt(size.x), Mathf.CeilToInt(size.y), Mathf.Min(28, (int)(size.y * 0.35f)), color);
            b.Bg.type = Image.Type.Sliced;
            b.Bg.color = Color.white;
            var lgo = new GameObject("Label");
            lgo.transform.SetParent(rt, false);
            b.Label = UiText.Make(lgo.transform, label, fontSize, Color.white);
            var lrt = CanvasFactory.RectOf(lgo);
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = size;
            lrt.anchoredPosition = Vector2.zero;
            if (TouchInputManager.I != null) TouchInputManager.I.Register(b);
            return b;
        }

        public bool Contains(Vector2 screenPos) =>
            isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(RT, screenPos);

        public void OnTouch(Touch t)
        {
            if (!Interactable) return;
            if (t.phase == TouchPhase.Began)
            {
                touchId = t.fingerId;
                pressed = true;
                lastPos = t.position;
                RT.localScale = Vector3.one * 0.94f;
                OnPressChanged?.Invoke(true);
                AudioManager.I?.Play2D("sfx_click", 0.5f);
                Util.Haptic(8f);
            }
        }

        public void OnTouchEnd(int id)
        {
            if (!pressed || id != touchId) return;
            pressed = false;
            touchId = -1;
            RT.localScale = Vector3.one;
            OnPressChanged?.Invoke(false);
            if (Interactable && Contains(lastPos)) OnClick?.Invoke();
        }

        public void SetText(string s) { if (Label != null) Label.text = s; }
        public void SetColor(Color c) { BaseColor = c; if (Bg != null) Bg.color = c; }
        public void SetInteractable(bool v) { Interactable = v; if (Bg != null) Bg.enabled = v; }
        public void SetVisible(bool v) { gameObject.SetActive(v); }

        void OnDestroy() { TouchInputManager.I?.Unregister(this); }
    }

    // ----------------------------------------------------------------------
    public class ToggleWidget : ButtonWidget
    {
        public bool State;
        public string OnText = "ВКЛ", OffText = "ВЫКЛ";
        public string Title = "";
        public Action<bool> OnChanged;

        public static ToggleWidget Create(Transform parent, string title, Vector2 anchoredPos, Vector2 size,
            bool initial, Action<bool> onChanged)
        {
            var b = Create(parent, "", anchoredPos, size, new Color(0.2f, 0.55f, 0.35f), null);
            var t = b.gameObject.AddComponent<ToggleWidget>();
            // Copy базовых ссылок
            t.RT = b.RT; t.Bg = b.Bg; t.Label = b.Label; t.BaseColor = b.BaseColor; t.OnClick = b.OnClick;
            t.Title = title; t.State = initial; t.OnChanged = onChanged;
            t.Refresh();
            t.OnClick = () => { t.State = !t.State; t.Refresh(); t.OnChanged?.Invoke(t.State); AudioManager.I?.Play2D("sfx_click"); };
            // старая регистрация b — дубликат Contains: отменить регистрацию базового
            TouchInputManager.I?.Unregister(b);
            TouchInputManager.I?.Register(t);
            return t;
        }

        void Refresh()
        {
            SetText(Title + ": " + (State ? OnText : OffText));
            SetColor(State ? new Color(0.18f, 0.52f, 0.34f) : new Color(0.35f, 0.2f, 0.22f));
        }
    }

    // ----------------------------------------------------------------------
    public class CycleWidget : ButtonWidget
    {
        public string[] Options;
        public int Index;
        public string Name = "";
        public Action<int> OnChanged;

        public static CycleWidget Create(Transform parent, string name, string[] options, int initial,
            Vector2 anchoredPos, Vector2 size, Action<int> onChanged)
        {
            var b = ButtonWidget.Create(parent, "", anchoredPos, size, new Color(0.25f, 0.3f, 0.5f), null);
            var c = b.gameObject.AddComponent<CycleWidget>();
            c.RT = b.RT; c.Bg = b.Bg; c.Label = b.Label; c.BaseColor = b.BaseColor;
            c.Options = options; c.Index = Mathf.Clamp(initial, 0, options.Length - 1);
            c.Name = name; c.OnChanged = onChanged;
            c.OnClick = () => { c.Index = (c.Index + 1) % c.Options.Length; c.Refresh(); c.OnChanged?.Invoke(c.Index); AudioManager.I?.Play2D("sfx_click"); };
            TouchInputManager.I?.Unregister(b);
            TouchInputManager.I?.Register(c);
            c.Refresh();
            return c;
        }

        public void SetIndex(int i) { Index = Mathf.Clamp(i, 0, Options.Length - 1); Refresh(); }

        void Refresh() => SetText(Name + ": " + Options[Index]);
    }

    // ----------------------------------------------------------------------
    public class SliderWidget : MonoBehaviour, IWidgetTouch
    {
        public RectTransform RT, TrackRT, KnobRT;
        public Text Label, ValueText;
        public Image Track, Knob;
        public float Min, Max, Value;
        public Action<float> OnChange;
        public Action OnCommitted;
        public string Format = "0.##";

        bool dragging;
        int touchId = -1;

        public static SliderWidget Create(Transform parent, string label, float min, float max, float value,
            Vector2 anchoredPos, float width, Action<float> onChange, string format = "0.##")
        {
            float rowW = width + 320f;
            var go = new GameObject("Slider_" + label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(rowW, 70);
            rt.anchoredPosition = anchoredPos;
            var s = go.AddComponent<SliderWidget>();
            s.RT = rt; s.Min = min; s.Max = max; s.Value = value; s.OnChange = onChange; s.Format = format;

            var lgo = new GameObject("L");
            lgo.transform.SetParent(rt, false);
            s.Label = UiText.Make(lgo.transform, label, 26, new Color(0.9f, 0.92f, 1f), TextAnchor.MiddleLeft);
            var lrt = CanvasFactory.RectOf(lgo);
            lrt.anchorMin = new Vector2(0, 0.5f); lrt.anchorMax = new Vector2(0, 0.5f);
            lrt.pivot = new Vector2(0, 0.5f);
            lrt.sizeDelta = new Vector2(190, 62);
            lrt.anchoredPosition = new Vector2(-rowW * 0.5f + 10f, 0);

            var tgo = new GameObject("Track");
            tgo.transform.SetParent(rt, false);
            s.Track = tgo.AddComponent<Image>();
            s.Track.sprite = Sprites.RoundRect(200, 14, 7, new Color(1, 1, 1, 0.22f));
            s.TrackRT = (RectTransform)tgo.transform;
            s.TrackRT.anchorMin = s.TrackRT.anchorMax = s.TrackRT.pivot = new Vector2(0.5f, 0.5f);
            s.TrackRT.sizeDelta = new Vector2(width, 14);
            s.TrackRT.anchoredPosition = new Vector2(30, 0);

            var vgo = new GameObject("Val");
            vgo.transform.SetParent(rt, false);
            s.ValueText = UiText.Make(vgo.transform, "0", 24, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleRight);
            var vrt = CanvasFactory.RectOf(vgo);
            vrt.anchorMin = new Vector2(1, 0.5f); vrt.anchorMax = new Vector2(1, 0.5f);
            vrt.pivot = new Vector2(1, 0.5f);
            vrt.sizeDelta = new Vector2(80, 50);
            vrt.anchoredPosition = new Vector2(-10, 0);

            var kgo = new GameObject("Knob");
            kgo.transform.SetParent(rt, false);
            s.Knob = kgo.AddComponent<Image>();
            s.Knob.sprite = Sprites.Circle(40, new Color(0.55f, 0.85f, 1f));
            s.KnobRT = (RectTransform)kgo.transform;
            s.KnobRT.anchorMin = s.KnobRT.anchorMax = s.KnobRT.pivot = new Vector2(0.5f, 0.5f);
            s.KnobRT.sizeDelta = new Vector2(40, 40);

            if (TouchInputManager.I != null) TouchInputManager.I.Register(s);
            s.Refresh();
            return s;
        }

        public bool Contains(Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(RT, p);

        public void OnTouch(Touch t)
        {
            if (t.phase == TouchPhase.Began || (dragging && t.fingerId == touchId))
            {
                dragging = true; touchId = t.fingerId;
                UpdateFromTouch(t.position);
            }
            else if (dragging && t.fingerId == touchId)
            {
                UpdateFromTouch(t.position);
            }
        }

        public void OnTouchEnd(int id)
        {
            if (id == touchId)
            {
                dragging = false; touchId = -1;
                OnCommitted?.Invoke();
                SaveSystem.Save();
            }
        }

        void UpdateFromTouch(Vector2 screenPos)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(TrackRT, screenPos, null, out var local)) return;
            float w = TrackRT.rect.width;
            float k = Mathf.Clamp01(local.x / w + 0.5f);
            Value = Min + (Max - Min) * k;
            Refresh();
            OnChange?.Invoke(Value);
        }

        public void SetValue(float v, bool notify = true)
        {
            Value = Mathf.Clamp(v, Min, Max);
            Refresh();
            if (notify) OnChange?.Invoke(Value);
        }

        void Refresh()
        {
            float k = Max > Min ? (Value - Min) / (Max - Min) : 0f;
            float w = TrackRT != null ? TrackRT.rect.width : 1f;
            if (KnobRT != null) KnobRT.anchoredPosition = s_TrackPos + new Vector2((k - 0.5f) * w, 0);
            if (ValueText != null) ValueText.text = Value.ToString(Format);
        }

        Vector2 s_TrackPos => TrackRT != null ? TrackRT.anchoredPosition : Vector2.zero;

        void OnDestroy() { TouchInputManager.I?.Unregister(this); }
    }

    // ----------------------------------------------------------------------
    public class JoystickWidget : MonoBehaviour
    {
        public bool IsLeft;
        public RectTransform BaseRT, KnobRT;
        public Image BaseImg, KnobImg;
        public Vector2 Value;          // сглаженное -1..1
        Vector2 raw;
        int activeTouch = -1;
        public bool EditMode;

        Vector2 normPos = new Vector2(0.17f, 0.2f);
        float sizeScale = 1f, opacity = 0.75f;
        int lastScreenW, lastScreenH;

        public static JoystickWidget Create(Transform parent, bool isLeft)
        {
            var go = new GameObject(isLeft ? "StickL" : "StickR");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(320, 320);
            var j = go.AddComponent<JoystickWidget>();
            j.IsLeft = isLeft;
            j.BaseRT = rt;
            j.BaseImg = go.AddComponent<Image>();
            j.BaseImg.sprite = Sprites.Ring(320, new Color(1, 1, 1, 0.5f), 0.14f);
            j.BaseImg.color = new Color(1, 1, 1, 0.75f);
            var kgo = new GameObject("Knob");
            kgo.transform.SetParent(rt, false);
            j.KnobImg = kgo.AddComponent<Image>();
            j.KnobImg.sprite = Sprites.Circle(130, new Color(1, 1, 1, 0.85f), 1f, 5f);
            j.KnobRT = (RectTransform)kgo.transform;
            j.KnobRT.anchorMin = j.KnobRT.anchorMax = j.KnobRT.pivot = new Vector2(0.5f, 0.5f);
            j.KnobRT.sizeDelta = new Vector2(130, 130);
            j.Relayout();
            return j;
        }

        public void ApplySettings(GameSettings s)
        {
            if (s == null) return;
            normPos = IsLeft ? new Vector2(s.stickLx, s.stickLy) : new Vector2(s.stickRx, s.stickRy);
            sizeScale = s.stickScale;
            opacity = s.stickOpacity;
            Relayout();
        }

        public void Relayout()
        {
            if (BaseRT == null) return;
            // размеры и позиция — в единицах canvas (независимо от DPR/масштаба)
            float unit = CanvasHeightUnits() / 1080f;
            float basePx = 320f * sizeScale * unit;
            BaseRT.sizeDelta = new Vector2(basePx, basePx);
            PlaceAtNorm();
            if (KnobImg != null) KnobImg.color = new Color(1, 1, 1, Mathf.Clamp01(opacity + 0.15f));
            if (BaseImg != null) BaseImg.color = new Color(1, 1, 1, opacity);
            lastScreenW = Screen.width; lastScreenH = Screen.height;
        }

        void CanvasSize(out float cw, out float ch)
        {
            CanvasFactory.CanvasUnits(out cw, out ch);
            var canvas = BaseRT != null ? BaseRT.GetComponentInParent<Canvas>() : null;
            if (canvas != null)
            {
                var crt = canvas.GetComponent<RectTransform>();
                if (crt != null && crt.rect.width > 1f) { cw = crt.rect.width; ch = crt.rect.height; }
            }
        }

        float CanvasHeightUnits() { CanvasSize(out _, out var ch); return ch; }

        void PlaceAtNorm()
        {
            if (BaseRT == null) return;
            CanvasSize(out var cw, out var ch);
            BaseRT.anchoredPosition = new Vector2((normPos.x - 0.5f) * cw, (normPos.y - 0.5f) * ch);
        }

        public bool ContainsScreen(Vector2 screenPos)
        {
            if (BaseRT == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(BaseRT, screenPos, null, out var local)) return false;
            float r = BaseRT.rect.width * 0.5f * 1.7f;
            return local.sqrMagnitude <= r * r;
        }

        public void HandleTouch(Touch t)
        {
            if (EditMode)
            {
                if (t.phase == TouchPhase.Began) activeTouch = t.fingerId;
                if (t.fingerId == activeTouch)
                {
                    // перетаскивание позиции джойстика в режиме настройки
                    float nx = Mathf.Clamp01(t.position.x / Mathf.Max(1, Screen.width));
                    float ny = Mathf.Clamp01(t.position.y / Mathf.Max(1, Screen.height));
                    // ограничиваем зонами: левый — левая половина, правый — правая
                    if (IsLeft) nx = Mathf.Clamp(nx, 0.06f, 0.45f); else nx = Mathf.Clamp(nx, 0.55f, 0.94f);
                    ny = Mathf.Clamp(ny, 0.08f, 0.6f);
                    normPos = new Vector2(nx, ny);
                    PlaceAtNorm();
                }
                return;
            }
            if (t.phase == TouchPhase.Began) activeTouch = t.fingerId;
            if (t.fingerId != activeTouch) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(BaseRT, t.position, null, out var local)) return;
            float r = BaseRT.rect.width * 0.42f;
            raw = Vector2.ClampMagnitude(local / r, 1f);
        }

        public void HandleTouchEnd(int id)
        {
            if (id == activeTouch)
            {
                activeTouch = -1;
                raw = Vector2.zero;
            }
        }

        void Update()
        {
            if (BaseRT == null) return;
            if (lastScreenW != Screen.width || lastScreenH != Screen.height) Relayout();
            Value = Vector2.MoveTowards(Value, raw, 14f * Time.unscaledDeltaTime);
            if (KnobRT != null)
            {
                float r = BaseRT.rect.width * 0.42f;
                KnobRT.anchoredPosition = raw * r;
                KnobRT.localScale = Vector3.one * (activeTouch >= 0 ? 1.08f : 1f);
            }
        }
    }

    // ----------------------------------------------------------------------
    public class ScrollArea : MonoBehaviour, IWidgetTouch
    {
        public RectTransform ViewRT, ContentRT;
        public bool GridLayout;
        float scrollY, maxScroll;
        int dragTouch = -1;
        Vector2 dragStartLocal;
        float scrollStart;

        public static ScrollArea Create(Transform parent, string name, Vector2 anchoredPos, Vector2 size, bool grid = false, Vector2? cell = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RectTransform>();
            view.anchorMin = view.anchorMax = view.pivot = new Vector2(0.5f, 0.5f);
            view.sizeDelta = size;
            view.anchoredPosition = anchoredPos;
            go.AddComponent<RectMask2D>();
            var s = go.AddComponent<ScrollArea>();
            s.ViewRT = view;
            s.GridLayout = grid;

            var cgo = new GameObject("Content");
            cgo.transform.SetParent(view, false);
            var content = cgo.AddComponent<RectTransform>();
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = new Vector2(0, 0);
            content.anchoredPosition = Vector2.zero;
            s.ContentRT = content;

            if (grid)
            {
                var gl = cgo.AddComponent<GridLayoutGroup>();
                gl.cellSize = cell ?? new Vector2(300, 150);
                gl.spacing = new Vector2(18, 18);
                gl.padding = new RectOffset(10, 10, 10, 10);
                gl.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                var vl = cgo.AddComponent<VerticalLayoutGroup>();
                vl.spacing = 14;
                vl.childAlignment = TextAnchor.UpperCenter;
                vl.childControlWidth = false;
                vl.childControlHeight = false;
                vl.padding = new RectOffset(10, 10, 20, 20);
            }
            var fitter = cgo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (TouchInputManager.I != null) TouchInputManager.I.Register(s);
            return s;
        }

        public bool Contains(Vector2 p) => RectTransformUtility.RectangleContainsScreenPoint(ViewRT, p);

        public void OnTouch(Touch t)
        {
            if (t.phase == TouchPhase.Began)
            {
                dragTouch = t.fingerId;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(ViewRT, t.position, null, out dragStartLocal);
                scrollStart = scrollY;
            }
            else if (t.fingerId == dragTouch)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(ViewRT, t.position, null, out var local))
                {
                    scrollY = scrollStart + (dragStartLocal.y - local.y);
                    ClampScroll();
                }
            }
        }

        public void OnTouchEnd(int id) { if (id == dragTouch) dragTouch = -1; }

        void ClampScroll()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(ContentRT);
            float contentH = ContentRT.rect.height;
            float viewH = ViewRT.rect.height;
            maxScroll = Mathf.Max(0, contentH - viewH + 40);
            scrollY = Mathf.Clamp(scrollY, -10, maxScroll);
            ContentRT.anchoredPosition = new Vector2(0, -scrollY);
        }

        public void RefreshScroll() => ClampScroll();

        public RectTransform NewItemRow(string name, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(ContentRT, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = size.y;
            le.preferredWidth = size.x;
            le.minHeight = size.y;
            le.minWidth = size.x;
            return rt;
        }

        void OnDestroy() { TouchInputManager.I?.Unregister(this); }
    }

    // ----------------------------------------------------------------------
    /// <summary>Ввод текста через системную клавиатуру (TouchScreenKeyboard).</summary>
    public class NickInput : MonoBehaviour
    {
        public string Value = "";
        public Action<string> OnDone;
        public ButtonWidget Button;
        TouchScreenKeyboard kb;

        public static NickInput Create(Transform parent, string initial, Vector2 anchoredPos, Vector2 size,
            Action<string> onDone, string buttonText = "Ввести ник")
        {
            var go = new GameObject("NickInput");
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<NickInput>();
            n.OnDone = onDone;
            n.Value = initial ?? "";
            n.buttonLabel = buttonText;
            n.Button = ButtonWidget.Create(parent, buttonText, anchoredPos, size, new Color(0.3f, 0.45f, 0.8f), () => n.Open());
            return n;
        }

        public void Open(string initial = null)
        {
            if (kb != null && kb.active) return;
            string start = initial ?? Value ?? "";
            kb = TouchScreenKeyboard.Open(start, TouchScreenKeyboardType.Default, false, false, false, false);
            if (Button != null) Button.SetText(buttonLabel + "...");
        }

        string buttonLabel = "Ввести ник";

        void Update()
        {
            if (kb == null) return;
            if (kb.active)
            {
                Value = kb.text;
                if (Button != null) Button.SetText((Value.Length > 0 ? Value : "...") + " ✎");
            }
            else
            {
                Value = kb.text;
                var done = OnDone;
                kb = null;
                if (Button != null) Button.SetText(buttonLabel);
                done?.Invoke(Value);
            }
        }
    }
}
