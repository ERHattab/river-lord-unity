using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using RiverLord.Characters;
using RiverLord.Core;
using RiverLord.Presentation;

namespace RiverLord.Combat
{
    /// <summary>
    /// Epic multi-phase boss encounter in the live valley: telegraph rings, heavy slams,
    /// camera shake, slash trails, and a boss health/phase bar.
    /// </summary>
    public sealed class BossEncounterDirector : MonoBehaviour
    {
        public static BossEncounterDirector Instance { get; private set; }

        public bool IsFighting { get; private set; }

        private CharacterRig _boss;
        private CharacterRig[] _heroes;
        private BossTelegraphController _telegraph;
        private GameObject _hud;
        private Image _hpFill;
        private Text _hpLabel;
        private Text _phaseLabel;
        private float _hp = 1f;
        private int _phase = 1;
        private Transform _world;
        private int _stageNumber;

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

            EnsureHud();
            _hud.SetActive(true);
            _hp = 1f;
            _phase = 1;
            RefreshHud();

            Vector3 bossPos = new Vector3(0f, 0f, 15.5f);
            string bossId = _stageNumber >= 40 ? "boss_yeti" : "boss_wyvern";
            _boss = ProceduralCharacterFactory.BuildBoss(_world != null ? _world : transform, bossId, bossPos);
            CombatVfx.AttachSlashTrail(_boss.weapon);

            _heroes = new[]
            {
                ProceduralCharacterFactory.Spawn(_world, "lord", new Vector3(-1.5f, 0f, 12.2f), mounted: true),
                ProceduralCharacterFactory.Spawn(_world, "alparslan", new Vector3(1.8f, 0f, 12.0f), mounted: true),
                ProceduralCharacterFactory.Spawn(_world, "sera", new Vector3(-3.2f, 0f, 11.4f)),
                ProceduralCharacterFactory.Spawn(_world, "bram", new Vector3(3.2f, 0f, 11.6f)),
            };
            for (int i = 0; i < _heroes.Length; i++) CombatVfx.AttachSlashTrail(_heroes[i].weapon);

            var telegraphGo = new GameObject("BossTelegraph");
            telegraphGo.transform.SetParent(_world, false);
            _telegraph = telegraphGo.AddComponent<BossTelegraphController>();
            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outer.name = "OuterRing";
            outer.transform.SetParent(telegraphGo.transform, false);
            outer.GetComponent<Renderer>().sharedMaterial = World.StudioMaterials.Emissive("tele_outer", new Color(0.9f, 0.2f, 0.1f), new Color(0.9f, 0.15f, 0.05f), 1.6f);
            Destroy(outer.GetComponent<Collider>());
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "InnerFill";
            inner.transform.SetParent(telegraphGo.transform, false);
            inner.GetComponent<Renderer>().sharedMaterial = World.StudioMaterials.Emissive("tele_inner", new Color(1f, 0.35f, 0.1f), new Color(1f, 0.25f, 0.05f), 2.0f);
            Destroy(inner.GetComponent<Collider>());
            _telegraph.ResetEncounter("source_keeper");

            Object.FindFirstObjectByType<Cutscenes.OpeningCinematicDirector>()?.PlayMiniBeat(
                "Boss", "Kaynak Bekçisi", "Bu nehir Kara Baraj'a aittir! Diz çökün!", "keeper");

            float attackTimer = 1.4f;
            float slamTimer = 3.6f;
            while (_hp > 0f)
            {
                attackTimer -= Time.deltaTime;
                slamTimer -= Time.deltaTime;
                FaceCombatants();

                if (attackTimer <= 0f)
                {
                    attackTimer = _phase >= 3 ? 0.55f : 0.85f;
                    HeroStrike();
                }

                if (slamTimer <= 0f)
                {
                    slamTimer = _phase >= 3 ? 2.4f : 3.8f;
                    yield return BossSlam();
                }

                _telegraph.ReportBossHealthNormalized(_hp);
                UpdatePhase();
                RefreshHud();
                yield return null;
            }

            yield return VictoryRoutine();
        }

        private void HeroStrike()
        {
            if (_heroes == null || _boss == null) return;
            int idx = Random.Range(0, _heroes.Length);
            var hero = _heroes[idx];
            if (hero == null) return;
            hero.animator?.PlayAttack();
            CombatVfx.PlaySlash(hero.weapon);
            CombatVfx.SpawnSparks(_boss.transform.position + Vector3.up * 2.2f);
            RiverLord.Feel.GameFeelManager.Instance?.BossHit();
            float dmg = 0.035f + Random.Range(0f, 0.02f);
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
            _boss.animator?.PlayAttack();
            CombatVfx.PlaySlash(_boss.weapon);
            bool impacted = false;
            Vector3 center = _heroes != null && _heroes[0] != null ? _heroes[0].transform.position : Vector3.zero;
            _telegraph.TriggerGroundAoeTelegraph(center, () => impacted = true);
            float wait = 0f;
            while (!impacted && wait < 2f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
            VillageCameraController.Instance?.Shake(_phase >= 3 ? 0.42f : 0.28f, 0.4f);
            CombatVfx.SpawnImpact(center + Vector3.up * 0.2f, new Color(1f, 0.4f, 0.12f), 24);
            RiverLord.Feel.GameFeelManager.Instance?.BossHit();
            if (_heroes != null)
            {
                for (int i = 0; i < _heroes.Length; i++) _heroes[i]?.animator?.PlayHit();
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
                ? "Kaynak Bekçisi öfkelendi — 2. Evre!"
                : "Son Evre: Baraj gazabı!");
            if (_boss != null) _boss.transform.localScale = Vector3.one * (2.35f + _phase * 0.12f);
        }

        private void FaceCombatants()
        {
            if (_boss == null || _heroes == null) return;
            _boss.transform.LookAt(new Vector3(0f, _boss.transform.position.y, 11f));
            for (int i = 0; i < _heroes.Length; i++)
            {
                if (_heroes[i] == null) continue;
                Vector3 dir = _boss.transform.position - _heroes[i].transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    _heroes[i].transform.rotation = Quaternion.Slerp(_heroes[i].transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
                _heroes[i].animator?.SetLocomotion(0.2f);
                if (_heroes[i].mount != null) _heroes[i].mount.moving = false;
            }
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 desired = new Vector3(0f, 14f, 4f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, desired, Time.deltaTime * 2f);
                cam.transform.LookAt(new Vector3(0f, 1.6f, 14f));
            }
        }

        private IEnumerator VictoryRoutine()
        {
            RefreshHud();
            GameEvents.RaiseToast("Kaynak Bekçisi düştü!");
            GameManager.Instance?.Audio?.PlaySfx("victory");
            VillageCameraController.Instance?.Shake(0.3f, 0.45f);
            yield return new WaitForSeconds(1.1f);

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
            if (_telegraph != null) Destroy(_telegraph.gameObject);
            if (_hud != null) _hud.SetActive(false);
            if (VillageCameraController.Instance != null)
            {
                VillageCameraController.Instance.CinematicLock = false;
                VillageCameraController.Instance.FocusOn(new Vector3(0f, 0f, -1f));
            }
            GameManager.Instance?.SetCutsceneState(false);
            GameManager.Instance?.Audio?.PlayVillageMusic();
            IsFighting = false;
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
            _hpFill.color = new Color(0.82f, 0.22f, 0.14f, 0.95f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;

            _phaseLabel = MakeLabel(_hud.transform, "Phase", new Vector2(0f, 0.62f), new Vector2(1f, 1f));
            _hpLabel = MakeLabel(_hud.transform, "Hp", new Vector2(0f, 0f), new Vector2(1f, 0.2f));
        }

        private void RefreshHud()
        {
            if (_hpFill != null) _hpFill.fillAmount = _hp;
            if (_phaseLabel != null) _phaseLabel.text = $"Kaynak Bekçisi  ·  Evre {_phase}/3";
            if (_hpLabel != null) _hpLabel.text = $"Can %{Mathf.RoundToInt(_hp * 100f)}";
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
            txt.color = new Color(1f, 0.88f, 0.55f);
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
