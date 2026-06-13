using System;
using UnityEngine;
using SigiriyaRun.Core;
using SigiriyaRun.Collectibles;
using SigiriyaRun.World;
using SigiriyaRun.CameraSystem;

namespace SigiriyaRun.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InputHandler inputHandler;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private RunnerCamera runnerCamera;
        [SerializeField] private bool useSimpleVisualAnimation = true;

        [Header("Lane Movement")]
        [SerializeField] private float laneWidth = 3.0f;
        [SerializeField] private float laneSwitchSpeed = 18f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpForce = 13.5f;
        [SerializeField] private float gravity = -38f;
        [SerializeField] private float fastFallVelocity = -28f;
        [SerializeField] private float coyoteTime = 0.08f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Slide")]
        [SerializeField] private float slideDuration = 0.65f;
        [SerializeField] private float standingHeight = 2.0f;
        [SerializeField] private float slidingHeight = 0.9f;

        private CharacterController _controller;
        private int _currentLane; // -1 = Left, 0 = Center, 1 = Right
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _isSliding;
        private bool _queuedSlideOnLand;
        private float _slideTimer;
        private float _runCycleTime;
        private Vector3 _initialVisualScale = Vector3.one;
        private Vector3 _initialVisualLocalPos = Vector3.zero;
        private bool _isDead;

        public int CurrentLane => _currentLane;
        public bool IsSliding => _isSliding;
        public bool IsGrounded => _controller != null && _controller.isGrounded;
        public float VerticalVelocity => _verticalVelocity;
        public bool IsDead => _isDead;

        public event Action OnJumped;
        public event Action OnSlid;
        public event Action OnLaneSwitched;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (inputHandler == null)
            {
                inputHandler = GetComponent<InputHandler>();
            }
            if (visualRoot != null)
            {
                _initialVisualScale = visualRoot.localScale;
                _initialVisualLocalPos = visualRoot.localPosition;
            }
            ApplyColliderHeight(standingHeight);
        }

        private void OnEnable()
        {
            if (inputHandler != null)
            {
                inputHandler.OnSwipeLeft += HandleMoveLeft;
                inputHandler.OnSwipeRight += HandleMoveRight;
                inputHandler.OnSwipeUp += HandleJumpInput;
                inputHandler.OnSwipeDown += HandleSlideInput;
                inputHandler.OnStartOrTap += HandleStartInput;
                inputHandler.OnPausePressed += HandlePauseInput;
            }
        }

        private void OnDisable()
        {
            if (inputHandler != null)
            {
                inputHandler.OnSwipeLeft -= HandleMoveLeft;
                inputHandler.OnSwipeRight -= HandleMoveRight;
                inputHandler.OnSwipeUp -= HandleJumpInput;
                inputHandler.OnSwipeDown -= HandleSlideInput;
                inputHandler.OnStartOrTap -= HandleStartInput;
                inputHandler.OnPausePressed -= HandlePauseInput;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null)
                return;

            GameState state = GameManager.Instance.State;
            if (state == GameState.Paused || state == GameState.GameOver)
                return;

            if (state == GameState.Ready)
            {
                UpdateIdleVisual();
                return;
            }

            UpdateTimers();
            UpdateSlideState();
            MoveCharacter();
            UpdateRunningVisual();
            GameManager.Instance.ReportDistance(transform.position.z);
        }

        private void UpdateTimers()
        {
            if (_controller.isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_queuedSlideOnLand)
                {
                    _queuedSlideOnLand = false;
                    StartSlide();
                }
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
            }
        }

        private void MoveCharacter()
        {
            // Horizontal lane movement
            float targetX = _currentLane * laneWidth;
            float newX = Mathf.Lerp(transform.position.x, targetX, laneSwitchSpeed * Time.deltaTime);
            float deltaX = newX - transform.position.x;

            // Vertical jump & gravity
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                if (_isSliding)
                {
                    EndSlide();
                }
                _verticalVelocity = jumpForce;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                OnJumped?.Invoke();
            }

            _verticalVelocity += gravity * Time.deltaTime;

            // Forward movement
            float forwardDelta = GameManager.Instance.CurrentRunSpeed * Time.deltaTime;

            Vector3 motion = new Vector3(deltaX, _verticalVelocity * Time.deltaTime, forwardDelta);
            _controller.Move(motion);
        }

        private void UpdateSlideState()
        {
            if (!_isSliding)
                return;

            _slideTimer -= Time.deltaTime;
            if (_slideTimer <= 0f)
            {
                EndSlide();
            }
        }

        private void StartSlide()
        {
            _isSliding = true;
            _slideTimer = slideDuration;
            ApplyColliderHeight(slidingHeight);
            OnSlid?.Invoke();
        }

        private void EndSlide()
        {
            _isSliding = false;
            _slideTimer = 0f;
            ApplyColliderHeight(standingHeight);
        }

        private void ApplyColliderHeight(float height)
        {
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void UpdateIdleVisual()
        {
            if (!useSimpleVisualAnimation || visualRoot == null)
                return;

            float breathe = Mathf.Sin(Time.time * 2.5f) * 0.03f;
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _initialVisualLocalPos + Vector3.up * breathe, 8f * Time.deltaTime);
            visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.identity, 8f * Time.deltaTime);
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, _initialVisualScale, 8f * Time.deltaTime);
        }

        private void UpdateRunningVisual()
        {
            if (!useSimpleVisualAnimation || visualRoot == null)
                return;

            float speedFactor = GameManager.Instance.CurrentRunSpeed / Mathf.Max(1f, GameManager.Instance.StartSpeed);
            _runCycleTime += Time.deltaTime * (10f * speedFactor);

            float targetX = _currentLane * laneWidth;
            float laneDelta = Mathf.Clamp(targetX - transform.position.x, -2f, 2f);
            float leanZ = -laneDelta * 10f;

            if (_isSliding)
            {
                Vector3 slidePos = _initialVisualLocalPos + new Vector3(0f, -0.32f, 0f);
                Vector3 slideScale = new Vector3(_initialVisualScale.x * 1.15f, _initialVisualScale.y * 0.48f, _initialVisualScale.z * 1.15f);
                Quaternion slideRot = Quaternion.Euler(-28f, 0f, leanZ * 0.5f);

                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, slidePos, 18f * Time.deltaTime);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, slideScale, 18f * Time.deltaTime);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, slideRot, 18f * Time.deltaTime);
            }
            else if (!_controller.isGrounded)
            {
                Vector3 airScale = new Vector3(_initialVisualScale.x * 0.94f, _initialVisualScale.y * 1.08f, _initialVisualScale.z * 0.94f);
                Quaternion airRot = Quaternion.Euler(10f, 0f, leanZ);

                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _initialVisualLocalPos, 12f * Time.deltaTime);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, airScale, 12f * Time.deltaTime);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, airRot, 12f * Time.deltaTime);
            }
            else
            {
                float bob = Mathf.Abs(Mathf.Sin(_runCycleTime)) * 0.12f;
                float pitch = Mathf.Sin(_runCycleTime * 2f) * 3.5f + 8f;
                Vector3 runPos = _initialVisualLocalPos + new Vector3(0f, bob, 0f);
                Quaternion runRot = Quaternion.Euler(pitch, 0f, leanZ);

                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, runPos, 16f * Time.deltaTime);
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, _initialVisualScale, 16f * Time.deltaTime);
                visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, runRot, 14f * Time.deltaTime);
            }
        }

        private void HandleStartInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Ready)
            {
                GameManager.Instance.StartGame();
            }
        }

        private void HandlePauseInput()
        {
            if (GameManager.Instance == null)
                return;

            if (GameManager.Instance.State == GameState.Playing || GameManager.Instance.State == GameState.Paused)
            {
                GameManager.Instance.TogglePause();
            }
        }

        private void HandleMoveLeft()
        {
            if (!CanAcceptRunInput())
                return;

            int nextLane = Mathf.Max(-1, _currentLane - 1);
            if (nextLane != _currentLane)
            {
                _currentLane = nextLane;
                OnLaneSwitched?.Invoke();
            }
        }

        private void HandleMoveRight()
        {
            if (!CanAcceptRunInput())
                return;

            int nextLane = Mathf.Min(1, _currentLane + 1);
            if (nextLane != _currentLane)
            {
                _currentLane = nextLane;
                OnLaneSwitched?.Invoke();
            }
        }

        private void HandleJumpInput()
        {
            if (!CanAcceptRunInput())
                return;

            _queuedSlideOnLand = false;
            _jumpBufferTimer = jumpBufferTime;
        }

        private void HandleSlideInput()
        {
            if (!CanAcceptRunInput())
                return;

            if (_controller.isGrounded)
            {
                StartSlide();
            }
            else
            {
                _verticalVelocity = Mathf.Min(_verticalVelocity, fastFallVelocity);
                _queuedSlideOnLand = true;
            }
        }

        private bool CanAcceptRunInput()
        {
            return GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && !_isDead;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isDead || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            Coin coin = other.GetComponentInParent<Coin>();
            if (coin != null)
            {
                GameManager.Instance.AddCoin(coin.Value);
                coin.Collect();
                return;
            }

            Obstacle obstacle = other.GetComponentInParent<Obstacle>();
            if (obstacle != null)
            {
                _isDead = true;
                if (runnerCamera != null)
                {
                    runnerCamera.TriggerShake();
                }
                GameManager.Instance.TriggerGameOver();
            }
        }
    }
}
