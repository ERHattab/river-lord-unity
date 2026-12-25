using System.Collections.Generic;
using UnityEngine;
using RiverLord.Core;

namespace RiverLord.UI
{
    public sealed class GuideTargetMarker : MonoBehaviour
    {
        public string targetId;

        private void Start()
        {
            var router = Object.FindFirstObjectByType<OneTapGuideRouter>();
            router?.RegisterTarget(targetId, transform);
        }
    }

    /// <summary>
    /// Renders a glowing golden ground breadcrumb trail from the player's Lord / Hearth
    /// to the active objective target and powers the one-tap "Git ▸" prerequisite router
    /// so players never hit a dead click.
    /// </summary>
    public sealed class OneTapGuideRouter : MonoBehaviour
    {
        [SerializeField] private LineRenderer breadcrumbLine;
        [SerializeField] private Transform originTransform;
        [SerializeField] private float yOffset = 0.25f;
        [SerializeField] private float pulseSpeed = 3.2f;

        private readonly Dictionary<string, Transform> _targets = new Dictionary<string, Transform>();
        private Transform _activeTarget;
        private GameObject _groundRing;

        public void SetReferences(LineRenderer line, Transform origin)
        {
            breadcrumbLine = line;
            originTransform = origin;
        }

        public void RegisterTarget(string targetId, Transform targetTransform)
        {
            if (!string.IsNullOrEmpty(targetId) && targetTransform != null)
            {
                _targets[targetId] = targetTransform;
            }
        }

        public bool RouteToTarget(string targetId, string reasonLabelTr = null)
        {
            if (!_targets.TryGetValue(targetId, out var target) || target == null)
            {
                GameEvents.RaiseToast("Hedef bölge haritada hazırlanıyor...");
                return false;
            }

            _activeTarget = target;
            EnsureGroundRing(target.position);
            if (breadcrumbLine != null) breadcrumbLine.enabled = true;

            var villageCam = RiverLord.Presentation.VillageCameraController.Instance;
            if (villageCam != null)
            {
                villageCam.FocusOn(target.position);
            }
            else
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 camPos = cam.transform.position;
                    cam.transform.position = new Vector3(target.position.x, camPos.y, target.position.z - 12f);
                    cam.transform.LookAt(target.position);
                }
            }

            if (!string.IsNullOrEmpty(reasonLabelTr))
            {
                GameEvents.RaiseToast($"Yönlendirildi ▸ {reasonLabelTr}");
            }
            return true;
        }

        public void ClearRoute()
        {
            _activeTarget = null;
            if (breadcrumbLine != null) breadcrumbLine.enabled = false;
            if (_groundRing != null) _groundRing.SetActive(false);
        }

        private void Update()
        {
            if (_activeTarget == null || breadcrumbLine == null || originTransform == null) return;

            Vector3 start = originTransform.position + Vector3.up * yOffset;
            Vector3 end = _activeTarget.position + Vector3.up * yOffset;
            const int segments = 12;
            breadcrumbLine.positionCount = segments;

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
                breadcrumbLine.SetPosition(i, p);
            }

            float width = 0.22f + Mathf.Sin(Time.time * pulseSpeed) * 0.06f;
            breadcrumbLine.startWidth = width;
            breadcrumbLine.endWidth = width * 0.7f;

            if (_groundRing != null && _activeTarget != null)
            {
                _groundRing.SetActive(true);
                _groundRing.transform.position = _activeTarget.position + Vector3.up * 0.08f;
                float pulse = 1.6f + Mathf.Sin(Time.time * pulseSpeed) * 0.25f;
                _groundRing.transform.localScale = new Vector3(pulse, 0.04f, pulse);
            }
        }

        private void EnsureGroundRing(Vector3 world)
        {
            if (_groundRing == null)
            {
                _groundRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _groundRing.name = "QuestPulseRing";
                Object.Destroy(_groundRing.GetComponent<Collider>());
                var rend = _groundRing.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.sharedMaterial = RiverLord.World.StudioMaterials.Lit("quest_ring", new Color(0.72f, 0.60f, 0.28f), 0.04f, 0.25f);
                }
            }
            _groundRing.SetActive(true);
            _groundRing.transform.position = world + Vector3.up * 0.08f;
        }
    }
}
