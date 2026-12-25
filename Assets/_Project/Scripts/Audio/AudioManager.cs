using System.Collections.Generic;
using UnityEngine;
using RiverLord.Art;

namespace RiverLord.Audio
{
    /// <summary>
    /// Lightweight mobile-friendly BGM & SFX controller wired to the real River Lord audio clips.
    /// Rotates bgm_village and bgm_hearth in village ambience so both tracks play naturally.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        [Header("Music Clips")]
        [SerializeField] private AudioClip bgmVillage;
        [SerializeField] private AudioClip bgmBattle;
        [SerializeField] private AudioClip bgmHearth;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip sfxClick;
        [SerializeField] private AudioClip sfxBuild;
        [SerializeField] private AudioClip sfxCoin;
        [SerializeField] private AudioClip sfxLevelUp;
        [SerializeField] private AudioClip sfxForge;
        [SerializeField] private AudioClip sfxSlash;
        [SerializeField] private AudioClip sfxHit;
        [SerializeField] private AudioClip sfxWater;
        [SerializeField] private AudioClip sfxVictory;

        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        private bool _musicMuted;
        private bool _sfxMuted;
        private bool _inVillagePlaylist;
        private bool _playingHearth;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private Dictionary<string, AudioClip> _sfxMap;

        private void Awake()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.volume = musicVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = sfxVolume;

            EnsureCatalogClips();
            RebuildMap();
        }

        private void Update()
        {
            if (!_inVillagePlaylist || _musicMuted || _musicSource == null) return;
            if (bgmVillage == null || bgmHearth == null) return;
            if (!_musicSource.isPlaying && _musicSource.clip != null)
            {
                _playingHearth = !_playingHearth;
                PlayMusicInternal(_playingHearth ? bgmHearth : bgmVillage, loop: false);
            }
        }

        private void EnsureCatalogClips()
        {
            bgmVillage ??= AssetOverrideRegistry.LoadAudio("bgm_village");
            bgmBattle ??= AssetOverrideRegistry.LoadAudio("bgm_battle");
            bgmHearth ??= AssetOverrideRegistry.LoadAudio("bgm_hearth");
            sfxClick ??= AssetOverrideRegistry.LoadAudio("sfx_click");
            sfxBuild ??= AssetOverrideRegistry.LoadAudio("sfx_build");
            sfxCoin ??= AssetOverrideRegistry.LoadAudio("sfx_coin");
            sfxLevelUp ??= AssetOverrideRegistry.LoadAudio("sfx_levelup");
            sfxForge ??= AssetOverrideRegistry.LoadAudio("sfx_forge");
            sfxSlash ??= AssetOverrideRegistry.LoadAudio("sfx_slash");
            sfxHit ??= AssetOverrideRegistry.LoadAudio("sfx_hit");
            sfxWater ??= AssetOverrideRegistry.LoadAudio("sfx_water");
            sfxVictory ??= AssetOverrideRegistry.LoadAudio("sfx_victory");
        }

        private void RebuildMap()
        {
            _sfxMap = new Dictionary<string, AudioClip>
            {
                { "click", sfxClick },
                { "build", sfxBuild },
                { "coin", sfxCoin },
                { "levelup", sfxLevelUp },
                { "forge", sfxForge },
                { "slash", sfxSlash },
                { "hit", sfxHit },
                { "water", sfxWater },
                { "victory", sfxVictory },
            };
        }

        public void AssignClips(
            AudioClip village, AudioClip battle, AudioClip hearth,
            AudioClip click, AudioClip build, AudioClip coin, AudioClip levelUp,
            AudioClip forge, AudioClip slash, AudioClip hit, AudioClip water, AudioClip victory)
        {
            bgmVillage = village;
            bgmBattle = battle;
            bgmHearth = hearth;
            sfxClick = click;
            sfxBuild = build;
            sfxCoin = coin;
            sfxLevelUp = levelUp;
            sfxForge = forge;
            sfxSlash = slash;
            sfxHit = hit;
            sfxWater = water;
            sfxVictory = victory;
            RebuildMap();
        }

        public void PlayVillageMusic()
        {
            EnsureCatalogClips();
            bool hasBoth = bgmVillage != null && bgmHearth != null;
            _inVillagePlaylist = hasBoth;
            AudioClip target = _playingHearth && bgmHearth != null
                ? bgmHearth
                : (bgmVillage != null ? bgmVillage : bgmHearth);
            PlayMusicInternal(target, loop: !hasBoth);
        }

        public void PlayHearthMusic()
        {
            EnsureCatalogClips();
            _inVillagePlaylist = bgmVillage != null && bgmHearth != null;
            _playingHearth = bgmHearth != null;
            PlayMusicInternal(bgmHearth != null ? bgmHearth : bgmVillage, loop: !_inVillagePlaylist);
        }

        public void PlayBattleMusic()
        {
            EnsureCatalogClips();
            _inVillagePlaylist = false;
            PlayMusicInternal(bgmBattle, loop: true);
        }

        public void PlayMusic(AudioClip clip)
        {
            _inVillagePlaylist = false;
            PlayMusicInternal(clip, loop: true);
        }

        private void PlayMusicInternal(AudioClip clip, bool loop)
        {
            if (clip == null || _musicSource == null) return;
            _musicSource.loop = loop;
            if (_musicMuted)
            {
                _musicSource.clip = clip;
                _musicSource.Stop();
                return;
            }
            if (_musicSource.clip == clip && _musicSource.isPlaying) return;
            _musicSource.clip = clip;
            _musicSource.volume = musicVolume;
            _musicSource.Play();
        }

        public void PlaySfx(string key)
        {
            if (_sfxMuted || _sfxSource == null || _sfxMap == null) return;
            if (_sfxMap.TryGetValue(key, out AudioClip clip) && clip != null)
            {
                _sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }

        public void SetMuted(bool musicMuted, bool sfxMuted)
        {
            _musicMuted = musicMuted;
            _sfxMuted = sfxMuted;
            if (_musicSource == null) return;
            if (_musicMuted) _musicSource.Stop();
            else if (_musicSource.clip != null && !_musicSource.isPlaying) _musicSource.Play();
        }

        public void SetVolumes(float music, float sfx)
        {
            musicVolume = Mathf.Clamp01(music);
            sfxVolume = Mathf.Clamp01(sfx);
            if (_musicSource != null) _musicSource.volume = musicVolume;
            if (_sfxSource != null) _sfxSource.volume = sfxVolume;
        }
    }
}
