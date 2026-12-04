// ============================================================================
// GRINNERS — контроллер локального игрока: связывает джойстики с руками,
// камеру с разворотом корпуса, кнопки — с лазанием/захватом/прыжком/
// взаимодействием/эмоциями. Отскок от стен (wall jump) — по контакту кистей.
// ============================================================================
using UnityEngine;
using Grinner.World;

namespace Grinner.Character
{
    public class PlayerController : MonoBehaviour
    {
        public GrinnerAvatar Avatar;
        public GrinnerBody Body;
        public ClimbController Climb;

        PhysicalArm ArmL => Avatar != null ? Avatar.ArmL : null;
        PhysicalArm ArmR => Avatar != null ? Avatar.ArmR : null;

        float wallJumpCd;

        public void Init(GrinnerAvatar av)
        {
            Avatar = av;
            Body = av != null ? av.BodyRb : null;
            var climb = av.gameObject.AddComponent<ClimbController>();
            climb.Init(av);
            Climb = climb;
        }

        void Update()
        {
            if (Avatar == null) return;
            var ti = TouchInputManager.I;
            var p = SaveSystem.Profile;

            // --- джойстики → руки (с индивидуальной чувствительностью) ---
            if (ti != null && ArmL != null && ArmR != null)
            {
                float sL = p != null ? p.settings.sensL : 1f;
                float sR = p != null ? p.settings.sensR : 1f;
                ArmL.Input = Vector2.ClampMagnitude(ti.StickL * (0.55f + 0.55f * sL), 1.25f);
                ArmR.Input = Vector2.ClampMagnitude(ti.StickR * (0.55f + 0.55f * sR), 1.25f);
            }

            // --- корпус смотрит туда, куда смотрит камера ---
            var camComp = GrinnerGame.I != null && GrinnerGame.I.Cam != null ? GrinnerGame.I.Cam.GetComponent<PlayerCamera>() : null;
            if (camComp != null) Avatar.FaceYaw = camComp.Yaw;

            // --- подсветка кнопок HUD ---
            if (GrinnerGame.I != null && GrinnerGame.I.Hud != null)
            {
                GrinnerGame.I.Hud.SetGrabActive(ArmL != null && (ArmL.IsAnchored || ArmR != null && ArmR.IsAnchored));
                if (Climb != null) GrinnerGame.I.Hud.SetClimbActive(Climb.Enabled);
            }

            wallJumpCd -= Time.deltaTime;

#if UNITY_EDITOR || UNITY_STANDALONE
            // быстрый тест гэгов на ПК: 1/2 — руки, 3 — голова, 4 — раскол,
            // 5 — тряпка, 0 — собрать всё обратно
            if (Input.GetKeyDown(KeyCode.Alpha1)) TearArm(true);
            if (Input.GetKeyDown(KeyCode.Alpha2)) TearArm(false);
            if (Input.GetKeyDown(KeyCode.Alpha3)) TearHead();
            if (Input.GetKeyDown(KeyCode.Alpha4)) SplitBody();
            if (Input.GetKeyDown(KeyCode.Alpha5)) Ragdoll();
            if (Input.GetKeyDown(KeyCode.Alpha0)) Reassemble();
#endif
        }

        // ------------------------------------------------------------------
        // Кнопки HUD
        // ------------------------------------------------------------------
        public void ClimbToggle()
        {
            if (Climb != null) Climb.SetEnabled(!Climb.Enabled);
        }

        public void GrabToggle()
        {
            var l = ArmL; var r = ArmR;
            if (l != null && l.IsAnchored) { l.Release(); }
            else if (r != null && r.IsAnchored) { r.Release(); }
            else
            {
                if (l != null) l.TryGrab();
                if (r != null) r.TryGrab();
            }
        }

        // ------------------------------------------------------------------
        // Физические гэги (кнопки панели ТЕЛО)
        // ------------------------------------------------------------------
        public void TearArm(bool left)
        {
            if (Avatar != null) Avatar.PlayEmote(left ? "armpopL" : "armpopR");
        }

        public void TearHead()
        {
            if (Avatar != null) Avatar.PlayEmote("headpop");
        }

        public void SplitBody()
        {
            if (Avatar != null) Avatar.PlayEmote("split");
        }

        public void Ragdoll()
        {
            if (Avatar != null) Avatar.PlayEmote("ragdoll");
        }

        public void Reassemble()
        {
            if (Avatar != null) Avatar.PlayEmote("reassemble");
        }

        public void Jump()
        {
            if (Body == null || Body.Rb == null) return;
            if (Body.Grounded)
            {
                Body.Jump(7.2f);
                return;
            }
            // wall jump: кисть касается стены — отталкиваемся от неё
            if (wallJumpCd > 0) return;
            PhysicalArm arm = null;
            if (ArmL != null && ArmL.Touching) arm = ArmL;
            else if (ArmR != null && ArmR.Touching) arm = ArmR;
            if (arm != null)
            {
                Vector3 away = -arm.ContactNormal;
                away.y = 0;
                if (away.sqrMagnitude < 0.01f) away = Vector3.back;
                away.Normalize();
                Body.Rb.linearVelocity = away * 6.8f + Vector3.up * 5.6f;
                wallJumpCd = 0.35f;
                AudioManager.I?.PlayAt(arm.transform.position, "sfx_jump", 0.8f, 1.1f);
                Util.Debris(arm.ContactPoint, new Color(0.75f, 0.75f, 0.78f), 6, 3f);
                Util.Haptic(16f);
                Progression.I?.OnJump();
            }
        }

        public void Interact()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 3.6f, ~(1 << 8), QueryTriggerInteraction.Ignore))
            {
                var inter = hit.collider.GetComponentInParent<Interactable>();
                if (inter != null)
                {
                    inter.Use(ArmL);
                    return;
                }
            }
            AudioManager.I?.Play2D("sfx_error", 0.2f, 1.5f);
        }

        public void PlayEmote(string id)
        {
            if (Avatar != null) Avatar.PlayEmote(id);
        }
    }
}
