using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RiverLord.World
{
    /// <summary>
    /// Global URP volume for the Village: ACES, muted saturation, warm filter, restrained bloom.
    /// Built at setup time and again at Play Mode so the muted medieval grade always applies.
    /// </summary>
    public static class VillagePostProcess
    {
        public const string VolumeName = "VillageMedievalVolume";

        public static void Ensure()
        {
            EnableCameraPostProcessing();

            var existing = GameObject.Find(VolumeName);
            Volume volume = existing != null ? existing.GetComponent<Volume>() : null;
            if (volume == null)
            {
                var go = existing != null ? existing : new GameObject(VolumeName);
                volume = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
            }

            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 1f;
            volume.profile = BuildProfile();
        }

        public static VolumeProfile BuildProfile()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "RiverLordMedievalVolume";

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-16f);
            color.contrast.Override(8f);
            color.postExposure.Override(0.05f);
            color.colorFilter.Override(new Color(1.0f, 0.95f, 0.88f, 1f));
            color.hueShift.Override(0f);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.55f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.78f, 1f));
            bloom.highQualityFiltering.Override(false);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.42f);
            vignette.color.Override(new Color(0.12f, 0.09f, 0.06f, 1f));
            vignette.rounded.Override(false);

            return profile;
        }

        public static void EnableCameraPostProcessing()
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
            {
                var cam = cameras[i];
                if (cam == null) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }
    }
}
