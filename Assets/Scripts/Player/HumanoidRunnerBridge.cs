using UnityEngine;
using SigiriyaRun.Core;

namespace SigiriyaRun.Player
{
    [DisallowMultipleComponent]
    public class HumanoidRunnerBridge : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform tiltRoot;
        [SerializeField] private ParticleSystem footstepDust;

        [Header("Feel & Banking")]
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private float maxBankAngle = 14f;
        [SerializeField] private float bankLerpSpeed = 12f;
        [SerializeField] private float runningDustRate = 18f;
        [SerializeField] private float slidingDustRate = 32f;

        private static readonly int HashIsRunning = Animator.StringToHash("IsRunning");
        private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashIsSliding = Animator.StringToHash("IsSliding");
        private static readonly int HashIsDead = Animator.StringToHash("IsDead");
        private static readonly int HashRunSpeed = Animator.StringToHash("RunSpeed");

        // Procedural biomechanical fallback for Humanoid rigs (e.g. Mixamo Erika Archer) when no animation clips are installed yet
        private struct BoneRest
        {
            public Transform bone;
            public Quaternion restWorldRot;
            public Quaternion restLocalRot;
            public Vector3 restLocalPos;
            public bool valid;
        }

        private bool _useProceduralBones;
        private Quaternion _rootRestWorldRot;
        private BoneRest _hips, _spine, _chest, _head;
        private BoneRest _lUpperArm, _lLowerArm, _rUpperArm, _rLowerArm;
        private BoneRest _lUpperLeg, _lLowerLeg, _rUpperLeg, _rLowerLeg;
        private float _stridePhase;

        private void Awake()
        {
            if (playerController == null)
                playerController = GetComponentInParent<PlayerController>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (tiltRoot == null)
                tiltRoot = transform;

            if (animator != null)
            {
                animator.applyRootMotion = false;
                bool hasClips = animator.runtimeAnimatorController != null &&
                                animator.runtimeAnimatorController.animationClips != null &&
                                animator.runtimeAnimatorController.animationClips.Length > 0;

                if (!hasClips && animator.isHuman)
                {
                    InitProceduralBones();
                }
            }
        }

        private void InitProceduralBones()
        {
            Transform refRoot = playerController != null ? playerController.transform : transform;
            _rootRestWorldRot = refRoot.rotation;

            _hips = CaptureBone(HumanBodyBones.Hips);
            _spine = CaptureBone(HumanBodyBones.Spine);
            _chest = CaptureBone(HumanBodyBones.Chest);
            _head = CaptureBone(HumanBodyBones.Head);

            _lUpperArm = CaptureBone(HumanBodyBones.LeftUpperArm);
            _lLowerArm = CaptureBone(HumanBodyBones.LeftLowerArm);
            _rUpperArm = CaptureBone(HumanBodyBones.RightUpperArm);
            _rLowerArm = CaptureBone(HumanBodyBones.RightLowerArm);

            _lUpperLeg = CaptureBone(HumanBodyBones.LeftUpperLeg);
            _lLowerLeg = CaptureBone(HumanBodyBones.LeftLowerLeg);
            _rUpperLeg = CaptureBone(HumanBodyBones.RightUpperLeg);
            _rLowerLeg = CaptureBone(HumanBodyBones.RightLowerLeg);

            _useProceduralBones = _hips.valid && _lUpperArm.valid && _rUpperArm.valid && _lUpperLeg.valid && _rUpperLeg.valid;
            if (_useProceduralBones)
            {
                // Disable empty AnimatorController so it never fights our procedural biomechanical poses
                animator.enabled = false;
            }
        }

        private BoneRest CaptureBone(HumanBodyBones humanBone)
        {
            Transform t = animator != null ? animator.GetBoneTransform(humanBone) : null;
            if (t == null) return default;
            return new BoneRest
            {
                bone = t,
                restWorldRot = t.rotation,
                restLocalRot = t.localRotation,
                restLocalPos = t.localPosition,
                valid = true
            };
        }

        private void Update()
        {
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready;
            bool isDead = state == GameState.GameOver || (playerController != null && playerController.IsDead);
            bool isPlaying = state == GameState.Playing && !isDead;
            bool isGrounded = playerController == null || playerController.IsGrounded;
            bool isSliding = playerController != null && playerController.IsSliding;

            float speedMultiplier = 1f;
            if (GameManager.Instance != null && GameManager.Instance.StartSpeed > 0.1f)
            {
                speedMultiplier = Mathf.Clamp(GameManager.Instance.CurrentRunSpeed / GameManager.Instance.StartSpeed, 0.85f, 1.85f);
            }

            if (!_useProceduralBones && animator != null && animator.enabled)
            {
                animator.SetBool(HashIsRunning, isPlaying);
                animator.SetBool(HashIsGrounded, isGrounded);
                animator.SetBool(HashIsSliding, isPlaying && isSliding);
                animator.SetBool(HashIsDead, isDead);
                animator.SetFloat(HashRunSpeed, isPlaying ? speedMultiplier : 1f);
            }

            // Subtle lateral banking into lane switches
            if (tiltRoot != null && playerController != null)
            {
                float targetBank = 0f;
                if (isPlaying)
                {
                    float targetX = playerController.CurrentLane * laneWidth;
                    float dx = Mathf.Clamp((targetX - playerController.transform.position.x) / Mathf.Max(0.1f, laneWidth), -1f, 1f);
                    targetBank = -dx * maxBankAngle;
                }

                Quaternion desiredRot = Quaternion.Euler(0f, 0f, targetBank);
                tiltRoot.localRotation = Quaternion.Lerp(tiltRoot.localRotation, desiredRot, bankLerpSpeed * Time.deltaTime);
            }

            // Drive footstep & slide dust trail
            if (footstepDust != null)
            {
                float targetRate = 0f;
                if (isPlaying)
                {
                    if (isSliding) targetRate = slidingDustRate;
                    else if (isGrounded) targetRate = runningDustRate;
                }
                var emission = footstepDust.emission;
                emission.rateOverTime = targetRate;
            }
        }

        private void LateUpdate()
        {
            if (!_useProceduralBones)
                return;

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready;
            if (state == GameState.Paused)
                return;

            bool isDead = state == GameState.GameOver || (playerController != null && playerController.IsDead);
            bool isPlaying = state == GameState.Playing && !isDead;
            bool isGrounded = playerController == null || playerController.IsGrounded;
            bool isSliding = playerController != null && playerController.IsSliding;
            float dt = isDead ? Time.unscaledDeltaTime : Time.deltaTime;

            float speedFactor = 1f;
            if (GameManager.Instance != null && GameManager.Instance.StartSpeed > 0.1f)
            {
                speedFactor = Mathf.Clamp(GameManager.Instance.CurrentRunSpeed / GameManager.Instance.StartSpeed, 0.9f, 1.85f);
            }

            if (isDead)
            {
                ApplyCrashPose(dt);
            }
            else if (!isPlaying)
            {
                ApplyIdlePose(dt);
            }
            else if (isSliding)
            {
                ApplySlidePose(dt);
            }
            else if (!isGrounded)
            {
                ApplyJumpPose(dt);
            }
            else
            {
                ApplySprintPose(dt, speedFactor);
            }
        }

        private void ApplyIdlePose(float dt)
        {
            float breathe = Mathf.Sin(Time.time * 2.2f);
            float look = Mathf.Sin(Time.time * 0.85f) * 8f;

            SetHipsOffset(new Vector3(0f, breathe * 0.01f, 0f), 8f * dt);
            ApplyDelta(_hips, Quaternion.identity, 8f * dt);
            ApplyDelta(_spine, Quaternion.Euler(2f + breathe * 1.5f, 0f, 0f), 8f * dt);
            ApplyDelta(_chest, Quaternion.Euler(breathe * 1.2f, 0f, 0f), 8f * dt);
            ApplyDelta(_head, Quaternion.Euler(-2f - breathe * 1.2f, look, 0f), 6f * dt);

            // Natural relaxed arms down from T-pose (left arms drop +Z, right arms drop -Z in Unity character space)
            ApplyDelta(_lUpperArm, Quaternion.Euler(6f, 0f, 68f + breathe * 1.5f), 8f * dt);
            ApplyDelta(_lLowerArm, Quaternion.Euler(-14f, 0f, 0f), 8f * dt);
            ApplyDelta(_rUpperArm, Quaternion.Euler(6f, 0f, -68f - breathe * 1.5f), 8f * dt);
            ApplyDelta(_rLowerArm, Quaternion.Euler(-14f, 0f, 0f), 8f * dt);

            ApplyDelta(_lUpperLeg, Quaternion.Euler(-3f, 0f, 2f), 8f * dt);
            ApplyDelta(_lLowerLeg, Quaternion.Euler(5f, 0f, 0f), 8f * dt);
            ApplyDelta(_rUpperLeg, Quaternion.Euler(3f, 0f, -2f), 8f * dt);
            ApplyDelta(_rLowerLeg, Quaternion.Euler(5f, 0f, 0f), 8f * dt);
        }

        private void ApplySprintPose(float dt, float speedFactor)
        {
            _stridePhase += dt * 11.2f * Mathf.Lerp(1f, 1.42f, Mathf.Clamp01((speedFactor - 1f) * 0.8f));
            float sin = Mathf.Sin(_stridePhase);
            float cos = Mathf.Cos(_stridePhase);
            float bounce = Mathf.Abs(sin) * 0.055f;

            SetHipsOffset(new Vector3(0f, bounce, 0f), 20f * dt);
            ApplyDelta(_hips, Quaternion.Euler(10f, sin * 9f, 0f), 16f * dt);
            ApplyDelta(_spine, Quaternion.Euler(8f, -sin * 8f, 0f), 16f * dt);
            ApplyDelta(_chest, Quaternion.Euler(6f, -sin * 10f, 0f), 16f * dt);
            ApplyDelta(_head, Quaternion.Euler(-18f, sin * 6f, 0f), 14f * dt);

            // Legs: thigh swings forward (-X) and back (+X); knee bends backward (+X) on recovery
            float lKnee = Mathf.Max(8f, -cos * 68f + 22f);
            float rKnee = Mathf.Max(8f, cos * 68f + 22f);
            ApplyDelta(_lUpperLeg, Quaternion.Euler(-sin * 50f - 8f, 0f, 0f), 22f * dt);
            ApplyDelta(_lLowerLeg, Quaternion.Euler(lKnee, 0f, 0f), 22f * dt);
            ApplyDelta(_rUpperLeg, Quaternion.Euler(sin * 50f - 8f, 0f, 0f), 22f * dt);
            ApplyDelta(_rLowerLeg, Quaternion.Euler(rKnee, 0f, 0f), 22f * dt);

            // Opposite arm pump down from T-pose with bent elbows
            ApplyDelta(_lUpperArm, Quaternion.Euler(sin * 48f, 0f, 68f), 22f * dt);
            ApplyDelta(_lLowerArm, Quaternion.Euler(-78f + sin * 14f, 0f, 0f), 22f * dt);
            ApplyDelta(_rUpperArm, Quaternion.Euler(-sin * 48f, 0f, -68f), 22f * dt);
            ApplyDelta(_rLowerArm, Quaternion.Euler(-78f - sin * 14f, 0f, 0f), 22f * dt);
        }

        private void ApplyJumpPose(float dt)
        {
            float vy = playerController != null ? playerController.VerticalVelocity : 0f;
            bool rising = vy > 1.0f;

            SetHipsOffset(new Vector3(0f, 0.04f, 0f), 12f * dt);
            ApplyDelta(_hips, Quaternion.Euler(rising ? 6f : 14f, 0f, 0f), 12f * dt);
            ApplyDelta(_spine, Quaternion.Euler(rising ? -4f : 8f, 0f, 0f), 12f * dt);
            ApplyDelta(_chest, Quaternion.Euler(4f, 0f, 0f), 12f * dt);
            ApplyDelta(_head, Quaternion.Euler(-10f, 0f, 0f), 12f * dt);

            ApplyDelta(_lUpperLeg, Quaternion.Euler(rising ? -58f : -28f, 0f, 0f), 14f * dt);
            ApplyDelta(_lLowerLeg, Quaternion.Euler(rising ? 72f : 42f, 0f, 0f), 14f * dt);
            ApplyDelta(_rUpperLeg, Quaternion.Euler(rising ? 22f : -42f, 0f, 0f), 14f * dt);
            ApplyDelta(_rLowerLeg, Quaternion.Euler(rising ? 28f : 56f, 0f, 0f), 14f * dt);

            ApplyDelta(_lUpperArm, Quaternion.Euler(rising ? -44f : -18f, 0f, 52f), 14f * dt);
            ApplyDelta(_lLowerArm, Quaternion.Euler(-52f, 0f, 0f), 14f * dt);
            ApplyDelta(_rUpperArm, Quaternion.Euler(rising ? 26f : -18f, 0f, -52f), 14f * dt);
            ApplyDelta(_rLowerArm, Quaternion.Euler(-48f, 0f, 0f), 14f * dt);
        }

        private void ApplySlidePose(float dt)
        {
            // Classic action-movie baseball slide low under high arches
            SetHipsOffset(new Vector3(0f, -0.44f, 0f), 20f * dt);
            ApplyDelta(_hips, Quaternion.Euler(-52f, 0f, 0f), 18f * dt);
            ApplyDelta(_spine, Quaternion.Euler(-10f, 0f, 0f), 18f * dt);
            ApplyDelta(_chest, Quaternion.Euler(6f, 0f, 0f), 18f * dt);
            ApplyDelta(_head, Quaternion.Euler(48f, 0f, 0f), 18f * dt);

            ApplyDelta(_lUpperLeg, Quaternion.Euler(-28f, 0f, -6f), 18f * dt);
            ApplyDelta(_lLowerLeg, Quaternion.Euler(8f, 0f, 0f), 18f * dt);
            ApplyDelta(_rUpperLeg, Quaternion.Euler(-48f, 0f, 8f), 18f * dt);
            ApplyDelta(_rLowerLeg, Quaternion.Euler(52f, 0f, 0f), 18f * dt);

            ApplyDelta(_lUpperArm, Quaternion.Euler(32f, 0f, 44f), 18f * dt);
            ApplyDelta(_lLowerArm, Quaternion.Euler(-28f, 0f, 0f), 18f * dt);
            ApplyDelta(_rUpperArm, Quaternion.Euler(32f, 0f, -44f), 18f * dt);
            ApplyDelta(_rLowerArm, Quaternion.Euler(-28f, 0f, 0f), 18f * dt);
        }

        private void ApplyCrashPose(float dt)
        {
            SetHipsOffset(new Vector3(0f, -0.35f, -0.1f), 8f * dt);
            ApplyDelta(_hips, Quaternion.Euler(-42f, 0f, 10f), 8f * dt);
            ApplyDelta(_spine, Quaternion.Euler(14f, 0f, 0f), 8f * dt);
            ApplyDelta(_head, Quaternion.Euler(18f, 0f, -12f), 8f * dt);

            ApplyDelta(_lUpperArm, Quaternion.Euler(-68f, 0f, 38f), 8f * dt);
            ApplyDelta(_rUpperArm, Quaternion.Euler(-52f, 0f, -38f), 8f * dt);
            ApplyDelta(_lUpperLeg, Quaternion.Euler(24f, 0f, 0f), 8f * dt);
            ApplyDelta(_rUpperLeg, Quaternion.Euler(-38f, 0f, 0f), 8f * dt);
        }

        private void SetHipsOffset(Vector3 rootSpaceOffset, float factor)
        {
            if (!_hips.valid) return;
            Vector3 targetLocal = _hips.restLocalPos + rootSpaceOffset;
            _hips.bone.localPosition = Vector3.Lerp(_hips.bone.localPosition, targetLocal, factor);
        }

        private void ApplyDelta(BoneRest b, Quaternion rootSpaceDelta, float factor)
        {
            if (!b.valid) return;
            // Convert root-space delta rotation cleanly onto any rig's bone rest orientation
            Quaternion currentRootRot = playerController != null ? playerController.transform.rotation : _rootRestWorldRot;
            Quaternion targetWorldRot = currentRootRot * rootSpaceDelta * Quaternion.Inverse(_rootRestWorldRot) * b.restWorldRot;
            b.bone.rotation = Quaternion.Slerp(b.bone.rotation, targetWorldRot, factor);
        }
    }
}
