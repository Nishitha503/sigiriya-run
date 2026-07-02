using UnityEngine;
using SigiriyaRun.Core;
using SigiriyaRun.Player;

namespace SigiriyaRun.World
{
    public class YakkaChaser : MonoBehaviour
    {
        [System.Serializable]
        public class YakkaRig
        {
            public Transform root;
            public Transform torso;
            public Transform head;
            public Transform leftArm;
            public Transform rightArm;
            public Transform leftLeg;
            public Transform rightLeg;
            public float lateralOffset;
            public float depthOffset;
            public float phaseOffset;
            public float scale = 1f;
        }

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private YakkaRig[] yakku;

        [Header("Chase Distances")]
        [SerializeField] private float readyDistance = 4.2f;
        [SerializeField] private float closeBurstDistance = 2.5f;
        [SerializeField] private float stalkDistance = 5.1f;
        [SerializeField] private float lungeDistance = 0.85f;
        [SerializeField] private float burstDuration = 4.5f;
        [SerializeField] private float laneFollowSpeed = 7.2f;

        private float _currentDistance;
        private float _playTimer;
        private float _followX;
        private float _stridePhase;

        private void Start()
        {
            _currentDistance = readyDistance;
            if (player != null)
            {
                _followX = player.position.x;
            }
        }

        private void Update()
        {
            if (player == null || yakku == null || yakku.Length == 0)
                return;

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready;
            if (state == GameState.Paused)
                return;

            float dt = state == GameState.GameOver ? Time.unscaledDeltaTime : Time.deltaTime;

            // Smoothly determine pack distance behind player
            float targetDistance;
            if (state == GameState.Ready)
            {
                _playTimer = 0f;
                targetDistance = readyDistance;
            }
            else if (state == GameState.Playing)
            {
                _playTimer += dt;
                float t = Mathf.Clamp01(_playTimer / Mathf.Max(0.5f, burstDuration));
                targetDistance = Mathf.Lerp(closeBurstDistance, stalkDistance, t * t);
            }
            else // GameOver
            {
                targetDistance = lungeDistance;
            }

            _currentDistance = Mathf.Lerp(_currentDistance, targetDistance, 4.5f * dt);
            _followX = Mathf.Lerp(_followX, player.position.x, laneFollowSpeed * dt);

            float speedFactor = 1f;
            if (GameManager.Instance != null && GameManager.Instance.StartSpeed > 0.1f)
            {
                speedFactor = Mathf.Clamp(GameManager.Instance.CurrentRunSpeed / GameManager.Instance.StartSpeed, 0.9f, 1.75f);
            }

            _stridePhase += dt * (state == GameState.Playing ? 12.5f * speedFactor : 3.2f);
            float baseGroundY = player.position.y * 0.45f;

            for (int i = 0; i < yakku.Length; i++)
            {
                YakkaRig rig = yakku[i];
                if (rig == null || rig.root == null)
                    continue;

                float phase = _stridePhase + rig.phaseOffset;
                float sin = Mathf.Sin(phase);
                float absSin = Mathf.Abs(sin);

                float targetX = _followX + rig.lateralOffset;
                if (state == GameState.GameOver)
                {
                    targetX = player.position.x + rig.lateralOffset * 0.55f;
                }

                float targetZ = player.position.z - _currentDistance - rig.depthOffset;
                float bounceY = state == GameState.Playing ? absSin * 0.42f : absSin * 0.08f;

                rig.root.position = new Vector3(targetX, baseGroundY + bounceY, targetZ);
                rig.root.localScale = Vector3.one * rig.scale;

                if (state == GameState.Playing)
                {
                    float sway = Mathf.Cos(phase) * 5f;
                    rig.root.rotation = Quaternion.Euler(14f, sway, -sway * 0.6f);

                    SetRot(rig.torso, Quaternion.Euler(12f, sin * 14f, 0f), 14f * dt);
                    SetRot(rig.head, Quaternion.Euler(-16f, -sin * 10f, Mathf.Sin(phase * 2f) * 6f), 14f * dt);
                    SetRot(rig.leftArm, Quaternion.Euler(-55f - sin * 42f, 10f, 22f), 18f * dt);
                    SetRot(rig.rightArm, Quaternion.Euler(-55f + sin * 42f, -10f, -22f), 18f * dt);
                    SetRot(rig.leftLeg, Quaternion.Euler(sin * 48f, 0f, 0f), 18f * dt);
                    SetRot(rig.rightLeg, Quaternion.Euler(-sin * 48f, 0f, 0f), 18f * dt);
                }
                else if (state == GameState.Ready)
                {
                    float breathe = Mathf.Sin(Time.time * 3.2f + rig.phaseOffset);
                    rig.root.rotation = Quaternion.Euler(6f, Mathf.Sin(Time.time * 1.4f + rig.phaseOffset) * 8f, 0f);
                    SetRot(rig.torso, Quaternion.Euler(breathe * 5f, 0f, 0f), 8f * dt);
                    SetRot(rig.head, Quaternion.Euler(-8f + breathe * 4f, 0f, 0f), 8f * dt);
                    SetRot(rig.leftArm, Quaternion.Euler(-38f + breathe * 10f, 12f, 26f), 8f * dt);
                    SetRot(rig.rightArm, Quaternion.Euler(-38f + breathe * 10f, -12f, -26f), 8f * dt);
                    SetRot(rig.leftLeg, Quaternion.Euler(-14f, 0f, 0f), 8f * dt);
                    SetRot(rig.rightLeg, Quaternion.Euler(14f, 0f, 0f), 8f * dt);
                }
                else // GameOver lunge & grab!
                {
                    rig.root.rotation = Quaternion.Euler(18f, 0f, 0f);
                    SetRot(rig.torso, Quaternion.Euler(8f, 0f, 0f), 12f * dt);
                    SetRot(rig.head, Quaternion.Euler(-22f, 0f, 0f), 12f * dt);
                    SetRot(rig.leftArm, Quaternion.Euler(-122f, 14f, 28f), 14f * dt);
                    SetRot(rig.rightArm, Quaternion.Euler(-122f, -14f, -28f), 14f * dt);
                }
            }
        }

        private static void SetRot(Transform t, Quaternion target, float factor)
        {
            if (t != null)
            {
                t.localRotation = Quaternion.Lerp(t.localRotation, target, factor);
            }
        }
    }
}
