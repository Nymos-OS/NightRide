using UnityEngine;

namespace NightRide
{
    /// <summary>모든 소리의 음량을 한곳에서 맞춘다. 차 밖 소리는 창문이 닫혀 있으면 먹먹하게 들린다.</summary>
    public sealed class Mixer : MonoBehaviour
    {
        public SoundBank Bank { get; private set; }

        /// <summary>엔진이 켜져 있는지. 꺼지면 바로 조용해진다.</summary>
        public bool Running;
        /// <summary>0은 정차 중, 1은 주행 속도.</summary>
        public float Speed;
        /// <summary>라디오에서 사람이 말하는 중인지.</summary>
        public bool OnAir;
        /// <summary>전기 간섭의 세기(0~1).</summary>
        public float Interference;
        public bool WindowOpen;
        public bool AtStation;
        /// <summary>태운 것이 다가온 정도(0~1). 숨소리와 심장 소리가 커진다.</summary>
        public float Dread;
        /// <summary>룸미러로 눈이 마주친 동안 숨을 참는다.</summary>
        public bool HoldsBreath;
        /// <summary>창밖에서 들리는 숨소리(0~1).</summary>
        public float BreathOutside;
        /// <summary>모든 반복 음을 끊는다.</summary>
        public bool Silent;

        const float MuffledCutoff = 750f, OpenCutoff = 18000f;

        AudioSource idle, road, hiss, voice, interference, breath, heart, drone, night, hum, inside, outside, door, left, menu;
        AudioLowPassFilter wall;
        float window, nextHowl;

        public static Mixer Build(Transform parent)
        {
            var m = Kit.Group("Mixer", parent, Vector3.zero).gameObject.AddComponent<Mixer>();
            m.Bank = new SoundBank();
            GameObject cab = m.gameObject, world = Kit.Group("Outside", m.transform, Vector3.zero).gameObject;
            m.idle = Source(cab, m.Bank.Idle);
            m.road = Source(cab, m.Bank.Road);
            m.hiss = Source(cab, m.Bank.Static);
            m.voice = Source(cab, m.Bank.Voice);
            m.interference = Source(cab, m.Bank.Interference);
            m.breath = Source(cab, m.Bank.Breath);
            m.heart = Source(cab, m.Bank.Heart);
            m.drone = Source(cab, m.Bank.Drone);
            m.inside = Source(cab, null);
            m.door = Source(cab, null);
            m.door.panStereo = 0.45f;
            m.left = Source(cab, null);
            m.left.panStereo = -0.5f;
            m.menu = Source(cab, null);
            m.menu.ignoreListenerPause = true;
            m.night = Source(world, m.Bank.Night);
            m.hum = Source(world, m.Bank.Hum);
            m.outside = Source(world, null);
            m.outside.panStereo = 0.45f;
            m.wall = world.AddComponent<AudioLowPassFilter>();
            m.wall.cutoffFrequency = MuffledCutoff;
            m.nextHowl = Time.time + Random.Range(25f, 60f);
            return m;
        }

        static AudioSource Source(GameObject on, AudioClip loop)
        {
            AudioSource s = on.AddComponent<AudioSource>();
            s.clip = loop;
            s.loop = loop != null;
            s.playOnAwake = false;
            s.volume = loop != null ? 0f : 1f;
            if (loop != null) s.Play();
            return s;
        }

        public void Play(AudioClip clip, float volume = 1f) => inside.PlayOneShot(clip, volume);

        /// <summary>조수석 문에서 나는 소리.</summary>
        public void PlayAtDoor(AudioClip clip, float volume = 1f) => door.PlayOneShot(clip, volume);

        /// <summary>옆 차선에서 나는 소리.</summary>
        public void PlayLeft(AudioClip clip, float volume = 1f) => left.PlayOneShot(clip, volume);

        /// <summary>일시정지 중에도 들리는 소리.</summary>
        public void PlayMenu(AudioClip clip) => menu.PlayOneShot(clip);

        /// <summary>차 밖에서 나는 소리. 창문이 닫혀 있으면 먹먹하다.</summary>
        public void PlayOutside(AudioClip clip, float volume = 1f) => outside.PlayOneShot(clip, volume);

        /// <summary>밤이 시작되기 전 상태로 되돌린다.</summary>
        public void ResetNight()
        {
            foreach (AudioSource s in new[] { inside, outside, door, left }) s.Stop();
            Running = true;
            OnAir = WindowOpen = AtStation = HoldsBreath = Silent = false;
            Speed = Interference = Dread = BreathOutside = 0f;
        }

        /// <summary>반복 음을 바로 끊고 정적을 만든다.</summary>
        public void Hush()
        {
            Silent = true;
            foreach (AudioSource s in new[] { idle, road, hiss, voice, interference, breath, heart, drone, night, hum }) s.volume = 0f;
        }

        void Update()
        {
            window = Mathf.MoveTowards(window, WindowOpen ? 1f : 0f, Time.deltaTime / 0.6f);
            // 귀는 주파수를 비율로 듣기 때문에 지수로 보간한다.
            wall.cutoffFrequency = MuffledCutoff * Mathf.Pow(OpenCutoff / MuffledCutoff, window);

            float gas = Running ? 1f : 0f;
            idle.pitch = 1f + 0.45f * Speed;
            Fade(idle, gas * Mathf.Lerp(0.20f + 0.08f * window, 0.14f, Speed), 1.5f);
            road.pitch = 0.80f + 0.20f * Speed;
            Fade(road, gas * 0.60f * Speed, 1.5f);

            Fade(hiss, gas * ((OnAir ? 0.14f : 0.035f) + 0.30f * Interference), 3f);
            Fade(voice, OnAir ? 0.40f : 0f, 2f);
            Fade(interference, 0.45f * Interference, 6f);

            Fade(night, 0.30f + 0.45f * window - 0.18f * Speed, 0.8f);
            Fade(hum, AtStation ? 0.7f : 0f, 0.6f);

            breath.panStereo = BreathOutside > 0f ? 0.45f : 0f;
            Fade(breath, Mathf.Max(0.55f * BreathOutside, Dread > 0f && !HoldsBreath ? 0.10f + 0.75f * Dread : 0f), 1.5f);
            heart.pitch = 0.9f + 0.5f * Dread;
            Fade(heart, 0.9f * Mathf.InverseLerp(0.25f, 1f, Dread), 1f);
            Fade(drone, 0.05f + 0.55f * Dread, 0.5f);

            if (!Silent && Time.time > nextHowl)
            {
                nextHowl = Time.time + Random.Range(45f, 100f);
                PlayOutside(Bank.Howl, 0.5f);
            }
        }

        void Fade(AudioSource s, float volume, float perSecond) =>
            s.volume = Mathf.MoveTowards(s.volume, Silent ? 0f : volume, perSecond * Time.deltaTime);
    }
}
