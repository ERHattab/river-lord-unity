using UnityEngine;

namespace RiverLord.Art
{
    /// <summary>
    /// Rejects weapon-only or prop meshes that were dropped into a character slot.
    /// axe_raider.glb currently contains a double-headed axe (node Axe_Double, no skin,
    /// no animation). Until the art team lands a real raider body, spawn code must
    /// fall back to an articulated humanoid instead of a floating axe.
    /// </summary>
    public static class CharacterMeshGuard
    {
        public static bool IsUsableHumanoid(GameObject instance, string assetId)
        {
            if (instance == null) return false;

            if (HasSkinnedBody(instance)) return true;
            if (HasHumanoidAvatar(instance)) return true;
            if (LooksLikeWeaponOrProp(instance, assetId)) return false;
            return HasHumanoidProportions(instance);
        }

        public static bool LooksLikeWeaponOrProp(GameObject instance, string assetId)
        {
            if (instance == null) return true;

            string blob = CollectNames(instance).ToLowerInvariant();
            if (blob.Contains("axe_double") || blob.Contains("double_battleaxe") || blob.Contains("wpn_"))
                return true;
            if (!string.IsNullOrEmpty(assetId) && assetId.StartsWith("wpn_"))
                return true;

            var bounds = ModelScaleNormalizer.ComputeWorldBounds(instance);
            Vector3 size = bounds.size;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float shortest = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (longest < 0.01f) return true;

            // A standing person is never a paper-thin slab. The current axe mesh is ~2.0 x 4.5 x 0.25.
            if (shortest / longest < 0.16f && !HasSkinnedBody(instance))
                return true;

            int meshCount = instance.GetComponentsInChildren<MeshFilter>(true).Length
                            + instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
            if (meshCount <= 2 && size.y > 2.4f && size.z < 0.45f && !HasSkinnedBody(instance))
                return true;

            return false;
        }

        private static bool HasSkinnedBody(GameObject instance)
        {
            var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            return skins != null && skins.Length > 0;
        }

        private static bool HasHumanoidAvatar(GameObject instance)
        {
            var animators = instance.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                var avatar = animators[i] != null ? animators[i].avatar : null;
                if (avatar != null && avatar.isHuman) return true;
            }
            return false;
        }

        private static bool HasHumanoidProportions(GameObject instance)
        {
            var bounds = ModelScaleNormalizer.ComputeWorldBounds(instance);
            Vector3 size = bounds.size;
            if (size.y < 0.8f) return false;
            if (size.y < size.x * 0.55f) return false;
            if (size.z < 0.18f) return false;
            return size.y >= size.z * 0.85f;
        }

        private static string CollectNames(GameObject instance)
        {
            var transforms = instance.GetComponentsInChildren<Transform>(true);
            var sb = new System.Text.StringBuilder(instance.name);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null) sb.Append(' ').Append(transforms[i].name);
            }

            var filters = instance.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] != null && filters[i].sharedMesh != null)
                    sb.Append(' ').Append(filters[i].sharedMesh.name);
            }
            return sb.ToString();
        }
    }
}
