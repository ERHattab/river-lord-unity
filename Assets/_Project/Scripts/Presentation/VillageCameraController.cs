using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace RiverLord.Presentation
{
    public sealed class VillageCameraController : MonoBehaviour
    {
        public static VillageCameraController Instance { get; private set; }

        [SerializeField] private float panSpeed = 0.045f;
        [SerializeField] private float zoomSpeed = 0.08f;
        [SerializeField] private float minHeight = 10f;
        [SerializeField] private float maxHeight = 24f;
        [SerializeField] private Vector2 bounds = new Vector2(22f, 26f);

        private Camera _cam;
        private Vector3 _focus = new Vector3(0f, 0f, -2.2f);
        private float _height = 17.4f;
        private const float VillagePitch = 50f;
        private const float VillageFov = 32f;
        private Vector2 _lastPointer;
        private bool _dragging;
        private float _shakeTimer;
        private float _shakeAmp;
        private Vector3 _shakeOffset;
        private bool _cinematicLock;
        private bool _combatFraming;
        private Vector3 _combatLead;
        private Vector3 _combatBoss;

        public bool CinematicLock
        {
            get => _cinematicLock;
            set => _cinematicLock = value;
        }

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>() ?? Camera.main;
            if (_cam != null) _cam.fieldOfView = VillageFov;
        }

        private void Start()
        {
            SnapTransform();
        }

        private void SnapTransform()
        {
            Vector3 pos = VillageCameraPosition(_focus, _height);
            transform.position = pos;
            transform.LookAt(_focus + Vector3.up * 1.15f);
        }

        public void FocusOn(Vector3 world, bool instant = false)
        {
            _focus = new Vector3(world.x, 0f, world.z);
            if (instant) ApplyTransform();
        }

        public void SetCombatFraming(bool enabled)
        {
            _combatFraming = enabled;
            if (enabled)
            {
                _height = 8.1f;
            }
            else
            {
                _height = 17.4f;
                if (_cam != null) _cam.fieldOfView = VillageFov;
            }
        }

        public void SetCombatFocus(Vector3 lead, Vector3 boss)
        {
            _combatLead = lead;
            _combatBoss = boss;
            _focus = Vector3.Lerp(lead, boss, 0.42f);
            _focus.y = 0f;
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
            if (!_combatFraming) _cam.fieldOfView = VillageFov;

            if (!_cinematicLock && !_combatFraming) HandleInput();

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                _shakeOffset = Random.insideUnitSphere * _shakeAmp;
                _shakeOffset.z *= 0.4f;
            }
            else _shakeOffset = Vector3.zero;

            ApplyTransform();
        }

        public static bool IsPointerOverUI()
        {
            var es = EventSystem.current;
            if (es == null) return false;

            if (es.IsPointerOverGameObject()) return true;

            bool anyTouchPressed = false;
            if (Touchscreen.current != null)
            {
                var touches = Touchscreen.current.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    TouchControl touch = touches[i];
                    if (touch == null || !touch.press.isPressed) continue;
                    anyTouchPressed = true;
                    int fingerId = touch.touchId.ReadValue();
                    if (es.IsPointerOverGameObject(fingerId)) return true;
                    if (RaycastUi(es, touch.position.ReadValue())) return true;
                }
            }

            if (anyTouchPressed) return false;

            if (Pointer.current != null && RaycastUi(es, Pointer.current.position.ReadValue()))
            {
                return true;
            }

            if (Mouse.current != null && RaycastUi(es, Mouse.current.position.ReadValue()))
            {
                return true;
            }

            return false;
        }

        private static bool RaycastUi(EventSystem es, Vector2 screenPos)
        {
            if (es == null) return false;
            var data = new PointerEventData(es) { position = screenPos };
            var hits = new List<RaycastResult>();
            es.RaycastAll(data, hits);
            return hits.Count > 0;
        }

        private void HandleInput()
        {
            Vector2 pointer = Vector2.zero;
            bool pressed = false;
            bool held = false;
            float scroll = 0f;
            bool overUi = IsPointerOverUI();

            TouchControl activeA = null;
            TouchControl activeB = null;
            int activeTouchCount = 0;
            if (Touchscreen.current != null)
            {
                var touches = Touchscreen.current.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    TouchControl t = touches[i];
                    if (t == null || !t.press.isPressed) continue;
                    activeTouchCount++;
                    if (activeA == null) activeA = t;
                    else if (activeB == null) activeB = t;
                }
            }

            if (activeTouchCount >= 2 && activeA != null && activeB != null)
            {
                _dragging = false;
                if (!overUi)
                {
                    Vector2 posA = activeA.position.ReadValue();
                    Vector2 posB = activeB.position.ReadValue();
                    Vector2 prevA = posA - activeA.delta.ReadValue();
                    Vector2 prevB = posB - activeB.delta.ReadValue();
                    float prevDist = (prevA - prevB).magnitude;
                    float currDist = (posA - posB).magnitude;
                    _height = Mathf.Clamp(_height - (currDist - prevDist) * 0.02f, minHeight, maxHeight);
                }
                return;
            }

            if (activeTouchCount == 1 && activeA != null)
            {
                pointer = activeA.position.ReadValue();
                pressed = activeA.press.wasPressedThisFrame;
                held = true;
            }
            else if (Mouse.current != null)
            {
                pointer = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                held = Mouse.current.leftButton.isPressed;
                scroll = Mouse.current.scroll.ReadValue().y;
            }

            if (!overUi && Mathf.Abs(scroll) > 0.01f)
            {
                _height = Mathf.Clamp(_height - scroll * zoomSpeed * 0.02f, minHeight, maxHeight);
            }

            if (pressed)
            {
                _dragging = !overUi;
                _lastPointer = pointer;
            }
            if (!held) _dragging = false;
            if (_dragging && overUi)
            {
                _dragging = false;
            }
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
            if (_cinematicLock && !_combatFraming) return;

            Vector3 pos;
            Vector3 look;
            if (_combatFraming)
            {
                Vector3 mid = Vector3.Lerp(_combatLead, _combatBoss, 0.42f);
                pos = mid + new Vector3(4.8f, 7.6f, -6.4f) + _shakeOffset;
                look = mid + Vector3.up * 1.55f;
            }
            else
            {
                pos = VillageCameraPosition(_focus, _height) + _shakeOffset;
                look = _focus + Vector3.up * 1.15f;
            }

            transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-Time.deltaTime * 8f));
            transform.LookAt(look);
        }

        private static Vector3 VillageCameraPosition(Vector3 focus, float height)
        {
            float pitchRad = VillagePitch * Mathf.Deg2Rad;
            float back = height / Mathf.Tan(pitchRad);
            return focus + new Vector3(0f, height, -back);
        }
    }
}
