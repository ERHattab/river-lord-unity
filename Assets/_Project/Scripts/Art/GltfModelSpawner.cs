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

                var import = new GltfImport();
                bool loaded = await import.Load("file://" + fullPath);
                if (!loaded)
                {
                    onDone?.Invoke(null);
                    return;
                }

                var root = new GameObject(Path.GetFileNameWithoutExtension(assetPath));
                root.transform.SetParent(parent, false);
                root.transform.localPosition = localPos;
                root.transform.localScale = Vector3.one * scale;
                await import.InstantiateMainSceneAsync(root.transform);
                StripColliders(root);
                MedievalPaletteNormalizer.Apply(root);
                RiverLord.Presentation.GltfClipAnimator.EnsureOn(root, bobIfNoClips: false);
                onDone?.Invoke(root);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[River Lord] GLB yüklenemedi ({assetPath}): {ex.Message}");
                onDone?.Invoke(null);
            }
        }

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
