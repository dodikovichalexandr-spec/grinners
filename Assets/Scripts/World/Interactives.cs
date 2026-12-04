// ============================================================================
// GRINNERS — интерактивные объекты и поверхности мира:
// лазаемые поверхности, точки хвата, вода, батуты, кнопки, двери, лифты/
// платформы (перевозят игрока), ломающиеся панели,[prop]ы, бананы,
// телепорты, нокклип-зоны (секретные проходы), чекпойнты, механики.
// ============================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Grinner.Character;

namespace Grinner.World
{
    // ---------------- поверхности ----------------
    public class ClimbableSurface : MonoBehaviour
    {
        public float Grip = 1f;       // 0..1 (скользкие: стекло/плитка)
        public string MatName = "";
    }

    public class GrabPoint : MonoBehaviour { }

    public class WaterVolume : MonoBehaviour
    {
        public float Buoy = 1.55f;    // во сколько раз архимедова сила больше гравитации
        public float Drag = 2.4f;
    }

    public class BouncySurface : MonoBehaviour
    {
        public float Power = 1.45f;
        public float MinBounce = 8.5f;

        void OnCollisionStay(Collision c)
        {
            var body = c.collider.GetComponentInParent<GrinnerBody>();
            if (body == null || body.Rb == null) return;
            float vy = body.Rb.linearVelocity.y;
            if (vy < 1f)
            {
                float bounce = Mathf.Max(MinBounce, Mathf.Abs(Mathf.Min(vy, 0f)) * Power);
                body.Rb.linearVelocity = new Vector3(body.Rb.linearVelocity.x * 1.02f, bounce, body.Rb.linearVelocity.z * 1.02f);
                AudioManager.I?.PlayAt(body.transform.position, "sfx_jump", 0.8f, 0.7f);
                Util.Haptic(18f);
            }
        }
    }

    // ---------------- интерактивы ----------------
    public class Interactable : MonoBehaviour
    {
        public string Hint = "";
        public virtual void Use(PhysicalArm hand) { }
    }

    public class PressureButton : Interactable
    {
        public Action<bool> OnChanged;
        public bool Pressed;
        public float HoldTime = 0f;   // если > 0 — кратковременное нажатие
        Transform plate;
        MeshRenderer plateRend;
        Color baseColor;
        HashSet<int> activeContacts = new HashSet<int>();

        void Awake()
        {
            plate = transform.Find("Plate");
            if (plate == null) plate = transform;
            plateRend = plate.GetComponent<MeshRenderer>();
            if (plateRend != null) baseColor = plateRend.sharedMaterial.color;
        }

        void OnCollisionEnter(Collision c) => Touch(c, true);
        void OnCollisionExit(Collision c) => Touch(c, false);

        void Touch(Collision c, bool down)
        {
            bool hand = c.collider.GetComponentInParent<PhysicalArm>() != null;
            bool body = c.collider.GetComponentInParent<GrinnerBody>() != null;
            if (!hand && !body) return;
            int id = c.collider.GetInstanceID();
            if (down) activeContacts.Add(id); else activeContacts.Remove(id);
            SetPressed(activeContacts.Count > 0);
        }

        void SetPressed(bool v)
        {
            if (Pressed == v) return;
            Pressed = v;
            if (plate != null) plate.localPosition -= Vector3.up * (v ? 0.035f : -0.035f);
            if (plateRend != null) plateRend.sharedMaterial = Util.GetMat(
                "btn" + (v ? "_on" : "_off"), v ? new Color(0.3f, 0.9f, 0.4f) : baseColor,
                null, null, v ? new Color(0.2f, 0.8f, 0.3f) : (Color?)null, 0f, 0.5f);
            AudioManager.I?.PlayAt(transform.position, "sfx_button", 0.8f);
            OnChanged?.Invoke(v);
        }

        public override void Use(PhysicalArm hand)
        {
            SetPressed(true);
            StartCoroutine(AutoRelease());
        }

        IEnumerator AutoRelease()
        {
            yield return new WaitForSeconds(HoldTime > 0 ? HoldTime : 0.7f);
            SetPressed(false);
        }
    }

    public class Door : Interactable
    {
        public bool IsOpen;
        public float Travel = 2.8f;
        public bool Vertical = true;
        public float Speed = 1.6f;
        Rigidbody rb;
        Vector3 closedPos, openPos;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            closedPos = transform.position;
            openPos = closedPos + (Vertical ? Vector3.up : transform.right) * Travel;
        }

        public void SetOpen(bool open, bool silent = false)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            StopCoroutine(nameof(DoorRoutine));
            StartCoroutine(DoorRoutine(open ? openPos : closedPos));
            if (!silent) AudioManager.I?.PlayAt(transform.position, "sfx_door", 0.8f);
        }

        IEnumerator DoorRoutine(Vector3 to)
        {
            while (Vector3.Distance(transform.position, to) > 0.02f)
            {
                transform.position = Vector3.MoveTowards(transform.position, to, Speed * Time.deltaTime * 2f);
                yield return null;
            }
            transform.position = to;
        }

        public override void Use(PhysicalArm hand) => SetOpen(!IsOpen);
    }

    public class MovingPlatform : MonoBehaviour
    {
        public List<Vector3> Points = new List<Vector3>();
        public float Speed = 1.6f;
        public float Wait = 0.4f;
        Rigidbody rb;
        int idx;
        float waitT;
        Vector3 lastPos;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            lastPos = transform.position;
            if (Points.Count == 0) Points.Add(transform.position + Vector3.up * 3f);
        }

        void FixedUpdate()
        {
            if (Points.Count == 0) return;
            if (waitT > 0) { waitT -= Time.fixedDeltaTime; lastPos = transform.position; return; }
            Vector3 target = Points[idx];
            transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.fixedDeltaTime);
            if (Vector3.Distance(transform.position, target) < 0.02f)
            {
                idx = (idx + 1) % Points.Count;
                waitT = Wait;
            }
            Vector3 delta = transform.position - lastPos;
            lastPos = transform.position;
            if (delta.sqrMagnitude < 1e-9f) return;

            // перевозим игроков, стоящих на платформе
            var riders = Physics.OverlapBox(transform.position + Vector3.up * 0.45f,
                transform.lossyScale * 0.5f + new Vector3(0.25f, 0.55f, 0.25f),
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            foreach (var r in riders)
            {
                var body = r.GetComponentInParent<GrinnerBody>();
                if (body == null || body.Rb == null) continue;
                body.Rb.MovePosition(body.Rb.position + delta);
                body.Rb.linearVelocity = new Vector3(delta.x / Time.fixedDeltaTime, body.Rb.linearVelocity.y, delta.z / Time.fixedDeltaTime);
            }
        }
    }

    public class BreakablePanel : MonoBehaviour
    {
        public float TriggerSpeed = 4.5f;
        public Color DebrisColor = new Color(0.6f, 0.6f, 0.62f);

        void OnCollisionEnter(Collision c)
        {
            float rel = c.relativeVelocity.magnitude;
            bool hand = c.collider.GetComponentInParent<PhysicalArm>() != null;
            if (rel > TriggerSpeed || (hand && rel > TriggerSpeed * 0.55f)) Shatter();
        }

        void Shatter()
        {
            AudioManager.I?.PlayAt(transform.position, "sfx_thud", 0.9f);
            Util.Debris(transform.position, DebrisColor, 10, 5f);
            Destroy(gameObject);
        }
    }

    public class BananaPickup : MonoBehaviour
    {
        public static event Action OnCollected;
        public float RespawnTime = 25f;

        void OnTriggerEnter(Collider other)
        {
            var av = other.GetComponentInParent<GrinnerAvatar>();
            if (av == null || !av.IsLocal) return;
            Collect();
        }

        void Collect()
        {
            Progression.I?.AddBananas(1);
            AudioManager.I?.PlayAt(transform.position, "sfx_pickup", 0.7f);
            Util.Debris(transform.position, new Color(0.95f, 0.82f, 0.25f), 6, 3f);
            OnCollected?.Invoke();
            gameObject.SetActive(false);
            StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(RespawnTime);
            gameObject.SetActive(true);
        }

        void Update()
        {
            if (enabled) transform.Rotate(0, 90f * Time.deltaTime, 0);
        }
    }

    public class TeleportPad : MonoBehaviour
    {
        public Vector3 Dest;
        public string DestLabel = "";

        void OnTriggerEnter(Collider other)
        {
            var body = other.GetComponentInParent<GrinnerBody>();
            if (body == null) return;
            body.Rb.linearVelocity = Vector3.zero;
            body.transform.position = Dest;
            AudioManager.I?.PlayAt(Dest, "sfx_whoosh", 0.8f);
            Util.Shake(GrinnerGame.I != null ? GrinnerGame.I.Cam : null, 0.3f, 0.2f);
        }
    }

    /// <summary>Секретный «нокклип» — провал сквозь реальность в тайную зону.</summary>
    public class NoClipZone : MonoBehaviour
    {
        public Vector3 Dest;
        public string ToastText = "Ты провалился сквозь реальность...";

        void OnTriggerEnter(Collider other)
        {
            var av = other.GetComponentInParent<GrinnerAvatar>();
            if (av == null || !av.IsLocal) return;
            var body = av.BodyRb;
            if (body != null && body.Rb != null)
            {
                body.Rb.linearVelocity = Vector3.zero;
                av.transform.position = Dest;
            }
            AudioManager.I?.PlayAt(Dest, "sfx_whoosh", 1f, 0.7f);
            Progression.I?.Toast(ToastText);
        }
    }

    public class CheckpointRing : MonoBehaviour
    {
        public int Index;

        void OnTriggerEnter(Collider other)
        {
            var av = other.GetComponentInParent<GrinnerAvatar>();
            if (av == null || !av.IsLocal) return;
            ModeManager.Modes.I?.HandleCheckpoint(av.transform.root, Index);
        }
    }

    public class Grabbable : MonoBehaviour
    {
        public Rigidbody Rb;
    }

    /// <summary>Зона пониженной гравитации (космостанция, сна).</summary>
    public class LowGravity : MonoBehaviour
    {
        public float Factor = 0.25f;   // доля обычной гравитации
        readonly List<GrinnerBody> inside = new List<GrinnerBody>();

        void OnTriggerEnter(Collider other)
        {
            var b = other.GetComponentInParent<GrinnerBody>();
            if (b != null && !inside.Contains(b)) inside.Add(b);
        }

        void OnTriggerExit(Collider other)
        {
            var b = other.GetComponentInParent<GrinnerBody>();
            if (b != null) inside.Remove(b);
        }

        void FixedUpdate()
        {
            foreach (var b in inside)
            {
                if (b == null || b.Rb == null) { inside.Remove(b); continue; }
                // компенсация (1 - Factor) гравитации
                b.Rb.AddForce(Vector3.up * b.Rb.mass * 9.81f * (1f - Factor), ForceMode.Force);
            }
        }
    }

    /// <summary>Пустота: провал в космос → респавн на точку старта.</summary>
    public class VoidZone : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var av = other.GetComponentInParent<GrinnerAvatar>();
            if (av == null || !av.IsLocal) return;
            var body = av.BodyRb;
            AudioManager.I?.PlayAt(transform.position, "sfx_whoosh", 1f, 0.6f);
            if (body != null && body.Rb != null)
            {
                var map = World.MapDatabase.Find(GrinnerGame.I != null && GrinnerGame.I.Loader != null &&
                    GrinnerGame.I.Loader.Current != null ? GrinnerGame.I.Loader.Current.id : "");
                Vector3 sp = map != null ? map.spawnPoint : new Vector3(0, 3, 0);
                body.Rb.linearVelocity = Vector3.zero;
                av.transform.position = sp;
            }
            Progression.I?.Toast("Ты улетел в пустоту...");
        }
    }

    /// <summary>Платформа, вращающаяся вокруг своей оси Y.</summary>
    public class RotatingPlatform : MonoBehaviour
    {
        public float Speed = 12f;   // градусов/сек

        void Update() { transform.Rotate(0, Speed * Time.deltaTime, 0); }
    }

    public class Lever : Interactable
    {
        public Action<bool> OnToggled;
        public bool State;
        Transform handle;

        void Awake() { handle = transform.Find("Handle"); }

        public override void Use(PhysicalArm hand)
        {
            State = !State;
            if (handle != null) handle.localRotation = Quaternion.Euler(0, 0, State ? 45 : -45);
            AudioManager.I?.PlayAt(transform.position, "sfx_button", 0.9f, State ? 1.2f : 0.9f);
            OnToggled?.Invoke(State);
        }
    }

    // ---------------- фабрика физ-предметов ----------------
    public static class PropFactory
    {
        public static GameObject SpawnBall(Transform parent, Vector3 pos, Color c, float mass = 3f, float radius = 0.3f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.GetComponent<MeshRenderer>().sharedMaterial = Util.GetMat("prop_ball" + c.GetHashCode(), c, null, null, null, 0f, 0.4f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.linearDamping = 0.1f;
            rb.angularDamping = 0.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var g = go.AddComponent<Grabbable>();
            g.Rb = rb;
            return go;
        }

        public static GameObject SpawnCrate(Transform parent, Vector3 pos, Vector3 size, float mass = 8f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = MapKit.Mat("tex_wood", new Color(0.75f, 0.68f, 0.55f), 1f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var g = go.AddComponent<Grabbable>();
            g.Rb = rb;
            return go;
        }

        public static GameObject SpawnBarrel(Transform parent, Vector3 pos, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.7f, 1f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = MapKit.Mat("tex_metal", c, 1f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 10f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var g = go.AddComponent<Grabbable>();
            g.Rb = rb;
            return go;
        }

        /// <summary>Качели-доска на шарнире.</summary>
        public static GameObject SpawnSeesaw(Transform parent, Vector3 pos)
        {
            var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseGo.transform.SetParent(parent, false);
            baseGo.transform.position = pos + Vector3.up * 0.25f;
            baseGo.transform.localScale = new Vector3(0.3f, 0.25f, 0.3f);
            baseGo.GetComponent<MeshRenderer>().sharedMaterial = MapKit.Mat("tex_concrete", new Color(0.6f, 0.6f, 0.62f), 1f);

            var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.transform.SetParent(parent, false);
            plank.transform.position = pos + Vector3.up * 0.55f;
            plank.transform.localScale = new Vector3(3.4f, 0.12f, 0.5f);
            plank.GetComponent<MeshRenderer>().sharedMaterial = MapKit.Mat("tex_wood", new Color(0.8f, 0.7f, 0.55f), 1f);
            var rb = plank.AddComponent<Rigidbody>();
            rb.mass = 12f;
            rb.angularDamping = 1.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var anchorGo = new GameObject("SeesawAnchor");
            anchorGo.transform.SetParent(parent, false);
            anchorGo.transform.position = pos + Vector3.up * 0.55f;
            var anchorRb = anchorGo.AddComponent<Rigidbody>();
            anchorRb.isKinematic = true;

            var hinge = plank.AddComponent<HingeJoint>();
            hinge.connectedBody = anchorRb;
            hinge.anchor = plank.transform.InverseTransformPoint(anchorGo.transform.position);
            hinge.connectedAnchor = Vector3.zero;
            hinge.autoConfigureConnectedAnchor = false;
            var axis = anchorGo.transform.InverseTransformDirection(Vector3.forward);
            hinge.axis = axis;

            var g = plank.AddComponent<Grabbable>();
            g.Rb = rb;
            return plank;
        }
    }
}
