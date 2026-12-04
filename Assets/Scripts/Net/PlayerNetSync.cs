// ============================================================================
// GRINNERS — СИНХРОНИЗАЦИЯ ИГРОКОВ.
// Локальный: собирает позу (тело + кисти) и отправляет 20 Гц через
// NetManager.SendState. Удалённый: буферит снапшоты хоста и плавно
// интерполирует позу; кисти — простые визуальные «варежки».
// ============================================================================
using System.Collections;
using UnityEngine;
using Grinner.Character;

namespace Grinner.Net
{
    public class PlayerNetSync : MonoBehaviour
    {
        public string Pid;
        public bool IsLocal;
        public System.Net.IPAddress PeerIp = System.Net.IPAddress.Loopback;
        public int PeerPort;

        GrinnerAvatar av;
        GameObject handLGo, handRGo;
        bool handLDetached, handRDetached;
        Coroutine handLRestore, handRRestore;

        // локальный
        float sendT;
        float[] outState = new float[10];

        // удалённый
        readonly float[] target = new float[10];
        readonly float[] cur = new float[10];
        bool hasTarget;
        string lastEmote = "";

        void Update()
        {
            if (!IsLocal) return;
            sendT -= Time.deltaTime;
            if (sendT > 0) return;
            sendT = 0.05f; // 20 Гц
            if (av == null) return;

            outState[0] = transform.position.x;
            outState[1] = transform.position.y;
            outState[2] = transform.position.z;
            outState[3] = transform.eulerAngles.y;

            var al = av.ArmL;
            var ar = av.ArmR;
            if (al != null)
            {
                outState[4] = al.transform.position.x;
                outState[5] = al.transform.position.y;
                outState[6] = al.transform.position.z;
            }
            if (ar != null)
            {
                outState[7] = ar.transform.position.x;
                outState[8] = ar.transform.position.y;
                outState[9] = ar.transform.position.z;
            }

            NetManager.I?.SendState(outState);
        }

        void LateUpdate()
        {
            if (IsLocal || av == null || !hasTarget) return;

            float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
            for (int i = 0; i < 10; i++)
                cur[i] = Mathf.Lerp(cur[i], target[i], k);

            transform.position = new Vector3(cur[0], cur[1], cur[2]);
            transform.rotation = Quaternion.Euler(0, cur[3], 0);

            if (handLGo != null && !handLDetached) handLGo.transform.position = new Vector3(cur[4], cur[5], cur[6]);
            if (handRGo != null && !handRDetached) handRGo.transform.position = new Vector3(cur[7], cur[8], cur[9]);
        }

        // ------------------------------------------------------------------
        public void BindLocal(GrinnerAvatar a)
        {
            av = a;
            IsLocal = true;
            Pid = "H";
        }

        public void BindRemote(GrinnerAvatar a, string pid, string looks)
        {
            av = a;
            IsLocal = false;
            Pid = pid;

            // кисти-варежки цвета игрока
            var handColor = Color.white;
            var parts = (looks ?? "").Split('|');
            if (parts.Length > 2) handColor = GrinnerAvatar.ColorFromHex(parts[2], Color.white);
            handLGo = PhysicalArm.SpawnRemoteHand(av.transform, handColor);
            handRGo = PhysicalArm.SpawnRemoteHand(av.transform, handColor);
            handLGo.transform.localPosition = new Vector3(-0.3f, 0.2f, 0.1f);
            handRGo.transform.localPosition = new Vector3(0.3f, 0.2f, 0.1f);

            // стартовая поза = текущая позиция аватара
            cur[0] = transform.position.x; cur[1] = transform.position.y; cur[2] = transform.position.z;
        }

        public void ApplySnapshot(float[] s)
        {
            if (s == null || s.Length < 10) return;
            System.Array.Copy(s, target, 10);
            if (!hasTarget)
            {
                System.Array.Copy(s, cur, 10);
                hasTarget = true;
            }
        }

        /// <summary>Уничтожить все удалённые синхронизации (выход в меню).</summary>
        public static void ClearAll()
        {
            foreach (var s in Resources.FindObjectsOfTypeAll<PlayerNetSync>())
                if (!s.IsLocal) Destroy(s.gameObject);
        }

        public void PlayEmote(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            lastEmote = id;

            // у удалённого игрока нет физических рук — отрываем визуальные кисти
            if (id == "armpopL") { TearRemoteHand(true); return; }
            if (id == "armpopR") { TearRemoteHand(false); return; }
            if (id == "handpop") { TearRemoteHand(true); TearRemoteHand(false); return; }
            if (id == "reassemble")
            {
                RestoreRemoteHandNow(true);
                RestoreRemoteHandNow(false);
            }

            if (av != null) av.PlayEmoteVisual(id);
        }

        void TearRemoteHand(bool left)
        {
            var go = left ? handLGo : handRGo;
            if (go == null || (left ? handLDetached : handRDetached)) return;
            if (left) handLDetached = true; else handRDetached = true;

            if (left && handLRestore != null) { StopCoroutine(handLRestore); handLRestore = null; }
            if (!left && handRRestore != null) { StopCoroutine(handRRestore); handRRestore = null; }

            go.transform.SetParent(null, true);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.1f;
            rb.linearDamping = 0.25f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.12f;
            rb.linearVelocity = Vector3.up * 3.2f + UnityEngine.Random.insideUnitSphere * 2f;
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;

            var routine = StartCoroutine(RestoreRemoteHand(go, left, 5f));
            if (left) handLRestore = routine; else handRRestore = routine;
        }

        IEnumerator RestoreRemoteHand(GameObject go, bool left, float t)
        {
            yield return new WaitForSeconds(t);
            if (left) handLRestore = null; else handRRestore = null;
            ReattachRemoteHand(go, left);
        }

        void RestoreRemoteHandNow(bool left)
        {
            if (left && handLRestore != null) { StopCoroutine(handLRestore); handLRestore = null; }
            if (!left && handRRestore != null) { StopCoroutine(handRRestore); handRRestore = null; }
            ReattachRemoteHand(left ? handLGo : handRGo, left);
        }

        void ReattachRemoteHand(GameObject go, bool left)
        {
            if (go == null)
            {
                if (left) handLDetached = false; else handRDetached = false;
                return;
            }

            var rb = go.GetComponent<Rigidbody>();
            if (rb != null) Destroy(rb);
            var col = go.GetComponent<SphereCollider>();
            if (col != null) Destroy(col);

            if (av != null)
            {
                go.transform.SetParent(av.transform, true);
                go.transform.localPosition = new Vector3(left ? -0.3f : 0.3f, 0.2f, 0.1f);
                go.transform.localRotation = Quaternion.identity;
            }

            if (left) handLDetached = false; else handRDetached = false;
        }

        void OnDestroy()
        {
            // оторванные визуальные кисти не должны оставаться в сцене
            if (handLGo != null) Destroy(handLGo);
            if (handRGo != null) Destroy(handRGo);
        }
    }
}
