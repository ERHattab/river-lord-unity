using System;
using System.IO;
using UnityEngine;
using GLTFast;

namespace RiverLord.Art
{
    /// <summary>
    /// Instantiates imported GLB prefabs when available, otherwise streams the .glb
    /// through glTFast so teammate drops appear without a code change.
    /// </summary>
    public static class GltfModelSpawner
    {
        public static GameObject TryInstantiatePrefab(GameObject prefab, Transform parent, Vector3 localPos, float scale = 1f)
        {
            if (prefab == null) return null;
            var instance = UnityEngine.Object.Instantiate(prefab, parent);
            instance.transform.localPosition = localPos;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * scale;
            StripColliders(instance);
            BindImportedClips(instance, prefab);
            RiverLord.Presentation.GltfClipAnimator.EnsureOn(instance, bobIfNoClips: false);
            return instance;
        }

        public static async void SpawnGlbAsync(string assetPath, Transform parent, Vector3 localPos, float scale, Action<GameObject> onDone)
        {
            if (string.IsNullOrEmpty(assetPath) || parent == null)
            {
                onDone?.Invoke(null);
                return;
            }

            GltfImport import = null;
            try
            {
                string fullPath = assetPath;
                if (!Path.IsPathRooted(fullPath))
                {
                    string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
                    fullPath = Path.Combine(projectRoot, assetPath);
                }

                if (!File.Exists(fullPath))
                {
                    onDone?.Invoke(null);
                    return;
                }

                import = new GltfImport();
                bool loaded = await import.Load("file://" + fullPath);
                if (!loaded)
                {
                    import.Dispose();
                    onDone?.Invoke(null);
                    return;
                }

                var root = new GameObject(Path.GetFileNameWithoutExtension(assetPath));
                root.transform.SetParent(parent, false);
                root.transform.localPosition = localPos;
                root.transform.localScale = Vector3.one * scale;
                await import.InstantiateMainSceneAsync(root.transform);
                StripColliders(root);

                var handle = root.GetComponent<GltfImportHandle>() ?? root.AddComponent<GltfImportHandle>();
                handle.Import = import;
                import = null;

                MedievalPaletteNormalizer.Apply(root);
                var clips = handle.Import != null ? handle.Import.GetAnimationClips() : null;
                var animator = RiverLord.Presentation.GltfClipAnimator.EnsureOn(root, bobIfNoClips: true);
                if (animator != null && clips != null && clips.Length > 0)
                {
                    animator.BindExternalClips(clips);
                }
                onDone?.Invoke(root);
            }
            catch (Exception ex)
            {
                import?.Dispose();
                Debug.LogWarning($"[River Lord] GLB yüklenemedi ({assetPath}): {ex.Message}");
                onDone?.Invoke(null);
            }
        }

        public static void BindImportedClips(GameObject instance, GameObject prefab)
        {
            if (instance == null) return;
            var animator = instance.GetComponent<RiverLord.Presentation.GltfClipAnimator>()
                           ?? instance.GetComponentInChildren<RiverLord.Presentation.GltfClipAnimator>(true);
#if UNITY_EDITOR
            var clips = LoadClipsFromAsset(prefab != null ? prefab : instance);
            if (clips != null && clips.Length > 0)
            {
                if (animator == null)
                {
                    animator = RiverLord.Presentation.GltfClipAnimator.EnsureOn(instance, bobIfNoClips: false);
                }
                animator?.BindExternalClips(clips);
            }
#endif
        }

#if UNITY_EDITOR
        private static AnimationClip[] LoadClipsFromAsset(GameObject source)
        {
            if (source == null) return null;
            string path = UnityEditor.AssetDatabase.GetAssetPath(source);
            if (string.IsNullOrEmpty(path)) return null;
            var assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets == null || assets.Length == 0) return null;
            var list = new System.Collections.Generic.List<AnimationClip>();
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && clip != null && !clip.name.StartsWith("__preview", StringComparison.Ordinal))
                {
                    list.Add(clip);
                }
            }
            return list.Count > 0 ? list.ToArray() : null;
        }
#endif

        public static void StripColliders(GameObject root)
        {
            if (root == null) return;
            var cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) UnityEngine.Object.Destroy(cols[i]);
            }
        }
    }
}
