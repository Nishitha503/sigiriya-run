using System;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace SigiriyaRun.Player
{
    public class InputHandler : MonoBehaviour
    {
        private const string SensitivityKey = "SigiriyaRun_SwipeSensitivity";
        private const string TouchControlsKey = "SigiriyaRun_ShowTouchControls";

        [Header("Swipe Settings")]
        [SerializeField] private float minSwipeDistance = 45f;
        [Range(0f, 1f)] [SerializeField] private float swipeSensitivity = 0.55f;
        [SerializeField] private bool showOnScreenControls = true;

        public float SwipeSensitivity => swipeSensitivity;
        public bool ShowOnScreenControls => showOnScreenControls;

        public event Action OnSwipeLeft;
        public event Action OnSwipeRight;
        public event Action OnSwipeUp;
        public event Action OnSwipeDown;
        public event Action OnStartOrTap;
        public event Action OnPausePressed;
        public event Action<bool> OnTouchControlsVisibilityChanged;

        private Vector2 _pointerDownPos;
        private bool _pointerActive;
        private bool _swipeConsumed;

        private void Awake()
        {
            swipeSensitivity = PlayerPrefs.GetFloat(SensitivityKey, swipeSensitivity);
            showOnScreenControls = PlayerPrefs.GetInt(TouchControlsKey, showOnScreenControls ? 1 : 0) == 1;
            ApplySensitivity();
        }

        public void SetSwipeSensitivity(float value)
        {
            swipeSensitivity = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SensitivityKey, swipeSensitivity);
            PlayerPrefs.Save();
            ApplySensitivity();
        }

        public void SetShowOnScreenControls(bool visible)
        {
            showOnScreenControls = visible;
            PlayerPrefs.SetInt(TouchControlsKey, visible ? 1 : 0);
            PlayerPrefs.Save();
            OnTouchControlsVisibilityChanged?.Invoke(visible);
        }

        public void ToggleOnScreenControls() => SetShowOnScreenControls(!showOnScreenControls);

        private void ApplySensitivity()
        {
            minSwipeDistance = Mathf.Lerp(80f, 24f, swipeSensitivity);
        }

        // Public triggers for On-Screen HUD Control buttons (instant, zero-latency)
        public void TriggerLeft() => OnSwipeLeft?.Invoke();
        public void TriggerRight() => OnSwipeRight?.Invoke();
        public void TriggerJump() => OnSwipeUp?.Invoke();
        public void TriggerSlide() => OnSwipeDown?.Invoke();
        public void TriggerPause() => OnPausePressed?.Invoke();

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            ReadNewInputSystem();
#else
            ReadLegacyInput();
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        private void ReadNewInputSystem()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                    OnSwipeLeft?.Invoke();
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                    OnSwipeRight?.Invoke();
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                {
                    OnStartOrTap?.Invoke();
                    OnSwipeUp?.Invoke();
                }
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                    OnSwipeDown?.Invoke();
                if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    OnPausePressed?.Invoke();
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                Vector2 pos = touch.primaryTouch.position.ReadValue();
                if (touch.primaryTouch.press.wasPressedThisFrame)
                {
                    BeginPointer(pos, touch.primaryTouch.touchId.ReadValue());
                }
                else
                {
                    TrackPointer(pos);
                }
                return;
            }
            else if (touch != null && touch.primaryTouch.press.wasReleasedThisFrame)
            {
                EndPointer(touch.primaryTouch.position.ReadValue());
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    BeginPointer(mouse.position.ReadValue());
                }
                else if (mouse.leftButton.isPressed && _pointerActive)
                {
                    TrackPointer(mouse.position.ReadValue());
                }
                else if (mouse.leftButton.wasReleasedThisFrame && _pointerActive)
                {
                    EndPointer(mouse.position.ReadValue());
                }
            }
        }
#else
        private void ReadLegacyInput()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                OnSwipeLeft?.Invoke();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                OnSwipeRight?.Invoke();
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space))
            {
                OnStartOrTap?.Invoke();
                OnSwipeUp?.Invoke();
            }
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                OnSwipeDown?.Invoke();
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape))
                OnPausePressed?.Invoke();

            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began)
                {
                    BeginPointer(t.position, t.fingerId);
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    TrackPointer(t.position);
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    EndPointer(t.position);
                }
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                BeginPointer(Input.mousePosition);
            }
            else if (Input.GetMouseButton(0) && _pointerActive)
            {
                TrackPointer(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0) && _pointerActive)
            {
                EndPointer(Input.mousePosition);
            }
        }
#endif

        private void BeginPointer(Vector2 position, int pointerId = -1)
        {
            // Ignore clicks/touches on UI buttons and volume sliders on both PC and Android touchscreens
            if (EventSystem.current != null)
            {
                bool overUi = pointerId >= 0
                    ? EventSystem.current.IsPointerOverGameObject(pointerId) || EventSystem.current.IsPointerOverGameObject()
                    : EventSystem.current.IsPointerOverGameObject();
                if (overUi)
                {
                    _pointerActive = false;
                    _swipeConsumed = false;
                    return;
                }
            }

            _pointerDownPos = position;
            _pointerActive = true;
            _swipeConsumed = false;
        }

        private void TrackPointer(Vector2 position)
        {
            if (!_pointerActive || _swipeConsumed)
                return;

            Vector2 delta = position - _pointerDownPos;
            if (delta.magnitude < minSwipeDistance)
                return;

            _swipeConsumed = true;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0f)
                    OnSwipeRight?.Invoke();
                else
                    OnSwipeLeft?.Invoke();
            }
            else
            {
                if (delta.y > 0f)
                    OnSwipeUp?.Invoke();
                else
                    OnSwipeDown?.Invoke();
            }
        }

        private void EndPointer(Vector2 position)
        {
            if (_pointerActive && !_swipeConsumed)
            {
                Vector2 delta = position - _pointerDownPos;
                if (delta.magnitude >= minSwipeDistance)
                {
                    TrackPointer(position);
                }
                else
                {
                    OnStartOrTap?.Invoke();
                }
            }

            _pointerActive = false;
            _swipeConsumed = false;
        }
    }
}
