using UnityEngine;
using SigiriyaRun.Core;

namespace SigiriyaRun.CameraSystem
{
    public class RunnerCamera : MonoBehaviour
    {
        [Header("Follow Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 5.1f, -7.4f);
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 1.6f, 7.5f);
        [SerializeField] private float horizontalFollowSpeed = 6.5f;
        [SerializeField] private float horizontalFollowFactor = 0.65f;

        [Header("Dynamic FOV")]
        [SerializeField] private float baseFov = 58f;
        [SerializeField] private float maxFov = 72f;
        [SerializeField] private float fovLerpSpeed = 4f;

        [Header("Cinematic Feel")]
        [SerializeField] private float bankAngle = 2.4f;
        [SerializeField] private float bankLerpSpeed = 7f;
        [SerializeField] private float handheldAmplitude = 0.045f;
        [SerializeField] private float handheldFrequency = 9.5f;

        [Header("Crash Shake & Slow-Mo")]
        [SerializeField] private float shakeDuration = 0.42f;
        [SerializeField] private float shakeMagnitude = 0.40f;
        [SerializeField] private float impactSlowMoScale = 0.25f;
        [SerializeField] private float impactSlowMoDuration = 0.45f;

        private Camera _cam;
        private float _currentCamX;
        private float _currentBank;
        private float _shakeTimer;
        private float _slowMoTimer;
        private bool _slowMoActive;
        private bool _subscribedToManager;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void Start()
        {
            TrySubscribeGameManager();
            if (target != null)
            {
                _currentCamX = target.position.x * horizontalFollowFactor;
                SnapToTarget();
            }
        }

        private void OnEnable()
        {
            TrySubscribeGameManager();
        }

        private void OnDisable()
        {
            if (_subscribedToManager && GameManager.Instance != null)
            {
                GameManager.Instance.OnGameOver -= HandleGameOverImpact;
                _subscribedToManager = false;
            }
            RestoreTimeScale();
        }

        private void TrySubscribeGameManager()
        {
            if (!_subscribedToManager && GameManager.Instance != null)
            {
                GameManager.Instance.OnGameOver += HandleGameOverImpact;
                _subscribedToManager = true;
            }
        }

        private void HandleGameOverImpact()
        {
            TriggerShake();
            if (impactSlowMoDuration > 0f && impactSlowMoScale > 0f)
            {
                _slowMoTimer = impactSlowMoDuration;
                _slowMoActive = true;
                Time.timeScale = impactSlowMoScale;
            }
        }

        public void TriggerShake()
        {
            _shakeTimer = shakeDuration;
        }

        private void RestoreTimeScale()
        {
            if (_slowMoActive)
            {
                _slowMoActive = false;
                _slowMoTimer = 0f;
                if (GameManager.Instance == null || GameManager.Instance.State != GameState.Paused)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void SnapToTarget()
        {
            Vector3 desiredPos = new Vector3(
                _currentCamX + offset.x,
                target.position.y * 0.35f + offset.y,
                target.position.z + offset.z
            );
            transform.position = desiredPos;
            transform.LookAt(new Vector3(target.position.x * 0.45f, target.position.y * 0.25f, target.position.z) + lookAtOffset);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            TrySubscribeGameManager();

            float udt = Time.unscaledDeltaTime;

            // Update dramatic impact slow-motion recovery
            if (_slowMoActive)
            {
                _slowMoTimer -= udt;
                if (_slowMoTimer <= 0f)
                {
                    RestoreTimeScale();
                }
                else
                {
                    float t = 1f - Mathf.Clamp01(_slowMoTimer / Mathf.Max(0.01f, impactSlowMoDuration));
                    Time.timeScale = Mathf.Lerp(impactSlowMoScale, 1f, t * t);
                }
            }

            float targetX = target.position.x * horizontalFollowFactor;
            float prevX = _currentCamX;
            _currentCamX = Mathf.Lerp(_currentCamX, targetX, horizontalFollowSpeed * udt);
            float lateralVelocity = udt > 0.0001f ? (_currentCamX - prevX) / udt : 0f;

            Vector3 desiredPos = new Vector3(
                _currentCamX + offset.x,
                target.position.y * 0.35f + offset.y,
                target.position.z + offset.z
            );

            bool isPlaying = GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;

            // Subtle organic handheld sprint micro-bob while running
            if (isPlaying && handheldAmplitude > 0f)
            {
                float speedNorm = GameManager.Instance.StartSpeed > 0.1f
                    ? Mathf.Clamp(GameManager.Instance.CurrentRunSpeed / GameManager.Instance.StartSpeed, 1f, 1.8f)
                    : 1f;
                float phase = Time.time * handheldFrequency * speedNorm;
                desiredPos.y += Mathf.Sin(phase) * handheldAmplitude;
                desiredPos.x += Mathf.Cos(phase * 0.5f) * handheldAmplitude * 0.45f;
            }

            // Impact camera shake
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= udt;
                float strength = shakeMagnitude * Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, shakeDuration));
                desiredPos += Random.insideUnitSphere * strength;
            }

            transform.position = desiredPos;

            Vector3 lookTarget = new Vector3(
                target.position.x * 0.45f + lookAtOffset.x,
                target.position.y * 0.25f + lookAtOffset.y,
                target.position.z + lookAtOffset.z
            );
            transform.LookAt(lookTarget);

            // Subtle Dutch-angle cinema roll when carving between lanes
            float targetBank = isPlaying ? Mathf.Clamp(-lateralVelocity * 0.35f, -bankAngle, bankAngle) : 0f;
            _currentBank = Mathf.Lerp(_currentBank, targetBank, bankLerpSpeed * udt);
            transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, _currentBank);

            // Speed-based lens FOV ramp
            if (_cam != null && GameManager.Instance != null)
            {
                float speedRatio = Mathf.InverseLerp(
                    GameManager.Instance.StartSpeed,
                    GameManager.Instance.MaxSpeed,
                    GameManager.Instance.CurrentRunSpeed
                );
                float targetFov = isPlaying
                    ? Mathf.Lerp(baseFov, maxFov, speedRatio)
                    : baseFov;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovLerpSpeed * udt);
            }
        }
    }
}
