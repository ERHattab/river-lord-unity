using UnityEngine;
using RiverLord.Art;
using RiverLord.World;

namespace RiverLord.Characters
{
    public sealed class HorseActor : MonoBehaviour
    {
        public Transform riderSocket;
        public Transform[] legs;
        public Transform tail;
        public Transform neck;
        public float gaitSpeed = 1f;
        public bool moving;

        private float _phase;

        private void Update()
        {
            var clip = GetComponent<RiverLord.Presentation.GltfClipAnimator>()
                       ?? GetComponentInChildren<RiverLord.Presentation.GltfClipAnimator>(true);
            if (clip != null)
            {
                clip.SetMoving(moving);
                if (clip.HasClips) return;
            }

            _phase += Time.deltaTime * (moving ? 9.5f * gaitSpeed : 1.6f);
            float swing = moving ? 28f : 4f;
            if (legs != null)
            {
                for (int i = 0; i < legs.Length; i++)
                {
                    if (legs[i] == null) continue;
                    float sign = (i % 2 == 0) ? 1f : -1f;
                    if (i >= 2) sign = -sign;
                    legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_phase + i) * swing * sign, 0f, 0f);
                }
            }
            if (tail != null) tail.localRotation = Quaternion.Euler(18f + Mathf.Sin(_phase * 0.7f) * 10f, Mathf.Sin(_phase * 0.4f) * 8f, 0f);
            if (neck != null) neck.localRotation = Quaternion.Euler(-12f + Mathf.Sin(_phase * 0.5f) * 4f, 0f, 0f);
            if (moving)
            {
                transform.position += Vector3.up * (Mathf.Abs(Mathf.Sin(_phase)) * 0.015f);
            }
        }
    }

    public static class HorseFactory
    {
        public static HorseActor Spawn(Transform parent, string name, Vector3 worldPos, Color coat, bool armored, string riderId = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            worldPos = WalkableBounds.ClampToWalkable(worldPos);
            root.transform.position = worldPos;
            if (root.GetComponent<WalkClamp>() == null) root.AddComponent<WalkClamp>();

            string mountId = MountIdFor(riderId, coat, armored);
            var imported = StudioArtSpawner.TrySpawnMount(mountId, root.transform, Vector3.zero);
            if (imported == null)
            {
                string glb = AssetOverrideRegistry.ResolveMountGlbPath(mountId);
                if (!string.IsNullOrEmpty(glb))
                {
                    GltfModelSpawner.SpawnGlbAsync(glb, root.transform, Vector3.zero, 1f, go =>
                    {
                        if (go != null)
                        {
                            StudioArtSpawner.FinishImported(go, mountId, true);
                            RiverLord.Presentation.GltfClipAnimator.EnsureOn(go, bobIfNoClips: true);
                        }
                    });
                    var pending = root.AddComponent<HorseActor>();
                    var pendingSocket = StudioPrims.Empty(root.transform, "RiderSocket", new Vector3(0f, 1.42f, 0.02f));
                    pending.riderSocket = pendingSocket.transform;
                    return pending;
                }
            }
            else
            {
                var actorImported = root.AddComponent<HorseActor>();
                var socketImported = StudioPrims.Empty(root.transform, "RiderSocket", new Vector3(0f, 1.42f, 0.02f));
                actorImported.riderSocket = socketImported.transform;
                RiverLord.Presentation.GltfClipAnimator.EnsureOn(imported, bobIfNoClips: true);
                return actorImported;
            }

            var bodyMat = StudioMaterials.Lit("horse_" + ColorUtility.ToHtmlStringRGB(coat), coat, 0.04f, 0.32f);
            var maneMat = StudioMaterials.Lit("horse_mane", new Color(0.18f, 0.12f, 0.08f), 0.02f, 0.2f);
            var hoofMat = StudioMaterials.Lit("horse_hoof", new Color(0.16f, 0.12f, 0.10f), 0.08f, 0.25f);
            var leather = StudioMaterials.Lit("horse_tack", new Color(0.36f, 0.20f, 0.10f), 0.05f, 0.3f);
            var metal = StudioMaterials.Metal("horse_barding", new Color(0.72f, 0.62f, 0.28f), 0.7f);

            StudioPrims.Capsule(root.transform, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.55f, 1.15f), bodyMat);
            var neck = StudioPrims.Capsule(root.transform, "Neck", new Vector3(0f, 1.45f, 0.55f), new Vector3(0.28f, 0.38f, 0.28f), bodyMat);
            neck.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            StudioPrims.Sphere(root.transform, "Head", new Vector3(0f, 1.72f, 0.92f), new Vector3(0.28f, 0.26f, 0.42f), bodyMat);
            StudioPrims.Box(root.transform, "Mane", new Vector3(0f, 1.62f, 0.48f), new Vector3(0.08f, 0.42f, 0.55f), maneMat);
            var tail = StudioPrims.Capsule(root.transform, "Tail", new Vector3(0f, 1.05f, -0.72f), new Vector3(0.12f, 0.32f, 0.12f), maneMat);

            var legs = new Transform[4];
            Vector3[] legPos =
            {
                new Vector3(-0.18f, 0.42f, 0.38f),
                new Vector3(0.18f, 0.42f, 0.38f),
                new Vector3(-0.18f, 0.42f, -0.38f),
                new Vector3(0.18f, 0.42f, -0.38f)
            };
            for (int i = 0; i < 4; i++)
            {
                var leg = StudioPrims.Empty(root.transform, "Leg" + i, legPos[i]);
                StudioPrims.Cyl(leg.transform, "Upper", new Vector3(0f, -0.18f, 0f), new Vector3(0.10f, 0.20f, 0.10f), bodyMat);
                StudioPrims.Cyl(leg.transform, "Lower", new Vector3(0f, -0.52f, 0f), new Vector3(0.08f, 0.18f, 0.08f), bodyMat);
                StudioPrims.Cyl(leg.transform, "Hoof", new Vector3(0f, -0.74f, 0f), new Vector3(0.10f, 0.05f, 0.10f), hoofMat);
                legs[i] = leg.transform;
            }

            StudioPrims.Box(root.transform, "Saddle", new Vector3(0f, 1.38f, 0.02f), new Vector3(0.42f, 0.10f, 0.48f), leather);
            if (armored)
            {
                StudioPrims.Box(root.transform, "Barding", new Vector3(0f, 1.12f, 0.05f), new Vector3(0.62f, 0.28f, 0.95f), metal);
                StudioPrims.Box(root.transform, "Chanfron", new Vector3(0f, 1.74f, 1.05f), new Vector3(0.22f, 0.18f, 0.18f), metal);
            }

            var socket = StudioPrims.Empty(root.transform, "RiderSocket", new Vector3(0f, 1.52f, 0.02f));
            var actor = root.AddComponent<HorseActor>();
            actor.riderSocket = socket.transform;
            actor.legs = legs;
            actor.tail = tail.transform;
            actor.neck = neck.transform;
            return actor;
        }

        public static string MountIdFor(string riderId, Color coat, bool armored)
        {
            if (riderId == "lord") return "mount_warhorse_black";
            if (riderId == "alparslan") return "mount_warhorse_white";
            if (riderId == "donkey") return "mount_donkey_grey";
            if (armored) return "mount_warhorse_brown";
            if (coat.r > 0.45f) return "mount_donkey_grey";
            return "mount_warhorse_brown";
        }
    }
}
