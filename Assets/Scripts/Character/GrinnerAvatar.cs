// ============================================================================
// GRINNERS — аватар персонажа (оригинальный дизайн в духе «улыбастых»
// физических мультиплеерных игр): круглое тело, большая голова, широкая
// улыбка, две ОТДЕЛЬНЫЕ физические кисти. Внешность полностью процедурная:
// цвета, глаза, улыбка, аксессуары — всё меняется в редакторе персонажа.
// Локальный игрок: физика (Rigidbody). Удалённые игроки: кинематика +
// интерполяция сетевых снапшотов (PlayerNetSync).
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Grinner.World;

namespace Grinner.Character
{
    public class GrinnerAvatar : MonoBehaviour
    {
        public bool IsLocal;
        public bool NetworkDriven;     // для удалённых игроков
        public string Nick;

        public Transform Root => transform;
        public GrinnerBody BodyRb;
        public PhysicalArm ArmL, ArmR;

        public Transform HeadAnchor, ShoulderL, ShoulderR, BackAnchor, NeckAnchor;
        public Transform BodyVisual, HeadVisual;
        public Transform LowerBodyVisual;   // таз + ноги: отрываются при РАЗДЕЛИТЬ
        public float FaceYaw;          // куда «смотрит» корпус (задаёт камеру)

        public Material BodyMaterial => matBody;

        GameObject headVisualGo;
        List<GameObject> faceParts = new List<GameObject>();
        List<GameObject> attachedAcc = new List<GameObject>();
        TextMesh nameplate;
        Material matBody, matHead, matHand, matFace;
        float emoteT;
        string emoteId;

        // --- физические гэги: оторванные части и их возврат ---
        GameObject detachedHead;
        GameObject lowerChunk;
        Coroutine headRestoreRoutine;
        Coroutine lowerRestoreRoutine;
        Coroutine ragdollRoutine;

        public static GrinnerAvatar Spawn(string nick, bool local, Transform parent)
        {
            var go = new GameObject("Avatar_" + nick);
            go.transform.SetParent(parent, true);
            var av = go.AddComponent<GrinnerAvatar>();
            av.Nick = nick;
            av.IsLocal = local;
            av.NetworkDriven = !local;
            av.Build();
            av.SetNick(nick);
            return av;
        }

        // ------------------------------------------------------------------
        void Build()
        {
            matBody = MakeMat("body");
            matHead = MakeMat("head");
            matHand = MakeMat("hand");
            matFace = MakeMat("face");

            // --- тело (физический корпус) ---
            if (!NetworkDriven)
            {
                BodyRb = gameObject.AddComponent<GrinnerBody>();
            }
            else
            {
                var rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
            }

            BodyVisual = new GameObject("BodyVisual").transform;
            BodyVisual.SetParent(transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "BodyMesh";
            body.transform.SetParent(BodyVisual, false);
            body.transform.localPosition = new Vector3(0, 0.44f, 0);
            body.transform.localScale = new Vector3(0.70f, 0.82f, 0.62f);
            Destroy(body.GetComponent<Collider>());
            body.GetComponent<MeshRenderer>().sharedMaterial = matBody;
            BodyMesh = body;

            // --- таз и ноги (единый визуальный блок; при гэге «РАЗДЕЛИТЬ»
            //     отрывается и живёт отдельным Rigidbody) ---
            LowerBodyVisual = new GameObject("LowerBodyVisual").transform;
            LowerBodyVisual.SetParent(BodyVisual, false);
            LowerBodyVisual.localPosition = new Vector3(0, 0.03f, 0);
            MakeLegPart(PrimitiveType.Sphere, LowerBodyVisual, matBody,
                new Vector3(0, 0.16f, 0), new Vector3(0.44f, 0.26f, 0.38f));
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = MakeLegPart(PrimitiveType.Capsule, LowerBodyVisual, matBody,
                    new Vector3(s * 0.15f, 0.05f, 0), new Vector3(0.15f, 0.13f, 0.15f));
                if (leg != null) leg.transform.localRotation = Quaternion.Euler(0, 0, s * -4f);
            }

            // --- голова ---
            HeadAnchor = new GameObject("HeadAnchor").transform;
            HeadAnchor.SetParent(BodyVisual, false);
            HeadAnchor.localPosition = new Vector3(0, 0.95f, 0);
            BuildHead();

            // --- плечи / якоря ---
            ShoulderL = MakeAnchor("ShoulderL", new Vector3(-0.30f, 0.64f, 0.02f));
            ShoulderR = MakeAnchor("ShoulderR", new Vector3(0.30f, 0.64f, 0.02f));
            BackAnchor = MakeAnchor("BackAnchor", new Vector3(0, 0.45f, -0.30f));
            NeckAnchor = MakeAnchor("NeckAnchor", new Vector3(0, 0.72f, 0));

            // --- руки (физические, отдельные Rigidbody) ---
            if (!NetworkDriven)
            {
                var handParent = transform.parent != null ? transform.parent : transform;
                ArmL = PhysicalArm.Spawn(this, ArmSide.Left, handParent);
                ArmR = PhysicalArm.Spawn(this, ArmSide.Right, handParent);
            }

            // --- коллайдер тела (есть и у удалённых игроков — кинематический) ---
            var bodyCol = gameObject.AddComponent<CapsuleCollider>();
            bodyCol.radius = 0.28f;
            bodyCol.height = 0.92f;
            bodyCol.center = new Vector3(0, 0.46f, 0);
            bodyCol.material = new PhysicsMaterial("BodyPhys") { dynamicFriction = 0.65f, staticFriction = 0.65f, bounciness = 0.02f };
            if (!NetworkDriven && ArmL != null && ArmR != null)
            {
                Physics.IgnoreCollision(bodyCol, ArmL.Col);
                Physics.IgnoreCollision(bodyCol, ArmR.Col);
            }

            // имя над головой (для удалённых игроков)
            if (!IsLocal) BuildNameplate();
        }

        public GameObject BodyMesh { get; private set; }

        Material MakeMat(string which)
        {
            var m = new Material(Util.LitShader());
            m.color = Color.white;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            return m;
        }

        Transform MakeAnchor(string name, Vector3 pos)
        {
            var a = new GameObject(name).transform;
            a.SetParent(BodyVisual, false);
            a.localPosition = pos;
            return a;
        }

        static GameObject MakeLegPart(PrimitiveType type, Transform parent, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
            return go;
        }

        void BuildHead()
        {
            headVisualGo = new GameObject("HeadVisual");
            headVisualGo.transform.SetParent(HeadAnchor, false);
            headVisualGo.transform.localPosition = Vector3.zero;
            HeadVisual = headVisualGo.transform;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "HeadMesh";
            head.transform.SetParent(HeadVisual, false);
            head.transform.localPosition = Vector3.zero;
            head.transform.localScale = new Vector3(0.64f, 0.58f, 0.60f);
            Destroy(head.GetComponent<Collider>());
            head.GetComponent<MeshRenderer>().sharedMaterial = matHead;
        }

        void ClearFace()
        {
            foreach (var f in faceParts) if (f != null) Destroy(f);
            faceParts.Clear();
        }

        GameObject FacePart(PrimitiveType t, Vector3 pos, Vector3 scale, Color c, bool glow = false)
        {
            var go = GameObject.CreatePrimitive(t);
            go.transform.SetParent(HeadVisual, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat(
                "face_" + t + c.GetHashCode() + glow, c, null, null, glow ? c * 0.7f : (Color?)null, 0f, glow ? 0.9f : 0.35f);
            faceParts.Add(go);
            return go;
        }

        /// <summary>Перестроить глаза/улыбку под текущие стили и цвета профиля.</summary>
        public void RebuildFace()
        {
            ClearFace();
            var p = SaveSystem.Profile;
            Color faceC = p != null && !string.IsNullOrEmpty(p.faceColor)
                ? ColorFromHex(p.faceColor, new Color(0.08f, 0.08f, 0.11f))
                : new Color(0.08f, 0.08f, 0.11f);
            int eye = p != null ? p.eyeStyle : 0;
            int grin = p != null ? p.grinStyle : 0;
            Color white = new Color(0.97f, 0.97f, 0.94f);

            // ---- глаза ----
            if (eye == 1) // весёлые ^ ^
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var e = FacePart(PrimitiveType.Cube, new Vector3(s * 0.115f, 0.075f, 0.27f), new Vector3(0.14f, 0.035f, 0.04f), faceC);
                    e.transform.localRotation = Quaternion.Euler(0, 0, s * -28f);
                }
            }
            else if (eye == 2) // большие
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.12f, 0.05f, 0.245f), new Vector3(0.21f, 0.23f, 0.13f), white);
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.125f, 0.045f, 0.30f), new Vector3(0.09f, 0.10f, 0.05f), faceC);
                }
            }
            else if (eye == 3) // хитрые (полуприкрытые)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.115f, 0.04f, 0.25f), new Vector3(0.16f, 0.13f, 0.10f), white);
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.115f, 0.02f, 0.30f), new Vector3(0.06f, 0.06f, 0.04f), faceC);
                    var lid = FacePart(PrimitiveType.Cube, new Vector3(s * 0.115f, 0.105f, 0.27f), new Vector3(0.18f, 0.09f, 0.09f), matHead.color);
                }
            }
            else // классика
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.115f, 0.05f, 0.25f), new Vector3(0.155f, 0.175f, 0.105f), white);
                    FacePart(PrimitiveType.Sphere, new Vector3(s * 0.118f, 0.045f, 0.295f), new Vector3(0.07f, 0.08f, 0.045f), faceC);
                }
            }

            // ---- улыбка (дуга из «бусин») ----
            int beads = grin == 1 ? 9 : (grin == 2 ? 11 : 15);
            float radius = grin == 1 ? 0.13f : (grin == 2 ? 0.16f : 0.185f);
            float yBase = grin == 1 ? -0.075f : -0.10f;
            float span = grin == 2 ? 0.85f : 1.0f;
            for (int i = 0; i < beads; i++)
            {
                float a = Mathf.PI * (0.5f - 0.5f * span) + Mathf.PI * span * i / Mathf.Max(1, beads - 1);
                float x = Mathf.Cos(a) * radius;
                float y = yBase - Mathf.Sin(a) * radius * 0.42f;
                float z = 0.27f - Mathf.Abs(x) * 0.25f;
                FacePart(PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(0.034f, 0.024f, 0.018f), faceC);
            }
            if (grin == 2) // хитрая: приподнятый уголок
                FacePart(PrimitiveType.Sphere, new Vector3(radius * 0.95f, yBase + 0.045f, 0.20f), new Vector3(0.04f, 0.026f, 0.02f), faceC);
        }

        void BuildNameplate()
        {
            var go = new GameObject("Nameplate");
            go.transform.SetParent(HeadAnchor, false);
            go.transform.localPosition = new Vector3(0, 0.55f, 0);
            nameplate = go.AddComponent<TextMesh>();
            nameplate.text = Nick;
            nameplate.characterSize = 0.055f;
            nameplate.anchor = TextAnchor.MiddleCenter;
            nameplate.alignment = TextAlignment.Center;
            nameplate.color = new Color(1f, 0.92f, 0.5f);
            nameplate.fontSize = 48;
            try { nameplate.font = Util.Font(); } catch { }
        }

        public void SetNick(string nick)
        {
            Nick = nick;
            gameObject.name = "Avatar_" + nick;
            if (nameplate != null) nameplate.text = nick;
        }

        // ------------------------------------------------------------------
        // Внешность из профиля
        // ------------------------------------------------------------------
        public void ApplyAppearance(PlayerProfile p)
        {
            if (p == null) return;
            matBody.color = ColorFromHex(p.bodyColor, Color.white);
            if (matBody.HasProperty("_BaseColor")) matBody.SetColor("_BaseColor", matBody.color);
            if (matBody.HasProperty("_Color")) matBody.SetColor("_Color", matBody.color);
            matHead.color = ColorFromHex(p.headColor, Color.white);
            if (matHead.HasProperty("_BaseColor")) matHead.SetColor("_BaseColor", matHead.color);
            if (matHead.HasProperty("_Color")) matHead.SetColor("_Color", matHead.color);
            if (matHand != null)
            {
                matHand.color = ColorFromHex(p.handColor, Color.white);
                if (matHand.HasProperty("_BaseColor")) matHand.SetColor("_BaseColor", matHand.color);
                if (matHand.HasProperty("_Color")) matHand.SetColor("_Color", matHand.color);
                if (ArmL != null) ArmL.ApplyHandColor(matHand.color);
                if (ArmR != null) ArmR.ApplyHandColor(matHand.color);
            }
            matFace.color = ColorFromHex(p.faceColor, new Color(0.08f, 0.08f, 0.11f));
            RebuildFace();
            RefreshAccessories(p.equipped);
        }

        public void ApplyHandColorOnly(Color c)
        {
            if (ArmL != null) ArmL.ApplyHandColor(c);
            if (ArmR != null) ArmR.ApplyHandColor(c);
        }

        public static Color ColorFromHex(string hex, Color fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            }
            catch { }
            return fallback;
        }

        // ------------------------------------------------------------------
        // Аксессуары
        // ------------------------------------------------------------------
        public void RefreshAccessories(List<string> equipped)
        {
            ClearAccessories();
            if (equipped == null) return;
            foreach (var id in equipped)
            {
                var def = AccessoryCatalog.Find(id);
                if (def == null) continue;
                Transform anchor = def.slot switch
                {
                    "head" => HeadAnchor,
                    "face" => HeadAnchor,
                    "neck" => NeckAnchor,
                    "back" => BackAnchor,
                    "wings" => BackAnchor,
                    "hand" => ArmL != null ? ArmL.VisualAnchor : (Transform)BackAnchor,
                    "effect" => transform,
                    _ => HeadAnchor
                };
                if (anchor == null) continue;
                var go = AccessoryCatalog.Build(def, anchor);
                if (go != null) attachedAcc.Add(go);
            }
        }

        public void ClearAccessories()
        {
            foreach (var a in attachedAcc) if (a != null) Destroy(a);
            attachedAcc.Clear();
        }

        // ------------------------------------------------------------------
        // Эмоции
        // ------------------------------------------------------------------
        public void PlayEmote(string id)
        {
            if (IsLocal && GrinnerGame.I != null && GrinnerGame.I.IsOnline)
                Net.NetManager.SendEmote(id);
            PlayEmoteVisual(id);
        }

        public void PlayEmoteVisual(string id)
        {
            emoteId = id;
            emoteT = 0;
            switch (id)
            {
                case "wave":
                    if (ArmL != null) ArmL.Wave(1.6f);
                    break;
                case "dance":
                    if (!NetworkDriven) StartCoroutine(DanceRoutine());
                    else StartCoroutine(DanceRoutine());
                    break;
                case "headpop":
                    PopHead(4f);
                    break;
                case "handpop":
                    if (ArmL != null) ArmL.Detach();
                    if (ArmR != null) ArmR.Detach();
                    StartCoroutine(ReattachHandsRoutine(4f));
                    break;
                case "armpopL":
                    TearArm(ArmSide.Left, 6f);
                    break;
                case "armpopR":
                    TearArm(ArmSide.Right, 6f);
                    break;
                case "split":
                    SplitBody(6f);
                    break;
                case "ragdoll":
                    Ragdoll(3.5f);
                    break;
                case "reassemble":
                    ReassembleAll();
                    break;
                case "spin":
                    if (BodyRb != null) BodyRb.Spin();
                    break;
                case "shout":
                    AudioManager.I?.PlayAt(transform.position, "sfx_fall", 0.7f, 1.3f);
                    Util.Shake(GrinnerGame.I != null ? GrinnerGame.I.Cam : null, 0.5f, 0.25f);
                    if (BodyMesh != null) StartCoroutine(SquashPulse(BodyMesh.transform, 0.25f));
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Физические гэги: оторвать руку / разделить тело / собрать обратно
        // ------------------------------------------------------------------
        public void TearArm(ArmSide side, float autoReturn = 6f)
        {
            var arm = side == ArmSide.Left ? ArmL : ArmR;
            if (arm == null || arm.Mode == ArmMode.Detached) return;
            arm.Detach();
            AudioManager.I?.PlayAt(arm.transform.position, "sfx_pop", 0.9f, 0.85f);
            Util.Debris(arm.transform.position, matHand != null ? matHand.color : Color.white, 9, 3.2f);
            Util.Haptic(20f);
            StartCoroutine(ReattachArmRoutine(arm, autoReturn));
        }

        IEnumerator ReattachArmRoutine(PhysicalArm arm, float t)
        {
            yield return new WaitForSeconds(t);
            if (arm != null && arm.Mode == ArmMode.Detached) arm.Reattach();
        }

        /// <summary>Разделяет тело на верх и низ: таз с ногами падает отдельным Rigidbody.</summary>
        public void SplitBody(float autoReturn = 6f)
        {
            if (lowerChunk != null || LowerBodyVisual == null) return;
            lowerChunk = BuildLowerChunk();
            if (lowerChunk == null) return;
            LowerBodyVisual.gameObject.SetActive(false);
            AudioManager.I?.PlayAt(transform.position, "sfx_pop", 1f, 0.72f);
            Util.Debris(transform.position + Vector3.up * 0.18f,
                matBody != null ? matBody.color : Color.white, 14, 4f);
            Util.Haptic(30f);
            if (lowerRestoreRoutine != null) StopCoroutine(lowerRestoreRoutine);
            lowerRestoreRoutine = StartCoroutine(RestoreLowerRoutine(autoReturn));
        }

        GameObject BuildLowerChunk()
        {
            var go = new GameObject("DetachedLowerBody");
            go.transform.SetParent(transform.parent != null ? transform.parent : transform.root, true);
            go.transform.position = LowerBodyVisual.position;
            go.transform.rotation = transform.rotation;
            go.layer = gameObject.layer;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 16f;
            rb.linearDamping = 0.12f;
            rb.angularDamping = 0.45f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.20f;
            col.height = 0.52f;
            col.center = new Vector3(0, 0.16f, 0);
            col.material = new PhysicsMaterial("LowerBodyPhys")
            {
                dynamicFriction = 0.7f,
                staticFriction = 0.7f,
                bounciness = 0.04f
            };

            MakeLegPart(PrimitiveType.Sphere, go.transform, matBody,
                new Vector3(0, 0.18f, 0), new Vector3(0.44f, 0.26f, 0.38f));
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = MakeLegPart(PrimitiveType.Capsule, go.transform, matBody,
                    new Vector3(s * 0.15f, 0.05f, 0), new Vector3(0.15f, 0.13f, 0.15f));
                if (leg != null) leg.transform.localRotation = Quaternion.Euler(0, 0, s * -4f);
            }

            var bodyRb = BodyRb != null ? BodyRb.Rb : null;
            Vector3 v = bodyRb != null ? bodyRb.linearVelocity * 0.65f : Vector3.zero;
            rb.linearVelocity = v + Vector3.up * 1.4f + UnityEngine.Random.insideUnitSphere * 0.8f;
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 5f;
            return go;
        }

        IEnumerator RestoreLowerRoutine(float t)
        {
            yield return new WaitForSeconds(t);
            lowerRestoreRoutine = null;
            ReattachLowerCore();
        }

        void ReattachLower()
        {
            if (lowerRestoreRoutine != null)
            {
                StopCoroutine(lowerRestoreRoutine);
                lowerRestoreRoutine = null;
            }
            ReattachLowerCore();
        }

        void ReattachLowerCore()
        {
            if (lowerChunk != null) { Destroy(lowerChunk); lowerChunk = null; }
            if (LowerBodyVisual != null) LowerBodyVisual.gameObject.SetActive(true);
            AudioManager.I?.PlayAt(transform.position, "sfx_grab", 0.65f, 0.8f);
        }

        /// <summary>Мгновенно собирает все оторванные части обратно.</summary>
        public void ReassembleAll()
        {
            ReattachLower();

            if (headRestoreRoutine != null)
            {
                StopCoroutine(headRestoreRoutine);
                headRestoreRoutine = null;
            }
            if (detachedHead != null) { Destroy(detachedHead); detachedHead = null; }
            if (headVisualGo != null) headVisualGo.SetActive(true);

            if (ArmL != null && ArmL.Mode == ArmMode.Detached) ArmL.Reattach();
            if (ArmR != null && ArmR.Mode == ArmMode.Detached) ArmR.Reattach();

            if (ragdollRoutine != null)
            {
                StopCoroutine(ragdollRoutine);
                ragdollRoutine = null;
            }
            if (BodyRb != null) BodyRb.SetRagdoll(false);

            AudioManager.I?.PlayAt(transform.position, "sfx_pop", 0.55f, 1.2f);
            Util.Haptic(14f);
        }

        /// <summary>Тряпичная физика на время: стабилизация корпуса отключается.</summary>
        public void Ragdoll(float duration)
        {
            if (BodyRb != null)
            {
                BodyRb.SetRagdoll(true);
                if (ragdollRoutine != null) StopCoroutine(ragdollRoutine);
                ragdollRoutine = StartCoroutine(RagdollRoutine(duration));
            }
            else
            {
                StartCoroutine(DanceRoutine());
            }
        }

        IEnumerator RagdollRoutine(float t)
        {
            yield return new WaitForSeconds(t);
            ragdollRoutine = null;
            if (BodyRb != null) BodyRb.SetRagdoll(false);
        }

        IEnumerator ReattachHandsRoutine(float t)
        {
            yield return new WaitForSeconds(t);
            if (ArmL != null) ArmL.Reattach();
            if (ArmR != null) ArmR.Reattach();
        }

        IEnumerator DanceRoutine()
        {
            float t = 0;
            Vector3 baseScale = BodyVisual != null ? BodyVisual.localScale : Vector3.one;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                float s = 1f + 0.12f * Mathf.Sin(t * 14f);
                if (BodyVisual != null)
                {
                    BodyVisual.localScale = new Vector3(baseScale.x * (2 - s), baseScale.y * s, baseScale.z * (2 - s));
                    BodyVisual.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 9f) * 18f, Mathf.Sin(t * 7f) * 6f);
                }
                yield return null;
            }
            if (BodyVisual != null) { BodyVisual.localScale = baseScale; BodyVisual.localRotation = Quaternion.identity; }
        }

        IEnumerator SquashPulse(Transform t, float dur)
        {
            Vector3 s0 = t.localScale;
            float e = 0;
            while (e < dur)
            {
                e += Time.deltaTime;
                float k = 1f - 0.3f * Mathf.Sin(e / dur * Mathf.PI);
                t.localScale = new Vector3(s0.x * (2 - k), s0.y * k, s0.z * (2 - k));
                yield return null;
            }
            t.localScale = s0;
        }

        // ------------------------------------------------------------------
        // Отделяемая голова (забавная физика, работает и в мультиплеере)
        // ------------------------------------------------------------------
        public void PopHead(float duration)
        {
            if (headVisualGo == null || detachedHead != null) return;
            var headPos = HeadAnchor.position;
            var headGo = new GameObject("DetachedHead");
            if (transform.parent != null) headGo.transform.SetParent(transform.parent, true);
            headGo.transform.position = headPos;
            headGo.layer = gameObject.layer;
            var col = headGo.AddComponent<SphereCollider>();
            col.radius = 0.30f;
            var rb = headGo.AddComponent<Rigidbody>();
            rb.mass = 6f;
            rb.linearDamping = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.AddForce(UnityEngine.Random.insideUnitSphere.normalized * 3f + Vector3.up * 4f, ForceMode.Impulse);
            rb.AddTorque(UnityEngine.Random.insideUnitSphere * 6f, ForceMode.Impulse);
            var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mesh.transform.SetParent(headGo.transform, false);
            mesh.transform.localScale = new Vector3(0.64f, 0.58f, 0.60f);
            Destroy(mesh.GetComponent<Collider>());
            mesh.GetComponent<MeshRenderer>().sharedMaterial = matHead;
            headVisualGo.SetActive(false);
            detachedHead = headGo;
            AudioManager.I?.PlayAt(headPos, "sfx_pop", 1f, 0.65f);
            Util.Haptic(24f);
            if (headRestoreRoutine != null) StopCoroutine(headRestoreRoutine);
            headRestoreRoutine = StartCoroutine(RestoreHead(headGo, duration));
        }

        IEnumerator RestoreHead(GameObject detached, float t)
        {
            yield return new WaitForSeconds(t);
            headRestoreRoutine = null;
            if (detached != null) Destroy(detached);
            if (detachedHead == detached) detachedHead = null;
            if (headVisualGo != null) headVisualGo.SetActive(true);
        }

        // ------------------------------------------------------------------
        public Vector3 ShoulderWorld(ArmSide side)
        {
            var s = side == ArmSide.Left ? ShoulderL : ShoulderR;
            return s != null ? s.position : transform.position + Vector3.up * 0.64f;
        }

        void OnDestroy()
        {
            if (lowerChunk != null) Destroy(lowerChunk);
            if (detachedHead != null) Destroy(detachedHead);
            if (ArmL != null && ArmL.gameObject != null) Destroy(ArmL.gameObject);
            if (ArmR != null && ArmR.gameObject != null) Destroy(ArmR.gameObject);
        }
    }
}
