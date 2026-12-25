#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using RiverLord.Art;

namespace RiverLord.EditorTools
{
    /// <summary>
    /// Editor entry for the same weathering pass used at runtime on imported GLBs.
    /// </summary>
    public static class MedievalPaletteNormalizerEditor
    {
        [MenuItem("River Lord/Normalize Medieval Palette", priority = 30)]
        public static void NormalizeSelectionOrScene()
        {
            int count = 0;
            var selected = Selection.gameObjects;
            if (selected != null && selected.Length > 0)
            {
                for (int i = 0; i < selected.Length; i++)
                {
                    MedievalPaletteNormalizer.Apply(selected[i]);
                    count++;
                }
            }
            else
            {
                var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MedievalPaletteNormalizer.Apply(renderers[i]);
                    count++;
                }
            }

            Debug.Log($"[River Lord] Medieval palette normalized on {count} object(s).");
        }
    }
}
#endif
