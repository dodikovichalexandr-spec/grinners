// ============================================================================
// GRINNERS — ФИЗИЧЕСКАЯ РУКА (ядро игры).
//
// Кисть — НАСТОЯЩИЙ Rigidbody: на неё действуют гравитация, инерция,
// трение, столкновения. Серво-привод (управление скоростью) тянет кисть к
// цели, заданной джойстиком в пространстве тела. Контакта с поверхностью
// нет — толчка нет: отталкивание руками создаёт РЕАЛЬНЫЙ импульс телу
// (Ньютон III: рука давит в поверхность — поверхность толкает тело).
//
// Режимы: Free (свободное управление), Grab (удержание за точку/предмет),
// Climb (магнит лазания), Detached (рука отделена — чистая физика).
// Визуал руки — двухкостный IK (плечо-локоть-кисть) с упругим растяжением.
// ============================================================================
using UnityEngine;
using Grinner.World;

namespace Grinner.Character
{
    public enum ArmSide { Left, Right }

    public enum ArmMode { Free, Grab, Climb, Detached }

    public class PhysicalArm : MonoBehaviour
    {
        public ArmSide Side;
        public GrinnerAvatar Avatar;
        public Rigidbody Rb;
        public SphereCollider Col;
        public Transform VisualAnchor;

        public Vector2 Input;                 // -1..1 с джойстика
        public ArmMode Mode { get; private set; } = ArmMode.Free;
        public bool IsAnchored => Mode == ArmMode.Grab || Mode == ArmMode.Climb;

        public bool Touching;
        public Vector3 ContactNormal;         // от поверхности к кисти
        public Vector3 ContactPoint;
        public float LastContactT = -99f;

        public GameObject HeldProp;
        public Rigidbody HeldPropRb;

        public float Reach = 0.68f;
        public float Stiffness = 16f;

        const float L1 = 0.38f, L2 = 0.36f;   // визуальные сегменты (плечо/предплечье)
        GameObject upperSeg, foreSeg;
        Material handMat;

        Vector3 climbAnchor, climbNormal;
        FixedJoint joint;
        GameObject anchorGO;
        Rigidbody anchorRb;

        float lastPushT = -99f;
        float waveT = -1f, waveDur = 1.5f;

        // ------------------------------------------------------------------
        public static PhysicalArm Spawn(GrinnerAvatar av, ArmSide side, Transform parent)
        {
            float sx = side == ArmSide.Left ? -1f : 1f;
            var go = new GameObject("Hand_" + side);
            go.transform.SetParent(parent, true);
            go.layer = av.gameObject.layer;
            go.transform.position = av.ShoulderWorld(side) + new Vector3(sx * 0.08f, -0.36f, 0.14f);

            var arm = go.AddComponent<PhysicalArm>();
            arm.Avatar = av;
            arm.Side = side;

            arm.Rb = go.AddComponent<Rigidbody>();
            arm.Rb.mass = 1.3f;
            arm.Rb.linearDamping = 0.35f;
            arm.Rb.angularDamping = 1.5f;
            arm.Rb.interpolation = RigidbodyInterpolation.Interpolate;
            arm.Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            arm.Col = go.AddComponent<SphereCollider>();
            arm.Col.radius = 0.105f;
            arm.Col.material = new PhysicsMaterial("HandPhys") { dynamicFriction = 1.2f, staticFriction = 1.3f, bounciness = 0.02f };

            // --- визуал кисти (среднепальчиковая «варежка») ---
            arm.handMat = new Material(Util.LitShader());
            arm.handMat.color = new Color(0.86f, 0.85f, 0.91f);
            if (arm.handMat.HasProperty("_BaseColor")) arm.handMat.SetColor("_BaseColor", arm.handMat.color);

            BuildHandVisual(go, arm.handMat);

            arm.VisualAnchor = new GameObject("AccAnchor").transform;
            arm.VisualAnchor.SetParent(go.transform, false);
            arm.VisualAnchor.localPosition = new Vector3(0, 0.04f, 0.06f);

            // --- IK-визуал руки (сегменты), дети аватара ---
            var visualsRoot = new GameObject("ArmVisuals_" + side).transform;
            visualsRoot.SetParent(av.transform, false);
            arm.upperSeg = MakeSeg(visualsRoot, arm.handMat);
            arm.foreSeg = MakeSeg(visualsRoot, arm.handMat);

            return arm;
        }

        static GameObject MakeSeg(Transform parent, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(parent, false);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
            return go;
        }

        static void BuildHandVisual(GameObject go, Material mat)
        {
            void Part(PrimitiveType t, Vector3 pos, Vector3 scale)
            {
                var p = GameObject.CreatePrimitive(t);
                p.transform.SetParent(go.transform, false);
                p.transform.localPosition = pos;
                p.transform.localScale = scale;
                Destroy(p.GetComponent<Collider>());
                p.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            // ладонь
            Part(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.20f, 0.15f, 0.22f));
            // четыре пальца вперёд (+z)
            for (int i = 0; i < 4; i++)
            {
                float x = -0.06f + i * 0.04f;
                float len = (i == 1 || i == 2) ? 0.13f : 0.105f;
                Part(PrimitiveType.Capsule, new Vector3(x, 0.005f, 0.115f + len * 0.25f), new Vector3(0.05f, len, 0.05f));
            }
            // большой палец вбок
            var th = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            th.transform.SetParent(go.transform, false);
            th.transform.localPosition = new Vector3(-0.105f, -0.01f, 0.03f);
            th.transform.localRotation = Quaternion.Euler(35f, 0, -50f);
            th.transform.localScale = new Vector3(0.05f, 0.10f, 0.05f);
            Destroy(th.GetComponent<Collider>());
            th.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Упрощённая кисть для удалённых игроков (без физики).</summary>
        public static GameObject SpawnRemoteHand(Transform parent, Color color)
        {
            var go = new GameObject("RemoteHand");
            go.transform.SetParent(parent, true);
            var mat = new Material(Util.LitShader());
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            BuildHandVisual(go, mat);
            return go;
        }

        public void ApplyHandColor(Color c)
        {
            if (handMat == null) return;
            handMat.color = c;
            if (handMat.HasProperty("_BaseColor")) handMat.SetColor("_BaseColor", c);
        }

        // ------------------------------------------------------------------
        // Управление
        // ------------------------------------------------------------------
        public void Wave(float dur) { waveT = 0f; waveDur = dur; }

        public void SetClimbAnchor(Vector3 p, Vector3 n)
        {
            if (Mode == ArmMode.Detached) return;
            ReleaseHolds();
            Mode = ArmMode.Climb;
            climbAnchor = p;
            climbNormal = n;
        }

        public void ClearClimbAnchor()
        {
            if (Mode == ArmMode.Climb) Mode = ArmMode.Free;
        }

        public void Detach()
        {
            ReleaseHolds();
            Mode = ArmMode.Detached;
            Rb.linearVelocity += UnityEngine.Random.insideUnitSphere * 3f + Vector3.up * 3.5f;
            Rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 10f;
            AudioManager.I?.PlayAt(transform.position, "sfx_pop", 0.8f);
        }

        public void Reattach()
        {
            if (Mode == ArmMode.Detached)
            {
                Mode = ArmMode.Free;
                // рука возвращается к плечу, а не летит через всю карту
                if (Rb != null && Avatar != null)
                {
                    float sx = Side == ArmSide.Left ? -1f : 1f;
                    Vector3 rest = Avatar.ShoulderWorld(Side) +
                                   Avatar.transform.rotation * new Vector3(sx * 0.26f, -0.34f, 0.12f);
                    Rb.position = rest;
                    Rb.linearVelocity = Vector3.zero;
                    Rb.angularVelocity = Vector3.zero;
                }
                AudioManager.I?.PlayAt(transform.position, "sfx_grab", 0.6f);
            }
        }

        public bool TryGrab()
        {
            if (Mode == ArmMode.Grab) { Release(); return true; }
            if (Mode == ArmMode.Detached) Reattach();
            if (Mode == ArmMode.Climb) return false;

            var hits = Physics.OverlapSphere(Rb.position, 0.34f, ~0, QueryTriggerInteraction.Ignore);
            Rigidbody propRb = null;
            Vector3 bestPoint = Vector3.zero;
            bool foundPoint = false;
            float bestD = 99f;

            foreach (var h in hits)
            {
                if (h == null) continue;
                var gr = h.GetComponentInParent<Grabbable>();
                if (gr != null && !gr.Rb.isKinematic && gr.Rb.mass < 60f)
                {
                    float d = (h.transform.position - Rb.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; propRb = gr.Rb; HeldProp = gr.gameObject; HeldPropRb = gr.Rb; }
                    continue;
                }
                var gp = h.GetComponentInParent<GrabPoint>();
                if (gp != null)
                {
                    float d = (gp.transform.position - Rb.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; bestPoint = gp.transform.position; foundPoint = true; }
                }
            }

            if (propRb != null)
            {
                propRb.isKinematic = true;
                propRb.linearVelocity = Vector3.zero;
                Mode = ArmMode.Grab;
                AudioManager.I?.PlayAt(transform.position, "sfx_grab", 0.7f);
                return true;
            }
            if (foundPoint)
            {
                anchorGO = new GameObject("GrabAnchor");
                anchorGO.transform.position = bestPoint;
                if (Avatar != null && Avatar.transform.parent != null) anchorGO.transform.SetParent(Avatar.transform.parent, false);
                anchorRb = anchorGO.AddComponent<Rigidbody>();
                anchorRb.isKinematic = true;
                joint = gameObject.AddComponent<FixedJoint>();
                joint.connectedBody = anchorRb;
                joint.anchor = Vector3.zero;                       // центр кисти
                joint.connectedAnchor = anchorRb.transform.InverseTransformPoint(bestPoint); // = ноль
                joint.autoConfigureConnectedAnchor = false;
                Mode = ArmMode.Grab;
                AudioManager.I?.PlayAt(transform.position, "sfx_grab", 0.8f);
                Util.Haptic(14f);
                return true;
            }
            AudioManager.I?.Play2D("sfx_error", 0.25f, 1.4f);
            return false;
        }

        public void Release()
        {
            ReleaseHolds();
            Mode = ArmMode.Free;
        }

        void ReleaseHolds()
        {
            if (HeldProp != null)
            {
                HeldPropRb.isKinematic = false;
                HeldPropRb.linearVelocity = Rb.linearVelocity * 1.15f + Vector3.up * 1.2f;
                HeldPropRb.angularVelocity = Rb.angularVelocity * 0.5f;
                HeldProp = null;
                HeldPropRb = null;
                AudioManager.I?.PlayAt(transform.position, "sfx_whoosh", 0.5f);
            }
            if (joint != null) { Destroy(joint); joint = null; }
            if (anchorGO != null) { Destroy(anchorGO); anchorGO = null; anchorRb = null; }
        }

        // ------------------------------------------------------------------
        // Физика
        // ------------------------------------------------------------------
        void FixedUpdate()
        {
            if (Rb == null || Avatar == null) return;

            if (Mode == ArmMode.Detached) return; // чистая физика, сервы отключены

            Vector3 shoulder = Avatar.ShoulderWorld(Side);
            Vector3 target;

            if (Mode == ArmMode.Climb)
                target = climbAnchor;
            else if (Mode == ArmMode.Grab && joint != null)
                target = anchorRb != null ? anchorRb.position : Rb.position;
            else
                target = ComputeTarget(shoulder);

            if (waveT >= 0)
            {
                waveT += Time.fixedDeltaTime;
                if (waveT > waveDur) waveT = -1f;
                else
                {
                    float k = Mathf.Sin(waveT * 16f) * 0.10f;
                    target += Avatar.transform.right * k + Vector3.up * Mathf.Abs(Mathf.Sin(waveT * 8f)) * 0.08f;
                }
            }

            float stiff = Mode == ArmMode.Climb ? 30f : Stiffness;
            float maxSpeed = Mode == ArmMode.Climb ? 5.5f : 15f;
            Vector3 v = Vector3.ClampMagnitude((target - Rb.position) * stiff, maxSpeed);
            Rb.linearVelocity = v;

            if (v.sqrMagnitude > 0.3f)
            {
                var look = Quaternion.LookRotation(v.normalized, Vector3.up);
                Rb.MoveRotation(Quaternion.Slerp(Rb.rotation, look, 0.3f));
            }

            if (HeldProp != null)
            {
                HeldProp.transform.SetPositionAndRotation(
                    Rb.position + Rb.rotation * (Vector3.forward * 0.24f + Vector3.up * 0.02f),
                    Rb.rotation);
            }

            // --- отталкивание от поверхностей ---
            if (Touching && Mode == ArmMode.Free && Input.sqrMagnitude > 0.09f && Time.time - lastPushT > 0.13f)
            {
                float err = (target - Rb.position).magnitude;
                float press = Mathf.Clamp01(err / 0.30f);
                if (press > 0.12f) DoPush(press);
            }
        }

        Vector3 ComputeTarget(Vector3 shoulder)
        {
            float sx = Side == ArmSide.Left ? -1f : 1f;
            Vector3 rest = new Vector3(sx * 0.30f, -0.36f, 0.12f);
            float mag = Mathf.Clamp01(Input.magnitude);
            if (mag < 0.08f) return shoulder + Avatar.transform.rotation * rest;

            // джойстик: x — вправо/влево в пространстве тела, y — вверх/вниз,
            // при отклонении — лёгкое вытягивание вперёд
            Vector3 inLocal = new Vector3(
                Input.x * 0.50f,
                0.02f + Input.y * 0.50f,
                0.16f + mag * 0.24f);

            Vector3 local = Vector3.Lerp(rest, inLocal, mag);
            Vector3 world = shoulder + Avatar.transform.rotation * local;
            Vector3 off = world - shoulder;
            if (off.magnitude > Reach) world = shoulder + off.normalized * Reach;
            return world;
        }

        void DoPush(float press)
        {
            Vector3 dir = -ContactNormal;
            if (dir.sqrMagnitude < 0.01f)
                dir = (Rb.position - Avatar.transform.position + Vector3.up * 0.1f).normalized;
            dir.Normalize();

            bool both = false;
            var other = Side == ArmSide.Left ? Avatar.ArmR : Avatar.ArmL;
            if (other != null && Time.time - other.LastContactT < 0.18f) both = true;

            float power = (26f + 66f * press) * (both ? 1.7f : 1f);
            Vector3 imp = dir * power;
            if (both) imp += Avatar.transform.forward * 9f + Vector3.up * 5f;
            if (Rb.linearVelocity.magnitude > 5f) imp += Rb.linearVelocity * 0.85f;   // перенос инерции замаха
            imp = Vector3.ClampMagnitude(imp, 165f);

            if (Avatar.BodyRb != null) Avatar.BodyRb.ApplyPush(imp);
            lastPushT = Time.time;

            float vol = Mathf.Clamp01(0.25f + press * 0.75f);
            AudioManager.I?.PlayAt(ContactPoint, "sfx_slap", vol, 0.9f + UnityEngine.Random.Range(0f, 0.25f));
            Util.Debris(ContactPoint, new Color(0.7f, 0.7f, 0.72f), both ? 7 : 4, 2.2f + press * 2f);
            Util.Haptic(press > 0.6f ? 22f : 10f);
            Progression.I?.OnPush();
            if (both)
            {
                Util.Shake(GrinnerGame.I != null ? GrinnerGame.I.Cam : null, 0.4f * press + 0.15f, 0.2f);
                AudioManager.I?.PlayAt(ContactPoint, "sfx_thud", 0.5f, 1.2f);
            }
        }

        // ------------------------------------------------------------------
        // Контакты
        // ------------------------------------------------------------------
        void OnCollisionEnter(Collision c) => UpdateContact(c);
        void OnCollisionStay(Collision c) => UpdateContact(c);

        void UpdateContact(Collision c)
        {
            int n = Mathf.Min(c.contactCount, 4);
            if (n <= 0) { Touching = false; return; }
            Vector3 nrm = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var ct = c.GetContact(i);
                Vector3 toHand = Rb.position - ct.point;
                if (toHand.sqrMagnitude > 1e-8f) nrm += toHand.normalized;
            }
            if (nrm.sqrMagnitude < 1e-6f) return;
            ContactNormal = nrm.normalized;
            ContactPoint = c.GetContact(0).point;
            Touching = true;
            LastContactT = Time.time;
        }

        void OnCollisionExit(Collision c)
        {
            // сбрасываем только если больше нет контактов
            Touching = false;
        }

        // ------------------------------------------------------------------
        // IK-визуал
        // ------------------------------------------------------------------
        void LateUpdate()
        {
            if (Avatar == null || upperSeg == null) return;

            // оторванная рука: сегменты «плечо-локоть» скрываются, кисть
            // остаётся самостоятельным Rigidbody и летит по физике
            bool show = Mode != ArmMode.Detached;
            if (upperSeg.activeSelf != show) upperSeg.SetActive(show);
            if (foreSeg != null && foreSeg.activeSelf != show) foreSeg.SetActive(show);
            if (!show) return;

            Vector3 shoulder = Avatar.ShoulderWorld(Side);
            Vector3 hand = transform.position; // интерполированная позиция Rigidbody
            Vector3 d = hand - shoulder;
            float dist = d.magnitude;
            Vector3 dir = dist > 0.001f ? d / dist : Avatar.transform.forward;

            float clamped = Mathf.Min(dist, (L1 + L2) * 0.999f);
            float a = (L1 * L1 - L2 * L2 + clamped * clamped) / (2f * clamped);
            float h = Mathf.Sqrt(Mathf.Max(0.0001f, L1 * L1 - a * a));

            float sx = Side == ArmSide.Left ? -1f : 1f;
            Vector3 pole = Avatar.transform.rotation * new Vector3(sx * 0.8f, -0.45f, -0.25f);
            Vector3 poleProj = Vector3.ProjectOnPlane(pole, dir);
            if (poleProj.sqrMagnitude < 1e-6f) poleProj = Vector3.ProjectOnPlane(Vector3.down, dir);
            if (poleProj.sqrMagnitude < 1e-8f) poleProj = Vector3.right;
            poleProj.Normalize();

            Vector3 elbow = shoulder + dir * a + poleProj * h;
            float stretch = Mathf.Clamp(dist / (L1 + L2), 0.75f, 2.1f);

            PlaceSeg(upperSeg, shoulder, elbow, L1, stretch);
            PlaceSeg(foreSeg, elbow, hand, L2, stretch);
        }

        static void PlaceSeg(GameObject seg, Vector3 wa, Vector3 wb, float restLen, float stretch)
        {
            Vector3 midW = (wa + wb) * 0.5f;
            seg.transform.position = midW;
            Vector3 dirW = wb - wa;
            float len = dirW.magnitude;
            if (dirW.sqrMagnitude < 1e-8f) return;
            seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, dirW / len);
            float widen = 0.13f / Mathf.Sqrt(Mathf.Max(0.4f, stretch));
            seg.transform.localScale = new Vector3(widen, len * 0.5f + 0.02f, widen);
        }

        public Vector3 ClimbNormal => climbNormal;
        public Vector3 ClimbAnchorPos => climbAnchor;

        void OnDestroy()
        {
            // корректная очистка при уничтожении аватара
            if (HeldProp != null && HeldPropRb != null)
            {
                HeldPropRb.isKinematic = false;
                HeldProp = null;
            }
            if (joint != null) { Destroy(joint); joint = null; }
            if (anchorGO != null) { Destroy(anchorGO); anchorGO = null; }
        }
    }
}
