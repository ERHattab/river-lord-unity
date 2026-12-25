using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RiverLord.Presentation
{
    /// <summary>
    /// Plays imported GLB Animation / Animator / Playable clips on characters, enemies, bosses, and mounts.
    /// Falls back to a subtle root breath/bob when a model has no clips so nothing stays frozen.
    /// </summary>
    public sealed class GltfClipAnimator : MonoBehaviour
    {
        private const float CrossFadeSeconds = 0.12f;

        private Animation _legacy;
        private Animator _animator;
        private string _idle;
        private string _move;
        private string _attack;
        private string _hit;
        private string _death;
        private string _current;
        private bool _hasClips;
        private bool _dead;
        private bool _bobFallback;
        private Vector3 _baseLocalPos;
        private bool _baseCaptured;
        private float _bobPhase;
        private float _returnToIdleAt;
        private bool _moving;
        private readonly Dictionary<string, AnimationClip> _clipMap = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        private PlayableGraph _graph;
        private AnimationClipPlayable _playable;
        private bool _graphReady;
        private bool _playableLoop;
        private float _playableLength;

        public bool HasClips => _hasClips;
        public bool IsDead => _dead;

        public static GltfClipAnimator EnsureOn(GameObject root, bool bobIfNoClips)
        {
            if (root == null) return null;
            var existing = root.GetComponent<GltfClipAnimator>() ?? root.GetComponentInChildren<GltfClipAnimator>(true);
            if (existing != null)
            {
                existing.RefreshBaseTransform();
                existing.Bind();
                existing.PlayIdle();
                return existing;
            }

            bool hasPlayback = HasPlayableClips(root);
            if (!hasPlayback && !bobIfNoClips) return null;

            var host = root.GetComponent<GltfClipAnimator>() ?? root.AddComponent<GltfClipAnimator>();
            host.RefreshBaseTransform();
            host.Bind();
            host.PlayIdle();
            return host;
        }

        public static bool HasPlayableClips(GameObject root)
        {
            if (root == null) return false;
            var host = root.GetComponent<GltfClipAnimator>() ?? root.GetComponentInChildren<GltfClipAnimator>(true);
            if (host != null && host._clipMap.Count > 0) return true;

            var animations = root.GetComponentsInChildren<Animation>(true);
            for (int i = 0; i < animations.Length; i++)
            {
                if (CountLegacyClips(animations[i]) > 0) return true;
            }

            var animators = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                if (CountAnimatorClips(animators[i]) > 0) return true;
            }

            return false;
        }

        public void BindExternalClips(AnimationClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
                _clipMap[clip.name] = clip;
            }
            Bind();
            PlayIdle();
        }

        private void Awake()
        {
            RefreshBaseTransform();
            Bind();
        }

        private void Start()
        {
            if (!_baseCaptured) RefreshBaseTransform();
            if (!_dead) PlayIdle();
        }

        private void OnDestroy()
        {
            DestroyGraph();
        }

        public void RefreshBaseTransform()
        {
            _baseLocalPos = transform.localPosition;
            _baseCaptured = true;
        }

        public void Bind()
        {
            _legacy = FindLegacyAnimation();
            _animator = FindAnimator();
            HarvestClipsFromComponents();
            var names = CollectClipNames();
            _idle = PickClip(names, "idle", "stand", "breathe", "flying_idle", "flying idle");
            _move = PickClip(names, "walk", "run", "jog", "gallop", "move", "fly", "flying");
            _attack = PickClip(names, "attack", "slash", "swing", "sword_attack", "cast", "bite", "punch", "kick", "strike");
            _hit = PickClip(names, "hit_chest", "hitreact", "hit_react", "gethit", "damage", "hurt", "hit");
            _death = PickClip(names, "death", "die");
            if (string.IsNullOrEmpty(_idle) && names.Count > 0) _idle = names[0];
            if (string.IsNullOrEmpty(_move)) _move = _idle;
            _hasClips = names.Count > 0;
            _bobFallback = !_hasClips;
            ConfigureLegacyPlayback();
            EnsurePlayableHost();
        }

        public void PlayIdle()
        {
            if (_dead) return;
            _moving = false;
            _returnToIdleAt = 0f;
            PlayClip(_idle, loop: true);
        }

        public void PlayMove()
        {
            if (_dead) return;
            _moving = true;
            _returnToIdleAt = 0f;
            PlayClip(!string.IsNullOrEmpty(_move) ? _move : _idle, loop: true);
        }

        public void PlayAttack()
        {
            if (_dead) return;
            _moving = false;
            string clip = !string.IsNullOrEmpty(_attack) ? _attack : _idle;
            PlayClip(clip, loop: false);
            _returnToIdleAt = Time.time + ClipLength(clip, 0.55f);
        }

        public void PlayHit()
        {
            if (_dead) return;
            string clip = !string.IsNullOrEmpty(_hit) ? _hit : _idle;
            PlayClip(clip, loop: false);
            _returnToIdleAt = Time.time + ClipLength(clip, 0.28f);
        }

        public void PlayDeath()
        {
            _dead = true;
            _moving = false;
            _returnToIdleAt = 0f;
            string clip = !string.IsNullOrEmpty(_death) ? _death : _idle;
            PlayClip(clip, loop: false, clampForever: true);
        }

        public void SetMoving(bool moving)
        {
            if (_dead) return;
            if (moving) PlayMove();
            else PlayIdle();
        }

        private void Update()
        {
            if (_dead)
            {
                TickPlayable(false);
                return;
            }

            TickPlayable(true);

            if (_returnToIdleAt > 0f && Time.time >= _returnToIdleAt)
            {
                _returnToIdleAt = 0f;
                if (_moving) PlayMove();
                else PlayIdle();
            }

            if (!_bobFallback) return;

            if (!_baseCaptured)
            {
                RefreshBaseTransform();
            }
            else if (Mathf.Abs(transform.localPosition.y - _baseLocalPos.y) > 0.25f
                     || Mathf.Abs(transform.localPosition.x - _baseLocalPos.x) > 0.25f
                     || Mathf.Abs(transform.localPosition.z - _baseLocalPos.z) > 0.25f)
            {
                _baseLocalPos = transform.localPosition;
            }

            _bobPhase += Time.deltaTime * (_moving ? 7.4f : 1.8f);
            float amp = _moving ? 0.035f : 0.014f;
            transform.localPosition = _baseLocalPos + Vector3.up * (Mathf.Sin(_bobPhase) * amp);
        }

        private void PlayClip(string clipName, bool loop, bool clampForever = false)
        {
            if (string.IsNullOrEmpty(clipName) || !_hasClips)
            {
                _current = clipName;
                return;
            }

            if (_current == clipName && loop && !clampForever && IsPlaying(clipName)) return;
            _current = clipName;

            if (_legacy != null && _legacy.GetClip(clipName) != null)
            {
                var state = _legacy[clipName];
                WrapMode mode = clampForever ? WrapMode.ClampForever : (loop ? WrapMode.Loop : WrapMode.Once);
                if (state != null)
                {
                    state.wrapMode = mode;
                    _legacy.wrapMode = mode;
                }
                _legacy.CrossFade(clipName, CrossFadeSeconds);
                return;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.CrossFade(clipName, CrossFadeSeconds, 0);
                return;
            }

            PlayWithPlayables(clipName, loop);
        }

        private void PlayWithPlayables(string clipName, bool loop)
        {
            if (!_clipMap.TryGetValue(clipName, out var clip) || clip == null) return;
            EnsurePlayableHost();
            if (_animator == null) return;

            DestroyGraph();
            _graph = PlayableGraph.Create("RiverLordGltf");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _playable = AnimationClipPlayable.Create(_graph, clip);
            _playable.SetApplyFootIK(false);
            var output = AnimationPlayableOutput.Create(_graph, "GltfClip", _animator);
            output.SetSourcePlayable(_playable);
            _graph.Play();
            _graphReady = true;
            _playableLoop = loop;
            _playableLength = Mathf.Max(0.05f, clip.length);
        }

        private void TickPlayable(bool allowLoop)
        {
            if (!_graphReady || !_playable.IsValid()) return;
            double time = _playable.GetTime();
            if (time < _playableLength) return;
            if (allowLoop && _playableLoop)
            {
                _playable.SetTime(time % _playableLength);
                _playable.SetDone(false);
            }
            else
            {
                _playable.SetTime(_playableLength);
            }
        }

        private void EnsurePlayableHost()
        {
            if (_animator == null)
            {
                _animator = GetComponent<Animator>() ?? gameObject.AddComponent<Animator>();
            }
            _animator.enabled = true;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void DestroyGraph()
        {
            if (_graphReady && _graph.IsValid())
            {
                _graph.Destroy();
            }
            _graphReady = false;
        }

        private bool IsPlaying(string clipName)
        {
            if (_legacy != null && _legacy.GetClip(clipName) != null) return _legacy.IsPlaying(clipName);
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                var info = _animator.GetCurrentAnimatorStateInfo(0);
                return info.IsName(clipName);
            }
            return _graphReady && _current == clipName;
        }

        private float ClipLength(string clipName, float fallback)
        {
            if (string.IsNullOrEmpty(clipName)) return fallback;
            if (_legacy != null)
            {
                var clip = _legacy.GetClip(clipName);
                if (clip != null && clip.length > 0.05f) return clip.length;
            }
            if (_clipMap.TryGetValue(clipName, out var mapped) && mapped != null && mapped.length > 0.05f)
            {
                return mapped.length;
            }
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                var clips = _animator.runtimeAnimatorController.animationClips;
                if (clips != null)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (clips[i] != null && clips[i].name == clipName && clips[i].length > 0.05f)
                        {
                            return clips[i].length;
                        }
                    }
                }
            }
            return fallback;
        }

        private void ConfigureLegacyPlayback()
        {
            if (_legacy == null) return;
            _legacy.playAutomatically = true;
            _legacy.wrapMode = WrapMode.Loop;
            foreach (AnimationState state in _legacy)
            {
                if (state == null) continue;
                bool death = NameMatches(state.name, "death", "die");
                state.wrapMode = death ? WrapMode.ClampForever : WrapMode.Loop;
            }

            foreach (var pair in _clipMap)
            {
                if (pair.Value == null) continue;
                if (_legacy.GetClip(pair.Key) != null) continue;
                try
                {
                    pair.Value.legacy = true;
                    _legacy.AddClip(pair.Value, pair.Key);
                }
                catch (Exception)
                {
                    // Mecanim clips stay on the Playable path.
                }
            }
        }

        private void HarvestClipsFromComponents()
        {
            if (_legacy != null)
            {
                foreach (AnimationState state in _legacy)
                {
                    if (state == null || state.clip == null || string.IsNullOrEmpty(state.name)) continue;
                    _clipMap[state.name] = state.clip;
                }
                if (_legacy.clip != null) _clipMap[_legacy.clip.name] = _legacy.clip;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                var clips = _animator.runtimeAnimatorController.animationClips;
                if (clips != null)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (clips[i] == null || string.IsNullOrEmpty(clips[i].name)) continue;
                        _clipMap[clips[i].name] = clips[i];
                    }
                }
            }
        }

        private Animation FindLegacyAnimation()
        {
            var local = GetComponent<Animation>();
            if (CountLegacyClips(local) > 0) return local;
            var all = GetComponentsInChildren<Animation>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (CountLegacyClips(all[i]) > 0) return all[i];
            }
            if (local == null && _clipMap.Count > 0)
            {
                local = gameObject.AddComponent<Animation>();
            }
            return local;
        }

        private Animator FindAnimator()
        {
            var local = GetComponent<Animator>();
            if (local != null) return local;
            var all = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) return all[i];
            }
            return local;
        }

        private List<string> CollectClipNames()
        {
            var names = new List<string>();
            foreach (var pair in _clipMap)
            {
                if (string.IsNullOrEmpty(pair.Key)) continue;
                if (!names.Contains(pair.Key)) names.Add(pair.Key);
            }

            if (_legacy != null)
            {
                foreach (AnimationState state in _legacy)
                {
                    if (state == null || string.IsNullOrEmpty(state.name)) continue;
                    if (!names.Contains(state.name)) names.Add(state.name);
                }
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                var clips = _animator.runtimeAnimatorController.animationClips;
                if (clips != null)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (clips[i] == null || string.IsNullOrEmpty(clips[i].name)) continue;
                        if (!names.Contains(clips[i].name)) names.Add(clips[i].name);
                    }
                }
            }

            return names;
        }

        private static string PickClip(List<string> names, params string[] tokens)
        {
            if (names == null || names.Count == 0 || tokens == null) return null;
            for (int t = 0; t < tokens.Length; t++)
            {
                string token = tokens[t];
                for (int i = 0; i < names.Count; i++)
                {
                    if (NameMatches(names[i], token)) return names[i];
                }
            }
            return null;
        }

        private static bool NameMatches(string clipName, params string[] tokens)
        {
            if (string.IsNullOrEmpty(clipName) || tokens == null) return false;
            string n = clipName.ToLowerInvariant();
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!string.IsNullOrEmpty(tokens[i]) && n.IndexOf(tokens[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static int CountLegacyClips(Animation animation)
        {
            if (animation == null) return 0;
            int count = 0;
            foreach (AnimationState state in animation)
            {
                if (state != null) count++;
            }
            if (count == 0 && animation.clip != null) count = 1;
            return count;
        }

        private static int CountAnimatorClips(Animator animator)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 0;
            var clips = animator.runtimeAnimatorController.animationClips;
            return clips != null ? clips.Length : 0;
        }
    }
}
