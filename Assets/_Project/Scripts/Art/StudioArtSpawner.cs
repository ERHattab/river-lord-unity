using UnityEngine;

namespace RiverLord.Art
{
    /// <summary>
    /// Instantiates a catalog/GLB prefab override, then weathers materials and normalizes scale.
    /// Returns null when the imported prefab is missing so callers can stream the .glb or
    /// keep procedural studio fallbacks.
    /// </summary>
    public static class StudioArtSpawner
    {
        public static GameObject TrySpawnCharacter(string id, Transform parent, Vector3 localPos)
        {
            var instance = TrySpawnPrefab(AssetOverrideRegistry.LoadCharacterModel(id), id, parent, localPos, true);
            if (instance != null && !CharacterMeshGuard.IsUsableHumanoid(instance, id))
            {
                UnityEngine.Object.Destroy(instance);
                return null;
            }
            return instance;
        }

        public static GameObject TrySpawnEnvironment(string id, Transform parent, Vector3 localPos)
        {
            return TrySpawnPrefab(AssetOverrideRegistry.LoadEnvironmentModel(id), id, parent, localPos, true);
        }

        public static GameObject TrySpawnMount(string id, Transform parent, Vector3 localPos)
        {
            return TrySpawnPrefab(AssetOverrideRegistry.LoadMountModel(id), id, parent, localPos, true);
        }

        public static GameObject TrySpawnWeapon(string id, Transform parent, Vector3 localPos)
        {
            return TrySpawnPrefab(AssetOverrideRegistry.LoadWeaponModel(id), id, parent, localPos, false);
        }

        public static void FinishImported(GameObject instance, string assetId, bool ground)
        {
            if (instance == null) return;
            MedievalPaletteNormalizer.Apply(instance);
            ModelScaleNormalizer.Normalize(instance, assetId, ground);
            var clipAnim = RiverLord.Presentation.GltfClipAnimator.EnsureOn(instance, bobIfNoClips: true);
            clipAnim?.PlayIdle();
        }

        public static void SpawnGlbOrFallback(string glbPath, string assetId, Transform parent, Vector3 localPos, bool ground, System.Action<GameObject> onDone)
        {
            if (string.IsNullOrEmpty(glbPath) || parent == null)
            {
                onDone?.Invoke(null);
                return;
            }

            GltfModelSpawner.SpawnGlbAsync(glbPath, parent, localPos, 1f, go =>
            {
                if (go != null) FinishImported(go, assetId, ground);
                onDone?.Invoke(go);
            });
        }

        private static GameObject TrySpawnPrefab(GameObject prefab, string id, Transform parent, Vector3 localPos, bool ground)
        {
            if (prefab == null) return null;
            var instance = GltfModelSpawner.TryInstantiatePrefab(prefab, parent, localPos, 1f);
            FinishImported(instance, id, ground);
            return instance;
        }
    }
}
