using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Characters;
using RiverLord.Core;
using RiverLord.Presentation;
using RiverLord.UI;

namespace RiverLord.Combat
{
    /// <summary>
    /// Active multi-phase boss & escort encounter in the live valley:
    /// rotates all 5 boss GLBs and 3 escort enemy GLBs, gives the player direct
    /// virtual-joystick + Attack/Dodge/Skill control over the lead hero (with an
    /// optional Oto Savaş toggle), telegraph rings, slash trails, and phase scaling.
    /// </summary>
    public sealed class BossEncounterDirector : MonoBehaviour
    {
        public static BossEncounterDirector Instance { get; private set; }

        public bool IsFighting { get; private set; }

        private sealed class MinionUnit
        {
            public CharacterRig Rig;
            public float Hp;
            public float MaxHp;
            public float AttackCooldown;
            public bool Dead;
        }

        private static readonly (string id, string titleTr)[] BossRotation =
        {
            ("boss_wyvern", "Nehir Ejderi"),
            ("boss_yeti", "Buzul Devi"),
            ("boss_dragon", "Kızıl Kadim Ejder"),
            ("boss_demon_lord", "Kara Baraj Beyi"),
            ("boss_demon_warlord", "Demir Savaş Lordu"),
        };

        private static readonly string[] EscortPool =
        {
            "enemy_orc_warrior",
            "enemy_skeleton_knight",
            "enemy_skeleton_mage",
        };

        private CharacterRig _boss;
        private CharacterRig[] _heroes;
        private readonly List<MinionUnit> _minions = new List<MinionUnit>();
        private BossTelegraphController _telegraph;
        private CombatJoystickHUD _joystickHud;
        private GameObject _hud;
        private Image _hpFill;
        private Text _hpLabel;
        private Text _phaseLabel;
        private float _hp = 1f;
        private float _heroHp = 1f;
        private int _phase = 1;
        private Transform _world;
        private int _stageNumber;
        private int _encounterCount;
        private string _activeBossId = "boss_wyvern";
        private string _activeBossTitle = "Kaynak Bekçisi";

        private float _playerAttackCd;
        private float _dodgeCd;
        private float _skillCd;
        private float _dodgeInvulnTimer;
        private Vector3 _dashVelocity;
        private float _dashTimer;
        private Vector3 _activeTelegraphCenter;
        private bool _telegraphActive;

        private const float DodgeCooldownSeconds = 1.8f;
        private const float SkillCooldownSeconds = 6.0f;
        private const float HeroMoveSpeed = 6.2f;
        private const float ArenaMinX = -8.5f;
        private const float ArenaMaxX = 8.5f;
        private const float ArenaMinZ = 7.5f;
        private const float ArenaMaxZ = 20.5f;

        private void Awake()
        {
            Instance = this;
        }

        public void BindWorld(Transform world) => _world = world;

        public void StartEncounter(int stageNumber)
        {
            if (IsFighting) return;
            _stageNumber = stageNumber;
            StartCoroutine(RunEncounter());
        }

        private IEnumerator RunEncounter()
        {
            IsFighting = true;
            GameManager.Instance?.SetCutsceneState(true);
            GameManager.Instance?.Audio?.PlayBattleMusic();
            if (VillageCameraController.Instance != null)
            {
                VillageCameraController.Instance.CinematicLock = true;
                VillageCameraController.Instance.FocusOn(new Vector3(0f, 0f, 14f));
            }

            SelectBossForStage();
            EnsureHud();
            _hud.SetActive(true);
            EnsureJoystickHud();
            if (_joystickHud != null)
            {
                _joystickHud.SetAutoCombat(false);
                _joystickHud.SetVisible(true);
            }

            _hp = 1f;
            _heroHp = 1f;
            _phase = 1;
            _playerAttackCd = 0f;
            _dodgeCd = 0f;
            _skillCd = 0f;
            _dodgeInvulnTimer = 0f;
            _dashTimer = 0f;
            _telegraphActive = false;
            RefreshHud();

            Transform worldParent = _world != null ? _world : transform;
            Vector3 bossPos = new Vector3(0f, 0f, 16.5f);
            _boss = ProceduralCharacterFactory.BuildBoss(worldParent, _activeBossId, bossPos);
            CombatVfx.AttachSlashTrail(_boss.weapon);

            // Lead hero (index 0) is player-steered via virtual joystick; squadmates fight alongside.
            _heroes = new[]
            {
                ProceduralCharacterFactory.Spawn(worldParent, "alparslan", new Vector3(0f, 0f, 11.4f), mounted: true),
                ProceduralCharacterFactory.Spawn(worldParent, "lord", new Vector3(-2.6f, 0f, 11.8f), mounted: true),
                ProceduralCharacterFactory.Spawn(worldParent, "sera", new Vector3(-4.0f, 0f, 10.6f)),
                ProceduralCharacterFactory.Spawn(worldParent, "bram", new Vector3(3.4f, 0f, 11.2f)),
            };
            for (int i = 0; i < _heroes.Length; i++) CombatVfx.AttachSlashTrail(_heroes[i].weapon);

            SpawnEscortWave(worldParent, bossPos);

            var telegraphGo = new GameObject("BossTelegraph");
            telegraphGo.transform.SetParent(worldParent, false);
            _telegraph = telegraphGo.AddComponent<BossTelegraphController>();
            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outer.name = "OuterRing";
            outer.transform.SetParent(telegraphGo.transform, false);
            outer.GetComponent<Renderer>().sharedMaterial = World.StudioMaterials.Emissive("tele_outer", new Color(0.78f, 0.22f, 0.14f), new Color(0.78f, 0.16f, 0.08f), 1.4f);
            Destroy(outer.GetComponent<Collider>());
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "InnerFill";
            inner.transform.SetParent(telegraphGo.transform, false);
            inner.GetComponent<Renderer>().sharedMaterial = World.StudioMaterials.Emissive("tele_inner", new Color(0.92f, 0.32f, 0.12f), new Color(0.92f, 0.24f, 0.08f), 1.7f);
            Destroy(inner.GetComponent<Collider>());
            _telegraph.ResetEncounter(_activeBossId);

            Object.FindFirstObjectByType<Cutscenes.OpeningCinematicDirector>()?.PlayMiniBeat(
                "Boss", _activeBossTitle, "Bu nehir Kara Baraj'a aittir! Diz çökün!", "keeper");

            float allyAttackTimer = 1.2f;
            float slamTimer = 3.8f;
            while (_hp > 0f)
            {
                float dt = Time.deltaTime;
                _playerAttackCd = Mathf.Max(0f, _playerAttackCd - dt);
                _dodgeCd = Mathf.Max(0f, _dodgeCd - dt);
                _skillCd = Mathf.Max(0f, _skillCd - dt);
                _dodgeInvulnTimer = Mathf.Max(0f, _dodgeInvulnTimer - dt);

                UpdateLeadHeroControl(dt);
                UpdateSquadAndBossMovement(dt);
                UpdateMinions(dt);
                UpdateCombatCamera(dt);

                allyAttackTimer -= dt;
                if (allyAttackTimer <= 0f)
                {
                    allyAttackTimer = _phase >= 3 ? 0.72f : 1.05f;
                    AllyHeroStrike();
                }

                if (_joystickHud != null && _joystickHud.AutoCombatEnabled)
                {
                    if (_playerAttackCd <= 0f) PerformPlayerAttack();
                    if (_skillCd <= 0f) PerformPlayerSkill();
                }

                slamTimer -= dt;
                if (slamTimer <= 0f && !_telegraphActive)
                {
                    slamTimer = _phase >= 3 ? 3.0f : 4.4f;
                    StartCoroutine(BossSlam());
                }

                _telegraph.ReportBossHealthNormalized(_hp);
                UpdatePhase();
                RefreshHud();
                yield return null;
            }

            yield return VictoryRoutine();
        }

        private void SelectBossForStage()
        {
            int tier = Mathf.Max(0, (_stageNumber - 1) / 8);
            int idx = (tier + _encounterCount) % BossRotation.Length;
            _encounterCount++;
            _activeBossId = BossRotation[idx].id;
            _activeBossTitle = BossRotation[idx].titleTr;
        }

        private void SpawnEscortWave(Transform parent, Vector3 bossPos)
        {
            _minions.Clear();
            Vector3[] offsets =
            {
                new Vector3(-4.2f, 0f, -1.6f),
                new Vector3(4.2f, 0f, -1.6f),
                new Vector3(0f, 0f, -2.6f),
            };
            for (int i = 0; i < EscortPool.Length; i++)
            {
                string enemyId = EscortPool[i];
                var rig = ProceduralCharacterFactory.Spawn(parent, enemyId, bossPos + offsets[i], mounted: false);
                if (rig == null) continue;
                CombatVfx.AttachSlashTrail(rig.weapon);
                _minions.Add(new MinionUnit
                {
                    Rig = rig,
                    Hp = 100f,
                    MaxHp = 100f,
                    AttackCooldown = 1.6f + i * 0.45f,
                    Dead = false,
                });
            }
        }

        private void UpdateLeadHeroControl(float dt)
        {
            if (_heroes == null || _heroes.Length == 0 || _heroes[0] == null) return;
            var lead = _heroes[0];
            Vector3 moveDir = Vector3.zero;

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                Vector3 nextDash = lead.transform.position + _dashVelocity * dt;
                nextDash.x = Mathf.Clamp(nextDash.x, ArenaMinX, ArenaMaxX);
                nextDash.z = Mathf.Clamp(nextDash.z, ArenaMinZ, ArenaMaxZ);
                lead.transform.position = nextDash;
                lead.animator?.SetLocomotion(HeroMoveSpeed * 1.4f);
                if (lead.mount != null) lead.mount.moving = true;
                return;
            }

            if (_joystickHud != null && _joystickHud.AutoCombatEnabled && _boss != null)
            {
                Vector3 toBoss = _boss.transform.position - lead.transform.position;
                toBoss.y = 0f;
                if (_telegraphActive && Vector3.Distance(lead.transform.position, _activeTelegraphCenter) < 4.5f)
                {
                    Vector3 away = (lead.transform.position - _activeTelegraphCenter);
                    away.y = 0f;
                    moveDir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
                }
                else if (toBoss.magnitude > 3.1f)
                {
                    moveDir = toBoss.normalized;
                }
            }
            else if (_joystickHud != null)
            {
                Vector2 stick = _joystickHud.MoveInput;
                if (stick.sqrMagnitude > 0.02f)
                {
                    moveDir = new Vector3(stick.x, 0f, stick.y);
                }
            }

            float speed = moveDir.magnitude * HeroMoveSpeed;
            if (speed > 0.1f)
            {
                Vector3 next = lead.transform.position + moveDir * (HeroMoveSpeed * dt);
                next.x = Mathf.Clamp(next.x, ArenaMinX, ArenaMaxX);
                next.z = Mathf.Clamp(next.z, ArenaMinZ, ArenaMaxZ);
                lead.transform.position = next;
                Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized);
                lead.transform.rotation = Quaternion.Slerp(lead.transform.rotation, targetRot, dt * 10f);
                lead.animator?.SetLocomotion(speed);
                if (lead.mount != null) lead.mount.moving = true;
            }
            else
            {
                if (_boss != null)
                {
                    Vector3 lookBoss = _boss.transform.position - lead.transform.position;
                    lookBoss.y = 0f;
                    if (lookBoss.sqrMagnitude > 0.01f)
                    {
                        lead.transform.rotation = Quaternion.Slerp(lead.transform.rotation, Quaternion.LookRotation(lookBoss), dt * 6f);
                    }
                }
                lead.animator?.SetLocomotion(0f);
                if (lead.mount != null) lead.mount.moving = false;
            }
        }

        private void UpdateSquadAndBossMovement(float dt)
        {
            if (_boss == null || _heroes == null) return;
            var lead = _heroes.Length > 0 ? _heroes[0] : null;
            if (lead != null)
            {
                Vector3 bossLook = lead.transform.position - _boss.transform.position;
                bossLook.y = 0f;
                if (bossLook.sqrMagnitude > 0.01f)
                {
                    _boss.transform.rotation = Quaternion.Slerp(_boss.transform.rotation, Quaternion.LookRotation(bossLook), dt * 3.5f);
                }
            }

            for (int i = 1; i < _heroes.Length; i++)
            {
                var ally = _heroes[i];
                if (ally == null) continue;
                Vector3 dir = _boss.transform.position - ally.transform.position;
                dir.y = 0f;
                float dist = dir.magnitude;
                if (dist > 4.2f)
                {
                    ally.transform.position += dir.normalized * (3.2f * dt);
                    ally.animator?.SetLocomotion(3.2f);
                    if (ally.mount != null) ally.mount.moving = true;
                }
                else
                {
                    ally.animator?.SetLocomotion(0f);
                    if (ally.mount != null) ally.mount.moving = false;
                }
                if (dir.sqrMagnitude > 0.01f)
                {
                    ally.transform.rotation = Quaternion.Slerp(ally.transform.rotation, Quaternion.LookRotation(dir), dt * 5f);
                }
            }
        }

        private void UpdateMinions(float dt)
        {
            var lead = _heroes != null && _heroes.Length > 0 ? _heroes[0] : null;
            if (lead == null) return;

            for (int i = 0; i < _minions.Count; i++)
            {
                var m = _minions[i];
                if (m == null || m.Dead || m.Rig == null) continue;
                Vector3 toLead = lead.transform.position - m.Rig.transform.position;
                toLead.y = 0f;
                float dist = toLead.magnitude;
                if (toLead.sqrMagnitude > 0.01f)
                {
                    m.Rig.transform.rotation = Quaternion.Slerp(m.Rig.transform.rotation, Quaternion.LookRotation(toLead), dt * 5f);
                }

                if (dist > 2.4f)
                {
                    m.Rig.transform.position += toLead.normalized * (2.6f * dt);
                    m.Rig.animator?.SetLocomotion(2.6f);
                }
                else
                {
                    m.Rig.animator?.SetLocomotion(0f);
                    m.AttackCooldown -= dt;
                    if (m.AttackCooldown <= 0f)
                    {
                        m.AttackCooldown = 2.0f;
                        m.Rig.animator?.PlayAttack();
                        if (_dodgeInvulnTimer <= 0f)
                        {
                            DamageLeadHero(0.04f);
                        }
                    }
                }
            }
        }

        private void UpdateCombatCamera(float dt)
        {
            var cam = Camera.main;
            if (cam == null || _boss == null) return;
            Vector3 leadPos = (_heroes != null && _heroes.Length > 0 && _heroes[0] != null)
                ? _heroes[0].transform.position
                : new Vector3(0f, 0f, 12f);
            Vector3 mid = Vector3.Lerp(leadPos, _boss.transform.position, 0.45f);
            Vector3 desired = new Vector3(mid.x * 0.55f, 13.8f, mid.z - 9.8f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, desired, dt * 3.5f);
            cam.transform.LookAt(new Vector3(mid.x * 0.6f, 1.4f, mid.z + 0.5f));
        }

        private void PerformPlayerAttack()
        {
            if (!IsFighting || _playerAttackCd > 0f || _heroes == null || _heroes.Length == 0 || _heroes[0] == null) return;
            _playerAttackCd = 0.45f;
            var lead = _heroes[0];
            lead.animator?.PlayAttack();
            CombatVfx.PlaySlash(lead.weapon);
            GameManager.Instance?.Audio?.PlaySfx("slash");
            StartCoroutine(StopTrailLater(lead.weapon));

            bool hitSomething = false;
            if (_boss != null && Vector3.Distance(lead.transform.position, _boss.transform.position) <= 5.2f)
            {
                float dmg = 0.055f + Random.Range(0f, 0.02f);
                _hp = Mathf.Max(0f, _hp - dmg);
                _boss.animator?.PlayHit();
                CombatVfx.SpawnSparks(_boss.transform.position + Vector3.up * 2.0f);
                RiverLord.Feel.GameFeelManager.Instance?.BossHit();
                hitSomething = true;
            }

            for (int i = 0; i < _minions.Count; i++)
            {
                var m = _minions[i];
                if (m == null || m.Dead || m.Rig == null) continue;
                if (Vector3.Distance(lead.transform.position, m.Rig.transform.position) <= 4.2f)
                {
                    DamageMinion(m, 45f);
                    hitSomething = true;
                }
            }

            if (!hitSomething && _boss != null)
            {
                // Slight lunge toward boss when attacking just outside melee reach
                Vector3 toBoss = _boss.transform.position - lead.transform.position;
                toBoss.y = 0f;
                if (toBoss.sqrMagnitude > 0.01f)
                {
                    lead.transform.position += toBoss.normalized * 0.65f;
                }
            }
        }

        private void PerformPlayerDodge()
        {
            if (!IsFighting || _dodgeCd > 0f || _heroes == null || _heroes.Length == 0 || _heroes[0] == null) return;
            _dodgeCd = DodgeCooldownSeconds;
            _dodgeInvulnTimer = 0.55f;
            _dashTimer = 0.24f;

            var lead = _heroes[0];
            Vector2 stick = _joystickHud != null ? _joystickHud.MoveInput : Vector2.zero;
            Vector3 dir = stick.sqrMagnitude > 0.05f
                ? new Vector3(stick.x, 0f, stick.y).normalized
                : (_boss != null ? (lead.transform.position - _boss.transform.position) : -lead.transform.forward);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            _dashVelocity = dir.normalized * 14.5f;
            lead.transform.rotation = Quaternion.LookRotation(dir.normalized);
            GameManager.Instance?.Audio?.PlaySfx("click");
            CombatVfx.SpawnImpact(lead.transform.position + Vector3.up * 0.3f, new Color(0.76f, 0.68f, 0.50f), 10);
        }

        private void PerformPlayerSkill()
        {
            if (!IsFighting || _skillCd > 0f || _heroes == null || _heroes.Length == 0 || _heroes[0] == null) return;
            _skillCd = SkillCooldownSeconds;
            var lead = _heroes[0];
            lead.animator?.PlayAttack();
            CombatVfx.PlaySlash(lead.weapon);
            StartCoroutine(StopTrailLater(lead.weapon));
            VillageCameraController.Instance?.Shake(0.32f, 0.35f);
            CombatVfx.SpawnImpact(lead.transform.position + Vector3.up * 0.6f, new Color(0.84f, 0.64f, 0.26f), 26);
            GameManager.Instance?.Audio?.PlaySfx("victory");
            GameEvents.RaiseToast("Alparslan: Nehir Hücumu!");

            if (_boss != null && Vector3.Distance(lead.transform.position, _boss.transform.position) <= 8.0f)
            {
                _hp = Mathf.Max(0f, _hp - 0.14f);
                _boss.animator?.PlayHit();
                CombatVfx.SpawnSparks(_boss.transform.position + Vector3.up * 2.2f);
            }

            for (int i = 0; i < _minions.Count; i++)
            {
                var m = _minions[i];
                if (m == null || m.Dead || m.Rig == null) continue;
                if (Vector3.Distance(lead.transform.position, m.Rig.transform.position) <= 7.5f)
                {
                    DamageMinion(m, 95f);
                }
            }
        }

        private void DamageMinion(MinionUnit m, float dmg)
        {
            if (m == null || m.Dead || m.Rig == null) return;
            m.Hp -= dmg;
            CombatVfx.SpawnSparks(m.Rig.transform.position + Vector3.up * 1.2f);
            if (m.Hp <= 0f)
            {
                m.Dead = true;
                m.Rig.animator?.PlayDeath();
            }
            else
            {
                m.Rig.animator?.PlayHit();
            }
        }

        private void DamageLeadHero(float amount)
        {
            _heroHp = Mathf.Max(0f, _heroHp - amount);
            if (_heroes != null && _heroes.Length > 0) _heroes[0]?.animator?.PlayHit();
            if (_heroHp <= 0.01f)
            {
                _heroHp = 0.65f;
                GameEvents.RaiseToast("Bram & Lina cepheyi toparladı! (+%65 Can)");
                GameManager.Instance?.Audio?.PlaySfx("levelup");
            }
        }

        private void AllyHeroStrike()
        {
            if (_heroes == null || _heroes.Length <= 1 || _boss == null) return;
            int idx = Random.Range(1, _heroes.Length);
            var hero = _heroes[idx];
            if (hero == null) return;
            hero.animator?.PlayAttack();
            CombatVfx.PlaySlash(hero.weapon);
            CombatVfx.SpawnSparks(_boss.transform.position + Vector3.up * 2.2f);
            RiverLord.Feel.GameFeelManager.Instance?.BossHit();
            float dmg = 0.024f + Random.Range(0f, 0.014f);
            if (_phase >= 2) dmg *= 1.1f;
            _hp = Mathf.Max(0f, _hp - dmg);
            _boss.animator?.PlayHit();
            StartCoroutine(StopTrailLater(hero.weapon));
        }

        private IEnumerator StopTrailLater(Transform weapon)
        {
            yield return new WaitForSeconds(0.18f);
            CombatVfx.StopSlash(weapon);
        }

        private IEnumerator BossSlam()
        {
            if (_boss == null) yield break;
            _telegraphActive = true;
            _boss.animator?.PlayAttack();
            CombatVfx.PlaySlash(_boss.weapon);
            bool impacted = false;
            Vector3 center = _heroes != null && _heroes[0] != null ? _heroes[0].transform.position : Vector3.zero;
            _activeTelegraphCenter = center;
            _telegraph.TriggerGroundAoeTelegraph(center, () => impacted = true);
            float wait = 0f;
            while (!impacted && wait < 2f && IsFighting)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            _telegraphActive = false;
            if (!IsFighting) yield break;

            VillageCameraController.Instance?.Shake(_phase >= 3 ? 0.42f : 0.28f, 0.4f);
            CombatVfx.SpawnImpact(center + Vector3.up * 0.2f, new Color(0.88f, 0.36f, 0.12f), 24);
            RiverLord.Feel.GameFeelManager.Instance?.BossHit();

            if (_heroes != null && _heroes.Length > 0 && _heroes[0] != null)
            {
                float leadDist = Vector3.Distance(_heroes[0].transform.position, center);
                if (leadDist > 4.2f || _dodgeInvulnTimer > 0f)
                {
                    GameEvents.RaiseToast("Sıyrıldın!");
                }
                else
                {
                    DamageLeadHero(_phase >= 3 ? 0.22f : 0.15f);
                }

                for (int i = 1; i < _heroes.Length; i++)
                {
                    if (_heroes[i] != null && Vector3.Distance(_heroes[i].transform.position, center) <= 4.6f)
                    {
                        _heroes[i].animator?.PlayHit();
                    }
                }
            }
            CombatVfx.StopSlash(_boss.weapon);
        }

        private void UpdatePhase()
        {
            int next = _hp > 0.66f ? 1 : (_hp > 0.33f ? 2 : 3);
            if (next == _phase) return;
            _phase = next;
            VillageCameraController.Instance?.Shake(0.35f, 0.5f);
            GameEvents.RaiseToast(_phase == 2
                ? $"{_activeBossTitle} öfkelendi — 2. Evre!"
                : $"Son Evre: {_activeBossTitle} gazabı!");
            if (_boss != null) _boss.transform.localScale = Vector3.one * (2.35f + _phase * 0.12f);
        }

        private IEnumerator VictoryRoutine()
        {
            RefreshHud();
            _boss?.animator?.PlayDeath();
            for (int i = 0; i < _minions.Count; i++)
            {
                if (_minions[i] != null && !_minions[i].Dead)
                {
                    _minions[i].Dead = true;
                    _minions[i].Rig?.animator?.PlayDeath();
                }
            }
            GameEvents.RaiseToast($"{_activeBossTitle} düştü!");
            GameManager.Instance?.Audio?.PlaySfx("victory");
            VillageCameraController.Instance?.Shake(0.3f, 0.45f);
            yield return new WaitForSeconds(1.35f);

            var result = GameManager.Instance?.Expeditions?.RunExpeditionSimulation(_stageNumber);
            if (result != null && result.Victory)
            {
                GameEvents.RaiseToast($"Zafer! {result.ValleyNameTr}");
            }

            Cleanup();
        }

        private void Cleanup()
        {
            if (_boss != null) Destroy(_boss.gameObject);
            if (_heroes != null)
            {
                for (int i = 0; i < _heroes.Length; i++)
                {
                    if (_heroes[i] != null) Destroy(_heroes[i].gameObject);
                }
            }
            for (int i = 0; i < _minions.Count; i++)
            {
                if (_minions[i]?.Rig != null) Destroy(_minions[i].Rig.gameObject);
            }
            _minions.Clear();
            if (_telegraph != null) Destroy(_telegraph.gameObject);
            if (_hud != null) _hud.SetActive(false);
            if (_joystickHud != null) _joystickHud.SetVisible(false);
            if (VillageCameraController.Instance != null)
            {
                VillageCameraController.Instance.CinematicLock = false;
                VillageCameraController.Instance.FocusOn(new Vector3(0f, 0f, -1f));
            }
            GameManager.Instance?.SetCutsceneState(false);
            GameManager.Instance?.Audio?.PlayVillageMusic();
            IsFighting = false;
        }

        private void EnsureJoystickHud()
        {
            if (_joystickHud != null) return;
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            _joystickHud = CombatJoystickHUD.EnsureOn(canvas.transform);
            if (_joystickHud != null)
            {
                _joystickHud.OnAttackPressed += PerformPlayerAttack;
                _joystickHud.OnDodgePressed += PerformPlayerDodge;
                _joystickHud.OnSkillPressed += PerformPlayerSkill;
            }
        }

        private void EnsureHud()
        {
            if (_hud != null) return;
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            _hud = new GameObject("BossHud", typeof(RectTransform));
            var portraitGo = new GameObject("BossPortraitHud", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            portraitGo.transform.SetParent(_hud.transform, false);
            var pRect = portraitGo.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0f, 0.15f);
            pRect.anchorMax = new Vector2(0.16f, 1f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            var portrait = portraitGo.GetComponent<UnityEngine.UI.Image>();
            portrait.sprite = RiverLord.Art.AssetOverrideRegistry.LoadPortrait("boss_kaynak_bekcisi")
                              ?? RiverLord.Art.AssetOverrideRegistry.LoadPortrait("boss");
            portrait.preserveAspect = true;
            portrait.color = portrait.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.12f);
            _hud.transform.SetParent(canvas.transform, false);
            var rect = _hud.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, 0.78f);
            rect.anchorMax = new Vector2(0.88f, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var bg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(_hud.transform, false);
            Stretch(bg.GetComponent<RectTransform>(), new Vector2(0.18f, 0.15f), new Vector2(1f, 0.62f));
            bg.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 0.9f);

            var fill = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bg.transform, false);
            Stretch(fill.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            _hpFill = fill.GetComponent<Image>();
            _hpFill.color = new Color(0.68f, 0.22f, 0.16f, 0.95f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            _phaseLabel = MakeLabel(_hud.transform, "Phase", new Vector2(0f, 0.62f), new Vector2(1f, 1f));
            _hpLabel = MakeLabel(_hud.transform, "Hp", new Vector2(0f, 0f), new Vector2(1f, 0.2f));
        }

        private void RefreshHud()
        {
            if (_hpFill != null) _hpFill.fillAmount = _hp;
            if (_phaseLabel != null) _phaseLabel.text = $"{_activeBossTitle}  ·  Evre {_phase}/3";
            if (_hpLabel != null) _hpLabel.text = $"Can %{Mathf.RoundToInt(_hp * 100f)}";
            if (_joystickHud != null)
            {
                _joystickHud.SetCombatState(
                    _dodgeCd / DodgeCooldownSeconds,
                    _skillCd / SkillCooldownSeconds,
                    _heroHp,
                    _activeBossTitle);
            }
        }

        private static Text MakeLabel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), min, max);
            var txt = go.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 16;
            txt.color = new Color(0.86f, 0.78f, 0.56f);
            return txt;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
