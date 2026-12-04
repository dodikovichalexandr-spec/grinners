// ============================================================================
// GRINNERS — утилиты: материалы, спрайты UI, звук-позиционки, частицы, тряска,
// корутины и мини-твины. Всё создаётся в рантайме — проект автономен.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Object;

namespace Grinner
{
    public class CoroutineRunner : MonoBehaviour
    {
        public static CoroutineRunner I { get; private set; }
        void Awake() { I = this; DontDestroyOnLoad(gameObject); }
        public Coroutine Run(IEnumerator r) { return StartCoroutine(r); }
    }

    public static class Util
    {
        // ---------------- материалы ----------------
        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
        static Shader _lit;

        public static Shader LitShader()
        {
            if (_lit != null) return _lit;
            _lit = Shader.Find("Universal Render Pipeline/Lit");
            if (_lit == null) _lit = Shader.Find("Standard");
            if (_lit == null) _lit = Shader.Find("Diffuse");
            return _lit;
        }

        /// <summary>Кешируемый материал. key — уникальный строковый ключ.</summary>
        public static Material GetMat(string key, Color color, Texture tex = null,
            Vector2? tiling = null, Color? emission = null, float metallic = 0f, float smooth = 0.55f)
        {
            string emKey = emission.HasValue ? ("_E" + emission.Value.GetHashCode()) : "";
            string fullKey = key + "|" + color.GetHashCode() + "|" + (tex != null ? tex.GetInstanceID() : "0") +
                             (tiling.HasValue ? tiling.Value.GetHashCode() : "") + emKey + metallic + smooth;
            if (matCache.TryGetValue(fullKey, out var m) && m != null) return m;
            m = new Material(LitShader());
            m.color = color;
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (tex != null)
            {
                m.mainTexture = tex;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            }
            if (tiling.HasValue) m.mainTextureScale = tiling.Value;
            if (emission.HasValue && emission.Value != Color.black)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor"))
                    m.SetColor("_EmissionColor", emission.Value * 2.2f);
                if (m.HasProperty("_EmissionColor")) m.SetFloat("_GlobalIlluminationFactor", 1.4f);
            }
            float metal = metallic;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_MetallicGlossMap")) m.DisableKeyword("_METALLICGLOSSMAP");
            matCache[fullKey] = m;
            return m;
        }

        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        public static Texture2D Tex(string name)
        {
            if (texCache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Textures/" + name);
            if (t != null) texCache[name] = t;
            else Debug.LogWarning("[Grinner] текстура не найдена: " + name);
            return t;
        }

        static Font _font;
        public static Font Font()
        {
            if (_font != null) return _font;
            try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { _font = null; }
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return _font;
        }

        public static GameObject MakeGO(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        // ---------------- звук ----------------
        public static void PlaySoundAt(Vector3 pos, string clip, float vol = 1f, float pitch = 1f)
        {
            AudioManager.I?.PlayAt(pos, clip, vol, pitch);
        }
        public static void Play2D(string clip, float vol = 1f, float pitch = 1f)
        {
            AudioManager.I?.Play2D(clip, vol, pitch);
        }

        // ---------------- вибрация ----------------
        static float lastHaptic;
        public static void Haptic(float strengthMs = 12f)
        {
            if (GrinnerGame.Profile == null || !GrinnerGame.Profile.settings.vibration) return;
            if (Time.realtimeSinceStartup - lastHaptic < 0.08f) return;
            lastHaptic = Time.realtimeSinceStartup;
            try { Handheld.Vibrate(); } catch { /* не Android */ }
        }

        // ---------------- тряска камеры ----------------
        public static void Shake(Camera cam, float amount, float dur)
        {
            var sh = cam != null ? cam.GetComponent<CameraShake>() : null;
            if (sh == null && cam != null) sh = cam.gameObject.AddComponent<CameraShake>();
            sh?.Kick(amount, dur);
        }

        // ---------------- дебрис / частицы ----------------
        public static void Debris(Vector3 pos, Color color, int count = 8, float power = 4f)
        {
            VfxPool.Burst(pos, color, count, power);
        }

        class VfxPool : MonoBehaviour
        {
            static VfxPool _inst;
            static readonly Queue<GameObject> pool = new Queue<GameObject>();
            const int CAP = 96;

            public static void Burst(Vector3 pos, Color color, int count, float power)
            {
                if (_inst == null)
                {
                    var go = new GameObject("VfxPool");
                    if (GrinnerGame.I != null) go.transform.SetParent(GrinnerGame.I.VfxRoot, false);
                    _inst = go.AddComponent<VfxPool>();
                    DontDestroyOnLoad(go);
                }
                for (int i = 0; i < count; i++) _inst.SpawnOne(pos, color, power);
            }

            GameObject GetFree()
            {
                while (pool.Count > 0)
                {
                    var go = pool.Dequeue();
                    if (go != null) return go;
                }
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = "Debris";
                g.transform.SetParent(transform, false);
                var mr = g.GetComponent<MeshRenderer>();
                mr.sharedMaterial = GetMat("debris", Color.white, null, null, Color.black, 0f, 0.9f);
                return g;
            }

            void SpawnOne(Vector3 pos, Color color, float power)
            {
                var go = GetFree();
                go.transform.SetPositionAndRotation(pos, UnityEngine.Random.rotation);
                float s = UnityEngine.Random.Range(0.04f, 0.1f);
                go.transform.localScale = Vector3.one * s;
                var rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = false;
                rb.linearVelocity = UnityEngine.Random.insideUnitSphere * power + Vector3.up * power * 0.4f;
                rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
                go.GetComponent<MeshRenderer>().material = GetMat("debris_" + color.GetHashCode(), color, null, null, color * 0.35f, 0f, 0.9f);
                go.SetActive(true);
                StartCoroutine(DebrisLife(go, 1.6f));
            }

            IEnumerator DebrisLife(GameObject go, float life)
            {
                yield return new WaitForSeconds(life);
                if (go == null) yield break;
                go.SetActive(false);
                pool.Enqueue(go);
            }
        }
    }

    // ----------------------------------------------------------------------
    [DefaultExecutionOrder(20)] // после PlayerCamera, который позиционирует камеру в LateUpdate
    public class CameraShake : MonoBehaviour
    {
        float amp, dur, t;
        Camera cam;
        public void Kick(float amount, float duration)
        {
            amp = Mathf.Max(amp, amount) + amount * 0.5f;
            dur = duration;
            t = duration;
        }
        void Awake() { cam = GetComponent<Camera>(); if (cam == null) cam = Camera.main; }
        void LateUpdate()
        {
            if (cam == null || t <= 0) return;
            t -= Time.unscaledDeltaTime;
            float k = Mathf.Max(0, t / Mathf.Max(0.001f, dur));
            cam.transform.position += UnityEngine.Random.insideUnitSphere * (amp * k * 0.15f);
            if (t <= 0) amp = 0;
        }
    }

    // ----------------------------------------------------------------------
    // Мини-твины на корутинах
    // ----------------------------------------------------------------------
    public static class Tweens
    {
        public static Coroutine Scale(Transform t, Vector2 from, Vector2 to, float dur, Action onDone = null)
        {
            return Runner().StartCoroutine(ScaleRoutine(t, from, to, dur, onDone));
        }
        public static Coroutine Fade(UnityEngine.UI.Graphic r, float from, float to, float dur)
        {
            return Runner().StartCoroutine(FadeRoutine(r, from, to, dur));
        }
        static CoroutineRunner Runner()
        {
            if (CoroutineRunner.I == null)
            {
                var go = new GameObject("CoroutineRunner");
                DontDestroyOnLoad(go);
                go.AddComponent<CoroutineRunner>();
            }
            return CoroutineRunner.I;
        }
        static IEnumerator ScaleRoutine(Transform t, Vector2 from, Vector2 to, float dur, Action onDone)
        {
            float e = 0;
            while (e < dur)
            {
                e += Time.unscaledDeltaTime;
                float k = EaseOutBack(Mathf.Clamp01(e / dur));
                t.localScale = new Vector3(Mathf.Lerp(from.x, to.x, k), Mathf.Lerp(from.y, to.y, k), 1);
                yield return null;
            }
            onDone?.Invoke();
        }
        static IEnumerator FadeRoutine(UnityEngine.UI.Graphic r, float from, float to, float dur)
        {
            float e = 0;
            var c = r != null ? r.color : Color.clear;
            while (e < dur && r != null)
            {
                e += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, e / dur);
                c.a = a; r.color = c;
                yield return null;
            }
            if (r != null) { c.a = to; r.color = c; }
        }
        public static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
