// ============================================================================
// GRINNERS — СИСТЕМА ЛАЗАНИЯ (включается кнопкой ЛАЗАНИЕ).
// Кисти «магнитятся» к поверхностям в зоне досягаемости (raycast от плеча
// через кисть). Пока хотя бы одна кисть приклеена:
//  • тело не падает (сила удержания),
//  • джойстик вверх — подъём + авто-перехват свободной кисти выше,
//  • скользящие поверхности (стекло, плитка) требуют удержания: кисть
//    медленно съезжает вниз, если сцепление низкое,
//  • потолок: тянет вверх к опоре,
//  • козырёк над головой — подтягивание («перелезание»).
// ============================================================================
using UnityEngine;
using Grinner.World;

namespace Grinner.Character
{
    public class ClimbController : MonoBehaviour
    {
        public GrinnerAvatar Avatar;
        public GrinnerBody Body;
        public bool Enabled { get; private set; }

        float climbStatAcc;
        int climbStatMeters;
        float wallJumpHint;

        public void Init(GrinnerAvatar av)
        {
            Avatar = av;
            Body = av != null ? av.BodyRb : null;
        }

        public void Toggle() => SetEnabled(!Enabled);

        public void SetEnabled(bool on)
        {
            if (Enabled == on) return;
            Enabled = on;
            if (!on)
            {
                if (Avatar.ArmL != null) Avatar.ArmL.ClearClimbAnchor();
                if (Avatar.ArmR != null) Avatar.ArmR.ClearClimbAnchor();
            }
            AudioManager.I?.Play2D("sfx_button", 0.6f, on ? 1.1f : 0.85f);
            if (GrinnerGame.I != null && GrinnerGame.I.Hud != null) GrinnerGame.I.Hud.SetClimbActive(on);
        }

        void FixedUpdate()
        {
            if (!Enabled || Body == null || Body.Rb == null || Avatar == null) return;

            var armL = Avatar.ArmL;
            var armR = Avatar.ArmR;

            AcquireIfNeeded(armL);
            AcquireIfNeeded(armR);

            bool aL = armL != null && armL.Mode == ArmMode.Climb;
            bool aR = armR != null && armR.Mode == ArmMode.Climb;

            // если обе кисти на месте и рядом — отпускаем нижнюю для шага вверх
            if (aL && aR)
            {
                float dy = armL.transform.position.y - armR.transform.position.y;
                if (Mathf.Abs(dy) < 0.24f)
                {
                    if (dy >= 0) armR.ClearClimbAnchor(); else armL.ClearClimbAnchor();
                }
            }

            if (aL || aR) ApplyClimbForces(aL ? armL : null, aR ? armR : null);
        }

        void AcquireIfNeeded(PhysicalArm arm)
        {
            if (arm == null || arm.Mode != ArmMode.Free) return;
            Vector3 shoulder = Avatar.ShoulderWorld(arm.Side);
            Vector3 hand = arm.transform.position;
            Vector3 dir = hand - shoulder;
            float dist = dir.magnitude;
            if (dist < 0.06f) return;
            dir /= dist;
            const int climbMask = ~(1 << 8); // не «цепляемся» за собственное тело/кисти
            if (!Physics.Raycast(shoulder, dir, out var hit, dist + 0.6f, climbMask, QueryTriggerInteraction.Ignore)) return;
            var surf = hit.collider.GetComponentInParent<ClimbableSurface>();
            if (surf == null) return;
            if ((hit.point - hand).magnitude > 0.62f) return;
            arm.SetClimbAnchor(hit.point + hit.normal * 0.05f, hit.normal);
            AudioManager.I?.PlayAt(hand, "sfx_grab", 0.3f, 1.25f);
        }

        void ApplyClimbForces(PhysicalArm armA, PhysicalArm armB)
        {
            var rb = Body.Rb;
            Vector3 n = Vector3.zero;
            int cnt = 0;
            float gripSum = 0;
            Vector3 anchorAvg = Vector3.zero;

            foreach (var arm in new[] { armA, armB })
            {
                if (arm == null) continue;
                n += arm.ClimbNormal;
                anchorAvg += arm.ClimbAnchorPos;
                cnt++;
                var surf = SurfaceAt(arm.ClimbAnchorPos);
                gripSum += surf != null ? surf.Grip : 1f;
            }
            if (cnt == 0) return;
            n /= cnt;
            anchorAvg /= cnt;
            if (n.sqrMagnitude < 0.01f) n = Vector3.back;
            n.Normalize();
            float grip = gripSum / cnt;

            // скольжение: кисть съезжает вниз, если поверхность скользкая
            if (grip < 0.98f)
            {
                float slip = (1f - grip) * 0.30f * Time.fixedDeltaTime;
                foreach (var arm in new[] { armA, armB })
                {
                    if (arm == null) continue;
                    var p = arm.ClimbAnchorPos - Vector3.up * slip;
                    arm.SetClimbAnchor(p, arm.ClimbNormal);
                }
            }

            // удержание от падения
            if (rb.linearVelocity.y < 0.5f)
                rb.AddForce(Vector3.up * rb.mass * 9.81f * (0.85f + 0.15f * grip), ForceMode.Force);

            // прижатие к поверхности
            rb.AddForce(-n * rb.mass * 3.2f * grip, ForceMode.Force);

            // подъём по стикам
            float climbInput = 0f;
            if (Avatar.ArmL != null) climbInput = Mathf.Max(climbInput, Avatar.ArmL.Input.y);
            if (Avatar.ArmR != null) climbInput = Mathf.Max(climbInput, Avatar.ArmR.Input.y);

            if (climbInput > 0.25f)
            {
                Vector3 pull = (anchorAvg - rb.position);
                pull = pull.sqrMagnitude > 0.01f ? pull.normalized : Vector3.up;
                Vector3 dir = (pull * 0.45f + Vector3.up * 0.75f - n * 0.15f).normalized;
                rb.AddForce(dir * rb.mass * 30f * grip * climbInput, ForceMode.Force);
                if (rb.linearVelocity.y > 2.8f)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 2.8f, rb.linearVelocity.z);

                // статистика подъёма
                climbStatAcc += Mathf.Max(0, rb.linearVelocity.y) * Time.fixedDeltaTime;
                if (climbStatAcc > 2f)
                {
                    int m = (int)(climbStatAcc / 2f);
                    climbStatAcc -= m * 2f;
                    climbStatMeters += m;
                    Progression.I?.OnClimb(m * 1f);
                }

                // шаг свободной кисти вверх
                TryStep(armA, armB);
            }

            // козырёк над головой — подтягивание
            if (anchorAvg.y > transform.position.y + 0.95f)
            {
                rb.AddForce((Vector3.up * 34f - n * 16f) * rb.mass * 0.5f * grip, ForceMode.Force);
                if (rb.linearVelocity.y > 3.4f)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, 3.4f, rb.linearVelocity.z);
            }
        }

        void TryStep(PhysicalArm armA, PhysicalArm armB)
        {
            // ищем кисть, которая уже приклеена, и шаг второй вверх
            PhysicalArm anchored = armA != null && armA.Mode == ArmMode.Climb ? armA :
                                    (armB != null && armB.Mode == ArmMode.Climb ? armB : null);
            PhysicalArm free = anchored == armA ? armB : armA;
            if (anchored == null || free == null || free.Mode != ArmMode.Free) return;

            Vector3 want = anchored.ClimbAnchorPos + Vector3.up * 0.55f + anchored.ClimbNormal * 0.10f;
            Vector3 from = transform.position + Vector3.up * 0.6f;
            Vector3 dir = want - from;
            if (dir.sqrMagnitude < 0.01f) return;
            if (!Physics.Raycast(from, dir.normalized, out var hit, dir.magnitude + 0.45f, ~(1 << 8), QueryTriggerInteraction.Ignore)) return;
            var surf = hit.collider.GetComponentInParent<ClimbableSurface>();
            if (surf == null) return;
            free.SetClimbAnchor(hit.point + hit.normal * 0.05f, hit.normal);
            AudioManager.I?.PlayAt(free.transform.position, "sfx_grab", 0.22f, 1.35f);
        }

        static ClimbableSurface SurfaceAt(Vector3 p)
        {
            var hits = Physics.OverlapSphere(p, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var s = h.GetComponentInParent<ClimbableSurface>();
                if (s != null) return s;
            }
            return null;
        }
    }
}
