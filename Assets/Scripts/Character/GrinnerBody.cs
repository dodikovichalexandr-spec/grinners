// ============================================================================
// GRINNERS — физическое тело персонажа: Rigidbody, стабилизация корпуса,
// приземления (squash + тряска), прыжки, вода, вращение. Управляется
// вместе с физическими руками через PlayerController.
// ============================================================================
using System;
using System.Collections;
using UnityEngine;
using Grinner.World;

namespace Grinner.Character
{
    public class GrinnerBody : MonoBehaviour
    {
        public Rigidbody Rb;
        public GrinnerAvatar Avatar;

        [Header("Стабилизация")]
        public float UprightK = 260f;   // момент возврата «стоится»
        public float UprightD = 90f;    // демпфер
        public float YawK = 240f;       // разворот к взгляду камеры
        public float MaxAngular = 9f;

        public bool Grounded;
        public bool InWater;
        public bool Ragdoll;
        public float LastFallSpeed;
        public event Action<float> OnLand;

        Transform bodyVisual;
        Vector3 visualBaseScale = Vector3.one;
        float lastVy;
        float distanceTickPos;
        bool hasDistPos;

        void Awake()
        {
            Avatar = GetComponent<GrinnerAvatar>();
            Rb = GetComponent<Rigidbody>();
            if (Rb == null) Rb = gameObject.AddComponent<Rigidbody>();
            Rb.mass = 55f;
            Rb.linearDamping = 0.02f;
            Rb.angularDamping = 5f;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.centerOfMass = new Vector3(0, -0.06f, 0);

            bodyVisual = Avatar != null && Avatar.BodyMesh != null ? Avatar.BodyMesh.transform : null;
            if (bodyVisual != null) visualBaseScale = bodyVisual.localScale;
        }

        void FixedUpdate()
        {
            if (Rb == null) return;

            if (!Ragdoll)
            {
                // --- стабилизация: держим корпус «стоющимся» ---
                Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
                Vector3 torque = axis * UprightK - Rb.angularVelocity * UprightD;

                // --- разворот к направлению камеры ---
                if (Avatar != null)
                {
                    float curYaw = transform.eulerAngles.y;
                    float err = Mathf.DeltaAngle(curYaw, Avatar.FaceYaw);
                    torque += Vector3.up * Mathf.Clamp(err, -90, 90) * YawK * 0.02f;
                }
                torque = Vector3.ClampMagnitude(torque, 460f);
                Rb.AddTorque(torque, ForceMode.Force);

                if (Rb.angularVelocity.magnitude > MaxAngular)
                    Rb.angularVelocity = Rb.angularVelocity.normalized * MaxAngular;
            }
            else
            {
                Rb.angularDamping = 0.15f;
            }

            // --- земля / приземления ---
            bool wasGrounded = Grounded;
            Vector3 foot = transform.position + Vector3.down * 0.06f;
            Grounded = Physics.CheckSphere(foot, 0.10f, SelfMask(), QueryTriggerInteraction.Ignore);
            lastVy = Rb.linearVelocity.y;

            if (!wasGrounded && Grounded && lastVy < -4.5f)
            {
                OnLand?.Invoke(-lastVy);
                LandFx(-lastVy);
            }
            if (lastVy < -4.5f && !Grounded)
            {
                // падаем — свист (редко, чтобы не spam)
                if (UnityEngine.Random.value < 0.02f)
                    AudioManager.I?.PlayAt(transform.position, "sfx_fall", 0.35f, 1.1f);
            }

            // --- вода ---
            InWater = false;
            waterCheckT -= Time.fixedDeltaTime;
            if (waterCheckT <= 0)
            {
                waterCheckT = 0.25f;
                waterCache = GetComponentInParent<WaterVolume>() ?? ClosestWater();
            }
            var vol = waterCache;
            if (vol != null)
            {
                InWater = true;
                float buoy = 9.81f * (vol.Buoy - 1f);
                Rb.AddForce(Vector3.up * Rb.mass * buoy, ForceMode.Force);
                Rb.linearVelocity *= Mathf.Max(0.0f, 1f - vol.Drag * Time.fixedDeltaTime);
            }

            // --- дистанция (стата) ---
            if (!hasDistPos) { distanceTickPos = transform.position.x + transform.position.z; hasDistPos = true; }
            float cur = transform.position.x + transform.position.z;
            float delta = Mathf.Abs(cur - distanceTickPos);
            if (delta > 0.5f)
            {
                if (SaveSystem.Profile != null) SaveSystem.Profile.distanceMeters += delta * 0.5f;
                distanceTickPos = cur;
            }
        }

        int selfMask = ~(1 << 8); // исключаем слой игроков (своё тело) из проверки земли
        float waterCheckT;
        WaterVolume waterCache;

        int SelfMask() => selfMask;

        WaterVolume ClosestWater()
        {
            // Collide: триггеры воды должны находиться, даже если игрок ещё
            // не «вцепился» за них физикой
            var hits = Physics.OverlapSphere(transform.position, 0.4f, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                var w = h.GetComponentInParent<WaterVolume>();
                if (w != null) return w;
            }
            return null;
        }

        void LandFx(float impact)
        {
            float k = Mathf.Clamp01((impact - 4.5f) / 10f);
            AudioManager.I?.PlayAt(transform.position, "sfx_thud", 0.3f + k * 0.7f, 0.9f + k * 0.3f);
            Util.Shake(GrinnerGame.I != null ? GrinnerGame.I.Cam : null, 0.2f + k * 0.7f, 0.25f + k * 0.2f);
            Util.Debris(transform.position + Vector3.down * 0.35f, new Color(0.6f, 0.6f, 0.58f), 5 + (int)(k * 6), 2f + k * 3f);
            Util.Haptic(12f + k * 25f);
            if (bodyVisual != null) StartCoroutine(Squash(bodyVisual, 0.22f + k * 0.15f));
            // жёсткое падение иногда отрывает голову — чистая физика, без крови
            if (impact > 10.5f && Avatar != null && UnityEngine.Random.value < 0.4f)
                Avatar.PopHead(4.5f);
        }

        public void SetRagdoll(bool on)
        {
            Ragdoll = on;
            if (Rb != null)
            {
                Rb.angularDamping = on ? 0.15f : 5f;
                if (on)
                {
                    Rb.AddTorque(UnityEngine.Random.insideUnitSphere * 8f, ForceMode.Impulse);
                    Util.Haptic(18f);
                }
            }
        }

        IEnumerator Squash(Transform t, float dur)
        {
            float e = 0;
            while (e < dur)
            {
                e += Time.deltaTime;
                float k = Mathf.Sin(e / dur * Mathf.PI);
                t.localScale = new Vector3(
                    visualBaseScale.x * (1f + k * 0.35f),
                    visualBaseScale.y * (1f - k * 0.42f),
                    visualBaseScale.z * (1f + k * 0.35f));
                yield return null;
            }
            t.localScale = visualBaseScale;
        }

        public void ApplyPush(Vector3 impulse)
        {
            if (Rb == null) return;
            Rb.AddForce(impulse, ForceMode.Impulse);
        }

        public void Jump(float power = 7f)
        {
            if (Rb == null) return;
            Vector3 h = Vector3.ProjectOnPlane(Rb.linearVelocity, Vector3.up);
            Rb.linearVelocity = new Vector3(h.x * 0.9f, power, h.z * 0.9f);
            AudioManager.I?.PlayAt(transform.position, "sfx_jump", 0.6f);
            Progression.I?.OnJump();
            Util.Haptic(10f);
        }

        public void Spin()
        {
            if (Rb == null) return;
            StartCoroutine(SpinRoutine());
        }

        IEnumerator SpinRoutine()
        {
            float t = 0;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                if (Rb != null)
                {
                    Vector3 av = Rb.angularVelocity;
                    av.y = 14f;
                    Rb.angularVelocity = av;
                }
                yield return null;
            }
            if (Rb != null) Rb.angularVelocity = new Vector3(0, 4f, 0);
        }
    }
}
