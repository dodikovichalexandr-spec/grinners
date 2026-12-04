// ============================================================================
// GRINNERS — камера: режим обзора игрока (орбита + свайпы + коллизии + FOV)
// и режим меню (статичный план на персонажа).
// ============================================================================
using UnityEngine;

namespace Grinner
{
    public class PlayerCamera : MonoBehaviour
    {
        public Transform Target;
        public float Yaw = 0f;
        public float Pitch = 12f;
        public float Distance = 3.6f;
        public float HeightOffset = 0.9f;

        bool menuMode = true;
        float menuYaw = 0f;
        Vector3 smoothPos;
        bool hasSmooth;

        void LateUpdate()
        {
            var ti = TouchInputManager.I;
            float dt = Time.unscaledDeltaTime;

            if (menuMode || Target == null)
            {
                // режим меню: лёгкое покачивание вокруг точки interest
                menuYaw += dt * 6f;
                var center = Target != null ? Target.position + Vector3.up * 0.75f : new Vector3(0, 0.95f, 0);
                float r = 3.5f;
                Vector3 menuWant = center + new Vector3(Mathf.Sin(menuYaw * 0.15f) * 0.5f, 0.35f, -r);
                transform.position = Vector3.Lerp(transform.position, menuWant, 1f - Mathf.Exp(-3f * dt));
                Vector3 look = center + Vector3.up * 0.1f;
                Vector3 menuDir = look - transform.position;
                if (menuDir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(menuDir), 1f - Mathf.Exp(-4f * dt));
                return;
            }

            // --- обзор от свайпов ---
            if (ti != null && ti.LookDelta.sqrMagnitude > 0.001f)
            {
                var s = GrinnerGame.Profile != null ? GrinnerGame.Profile.settings : null;
                float sens = (s != null ? s.camSens : 1f) * 0.14f;
                bool inv = s != null && s.camInvert;
                Yaw += ti.LookDelta.x * sens;
                Pitch += (inv ? -ti.LookDelta.y : ti.LookDelta.y) * sens;
                Pitch = Mathf.Clamp(Pitch, -55f, 78f);
                ti.LookDelta = Vector2.zero;
            }

            // --- позиция с орбитой ---
            Vector3 focus = Target.position + Vector3.up * HeightOffset;
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 want = focus + rot * (Vector3.forward * -Distance);

            // защита от прохода сквозь геометрию
            Vector3 from = focus;
            Vector3 dir = want - from;
            float maxDist = dir.magnitude;
            if (maxDist > 0.05f && Physics.SphereCast(from, 0.22f, dir.normalized, out var hit, maxDist, ~0, QueryTriggerInteraction.Ignore))
                want = from + dir.normalized * Mathf.Max(0.4f, hit.distance - 0.25f);

            if (!hasSmooth) { smoothPos = want; hasSmooth = true; }
            float k = 1f - Mathf.Exp(-14f * dt);
            smoothPos = Vector3.Lerp(smoothPos, want, k);
            transform.position = smoothPos;
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-16f * dt));

            // FOV-кик от скорости
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                var body = Target.GetComponent<Grinner.Character.GrinnerBody>();
                float spd = body != null && body.Rb != null ? body.Rb.linearVelocity.magnitude : 0f;
                float wantFov = 60f + Mathf.Clamp(spd - 6f, 0f, 14f) * 1.1f;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, wantFov, 1f - Mathf.Exp(-5f * dt));
            }
        }

        public void SetMenuMode(bool menu)
        {
            menuMode = menu;
            hasSmooth = false;
        }
    }
}
