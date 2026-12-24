using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    public enum RoadEvent
    {
        Overtaken,          // 뒤에서 온 차가 추월하고는 앞에서 불이 꺼지며 사라진다
        DarkCar,            // 불을 끈 채 마주 오던 차가 코앞에서 불을 켠다
        SamePerson,         // 방금 지나친 사람이 또 서 있다
        Crosser,            // 뭔가 전조등 앞을 가로지른다
        OnTheRoof,          // 지붕에 뭔가 내려앉는다
        Whisper,            // 라디오가 기사에게 말을 건다
        Crowd,              // 등을 돌리고 선 사람들이 한꺼번에 돌아본다
        LightsOut           // 전조등이 나갔다 들어오면 길 한가운데 누가 있다
    }

    /// <summary>한 구간을 달리는 동안 벌어지는 일 하나. 단서와는 상관없고 피해도 없다.</summary>
    public sealed class Encounter
    {
        // 고장 난 차는 8초쯤 뒤로 지나가므로, 앞을 가리는 일은 그 뒤에 일으킨다.
        const float Late = 8.5f, Shoulder = -0.115f, OtherLane = -3.4f;

        static readonly string[] Whispers =
        {
            "'...듣고 계신 거 압니다, 기사님.'",
            "'...방금 지나친 사람, 아직도 트럭을 보고 있습니다.'",
            "'...오늘 밤 그 도로에 트럭은 한 대뿐입니다. 그런데 불빛은 왜 둘이죠?'",
            "'...기사님, 지금 몇 명이 타고 있습니까?'"
        };

        readonly RoadEvent kind;
        readonly Kit kit;
        readonly Car car;
        readonly Mixer mixer;
        readonly Transform scene;
        readonly Face stranger;
        readonly List<Transform> things = new List<Transform>();
        readonly string whisper;
        GameObject lamps;
        float began;                         // 마지막 단계가 시작된 시각
        int step;

        /// <summary>화면 아래에 띄울 지문과 라디오 문구. 없으면 빈 문자열이다.</summary>
        public string Line { get; private set; } = "";
        public string Radio { get; private set; } = "";
        public float RadioTime { get; private set; }
        public float Shake { get; private set; }
        public float Interference { get; private set; }

        /// <summary>오른쪽 갓길을 쓰는 일은 고장 난 차와 겹칠 수 없다.</summary>
        public static bool NeedsShoulder(RoadEvent e) => e == RoadEvent.SamePerson || e == RoadEvent.Crowd;

        public Encounter(RoadEvent kind, Kit kit, Car car, Mixer mixer, Transform scene, Face stranger)
        {
            this.kind = kind;
            this.kit = kit;
            this.car = car;
            this.mixer = mixer;
            this.scene = scene;
            this.stranger = stranger;
            whisper = Whispers[Random.Range(0, Whispers.Length)];
        }

        SoundBank Sounds => mixer.Bank;

        /// <summary>t는 출발한 뒤 지난 시간, moved는 이번 프레임에 도로가 움직인 거리.</summary>
        public void Step(float t, float moved)
        {
            foreach (Transform thing in things) thing.position += Vector3.back * moved;
            switch (kind)
            {
                case RoadEvent.Overtaken: Overtake(t, moved); break;
                case RoadEvent.DarkCar: MeetDarkCar(t); break;
                case RoadEvent.SamePerson: PassSamePerson(t); break;
                case RoadEvent.Crosser: Cross(t); break;
                case RoadEvent.OnTheRoof: LandOnRoof(t); break;
                case RoadEvent.Whisper: SpeakToDriver(t); break;
                case RoadEvent.Crowd: PassCrowd(t); break;
                case RoadEvent.LightsOut: LoseLights(t); break;
            }
        }

        public void End()
        {
            Clear();
            car.SetHeadlights(true);
        }

        void Clear()
        {
            foreach (Transform thing in things) Object.Destroy(thing.gameObject);
            things.Clear();
        }

        // 다음 단계로 넘어갈 시각이 되었으면 한 번만 true
        bool Begin(int next, float at, float t)
        {
            if (step != next || t < at) return false;
            step++;
            began = t;
            return true;
        }

        Person Stand(Face face, float x, float z, bool onRoad, bool reptile = false, Person.Pose pose = Person.Pose.Stand)
        {
            Person p = Person.Build(kit, scene, face, Tell.None, pose, reptile);
            p.transform.position = new Vector3(x, p.Height + (onRoad ? 0f : Shoulder), z);
            things.Add(p.transform);
            return p;
        }

        void Overtake(float t, float moved)
        {
            const float gain = 9f;
            if (Begin(0, 5f, t)) things.Add(Road.MovingCar(kit, scene, OtherLane, -30f, true, out lamps));
            if (step == 0 || things.Count == 0) return;
            things[0].position += Vector3.forward * (moved + gain * Time.deltaTime);
            // 소리는 2.6초 뒤가 가장 크다. 나란해지는 순간에 맞춘다.
            if (Begin(1, 5.7f, t)) mixer.PlayLeft(Sounds.Pass, 0.8f);
            if (things[0].position.z > 34f) Clear();
        }

        void MeetDarkCar(float t)
        {
            if (Begin(0, Late, t))
            {
                things.Add(Road.MovingCar(kit, scene, OtherLane, 125f, false, out lamps));
                lamps.SetActive(false);
            }
            if (step == 0) return;
            things[0].position += Vector3.back * (17f * Time.deltaTime);
            if (Begin(1, Late + 1f, t)) mixer.PlayLeft(Sounds.Pass, 0.9f);
            if (step == 2 && things[0].position.z < 44f)
            {
                step++;
                lamps.SetActive(true);
                mixer.PlayLeft(Sounds.OtherHorn, 0.9f);
            }
        }

        void PassSamePerson(float t)
        {
            // 처음에는 등을 돌리고, 다음에는 옆을 보고, 마지막에는 길 가까이에서 이쪽을 본다.
            if (Begin(0, 2.5f, t)) Stand(stranger, 3.1f, 75f, false).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            if (Begin(1, 5.5f, t)) Stand(stranger, 2.8f, 75f, false).transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            if (Begin(2, 8.5f, t)) Stand(stranger, 2.2f, 75f, false).Shine(true);
            if (step == 3 && things[2].position.z < 38f)
            {
                step++;
                mixer.Play(Sounds.Sting, 0.7f);
            }
        }

        void Cross(float t)
        {
            const float seconds = 1.1f, lean = 25f;
            if (Begin(0, Late, t))
            {
                Person p = Stand(stranger, -7f, 46f, true, true, Person.Pose.Grab);
                p.transform.position = new Vector3(-7f, p.Height * Mathf.Cos(lean * Mathf.Deg2Rad), 46f);
                p.transform.rotation = Quaternion.Euler(-lean, -90f, 0f);
                p.Shine(true);
                mixer.Play(Sounds.Sting, 0.5f);
            }
            if (things.Count == 0) return;
            float s = (t - began) / seconds;
            Vector3 at = things[0].position;
            things[0].position = new Vector3(Mathf.Lerp(-7f, 9f, s), at.y, at.z);
            if (s >= 1f) Clear();
        }

        void LandOnRoof(float t)
        {
            if (Begin(0, Late, t))
            {
                mixer.Play(Sounds.Thump);
                Line = Lang.T("(지붕 위로 뭔가 떨어졌다.)");
            }
            Shake = step == 1 ? 0.03f * Mathf.Clamp01(1f - (t - began) / 0.35f) : 0f;
            if (step == 1 && t > began + 1.2f)
            {
                step++;
                began = t;
                mixer.Play(Sounds.Crawl);
            }
            if (step == 2 && t > began + 0.8f) Line = "";
        }

        void SpeakToDriver(float t)
        {
            const float from = 9f, to = 12.6f;
            bool on = t > from && t < to;
            Radio = on ? Lang.T(whisper) : "";
            RadioTime = t - from;
            Interference = Mathf.Abs(t - from) < 0.25f || Mathf.Abs(t - to) < 0.2f ? 0.8f : 0f;
        }

        void PassCrowd(float t)
        {
            if (Begin(0, 4f, t))
            {
                int first = Random.Range(0, Person.Cast.Length);
                for (int i = 0; i < 5; i++)
                    Stand(new Face { Who = first + i * 3 }, 2.6f + 0.7f * (i % 2), 75f + i * 1.9f, false).transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (step == 1 && things[0].position.z < 33f)
            {
                step++;
                began = t;
                mixer.Play(Sounds.Sting, 0.6f);
                foreach (Transform thing in things) thing.GetComponent<Person>().Shine(true);
            }
            if (step != 2) return;
            foreach (Transform thing in things) thing.rotation = Quaternion.Euler(0f, Mathf.Lerp(180f, 0f, (t - began) / 0.3f), 0f);
        }

        void LoseLights(float t)
        {
            if (Begin(0, Late, t))
            {
                car.SetHeadlights(false);
                mixer.Play(Sounds.Click);
            }
            Interference = step == 1 && t < began + 0.4f ? 0.8f : 0f;
            if (Begin(1, Late + 1.3f, t))
            {
                Stand(stranger, 0.1f, 34f, true, true).Shine(true);
                car.SetHeadlights(true);
                mixer.Play(Sounds.Sting, 0.9f);
            }
            if (step == 2 && things[0].position.z < 7f)
            {
                // 부딪히기 직전에 다시 꺼진다. 불이 들어오면 아무도 없다.
                step++;
                began = t;
                Clear();
                car.SetHeadlights(false);
                mixer.Play(Sounds.Thump, 0.8f);
            }
            if (step != 3) return;
            Shake = 0.02f * Mathf.Clamp01(1f - (t - began) / 0.3f);
            if (t > began + 0.5f)
            {
                step++;
                car.SetHeadlights(true);
            }
        }
    }
}
