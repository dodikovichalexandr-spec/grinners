// ============================================================================
// GRINNERS — мультитач-ввод: два джойстика + свайпы камеры + кнопки UI.
// Собственный слой касаний (без EventSystem) — честный мультитач: обе руки
// игрока и свайп камеры обрабатываются одновременно.
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using Grinner.UI;

namespace Grinner
{
    /// <summary>Интерфейс интерактивных UI-виджетов, обрабатывающих касания.</summary>
    public interface IWidgetTouch
    {
        bool Contains(Vector2 screenPos);
        void OnTouch(Touch t);
        void OnTouchEnd(int id);
    }

    public enum TouchRole { None, UI, StickL, StickR, Look }

    public class TouchInputManager : MonoBehaviour
    {
        public static TouchInputManager I { get; private set; }

        public Vector2 StickL, StickR;      // -1..1 (сырые значения джойстиков)
        public Vector2 LookDelta;           // копится, сбрасывается камерой каждый кадр
        public bool LookEnabled = true;

        public float ScreenW, ScreenH;
        public bool LegacyAvailable = true;

        readonly List<IWidgetTouch> widgets = new List<IWidgetTouch>(); // порядок: позже = выше
        readonly Dictionary<int, TouchRole> roles = new Dictionary<int, TouchRole>();
        readonly Dictionary<int, Vector2> touchPos = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> lookPrev = new Dictionary<int, Vector2>();

        public JoystickWidget StickLWidget, StickRWidget;

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
        }

        public void Register(IWidgetTouch w) { if (w != null && !widgets.Contains(w)) widgets.Add(w); }
        public void Unregister(IWidgetTouch w) { widgets.Remove(w); }

        void Update()
        {
            ScreenW = Screen.width;
            ScreenH = Screen.height;
            if (!LegacyAvailable) return;

            Touch[] touches;
            try { touches = Input.touches; }
            catch
            {
                LegacyAvailable = false;
                Debug.LogWarning("[Grinner] Legacy Input отключён. Включите: Project Settings > Player > " +
                                 "Other Settings > Active Input Handling = Both или Input Manager (Old).");
                return;
            }

            var active = new HashSet<int>();
            foreach (var t in touches)
            {
                active.Add(t.fingerId);
                touchPos[t.fingerId] = t.position;
                if (!roles.ContainsKey(t.fingerId))
                {
                    var r = ResolveRole(t);
                    roles[t.fingerId] = r;
                    if (r == TouchRole.Look) lookPrev[t.fingerId] = t.position;
                }
                Dispatch(t);
            }
            // освободившиеся касания
            var ended = new List<int>();
            foreach (var kv in roles) if (!active.Contains(kv.Key)) ended.Add(kv.Key);
            foreach (var fp in ended)
            {
                DispatchEnd(fp);
                roles.Remove(fp);
                lookPrev.Remove(fp);
                touchPos.Remove(fp);
            }
        }

        TouchRole ResolveRole(Touch t)
        {
            Vector2 p = t.position;
            for (int i = widgets.Count - 1; i >= 0; i--)
                if (widgets[i] != null && widgets[i].Contains(p)) return TouchRole.UI;
            if (StickLWidget != null && StickLWidget.ContainsScreen(p)) return TouchRole.StickL;
            if (StickRWidget != null && StickRWidget.ContainsScreen(p)) return TouchRole.StickR;
            if (LookEnabled && p.y > ScreenH * 0.34f) return TouchRole.Look;
            return TouchRole.None;
        }

        void Dispatch(Touch t)
        {
            TouchRole role = roles.TryGetValue(t.fingerId, out var r) ? r : TouchRole.None;
            switch (role)
            {
                case TouchRole.UI:
                    for (int i = widgets.Count - 1; i >= 0; i--)
                        if (widgets[i] != null && widgets[i].Contains(t.position)) { widgets[i].OnTouch(t); return; }
                    break;
                case TouchRole.StickL:
                    StickLWidget?.HandleTouch(t);
                    StickL = StickLWidget != null ? StickLWidget.Value : Vector2.zero;
                    break;
                case TouchRole.StickR:
                    StickRWidget?.HandleTouch(t);
                    StickR = StickRWidget != null ? StickRWidget.Value : Vector2.zero;
                    break;
                case TouchRole.Look:
                    if (lookPrev.TryGetValue(t.fingerId, out var prev))
                    {
                        LookDelta += t.position - prev;
                        lookPrev[t.fingerId] = t.position;
                    }
                    else lookPrev[t.fingerId] = t.position;
                    break;
            }
        }

        void DispatchEnd(int fp)
        {
            TouchRole role = roles.TryGetValue(fp, out var r) ? r : TouchRole.None;
            Vector2 p = touchPos.TryGetValue(fp, out var tp) ? tp : new Vector2(-9999, -9999);
            switch (role)
            {
                case TouchRole.UI:
                    for (int i = widgets.Count - 1; i >= 0; i--)
                        if (widgets[i] != null && widgets[i].Contains(p)) { widgets[i].OnTouchEnd(fp); return; }
                    break;
                case TouchRole.StickL:
                    StickLWidget?.HandleTouchEnd(fp);
                    StickL = Vector2.zero;
                    break;
                case TouchRole.StickR:
                    StickRWidget?.HandleTouchEnd(fp);
                    StickR = Vector2.zero;
                    break;
            }
        }
    }
}
