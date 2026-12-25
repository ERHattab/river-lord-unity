using UnityEngine;
using UnityEngine.InputSystem;

namespace RiverLord.Presentation
{
    public sealed class VillageCameraController : MonoBehaviour
    {
        public static VillageCameraController Instance { get; private set; }

        [SerializeField] private float panSpeed = 0.045f;
        [SerializeField] private float zoomSpeed = 0.08f;
        [SerializeField] private float minHeight = 12f;
        [SerializeField] private float maxHeight = 28f;
        [SerializeField] private Vector2 bounds = new Vector2(22f, 22f);

        private Camera _cam;
        private Vector3 _focus = new Vector3(0f, 0f, -1f);
        private float _height = 18f;
        private Vector2 _lastPointer;
        private bool _dragging;
        private float _shakeTimer;
        private float _shakeAmp;
        private Vector3 _shakeOffset;
        private bool _cinematicLock;

        public bool CinematicLock
        {
            get => _cinematicLock;
            set => _cinematicLock = value;
        }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>() ?? Camera.main;
        }

        public void FocusOn(Vector3 world, bool instant = false)
        {
            _focus = new Vector3(world.x, 0f, world.z);
            if (instant) ApplyTransform();
        }

        public void Shake(float amplitude, float duration)
        {
            _shakeAmp = amplitude;
            _shakeTimer = duration;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            if (!_cinematicLock) HandleInput();

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                _shakeOffset = Random.insideUnitSphere * _shakeAmp;
                _shakeOffset.z *= 0.4f;
            }
            else _shakeOffset = Vector3.zero;

            ApplyTransform();
        }

        private void HandleInput()
        {
            Vector2 pointer = Vector2.zero;
            bool pressed = false;
            bool held = false;
            float scroll = 0f;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                pointer = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                held = true;
                if (Touchscreen.current.touches.Count >= 2)
                {
                    var a = Touchscreen.current.touches[0];
                    var b = Touchscreen.current.touches[1];
                    float prev = (a.position.ReadValue() - a.delta.ReadValue() - (b.position.ReadValue() - b.delta.ReadValue())).magnitude;
                    float curr = (a.position.ReadValue() - b.position.ReadValue()).magnitude;
                    _height = Mathf.Clamp(_height - (curr - prev) * 0.02f, minHeight, maxHeight);
                }
            }
            else if (Mouse.current != null)
            {
                pointer = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                held = Mouse.current.leftButton.isPressed;
                scroll = Mouse.current.scroll.ReadValue().y;
            }

            if (Mathf.Abs(scroll) > 0.01f)
            {
                _height = Mathf.Clamp(_height - scroll * zoomSpeed * 0.02f, minHeight, maxHeight);
            }

            if (pressed)
            {
                _dragging = true;
                _lastPointer = pointer;
            }
            if (!held) _dragging = false;
            if (_dragging)
            {
                Vector2 delta = pointer - _lastPointer;
                _lastPointer = pointer;
                _focus += new Vector3(-delta.x, 0f, -delta.y) * panSpeed * (_height / 18f);
                _focus.x = Mathf.Clamp(_focus.x, -bounds.x, bounds.x);
                _focus.z = Mathf.Clamp(_focus.z, -bounds.y, bounds.y);
            }
        }

        private void ApplyTransform()
        {
            Vector3 pos = _focus + new Vector3(0f, _height, -_height * 1.05f) + _shakeOffset;
            transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-Time.deltaTime * 8f));
            transform.LookAt(_focus + Vector3.up * 1.2f);
        }
    }
}
