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

            GameObject found = Catalog != null
                ? (Catalog.FindCharacter(id) ?? Catalog.FindEnemy(id) ?? Catalog.FindMount(id))
                : null;
            if (found == null) found = LoadPrefabFromKnownPaths(CharacterCandidates(id));
            if (found != null) PrefabCache["c:" + id] = found;
            return found;
        }

        public static GameObject LoadEnvironmentModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("e:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? Catalog.FindEnvironment(id) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(EnvironmentCandidates(id));
            if (found != null) PrefabCache["e:" + id] = found;
            return found;
        }

        public static GameObject LoadMountModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("m:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? Catalog.FindMount(id) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(MountCandidates(id));
            if (found != null) PrefabCache["m:" + id] = found;
            return found;
        }

        public static GameObject LoadWeaponModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("w:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? Catalog.FindWeapon(id) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(WeaponCandidates(id));
            if (found != null) PrefabCache["w:" + id] = found;
            return found;
        }

        public static GameObject LoadEnemyModel(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (PrefabCache.TryGetValue("n:" + id, out var cached) && cached != null) return cached;

            GameObject found = Catalog != null ? (Catalog.FindEnemy(id) ?? Catalog.FindCharacter(id)) : null;
            if (found == null) found = LoadPrefabFromKnownPaths(EnemyCandidates(id));
            if (found != null) PrefabCache["n:" + id] = found;
            return found;
        }

        public static Sprite LoadPortrait(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (SpriteCache.TryGetValue("p:" + id, out var cached) && cached != null) return cached;

            Sprite found = Catalog != null ? Catalog.FindPortrait(id) : null;
            if (found == null) found = LoadSpriteFromKnownPaths(PortraitCandidates(id));
            if (found != null) SpriteCache["p:" + id] = found;
            return found;
        }

        public static Sprite LoadIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = id.StartsWith("icon_") ? id : "icon_" + id;
            if (SpriteCache.TryGetValue("i:" + key, out var cached) && cached != null) return cached;

            Sprite found = Catalog != null ? (Catalog.FindIcon(key) ?? Catalog.FindIcon(id)) : null;
            if (found == null) found = LoadSpriteFromKnownPaths(IconCandidates(key)) ?? LoadSpriteFromKnownPaths(IconCandidates(id));
            if (found != null) SpriteCache["i:" + key] = found;
            return found;
        }

        public static Sprite LoadFrame(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (SpriteCache.TryGetValue("f:" + id, out var cached) && cached != null) return cached;

            Sprite found = Catalog != null ? Catalog.FindFrame(id) : null;
            if (found == null) found = LoadSpriteFromKnownPaths(FrameCandidates(id));
            if (found != null) SpriteCache["f:" + id] = found;
            return found;
        }

        public static Sprite LoadSplash()
        {
            return LoadSpriteFromKnownPaths(SplashCandidates())
                   ?? Resources.Load<Sprite>("RiverLordArt/keyart_splash_9x16");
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

        public static string ResolveCharacterGlbPath(string id) => FirstExistingAssetPath(CharacterCandidates(id));
        public static string ResolveEnvironmentGlbPath(string id) => FirstExistingAssetPath(EnvironmentCandidates(id));
        public static string ResolveMountGlbPath(string id) => FirstExistingAssetPath(MountCandidates(id));
        public static string ResolveWeaponGlbPath(string id) => FirstExistingAssetPath(WeaponCandidates(id));
        public static string ResolveEnemyGlbPath(string id) => FirstExistingAssetPath(EnemyCandidates(id));

        private static GameObject LoadPrefabFromKnownPaths(string[] candidates)
        {
#if UNITY_EDITOR
            if (candidates == null) return null;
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

        private static Sprite LoadSpriteFromKnownPaths(string[] candidates)
        {
#if UNITY_EDITOR
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(candidates[i]);
                    if (sprite != null) return sprite;
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[i]);
                    if (tex != null && tex.isReadable)
                    {
                        return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    }
                }
            }
#endif
            return null;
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
            return Resources.Load<Texture2D>("RiverLordArt/" + id);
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
            return Resources.Load<AudioClip>("RiverLordArt/" + id);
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
                $"{TeammateArtRoot}/Models/Enemies/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
                $"{StudioArtRoot}/Models/Enemies/{id}.glb",
            };
        }

        public static string[] EnemyCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Enemies/{id}.glb",
                $"{TeammateArtRoot}/Models/Characters/{id}.glb",
                $"{StudioArtRoot}/Models/Enemies/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
            };
        }

        public static string[] EnvironmentCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Environment/{id}.glb",
                $"{TeammateArtRoot}/Models/Characters/{id}.glb",
                $"{StudioArtRoot}/Models/Environment/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
            };
        }

        public static string[] MountCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Mounts/{id}.glb",
                $"{StudioArtRoot}/Models/Mounts/{id}.glb",
            };
        }

        public static string[] WeaponCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Models/Weapons/{id}.glb",
                $"{TeammateArtRoot}/Models/Characters/{id}.glb",
                $"{StudioArtRoot}/Models/Weapons/{id}.glb",
                $"{StudioArtRoot}/Models/Characters/{id}.glb",
            };
        }

        public static string[] PortraitCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Portraits/Heroes/{id}.jpg",
                $"{TeammateArtRoot}/Portraits/NPCs/{id}.jpg",
                $"{TeammateArtRoot}/Portraits/{id}.jpg",
                $"{TeammateArtRoot}/Portraits/{id}.png",
                $"{TeammateArtRoot}/Heroes/{id}.jpg",
                $"{StudioArtRoot}/Portraits/Heroes/{id}.jpg",
                $"{StudioArtRoot}/Portraits/NPCs/{id}.jpg",
                $"{StudioArtRoot}/Portraits/{id}.jpg",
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

        public static string[] FrameCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/UI/Frames/{id}.png",
                $"{StudioArtRoot}/UI/Frames/{id}.png",
            };
        }

        public static string[] SplashCandidates()
        {
            return new[]
            {
                $"{TeammateArtRoot}/UI/Splash/keyart_splash_9x16.jpg",
                $"{StudioArtRoot}/UI/Splash/keyart_splash_9x16.jpg",
            };
        }

        public static string[] TextureCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Textures/Environment/{id}.jpg",
                $"{TeammateArtRoot}/Textures/Environment/{id}.png",
                $"{TeammateArtRoot}/Textures/Water/{id}.png",
                $"{TeammateArtRoot}/Textures/Water/{id}.jpg",
                $"{StudioArtRoot}/Textures/Environment/{id}.jpg",
                $"{StudioArtRoot}/Textures/Environment/{id}.png",
                $"{StudioArtRoot}/Textures/Water/{id}.png",
            };
        }

        public static string[] AudioCandidates(string id)
        {
            return new[]
            {
                $"{TeammateArtRoot}/Audio/BGM/{id}.mp3",
                $"{TeammateArtRoot}/Audio/SFX/{id}.mp3",
                $"{TeammateArtRoot}/Audio/{id}.mp3",
                $"{StudioArtRoot}/Audio/BGM/{id}.mp3",
                $"{StudioArtRoot}/Audio/SFX/{id}.mp3",
                $"Assets/_Project/Audio/{id}.mp3",
            };
        }
    }
}
