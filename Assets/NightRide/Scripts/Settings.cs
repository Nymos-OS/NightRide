using UnityEngine;

namespace NightRide
{
    /// <summary>플레이어가 바꾸는 설정. 값은 모두 0~1 사이의 손잡이 위치로 저장한다.</summary>
    public static class Settings
    {
        const string VolumeKey = "NightRide.Volume", TurnKey = "NightRide.Sensitivity";

        public static float Volume { get; private set; } = 1f;
        public static float Sensitivity { get; private set; } = 0.5f;

        /// <summary>시선 속도 배율. 손잡이가 가운데면 1이다.</summary>
        public static float Turn => Mathf.Lerp(0.2f, 1.8f, Sensitivity);

        public static bool Fullscreen => Screen.fullScreen;

        public static void Load()
        {
            SetVolume(PlayerPrefs.GetFloat(VolumeKey, 1f));
            SetSensitivity(PlayerPrefs.GetFloat(TurnKey, 0.5f));
        }

        // 귀는 소리 크기를 비율로 듣기 때문에 제곱해서 손잡이 위치와 체감을 맞춘다.
        public static void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume * Volume;
        }

        public static void SetSensitivity(float value) => Sensitivity = Mathf.Clamp01(value);

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.SetFloat(TurnKey, Sensitivity);
            PlayerPrefs.Save();
        }

        /// <summary>전체 화면과 창 모드를 바꾼다. 고른 모드는 유니티가 저장한다.</summary>
        public static void ToggleFullscreen()
        {
            if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }
    }
}
