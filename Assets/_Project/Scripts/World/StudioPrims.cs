using UnityEngine;

namespace RiverLord.World
{
    public static class StudioPrims
    {
        public static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            StudioMaterials.TintRenderer(renderer, mat);
            var col = go.GetComponent<Collider>();
            if (col != null && !collider) Object.Destroy(col);
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
            => Prim(PrimitiveType.Cube, parent, name, localPos, scale, mat, collider);

        public static GameObject Cyl(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
            => Prim(PrimitiveType.Cylinder, parent, name, localPos, scale, mat, collider);

        public static GameObject Sphere(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
            => Prim(PrimitiveType.Sphere, parent, name, localPos, scale, mat, collider);

        public static GameObject Capsule(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool collider = false)
            => Prim(PrimitiveType.Capsule, parent, name, localPos, scale, mat, collider);

        public static GameObject Empty(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static MeshFilter RiverMesh(Transform parent, string name, float length, float width, int xSeg, int zSeg, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;

            var mesh = new Mesh { name = name + "_Mesh" };
            int vx = xSeg + 1;
            int vz = zSeg + 1;
            var verts = new Vector3[vx * vz];
            var uvs = new Vector2[vx * vz];
            var norms = new Vector3[vx * vz];
            var tris = new int[xSeg * zSeg * 6];

            for (int z = 0; z < vz; z++)
            {
                for (int x = 0; x < vx; x++)
                {
                    float u = x / (float)xSeg;
                    float v = z / (float)zSeg;
                    int i = z * vx + x;
                    verts[i] = new Vector3((u - 0.5f) * length, 0f, (v - 0.5f) * width);
                    uvs[i] = new Vector2(u, v);
                    norms[i] = Vector3.up;
                }
            }

            int t = 0;
            for (int z = 0; z < zSeg; z++)
            {
                for (int x = 0; x < xSeg; x++)
                {
                    int i = z * vx + x;
                    tris[t++] = i;
                    tris[t++] = i + vx;
                    tris[t++] = i + 1;
                    tris[t++] = i + 1;
                    tris[t++] = i + vx;
                    tris[t++] = i + vx + 1;
                }
            }

            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            return filter;
        }
    }
}
