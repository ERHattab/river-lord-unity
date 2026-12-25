using System;
using System.Collections.Generic;
using UnityEngine;

namespace RiverLord.Art
{
    [Serializable]
    public sealed class NamedPrefabEntry
    {
        public string id;
        public GameObject prefab;
    }

    [Serializable]
    public sealed class NamedSpriteEntry
    {
        public string id;
        public Sprite sprite;
    }

    [Serializable]
    public sealed class NamedTextureEntry
    {
        public string id;
        public Texture2D texture;
    }

    [Serializable]
    public sealed class NamedAudioEntry
    {
        public string id;
        public AudioClip clip;
    }

    /// <summary>
    /// Auto-populated override catalog. When teammate art exists under Assets/_Project/Art/
    /// (or the existing RiverLordArt pack), Setup Project writes those references here so
    /// runtime systems swap procedural fallbacks without code edits.
    /// </summary>
    [CreateAssetMenu(fileName = "RiverLordArtCatalog", menuName = "River Lord/Art Catalog")]
    public sealed class RiverLordArtCatalog : ScriptableObject
    {
        public const string ResourcesName = "RiverLordArtCatalog";

        public List<NamedPrefabEntry> characterModels = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> environmentModels = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> mountModels = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> weaponModels = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> enemyModels = new List<NamedPrefabEntry>();
        public List<NamedSpriteEntry> portraits = new List<NamedSpriteEntry>();
        public List<NamedSpriteEntry> icons = new List<NamedSpriteEntry>();
        public List<NamedSpriteEntry> frames = new List<NamedSpriteEntry>();
        public List<NamedTextureEntry> textures = new List<NamedTextureEntry>();
        public List<NamedAudioEntry> audioClips = new List<NamedAudioEntry>();

        public GameObject FindCharacter(string id) => FindPrefab(characterModels, id);
        public GameObject FindEnvironment(string id) => FindPrefab(environmentModels, id);
        public GameObject FindMount(string id) => FindPrefab(mountModels, id);
        public GameObject FindWeapon(string id) => FindPrefab(weaponModels, id);
        public GameObject FindEnemy(string id) => FindPrefab(enemyModels, id);
        public Sprite FindPortrait(string id) => FindSprite(portraits, id);
        public Sprite FindIcon(string id) => FindSprite(icons, id);
        public Sprite FindFrame(string id) => FindSprite(frames, id);
        public Texture2D FindTexture(string id) => FindTexture(textures, id);
        public AudioClip FindAudio(string id) => FindAudio(audioClips, id);

        public void UpsertCharacter(string id, GameObject prefab) => UpsertPrefab(characterModels, id, prefab);
        public void UpsertEnvironment(string id, GameObject prefab) => UpsertPrefab(environmentModels, id, prefab);
        public void UpsertMount(string id, GameObject prefab) => UpsertPrefab(mountModels, id, prefab);
        public void UpsertWeapon(string id, GameObject prefab) => UpsertPrefab(weaponModels, id, prefab);
        public void UpsertEnemy(string id, GameObject prefab) => UpsertPrefab(enemyModels, id, prefab);
        public void UpsertPortrait(string id, Sprite sprite) => UpsertSprite(portraits, id, sprite);
        public void UpsertIcon(string id, Sprite sprite) => UpsertSprite(icons, id, sprite);
        public void UpsertFrame(string id, Sprite sprite) => UpsertSprite(frames, id, sprite);
        public void UpsertTexture(string id, Texture2D texture) => UpsertTexture(textures, id, texture);
        public void UpsertAudio(string id, AudioClip clip) => UpsertAudio(audioClips, id, clip);

        private static GameObject FindPrefab(List<NamedPrefabEntry> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id) return list[i].prefab;
            }
            return null;
        }

        private static Sprite FindSprite(List<NamedSpriteEntry> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id) return list[i].sprite;
            }
            return null;
        }

        private static Texture2D FindTexture(List<NamedTextureEntry> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id) return list[i].texture;
            }
            return null;
        }

        private static AudioClip FindAudio(List<NamedAudioEntry> list, string id)
        {
            if (list == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id) return list[i].clip;
            }
            return null;
        }

        private static void UpsertPrefab(List<NamedPrefabEntry> list, string id, GameObject prefab)
        {
            if (list == null || string.IsNullOrEmpty(id) || prefab == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id)
                {
                    list[i].prefab = prefab;
                    return;
                }
            }
            list.Add(new NamedPrefabEntry { id = id, prefab = prefab });
        }

        private static void UpsertSprite(List<NamedSpriteEntry> list, string id, Sprite sprite)
        {
            if (list == null || string.IsNullOrEmpty(id) || sprite == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id)
                {
                    list[i].sprite = sprite;
                    return;
                }
            }
            list.Add(new NamedSpriteEntry { id = id, sprite = sprite });
        }

        private static void UpsertTexture(List<NamedTextureEntry> list, string id, Texture2D texture)
        {
            if (list == null || string.IsNullOrEmpty(id) || texture == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id)
                {
                    list[i].texture = texture;
                    return;
                }
            }
            list.Add(new NamedTextureEntry { id = id, texture = texture });
        }

        private static void UpsertAudio(List<NamedAudioEntry> list, string id, AudioClip clip)
        {
            if (list == null || string.IsNullOrEmpty(id) || clip == null) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].id == id)
                {
                    list[i].clip = clip;
                    return;
                }
            }
            list.Add(new NamedAudioEntry { id = id, clip = clip });
        }
    }
}
