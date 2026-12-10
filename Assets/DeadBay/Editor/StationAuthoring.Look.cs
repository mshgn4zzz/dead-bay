using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadBay.Editor
{
    public partial class StationAuthoring
    {
        private const string GradePath = Root + "/Art/Station Grade.asset";
        private const string AirFeatureName = "Height fog and lantern scatter";
        private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";

        private void ConfigureLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ReadColor("555e62");
            RenderSettings.ambientIntensity = 0.72f;
            RenderSettings.reflectionIntensity = 0.42f;
            RenderSettings.fog = false;

            ConfigureAirPass();
            Volume volume = Group("Global Grade", _world, Vector3.zero).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = ReadGrade();
        }

        private VolumeProfile ReadGrade()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GradePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, GradePath);
            }

            Bloom bloom = ReadOverride<Bloom>(profile);
            bloom.threshold.Override(0.96f);
            bloom.intensity.Override(0.46f);
            bloom.scatter.Override(0.63f);
            bloom.maxIterations.Override(4);

            Vignette vignette = ReadOverride<Vignette>(profile);
            vignette.intensity.Override(0.19f);
            vignette.smoothness.Override(0.54f);

            ColorAdjustments grade = ReadOverride<ColorAdjustments>(profile);
            grade.postExposure.Override(0.38f);
            grade.contrast.Override(13f);
            grade.saturation.Override(-17f);

            SplitToning toning = ReadOverride<SplitToning>(profile);
            toning.shadows.Override(new Color(0.474f, 0.493f, 0.516f));
            toning.highlights.Override(new Color(0.533f, 0.511f, 0.465f));
            toning.balance.Override(-8f);

            FilmGrain grain = ReadOverride<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            grain.response.Override(0.67f);

            Tonemapping tonemapping = ReadOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T ReadOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T settings) == false)
            {
                settings = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(settings, profile);
            }

            settings.active = true;
            EditorUtility.SetDirty(settings);
            return settings;
        }

        private void ConfigureAirPass()
        {
            UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            if (renderer == null)
            {
                throw new System.InvalidOperationException("The station needs its desktop URP renderer.");
            }

            Material air = UpdateMaterial("Station Air", "Dead Bay/Station Air");
            FullScreenPassRendererFeature feature = ReadAirFeature(renderer);
            feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            feature.requirements = ScriptableRenderPassInput.Depth;
            feature.fetchColorBuffer = false;
            feature.bindDepthStencilAttachment = false;
            feature.passMaterial = air;
            feature.passIndex = 0;
            feature.SetActive(true);
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(renderer);
        }

        private static FullScreenPassRendererFeature ReadAirFeature(UniversalRendererData renderer)
        {
            foreach (ScriptableRendererFeature entry in renderer.rendererFeatures)
            {
                if (entry is FullScreenPassRendererFeature air && entry.name == AirFeatureName)
                {
                    return air;
                }
            }

            FullScreenPassRendererFeature feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            feature.name = AirFeatureName;
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);

            SerializedObject data = new SerializedObject(renderer);
            SerializedProperty featureMap = data.FindProperty("m_RendererFeatureMap");
            int index = renderer.rendererFeatures.Count - 1;
            featureMap.arraySize = renderer.rendererFeatures.Count;
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id) == false)
            {
                throw new System.InvalidOperationException("Could not register the station air pass.");
            }

            featureMap.GetArrayElementAtIndex(index).longValue = id;
            data.ApplyModifiedPropertiesWithoutUndo();
            return feature;
        }
    }
}
