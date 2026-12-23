using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightRide
{
    /// <summary>밤하늘, 안개, 주변광, 카메라 후처리.</summary>
    public sealed class Look
    {
        readonly Material sky;
        readonly Camera cam;

        public Look(Camera cam)
        {
            this.cam = cam;
            Shader panoramic = Shader.Find("Skybox/Panoramic");
            if (panoramic != null)
            {
                sky = new Material(panoramic) { name = "NightSky" };
                sky.SetTexture("_MainTex", Art.Texture("sky"));
                RenderSettings.skybox = sky;
            }
            cam.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.011f;
            SetDawn(0f);
            DynamicGI.UpdateEnvironment();
            AddEffects();
        }

        /// <summary>0은 한밤, 1은 해 뜰 무렵.</summary>
        public void SetDawn(float dawn)
        {
            // 0.075는 하늘 그림의 지평선 아래 땅 색과 같아서 도로 끝이 하늘과 이어진다.
            Color haze = Color.Lerp(new Color(0.072f, 0.071f, 0.078f), new Color(0.55f, 0.42f, 0.38f), dawn);
            cam.backgroundColor = RenderSettings.fogColor = haze;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.105f, 0.115f, 0.145f), new Color(0.6f, 0.5f, 0.45f), dawn);
            if (sky == null) return;
            sky.SetFloat("_Exposure", Mathf.Lerp(1f, 22f, dawn * dawn));
            sky.SetColor("_Tint", Color.Lerp(new Color(0.5f, 0.5f, 0.5f), new Color(0.62f, 0.48f, 0.42f), dawn));
        }

        void AddEffects()
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var volume = new GameObject("Effects").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            VolumeProfile p = volume.profile;

            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            var color = p.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.25f);
            color.contrast.Override(12f);
            color.saturation.Override(-10f);
            color.colorFilter.Override(Color.white);
            color.hueShift.Override(0f);

            var bloom = p.Add<Bloom>(false);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.68f);

            var vignette = p.Add<Vignette>(false);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.45f);

            var grain = p.Add<FilmGrain>(false);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.38f);
            grain.response.Override(0.75f);
        }
    }
}
