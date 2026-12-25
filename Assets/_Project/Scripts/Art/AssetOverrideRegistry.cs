using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RiverLord.Art
{
    /// <summary>
    /// Runtime lookup for teammate art. Prefers Assets/_Project/Art/, then RiverLordArt,
    /// then the Resources catalog populated by Setup Project. Missing assets return null
    /// so callers can spawn studio procedural fallbacks without code edits.
    /// </summary>
    public static class AssetOverrideRegistry
    {
        public const string TeammateArtRoot = "Assets/_Project/Art";
        public const string StudioArtRoot = "Assets/RiverLordArt";

        private static RiverLordArtCatalog _catalog;
        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, AudioClip> AudioCache = new Dictionary<string, AudioClip>();

        public static RiverLordArtCatalog Catalog
        {
            get
            {
                if (_catalog == null)
                {
                    _catalog = Resources.Load<RiverLordArtCatalog>(RiverLordArtCatalog.ResourcesName);
                }
                return _catalog;
            }
        }

        public static void BindCatalog(RiverLordArtCatalog catalog)
        {
            _catalog = catalog;
        }

        public static GameObject LoadCharacterModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("c:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? Catalog.FindCharacter(id) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(id, character: true);
            if (found != null) PrefabCache["c:" + id] = found;
            return found;
        }

        public static GameObject LoadEnvironmentModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("e:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? Catalog.FindEnvironment(id) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(id, character: false);
            if (found != null) PrefabCache["e:" + id] = found;
            return found;
        }

        public static Sprite LoadPortrait(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (SpriteCache.TryGetValue("p:" + id, out var cached) && cached != null) return cached;

            Sprite found = Catalog != null ? Catalog.FindPortrait(id) : null;
            if (found == null) found = LoadSpriteFromKnownPaths(id, portrait: true);
            if (found != null) SpriteCache["p:" + id] = found;
            return found;
        }

        public static Sprite LoadIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = id.StartsWith("icon_") ? id : "icon_" + id;
            if (SpriteCache.TryGetValue("i:" + key, out var cached) && cached != null) return cached;

            Sprite found = Catalog != null ? (Catalog.FindIcon(key) ?? Catalog.FindIcon(id)) : null;
            if (found == null) found = LoadSpriteFromKnownPaths(key, portrait: false) ?? LoadSpriteFromKnownPaths(id, portrait: false);
            if (found != null) SpriteCache["i:" + key] = found;
            return found;
        }

        public static Texture2D LoadTexture(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (TextureCache.TryGetValue(id, out var cached) && cached != null) return cached;

            Texture2D found = Catalog != null ? Catalog.FindTexture(id) : null;
            if (found == null) found = LoadTextureFromKnownPaths(id);
            if (found != null) TextureCache[id] = found;
            return found;
        }

        public static AudioClip LoadAudio(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (AudioCache.TryGetValue(id, out var cached) && cached != null) return cached;

            AudioClip found = Catalog != null ? Catalog.FindAudio(id) : null;
            if (found == null) found = LoadAudioFromKnownPaths(id);
            if (found != null) AudioCache[id] = found;
            return found;
        }

        public static string ResolveCharacterGlbPath(string id)
        {
            return FirstExistingAssetPath(CharacterCandidates(id));
        }

        public static string ResolveEnvironmentGlbPath(string id)
        {
            return FirstExistingAssetPath(EnvironmentCandidates(id));
        }

        private static GameObject LoadPrefabFromKnownPaths(string id, bool character)
        {
#if UNITY_EDITOR
            string[] candidates = character ? CharacterCandidates(id) : EnvironmentCandidates(id);
            for (int i = 0; i < candidates.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(candidates[i]);
                if (prefab != null) return prefab;
                var all = AssetDatabase.LoadAllAssetsAtPath(candidates[i]);
                if (all == null) continue;
                for (int a = 0; a < all.Length; a++)
                {
                    if (all[a] is GameObject go) return go;
                }
            }
#endif
            return null;
        }

        private static Sprite LoadSpriteFromKnownPaths(string id, bool portrait)
        {
#if UNITY_EDITOR
            string[] candidates = portrait ? PortraitCandidates(id) : IconCandidates(id);
            for (int i = 0; i < candidates.Length; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(candidates[i]);
                if (sprite != null) return sprite;
            }
#endif
            string resourceName = portrait ? id : (id.StartsWith("icon_") ? id : "icon_" + id);
            return Resources.Load<Sprite>("RiverLordArt/" + resourceName);
        }

        private static Texture2D LoadTextureFromKnownPaths(string id)
        {
#if UNITY_EDITOR
            string[] candidates = TextureCandidates(id);
            for (int i = 0; i < candidates.Length; i++)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[i]);
                if (tex != null) return tex;
            }
#endif
            return null;
        }

        private static AudioClip LoadAudioFromKnownPaths(string id)
        {
#if UNITY_EDITOR
            string[] candidates = AudioCandidates(id);
            for (int i = 0; i < candidates.Length; i++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(candidates[i]);
                if (clip != null) return clip;
            }
#endif
            return null;
        }

        private static string FirstExistingAssetPath(string[] candidates)
        {
            if (candidates == null) return null;
            for (int i = 0; i < candidates.Length; i++)
            {
                string assetPath = candidates[i];
                string full = Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? "", assetPath);
                if (File.Exists(full) || File.Exists(assetPath)) return assetPath;
#if UNITY_EDITOR
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(assetPath))) return assetPath;
#endif
            }
            return null;
        }

        public static string[] CharacterCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Characters/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
            };
        }

        public static string[] EnvironmentCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Environment/{id}.glb",
                $"{StudioArtRoot}/Models/Environment/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
            };
        }

        public static string[] PortraitCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Portraits/{id}.jpg",
                $"{TeammateArtRoot}/Portraits/{id}.png",
                $"{TeammateArtRoot}/Heroes/{id}.jpg",
                $"{StudioArtRoot}/Portraits/{id}.jpg",
                $"{StudioArtRoot}/Portraits/Heroes/{id}.jpg",
                $"{StudioArtRoot}/Portraits/NPCs/{id}.jpg",
            };
        }

        public static string[] IconCandidates(string id)
        {
            string file = id.StartsWith("icon_") ? id : "icon_" + id;
            return new[]
            {
                $"{TeammateArtRoot}/UI/Icons/{file}.png",
                $"{TeammateArtRoot}/UI/Icons/{id}.png",
                $"{StudioArtRoot}/UI/Icons/{file}.png",
            };
        }

        public static string[] TextureCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Textures/Environment/{id}.jpg",
                $"{TeammateArtRoot}/Textures/Environment/{id}.png",
                $"{StudioArtRoot}/Textures/Environment/{id}.jpg",
                $"{StudioArtRoot}/Textures/Environment/{id}.png",
            };
        }

        public static string[] AudioCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Audio/{id}.mp3",
                $"{TeammateArtRoot}/Audio/{id}.wav",
                $"{TeammateArtRoot}/Audio/{id}.ogg",
                $"{StudioArtRoot}/Audio/BGM/{id}.mp3",
                $"{StudioArtRoot}/Audio/SFX/{id}.mp3",
                $"Assets/_Project/Audio/{id}.mp3",
            };
        }
    }
}
