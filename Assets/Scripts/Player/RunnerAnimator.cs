using UnityEngine;
using SigiriyaRun.Core;

namespace SigiriyaRun.Player
{
    public class RunnerAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform scarf;
        [SerializeField] private ParticleSystem footstepDust;

        [Header("Motion Tuning")]
        [SerializeField] private float baseStrideFrequency = 10.5f;
        [SerializeField] private float legSwingAngle = 46f;
        [SerializeField] private float armSwingAngle = 42f;
        [SerializeField] private float laneWidth = 3.0f;

        private float _stridePhase;
        private Vector3 _bodyBasePos;
        private bool _capturedBase;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<PlayerController>();
            }
            if (bodyRoot != null)
            {
                _bodyBasePos = bodyRoot.localPosition;
                _capturedBase = true;
            }
        }

        private void Update()
        {
            if (bodyRoot == null)
                return;

            if (!_capturedBase)
            {
                _bodyBasePos = bodyRoot.localPosition;
                _capturedBase = true;
            }

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready;
            float dt = Time.deltaTime;

            if (state == GameState.Paused)
                return;

            if (state == GameState.GameOver || (playerController != null && playerController.IsDead))
            {
                AnimateGameOver(dt);
                SetDustRate(0f);
                return;
            }

            if (state == GameState.Ready)
            {
                AnimateIdle(dt);
                SetDustRate(0f);
                return;
            }

            bool isSliding = playerController != null && playerController.IsSliding;
            bool isGrounded = playerController == null || playerController.IsGrounded;

            if (isSliding)
            {
                AnimateSlide(dt);
                SetDustRate(28f);
            }
            else if (!isGrounded)
            {
                AnimateAirborne(dt);
                SetDustRate(0f);
            }
            else
            {
                AnimateSprint(dt);
                SetDustRate(16f);
            }
        }

        private void AnimateIdle(float dt)
        {
            float breathe = Mathf.Sin(Time.time * 2.4f);
            bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, _bodyBasePos + new Vector3(0f, breathe * 0.025f, 0f), 8f * dt);
            bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.identity, 8f * dt);

            LerpRot(torso, Quaternion.Euler(breathe * 1.5f, 0f, 0f), 8f * dt);
            LerpRot(head, Quaternion.Euler(-breathe * 1.5f, Mathf.Sin(Time.time * 0.9f) * 8f, 0f), 6f * dt);
            LerpRot(leftArm, Quaternion.Euler(6f, 0f, 7f), 8f * dt);
            LerpRot(rightArm, Quaternion.Euler(6f, 0f, -7f), 8f * dt);
            LerpRot(leftLeg, Quaternion.identity, 8f * dt);
            LerpRot(rightLeg, Quaternion.identity, 8f * dt);
            LerpRot(scarf, Quaternion.Euler(12f + Mathf.Sin(Time.time * 4f) * 8f, Mathf.Sin(Time.time * 2.8f) * 10f, 0f), 8f * dt);
        }

        private void AnimateSprint(float dt)
        {
            float speedFactor = 1f;
            if (GameManager.Instance != null && GameManager.Instance.StartSpeed > 0.1f)
            {
                speedFactor = GameManager.Instance.CurrentRunSpeed / GameManager.Instance.StartSpeed;
            }

            _stridePhase += dt * baseStrideFrequency * Mathf.Lerp(1f, 1.45f, Mathf.Clamp01((speedFactor - 1f) * 0.8f));

            float sin = Mathf.Sin(_stridePhase);
            float absSin = Mathf.Abs(sin);

            // Subtle lateral banking into lane changes
            float leanZ = 0f;
            if (playerController != null)
            {
                float targetX = playerController.CurrentLane * laneWidth;
                float dx = Mathf.Clamp(targetX - playerController.transform.position.x, -2.5f, 2.5f);
                leanZ = -dx * 9.5f;
            }

            Vector3 targetBodyPos = _bodyBasePos + new Vector3(0f, absSin * 0.12f, 0f);
            bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, targetBodyPos, 18f * dt);
            bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.Euler(11f, 0f, leanZ), 14f * dt);

            LerpRot(torso, Quaternion.Euler(5f, sin * 10f, 0f), 16f * dt);
            LerpRot(head, Quaternion.Euler(-12f, -sin * 5f, -leanZ * 0.35f), 16f * dt);

            LerpRot(leftLeg, Quaternion.Euler(sin * legSwingAngle, 0f, 0f), 22f * dt);
            LerpRot(rightLeg, Quaternion.Euler(-sin * legSwingAngle, 0f, 0f), 22f * dt);

            LerpRot(leftArm, Quaternion.Euler(-sin * armSwingAngle, 0f, 8f), 22f * dt);
            LerpRot(rightArm, Quaternion.Euler(sin * armSwingAngle, 0f, -8f), 22f * dt);

            float flutter = Mathf.Sin(_stridePhase * 1.8f) * 14f;
            LerpRot(scarf, Quaternion.Euler(58f + flutter * 0.5f, Mathf.Cos(_stridePhase) * 12f, -leanZ * 0.6f), 16f * dt);
        }

        private void AnimateAirborne(float dt)
        {
            float vy = playerController != null ? playerController.VerticalVelocity : 0f;
            bool rising = vy > 1.0f;

            bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, _bodyBasePos + new Vector3(0f, 0.08f, 0f), 10f * dt);
            bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.Euler(rising ? 10f : 18f, 0f, 0f), 10f * dt);

            LerpRot(torso, Quaternion.Euler(rising ? -8f : 10f, 0f, 0f), 12f * dt);
            LerpRot(head, Quaternion.Euler(-10f, 0f, 0f), 12f * dt);

            LerpRot(leftLeg, Quaternion.Euler(rising ? -52f : -18f, 0f, 0f), 14f * dt);
            LerpRot(rightLeg, Quaternion.Euler(rising ? 32f : -36f, 0f, 0f), 14f * dt);

            LerpRot(leftArm, Quaternion.Euler(rising ? -48f : -28f, 0f, 16f), 14f * dt);
            LerpRot(rightArm, Quaternion.Euler(rising ? 36f : -28f, 0f, -16f), 14f * dt);

            LerpRot(scarf, Quaternion.Euler(rising ? 74f : 44f, 0f, 0f), 14f * dt);
        }

        private void AnimateSlide(float dt)
        {
            bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, _bodyBasePos + new Vector3(0f, -0.58f, 0f), 20f * dt);
            bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.Euler(-52f, 0f, 0f), 18f * dt);

            LerpRot(torso, Quaternion.Euler(-12f, 0f, 0f), 18f * dt);
            LerpRot(head, Quaternion.Euler(46f, 0f, 0f), 18f * dt);

            LerpRot(leftLeg, Quaternion.Euler(-30f, 0f, -6f), 18f * dt);
            LerpRot(rightLeg, Quaternion.Euler(-52f, 0f, 6f), 18f * dt);

            LerpRot(leftArm, Quaternion.Euler(34f, 0f, 22f), 18f * dt);
            LerpRot(rightArm, Quaternion.Euler(34f, 0f, -22f), 18f * dt);

            LerpRot(scarf, Quaternion.Euler(86f, Mathf.Sin(Time.time * 18f) * 10f, 0f), 20f * dt);
        }

        private void AnimateGameOver(float dt)
        {
            bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, _bodyBasePos + new Vector3(0f, -0.45f, -0.25f), 8f * dt);
            bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.Euler(-38f, 0f, 12f), 8f * dt);

            LerpRot(leftArm, Quaternion.Euler(-60f, 0f, 35f), 8f * dt);
            LerpRot(rightArm, Quaternion.Euler(-45f, 0f, -35f), 8f * dt);
            LerpRot(leftLeg, Quaternion.Euler(22f, 0f, 0f), 8f * dt);
            LerpRot(rightLeg, Quaternion.Euler(-32f, 0f, 0f), 8f * dt);
        }

        private void SetDustRate(float rate)
        {
            if (footstepDust == null)
                return;

            var emission = footstepDust.emission;
            emission.rateOverTime = rate;
        }

        private static void LerpRot(Transform t, Quaternion target, float factor)
        {
            if (t != null)
            {
                t.localRotation = Quaternion.Lerp(t.localRotation, target, factor);
            }
        }
    }
}
