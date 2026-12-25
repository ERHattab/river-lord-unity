using UnityEngine;
using RiverLord.Presentation;

namespace RiverLord.Characters
{
    public enum CharacterAnimState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Attack = 3,
        Gather = 4,
        Flee = 5,
        Hit = 6
    }

    public sealed class ProceduralCharacterAnimator : MonoBehaviour
    {
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform leftUpperArm;
        public Transform rightUpperArm;
        public Transform leftLowerArm;
        public Transform rightLowerArm;
        public Transform leftUpperLeg;
        public Transform rightUpperLeg;
        public Transform leftLowerLeg;
        public Transform rightLowerLeg;
        public Transform cape;
        public Transform weapon;
        public CharacterAnimState state = CharacterAnimState.Idle;
        public float moveSpeed;

        private float _phase;
        private float _attackTimer;
        private float _hitTimer;
        private bool _dead;
        private Vector3 _hipsBase;
        private Renderer[] _flashRenderers;
        private Color[] _flashColors;
        private GltfClipAnimator _clipAnimator;

        private void Start()
        {
            _clipAnimator = GetComponent<GltfClipAnimator>() ?? GetComponentInChildren<GltfClipAnimator>(true);
            if (hips != null) _hipsBase = hips.localPosition;
            _flashRenderers = GetComponentsInChildren<Renderer>();
            _flashColors = new Color[_flashRenderers.Length];
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                var mat = _flashRenderers[i] != null ? _flashRenderers[i].material : null;
                _flashColors[i] = mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            }
        }

        public void SetLocomotion(float speed)
        {
            moveSpeed = speed;
            if (_dead) return;
            EnsureClipAnimator();
            if (state == CharacterAnimState.Attack || state == CharacterAnimState.Hit || state == CharacterAnimState.Gather) return;
            if (speed > 3.2f) state = CharacterAnimState.Run;
            else if (speed > 0.15f) state = CharacterAnimState.Walk;
            else if (state != CharacterAnimState.Flee) state = CharacterAnimState.Idle;
            if (_clipAnimator != null)
            {
                if (state == CharacterAnimState.Walk || state == CharacterAnimState.Run || state == CharacterAnimState.Flee)
                    _clipAnimator.PlayMove();
                else
                    _clipAnimator.PlayIdle();
            }
        }

        public void PlayAttack()
        {
            if (_dead) return;
            state = CharacterAnimState.Attack;
            _attackTimer = 0.42f;
            EnsureClipAnimator();
            _clipAnimator?.PlayAttack();
        }

        public void PlayGather()
        {
            if (_dead) return;
            state = CharacterAnimState.Gather;
            EnsureClipAnimator();
            _clipAnimator?.PlayAttack();
        }

        public void PlayFlee()
        {
            if (_dead) return;
            state = CharacterAnimState.Flee;
            EnsureClipAnimator();
            _clipAnimator?.PlayMove();
        }

        public void PlayHit()
        {
            if (_dead) return;
            state = CharacterAnimState.Hit;
            _hitTimer = 0.22f;
            EnsureClipAnimator();
            _clipAnimator?.PlayHit();
        }

        public void PlayIdle()
        {
            if (_dead) return;
            state = CharacterAnimState.Idle;
            _attackTimer = 0f;
            _hitTimer = 0f;
            EnsureClipAnimator();
            _clipAnimator?.PlayIdle();
        }

        public void PlayDeath()
        {
            _dead = true;
            _attackTimer = 0f;
            _hitTimer = 0f;
            state = CharacterAnimState.Idle;
            ApplyFlash(false);
            EnsureClipAnimator();
            _clipAnimator?.PlayDeath();
        }

        private void EnsureClipAnimator()
        {
            if (_clipAnimator == null)
            {
                _clipAnimator = GetComponent<GltfClipAnimator>() ?? GetComponentInChildren<GltfClipAnimator>(true);
            }
        }

        private void Update()
        {
            if (_dead) return;
            EnsureClipAnimator();
            if (_clipAnimator != null && _clipAnimator.HasClips)
            {
                TickClipTimersAndFlash();
                return;
            }

            float dt = Time.deltaTime;
            float cadence = state == CharacterAnimState.Run || state == CharacterAnimState.Flee ? 11f : 7.2f;
            _phase += dt * (state == CharacterAnimState.Idle ? 1.8f : cadence);

            float swing = 0f;
            if (state == CharacterAnimState.Walk) swing = 28f;
            else if (state == CharacterAnimState.Run || state == CharacterAnimState.Flee) swing = 42f;
            else if (state == CharacterAnimState.Gather) swing = 18f;

            float s = Mathf.Sin(_phase);
            float c = Mathf.Cos(_phase);

            if (leftUpperLeg != null) leftUpperLeg.localRotation = Quaternion.Euler(s * swing, 0f, 0f);
            if (rightUpperLeg != null) rightUpperLeg.localRotation = Quaternion.Euler(-s * swing, 0f, 0f);
            if (leftLowerLeg != null) leftLowerLeg.localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * swing * 0.7f, 0f, 0f);
            if (rightLowerLeg != null) rightLowerLeg.localRotation = Quaternion.Euler(Mathf.Max(0f, s) * swing * 0.7f, 0f, 0f);

            if (state == CharacterAnimState.Attack)
            {
                _attackTimer -= dt;
                float t = 1f - Mathf.Clamp01(_attackTimer / 0.42f);
                float slash = Mathf.Sin(t * Mathf.PI) * 110f;
                if (rightUpperArm != null) rightUpperArm.localRotation = Quaternion.Euler(-20f - slash, 0f, -18f);
                if (rightLowerArm != null) rightLowerArm.localRotation = Quaternion.Euler(-slash * 0.35f, 0f, 0f);
                if (_attackTimer <= 0f) state = CharacterAnimState.Idle;
            }
            else if (state == CharacterAnimState.Gather)
            {
                float chop = Mathf.Abs(Mathf.Sin(_phase * 1.4f)) * 70f;
                if (rightUpperArm != null) rightUpperArm.localRotation = Quaternion.Euler(-30f - chop, 0f, 10f);
                if (leftUpperArm != null) leftUpperArm.localRotation = Quaternion.Euler(-20f, 0f, -12f);
            }
            else
            {
                if (leftUpperArm != null) leftUpperArm.localRotation = Quaternion.Euler(-s * swing * 0.85f, 0f, 8f);
                if (rightUpperArm != null) rightUpperArm.localRotation = Quaternion.Euler(s * swing * 0.85f, 0f, -8f);
                if (leftLowerArm != null) leftLowerArm.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                if (rightLowerArm != null) rightLowerArm.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }

            float breath = Mathf.Sin(_phase * 0.55f) * 0.015f;
            if (hips != null)
            {
                float bob = (state == CharacterAnimState.Idle) ? breath : Mathf.Abs(s) * 0.045f;
                hips.localPosition = _hipsBase + Vector3.up * bob;
            }
            if (torso != null) torso.localRotation = Quaternion.Euler(breath * 40f, s * 4f, 0f);
            if (head != null) head.localRotation = Quaternion.Euler(Mathf.Sin(_phase * 0.4f) * 3f, Mathf.Sin(_phase * 0.25f) * 6f, 0f);
            if (cape != null) cape.localRotation = Quaternion.Euler(8f + Mathf.Abs(s) * 10f, 0f, c * 4f);

            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                ApplyFlash(true);
                transform.position += -transform.forward * dt * 1.6f;
                if (_hitTimer <= 0f)
                {
                    ApplyFlash(false);
                    if (state == CharacterAnimState.Hit) state = CharacterAnimState.Idle;
                }
            }
        }

        private void TickClipTimersAndFlash()
        {
            float dt = Time.deltaTime;
            bool recovered = false;

            if (_attackTimer > 0f)
            {
                _attackTimer -= dt;
                if (_attackTimer <= 0f)
                {
                    _attackTimer = 0f;
                    if (state == CharacterAnimState.Attack)
                    {
                        state = CharacterAnimState.Idle;
                        recovered = true;
                    }
                }
            }

            if (_hitTimer > 0f)
            {
                _hitTimer -= dt;
                ApplyFlash(true);
                transform.position += -transform.forward * dt * 1.6f;
                if (_hitTimer <= 0f)
                {
                    _hitTimer = 0f;
                    ApplyFlash(false);
                    if (state == CharacterAnimState.Hit)
                    {
                        state = CharacterAnimState.Idle;
                        recovered = true;
                    }
                }
            }

            if (recovered)
            {
                if (moveSpeed > 0.15f)
                {
                    SetLocomotion(moveSpeed);
                }
                else
                {
                    _clipAnimator?.PlayIdle();
                }
            }
        }

        private void ApplyFlash(bool on)
        {
            if (_flashRenderers == null) return;
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                if (_flashRenderers[i] == null) continue;
                var mat = _flashRenderers[i].material;
                if (mat == null) continue;
                Color col = on ? Color.white : _flashColors[i];
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                else mat.color = col;
            }
        }
    }
}
