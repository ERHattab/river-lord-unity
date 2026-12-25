using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using RiverLord.Buildings;
using RiverLord.Characters;
using RiverLord.Core;
using RiverLord.UI;

namespace RiverLord.Presentation
{
    public sealed class VillageInteractionController : MonoBehaviour
    {
        private Vector2 _downPos;
        private bool _down;

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameFlowState.Cutscene) return;
            if (BossEncounterDirectorBusy()) return;

            Vector2 pos = Vector2.zero;
            bool pressed = false;
            bool released = false;

            bool touchActive = Touchscreen.current != null &&
                (Touchscreen.current.primaryTouch.press.isPressed
                 || Touchscreen.current.primaryTouch.press.wasPressedThisFrame
                 || Touchscreen.current.primaryTouch.press.wasReleasedThisFrame);

            if (touchActive)
            {
                var t = Touchscreen.current.primaryTouch;
                pos = t.position.ReadValue();
                pressed = t.press.wasPressedThisFrame;
                released = t.press.wasReleasedThisFrame;
            }
            else if (Mouse.current != null)
            {
                pos = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                released = Mouse.current.leftButton.wasReleasedThisFrame;
            }

            if (pressed)
            {
                _down = true;
                _downPos = pos;
            }

            if (released && _down)
            {
                _down = false;
                if ((pos - _downPos).sqrMagnitude > 180f) return;
                if (VillageCameraController.IsPointerOverUI()) return;
                TrySelect(pos);
            }
        }

        private static bool BossEncounterDirectorBusy()
        {
            var boss = Object.FindFirstObjectByType<RiverLord.Combat.BossEncounterDirector>();
            return boss != null && boss.IsFighting;
        }

        private void TrySelect(Vector2 screen)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 180f)) return;

            GameManager.Instance?.Audio?.PlaySfx("click");

            var building = hit.collider.GetComponentInParent<BuildingVisualAnchor>();
            if (building != null)
            {
                VillageCameraController.Instance?.FocusOn(building.transform.position);
                VillageHudDirector.Instance?.OpenBuildingRadial(building.buildingId);
                Object.FindFirstObjectByType<UIPanelController>()?.PulseSelection();
                return;
            }

            var marker = hit.collider.GetComponentInParent<ExpansionClickMarker>();
            if (marker != null)
            {
                marker.HandleClick();
                return;
            }

            var rig = hit.collider.GetComponentInParent<CharacterRig>();
            if (rig != null)
            {
                VillageCameraController.Instance?.FocusOn(rig.transform.position);
                VillageHudDirector.Instance?.OpenHeroDetail(rig.characterId);
            }
        }
    }

    public sealed class ExpansionClickMarker : MonoBehaviour
    {
        public int stage;
        public string displayNameTr;

        public void HandleClick()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            int current = gm.Territory != null ? gm.Territory.CurrentStage : 0;
            if (current >= stage)
            {
                GameEvents.RaiseToast($"{displayNameTr} zaten açık.");
                VillageCameraController.Instance?.FocusOn(transform.position);
                return;
            }

            GameEvents.RaiseToast($"{displayNameTr} için Beylik gücünü yükselt.");
            Object.FindFirstObjectByType<OneTapGuideRouter>()?.RouteToTarget("well", displayNameTr);
            VillageCameraController.Instance?.FocusOn(transform.position);
        }
    }
}
