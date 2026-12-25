using GLTFast;
using UnityEngine;

namespace RiverLord.Art
{
    /// <summary>
    /// Keeps a runtime glTFast import alive for the lifetime of the spawned instance.
    /// Disposing or losing the import too early drops textures and animation clips,
    /// which is what turns wolves and heroes into flat white meshes.
    /// </summary>
    public sealed class GltfImportHandle : MonoBehaviour
    {
        public GltfImport Import;

        private void OnDestroy()
        {
            if (Import == null) return;
            Import.Dispose();
            Import = null;
        }
    }
}
