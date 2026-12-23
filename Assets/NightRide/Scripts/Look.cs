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
            // 씬 기본 하늘은 파란 낮 하늘이라 그대로 두면 밤에도 물체가 파랗게 반사한다.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = NightReflection();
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

        // 어두운 땅, 희미한 지평선, 검푸른 하늘만 있는 반사용 큐브맵
        static Cubemap NightReflection()
        {
            const int size = 16;
            var ground = new Color(0.010f, 0.009f, 0.008f);
            var horizon = new Color(0.045f, 0.040f, 0.042f);
            var zenith = new Color(0.008f, 0.010f, 0.016f);
            var map = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "NightReflection" };
            for (int face = 0; face < 6; face++)
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = 1f - (y + 0.5f) / size * 2f;
                // 옆면은 v가 위쪽이고, 윗면과 아랫면은 거의 수직이다.
                float up = (face == 2 ? 1f : face == 3 ? -1f : v) / Mathf.Sqrt(1f + u * u + v * v);
                Color c = Color.Lerp(horizon, up > 0f ? zenith : ground, Mathf.Sqrt(Mathf.Abs(up)));
                map.SetPixel((CubemapFace)face, x, y, c);
            }
            map.Apply(true);
            return map;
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
