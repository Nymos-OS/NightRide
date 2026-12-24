using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    /// <summary>히치하이커. 로컬 -Z가 정면이고 머리 중심이 원점이다.</summary>
    public sealed class Person : MonoBehaviour
    {
        public enum Pose { Look, Stand, Thumb, Wave, Seat, Grab }

        public static readonly string[] Cast = { "Dale", "June", "Walter", "Rosa", "Marcus", "Tom", "Bill", "Linda", "Ray", "Grace" };

        static readonly Pose[] Shaped = { Pose.Stand, Pose.Thumb, Pose.Wave, Pose.Seat, Pose.Grab };

        /// <summary>같은 자리에 겹쳐 둘 수 있는 몸 하나. 사람 모습이거나 본모습이다.</summary>
        sealed class Form
        {
            public SkinnedMeshRenderer Body;
            public Transform Root;
            public Material Eyes, Lid;
            public Art.Entry EyeInfo;

            public void Set(string shape, float weight)
            {
                int i = Body.sharedMesh.GetBlendShapeIndex(shape);
                if (i >= 0) Body.SetBlendShapeWeight(i, weight * 100f);
            }
        }

        readonly List<Form> forms = new List<Form>();
        readonly float[] weight = new float[Shaped.Length];
        Form skin, truth;
        Tell tell;
        Pose pose;
        float nextBlink, flinchUntil, phase, slitAt, talkUntil;
        bool wasLit, talking;
        Vector3 joltNow;

        /// <summary>머리 중심에서 발바닥까지의 거리.</summary>
        public float Height { get; private set; }

        /// <summary>어려운 밤에는 단서가 더 짧고 흐리게 나타난다.</summary>
        public bool Subtle;

        public bool Breathes => tell != Tell.NoBreath;

        /// <summary>reptile이면 같은 옷을 입은 본모습을 만든다.</summary>
        public static Person Build(Kit kit, Transform parent, Face face, Tell tell, Pose pose, bool reptile = false)
        {
            var p = Kit.Group("Person", parent, Vector3.zero).gameObject.AddComponent<Person>();
            string who = Cast[face.Who % Cast.Length];
            p.tell = tell;
            p.nextBlink = Time.time + 1.5f;
            p.phase = Random.value * 6f;
            p.skin = p.Add(kit, reptile ? who + "R" : who);
            if (tell == Tell.SlipsWhenStartled || tell == Tell.MirrorShows)
            {
                p.truth = p.Add(kit, who + "R");
                p.truth.Body.enabled = tell == Tell.MirrorShows;
            }
            if (tell == Tell.MirrorShows)
            {
                // 맨눈에는 사람이, 거울에는 겹쳐 둔 본모습이 보인다.
                p.skin.Body.gameObject.layer = Car.UnreflectedLayer;
                p.truth.Body.gameObject.layer = Car.MirrorOnlyLayer;
            }
            p.Take(pose, true);
            return p;
        }

        Form Add(Kit kit, string name)
        {
            Art.Model model = kit.Art.Load(name);
            var f = new Form { Root = Kit.Group(name, transform, Vector3.zero) };
            f.Body = f.Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            f.Body.sharedMesh = model.Mesh;
            f.Body.updateWhenOffscreen = true;
            Material[] mats = kit.Art.MaterialsOf(model);
            for (int i = 0; i < mats.Length; i++)
            {
                // 눈과 순막은 사람마다 따로 움직이므로 복제한다.
                if (mats[i].name.EndsWith("_Eyes"))
                {
                    f.EyeInfo = kit.Art.Info(mats[i].name);
                    f.Eyes = mats[i] = new Material(mats[i]);
                }
                else if (mats[i].name == "Membrane") f.Lid = mats[i] = new Material(mats[i]);
            }
            f.Body.sharedMaterials = mats;
            if (f.Lid != null) f.Lid.SetFloat("_Cutoff", 1.1f);
            if (forms.Count == 0) Height = model.Height;
            forms.Add(f);
            return f;
        }

        /// <summary>자세를 바꾼다. now가 아니면 천천히 옮겨 간다.</summary>
        public void Take(Pose next, bool now = false)
        {
            pose = next;
            if (!now) return;
            for (int i = 0; i < weight.Length; i++) weight[i] = Shaped[i] == next ? 1f : 0f;
            ApplyPose();
        }

        void ApplyPose()
        {
            foreach (Form f in forms)
            {
                for (int i = 0; i < weight.Length; i++) f.Set(Shaped[i].ToString(), Mathf.SmoothStep(0f, 1f, weight[i]));
                if (tell == Tell.ThreeFingers) f.Set("Three", Mathf.SmoothStep(0f, 1f, weight[2]));
            }
        }

        /// <summary>손전등이 얼굴에 닿으면 홍채가 노랗게 변하고 동공이 세로로 갈라진다.</summary>
        public void SetLit(bool lit)
        {
            if (tell != Tell.SlitPupils || skin.Eyes == null || lit == wasLit) return;
            wasLit = lit;
            slitAt = Time.time;
            ShowEyes(lit ? "slit_open" : skin.EyeInfo.tex, lit);
        }

        void ShowEyes(string texture, bool bright)
        {
            skin.Eyes.mainTexture = Art.Texture(texture);
            Shine(bright, new Color(0.30f, 0.27f, 0.20f) * (Subtle ? 0.45f : 1f));
        }

        public static readonly Color DeadShine = new Color(0.8f, 0.76f, 0.48f);
        public static readonly Color RedShine = new Color(1.6f, 0.16f, 0.06f);

        /// <summary>어둠 속에서 눈만 빛난다.</summary>
        public void Shine(bool on) => Shine(on, DeadShine);

        public void Shine(bool on, Color glow)
        {
            Material eyes = skin.Eyes;
            if (eyes == null) return;
            if (!on) { eyes.DisableKeyword("_EMISSION"); return; }
            eyes.EnableKeyword("_EMISSION");
            eyes.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            eyes.SetTexture("_EmissionMap", eyes.mainTexture);
            eyes.SetColor("_EmissionColor", glow);
        }

        /// <summary>말하는 동안 입을 움직인다. 0이면 다문다.</summary>
        public void Talk(float seconds)
        {
            talkUntil = Time.time + seconds;
            talking = true;
        }

        void MoveLips()
        {
            if (!talking) return;
            talking = Time.time < talkUntil;
            float open = Mathf.Abs(Mathf.Sin(Time.time * 11f)) * (0.35f + 0.65f * Mathf.PerlinNoise(Time.time * 5f, phase));
            OpenMouth(talking && tell != Tell.LipsStill ? (Subtle ? 0.35f : 0.6f) * open : 0f);
        }

        /// <summary>경적에 움찔하며 눈을 감는다. 위장이 약한 개체는 그 순간 본모습이 드러난다.</summary>
        public void Flinch()
        {
            flinchUntil = Time.time + (Subtle ? 0.25f : 0.45f);
            if (tell == Tell.SlipsWhenStartled) ShowTruth(true);
        }

        void ShowTruth(bool on)
        {
            truth.Body.enabled = on;
            skin.Body.enabled = !on;
        }

        public void OpenMouth(float amount)
        {
            foreach (Form f in forms) f.Set("MouthOpen", amount);
        }

        void Update()
        {
            bool flinching = Time.time < flinchUntil;
            if (!flinching && tell == Tell.SlipsWhenStartled && truth.Body.enabled) ShowTruth(false);
            Vector3 jolt = flinching ? new Vector3(0, -0.03f, 0.07f) : Vector3.zero;
            transform.position += transform.rotation * (jolt - joltNow);
            joltNow = jolt;

            bool moved = false;
            for (int i = 0; i < weight.Length; i++)
            {
                float to = Shaped[i] == pose ? 1f : 0f;
                if (weight[i] == to) continue;
                weight[i] = Mathf.MoveTowards(weight[i], to, Time.deltaTime / 0.7f);
                moved = true;
            }
            if (moved) ApplyPose();

            // 서 있는 사람의 작은 흔들림
            const float sway = 0.006f;
            float t = Time.time + phase;
            foreach (Form f in forms) f.Root.localPosition = new Vector3(Mathf.Sin(t * 0.9f), Mathf.Sin(t * 1.7f) * 0.6f, Mathf.Sin(t * 0.6f)) * sway;

            if (wasLit && Time.time > slitAt + 0.35f && skin.Eyes.mainTexture.name != skin.EyeInfo.slit) ShowEyes(skin.EyeInfo.slit, true);
            MoveLips();
            Blink(flinching);
        }

        void Blink(bool flinching)
        {
            if (tell == Tell.NeverBlinks) return;
            bool sideways = tell == Tell.SidewaysBlink && !flinching;
            float length = sideways ? (Subtle ? 0.36f : 0.55f) : 0.15f;
            float cover = Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.time - nextBlink) / length));
            if (Time.time > nextBlink + length) nextBlink = Time.time + Random.Range(1.8f, 4f) * (Subtle ? 1.6f : 1f);
            skin.Set("Blink", flinching ? 1f : sideways ? 0f : cover);
            // 순막의 알파는 바깥쪽이 1이고 안쪽이 0이라, 기준을 낮추면 옆에서부터 덮인다.
            if (skin.Lid != null) skin.Lid.SetFloat("_Cutoff", sideways && cover > 0f ? 1f - cover : 1.1f);
        }

        void OnDestroy()
        {
            foreach (Form f in forms)
            {
                if (f.Eyes != null) Destroy(f.Eyes);
                if (f.Lid != null) Destroy(f.Lid);
            }
        }
    }
}
