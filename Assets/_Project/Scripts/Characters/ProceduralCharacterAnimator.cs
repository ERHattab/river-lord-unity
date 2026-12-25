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
        Hit = 6,
        Skill = 7,
        Dodge = 8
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
        private float _skillTimer;
        private float _dodgeTimer;
        private bool _dead;
        private Vector3 _hipsBase;
        private Quaternion _rightArmBase = Quaternion.identity;
        private Quaternion _weaponBase = Quaternion.identity;
        private Quaternion _hipsRotBase = Quaternion.identity;
        private bool _basesCaptured;
        private Renderer[] _flashRenderers;
        private Color[] _flashColors;
        private GltfClipAnimator _clipAnimator;
        private bool _lunging;

        private void Start()
        {
            BindImportedRigIfNeeded();
            _clipAnimator = GetComponent<GltfClipAnimator>() ?? GetComponentInChildren<GltfClipAnimator>(true);
            if (hips != null) _hipsBase = hips.localPosition;
            CaptureBases();
            _flashRenderers = GetComponentsInChildren<Renderer>();
            _flashColors = new Color[_flashRenderers.Length];
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                var mat = _flashRenderers[i] != null ? _flashRenderers[i].sharedMaterial : null;
                if (mat != null && mat.HasProperty("_BaseColor")) _flashColors[i] = mat.GetColor("_BaseColor");
                else if (mat != null && mat.HasProperty("_Color")) _flashColors[i] = mat.GetColor("_Color");
                else if (mat != null && mat.HasProperty("baseColorFactor")) _flashColors[i] = mat.GetColor("baseColorFactor");
                else _flashColors[i] = Color.white;
            }
        }

        public void BindImportedRigIfNeeded()
        {
            if (rightUpperArm == null) rightUpperArm = FindBone("upperarm_r", "RightArm", "upper_arm_r", "mixamorig:RightArm", "Arm_R");
            if (leftUpperArm == null) leftUpperArm = FindBone("upperarm_l", "LeftArm", "upper_arm_l", "mixamorig:LeftArm", "Arm_L");
            if (rightLowerArm == null) rightLowerArm = FindBone("lowerarm_r", "RightForeArm", "lower_arm_r", "mixamorig:RightForeArm");
            if (leftLowerArm == null) leftLowerArm = FindBone("lowerarm_l", "LeftForeArm", "lower_arm_l", "mixamorig:LeftForeArm");
            if (hips == null) hips = FindBone("pelvis", "Hips", "hips", "Pelvis", "Root");
            if (torso == null) torso = FindBone("spine_02", "spine_01", "Spine", "Chest", "Torso");
            if (head == null) head = FindBone("Head", "head");
            if (leftUpperLeg == null) leftUpperLeg = FindBone("thigh_l", "LeftUpLeg", "upperleg_l");
            if (rightUpperLeg == null) rightUpperLeg = FindBone("thigh_r", "RightUpLeg", "upperleg_r");
            if (weapon == null)
            {
                weapon = FindBone("Sword_Bronze", "Weapon_Sword", "weapon", "sword");
            }
        }

        public void SetLocomotion(float speed)
        {
            moveSpeed = speed;
            if (_dead) return;
            EnsureClipAnimator();
            if (state == CharacterAnimState.Attack || state == CharacterAnimState.Hit || state == CharacterAnimState.Gather
                || state == CharacterAnimState.Skill || state == CharacterAnimState.Dodge) return;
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
            BindImportedRigIfNeeded();
            CaptureBases();
            state = CharacterAnimState.Attack;
            _attackTimer = 0.42f;
            BeginLunge(0.55f);
            EnsureClipAnimator();
            _clipAnimator?.PlayAttack();
        }

        public void PlaySkill()
        {
            if (_dead) return;
            BindImportedRigIfNeeded();
            CaptureBases();
            state = CharacterAnimState.Skill;
            _skillTimer = 0.62f;
            BeginLunge(0.85f);
            EnsureClipAnimator();
            _clipAnimator?.PlayAttack();
        }

        public void PlayDodge()
        {
            if (_dead) return;
            BindImportedRigIfNeeded();
            CaptureBases();
            state = CharacterAnimState.Dodge;
            _dodgeTimer = 0.28f;
            EnsureClipAnimator();
            _clipAnimator?.PlayMove();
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
            BindImportedRigIfNeeded();

            bool clipsPlaying = _clipAnimator != null && _clipAnimator.HasClips;
            if (clipsPlaying)
            {
                TickClipTimersAndFlash();
                TickLunge();
                return;
            }

            TickProceduralBody();
            TickLunge();
        }

        private void LateUpdate()
        {
            if (_dead) return;
            if (_clipAnimator == null || !_clipAnimator.HasClips) return;
            ApplyCombatOverlay();
        }

        private void TickProceduralBody()
        {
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
                ApplyArmSwing(slash, 0f);
                if (_attackTimer <= 0f) state = CharacterAnimState.Idle;
            }
            else if (state == CharacterAnimState.Skill)
            {
                _skillTimer -= dt;
                float t = 1f - Mathf.Clamp01(_skillTimer / 0.62f);
                float slash = Mathf.Sin(t * Mathf.PI) * 160f;
                ApplyArmSwing(slash, t * 360f);
                if (hips != null) hips.localRotation = _hipsRotBase * Quaternion.Euler(0f, t * 360f, 0f);
                if (_skillTimer <= 0f)
                {
                    if (hips != null) hips.localRotation = _hipsRotBase;
                    state = CharacterAnimState.Idle;
                }
            }
            else if (state == CharacterAnimState.Dodge)
            {
                _dodgeTimer -= dt;
                float t = 1f - Mathf.Clamp01(_dodgeTimer / 0.28f);
                if (hips != null) hips.localRotation = _hipsRotBase * Quaternion.Euler(18f * Mathf.Sin(t * Mathf.PI), 0f, 22f * Mathf.Sin(t * Mathf.PI));
                if (_dodgeTimer <= 0f)
                {
                    if (hips != null) hips.localRotation = _hipsRotBase;
                    state = CharacterAnimState.Idle;
                }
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
            if (hips != null && state != CharacterAnimState.Skill && state != CharacterAnimState.Dodge)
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

        private void ApplyCombatOverlay()
        {
            if (state == CharacterAnimState.Attack && _attackTimer > 0f)
            {
                float t = 1f - Mathf.Clamp01(_attackTimer / 0.42f);
                float slash = Mathf.Sin(t * Mathf.PI) * 110f;
                ApplyArmSwing(slash, 0f);
            }
            else if (state == CharacterAnimState.Skill && _skillTimer > 0f)
            {
                float t = 1f - Mathf.Clamp01(_skillTimer / 0.62f);
                float slash = Mathf.Sin(t * Mathf.PI) * 160f;
                ApplyArmSwing(slash, t * 220f);
            }
            else if (state == CharacterAnimState.Dodge && _dodgeTimer > 0f)
            {
                float t = 1f - Mathf.Clamp01(_dodgeTimer / 0.28f);
                transform.Rotate(0f, 0f, 18f * Mathf.Sin(t * Mathf.PI) * Time.deltaTime * 8f, Space.Self);
            }
            else if ((state == CharacterAnimState.Walk || state == CharacterAnimState.Run) && moveSpeed > 0.15f)
            {
                _phase += Time.deltaTime * (state == CharacterAnimState.Run ? 11f : 7.2f);
                float s = Mathf.Sin(_phase);
                if (leftUpperLeg != null) leftUpperLeg.localRotation *= Quaternion.Euler(s * 8f, 0f, 0f);
                if (rightUpperLeg != null) rightUpperLeg.localRotation *= Quaternion.Euler(-s * 8f, 0f, 0f);
            }
        }

        private void ApplyArmSwing(float slash, float yaw)
        {
            if (rightUpperArm != null)
            {
                rightUpperArm.localRotation = _rightArmBase * Quaternion.Euler(-20f - slash, yaw * 0.15f, -18f);
            }
            if (rightLowerArm != null) rightLowerArm.localRotation = Quaternion.Euler(-slash * 0.35f, 0f, 0f);
            if (weapon != null)
            {
                weapon.localRotation = _weaponBase * Quaternion.Euler(-slash * 0.85f, yaw * 0.25f, slash * 0.2f);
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

            if (_skillTimer > 0f)
            {
                _skillTimer -= dt;
                if (_skillTimer <= 0f)
                {
                    _skillTimer = 0f;
                    if (state == CharacterAnimState.Skill)
                    {
                        state = CharacterAnimState.Idle;
                        recovered = true;
                    }
                }
            }

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= dt;
                if (_dodgeTimer <= 0f)
                {
                    _dodgeTimer = 0f;
                    if (state == CharacterAnimState.Dodge)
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
                RestoreOverlayBases();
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

        private void BeginLunge(float distance)
        {
            _lunging = true;
            transform.position += transform.forward * Mathf.Min(0.35f, distance * 0.35f);
        }

        private void TickLunge()
        {
            if (!_lunging) return;
            if (state != CharacterAnimState.Attack && state != CharacterAnimState.Skill)
            {
                _lunging = false;
            }
        }

        private void CaptureBases()
        {
            if (_basesCaptured) return;
            if (rightUpperArm != null) _rightArmBase = rightUpperArm.localRotation;
            if (weapon != null) _weaponBase = weapon.localRotation;
            if (hips != null)
            {
                _hipsBase = hips.localPosition;
                _hipsRotBase = hips.localRotation;
            }
            _basesCaptured = rightUpperArm != null || weapon != null || hips != null;
        }

        private void RestoreOverlayBases()
        {
            if (rightUpperArm != null) rightUpperArm.localRotation = _rightArmBase;
            if (weapon != null) weapon.localRotation = _weaponBase;
        }

        private void ApplyFlash(bool on)
        {
            if (_flashRenderers == null) return;
            for (int i = 0; i < _flashRenderers.Length; i++)
            {
                if (_flashRenderers[i] == null) continue;
                var mat = _flashRenderers[i].material;
                if (mat == null) continue;
                Color col = on ? new Color(1f, 0.92f, 0.82f, 1f) : _flashColors[i];
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                else if (mat.HasProperty("baseColorFactor")) mat.SetColor("baseColorFactor", col);
                else mat.color = col;
            }
        }

        private Transform FindBone(params string[] names)
        {
            if (names == null) return null;
            for (int i = 0; i < names.Length; i++)
            {
                var found = FindDeep(transform, names[i]);
                if (found != null) return found;
            }
            return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            if (string.Equals(root.name, name, System.StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
