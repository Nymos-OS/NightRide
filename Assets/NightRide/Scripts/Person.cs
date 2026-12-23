using UnityEngine;

namespace NightRide
{
    /// <summary>프리미티브로 만든 사람. 로컬 -Z가 정면이고 머리 중심이 원점이다.</summary>
    public sealed class Person : MonoBehaviour
    {
        /// <summary>위장이 벗겨진 모습.</summary>
        public static readonly Face Reptile = new Face { Skin = ReptileSkin, EyeGap = 0.058f, MouthWidth = 0.13f };
        const int ReptileSkin = 3;
        static readonly Color[] SkinTones = { new Color(0.86f, 0.68f, 0.55f), new Color(0.74f, 0.55f, 0.42f), new Color(0.80f, 0.72f, 0.66f), new Color(0.17f, 0.27f, 0.13f) };
        static readonly Color[] HairColors = { new Color(0.05f, 0.04f, 0.04f), new Color(0.22f, 0.13f, 0.08f), new Color(0.45f, 0.44f, 0.42f), new Color(0.38f, 0.22f, 0.10f) };
        static readonly Color[] Coats = { new Color(0.17f, 0.20f, 0.27f), new Color(0.30f, 0.12f, 0.11f), new Color(0.23f, 0.24f, 0.17f), new Color(0.33f, 0.30f, 0.25f) };

        readonly Transform[] lids = new Transform[2];
        readonly Renderer[] pupils = new Renderer[2];
        Material pupilDark, pupilShine;
        GameObject hands, trueFace;
        Renderer[] disguise;
        Tell tell;
        float nextBlink, flinchUntil;
        float eyeGap;
        Vector3 joltNow;

        public static Person Build(Kit kit, Transform parent, Face face, Tell tell)
        {
            Transform root = Kit.Group("Person", parent, Vector3.zero);
            var p = root.gameObject.AddComponent<Person>();
            p.tell = tell;
            p.nextBlink = Time.time + 1.5f;
            p.BuildHead(kit, face);
            p.BuildBody(kit, face);
            if (tell == Tell.SlipsWhenStartled)
            {
                p.disguise = p.GetComponentsInChildren<Renderer>(true);
                p.trueFace = Build(kit, root, Reptile, Tell.None).gameObject;
                p.trueFace.SetActive(false);
            }
            if (tell == Tell.MirrorShows) p.WearDisguise(kit);
            return p;
        }

        void BuildHead(Kit kit, Face f)
        {
            eyeGap = f.EyeGap;
            Transform t = transform;
            Material skin = kit.Mat("Skin" + f.Skin, SkinTones[f.Skin]);
            Material hair = kit.Mat("Hair" + f.HairColor, HairColors[f.HairColor]);
            Material white = kit.Mat("EyeWhite", new Color(0.85f, 0.83f, 0.78f));
            Material dark = kit.Mat("Dark", new Color(0.05f, 0.045f, 0.04f));
            pupilDark = dark;
            pupilShine = kit.Mat("EyeShine", new Color(0.95f, 1f, 0.75f), 3f);

            bool reptile = f.Skin == ReptileSkin;
            kit.Shape(PrimitiveType.Sphere, "Head", t, Vector3.zero, new Vector3(0.21f, 0.28f, 0.22f), skin);
            if (reptile)
            {
                // 튀어나온 주둥이와 정수리에서 광대로 이어지는 돌기
                Material ridge = kit.Mat("Ridge", new Color(0.09f, 0.15f, 0.07f));
                kit.Shape(PrimitiveType.Sphere, "Snout", t, new Vector3(0, -0.06f, -0.07f), new Vector3(0.17f, 0.11f, 0.17f), skin);
                for (int i = 0; i < 6; i++)
                    foreach (int s in new[] { -1, 1 })
                        kit.Shape(PrimitiveType.Sphere, "Ridge", t, new Vector3(s * (0.03f + i * 0.013f), 0.125f - i * 0.02f, -0.055f + i * 0.012f), Vector3.one * 0.03f, ridge);
                white = kit.Mat("EyeYellow", new Color(0.75f, 0.62f, 0.10f), 0.4f);
            }
            kit.Shape(PrimitiveType.Sphere, "Nose", t, new Vector3(0, -0.015f, -0.112f), new Vector3(0.03f, 0.055f, 0.035f), skin);
            kit.Box("Mouth", t, new Vector3(0, -0.075f, reptile ? -0.135f : -0.094f), new Vector3(f.MouthWidth, 0.009f, 0.014f), kit.Mat("Lip", new Color(0.42f, 0.17f, 0.16f)));

            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1 : 1) * f.EyeGap;
                kit.Shape(PrimitiveType.Sphere, "Eye", t, new Vector3(x, 0.025f, -0.088f), new Vector3(0.042f, 0.026f, 0.03f), white);
                pupils[i] = kit.Shape(PrimitiveType.Sphere, "Pupil", t, new Vector3(x, 0.025f, -0.1f), new Vector3(0.018f, 0.02f, 0.014f), dark).GetComponent<Renderer>();
                lids[i] = kit.Shape(PrimitiveType.Sphere, "Lid", t, new Vector3(x, 0.027f, -0.09f), new Vector3(0.05f, 0.036f, 0.04f), skin).transform;
                if (tell == Tell.SidewaysBlink) lids[i].GetComponent<Renderer>().sharedMaterial = kit.Mat("PaleLid", new Color(0.72f, 0.74f, 0.55f));
                lids[i].gameObject.SetActive(false);
                if (reptile) continue;
                kit.Box("Brow", t, new Vector3(x, 0.058f, -0.096f), new Vector3(0.05f, 0.009f, 0.014f), hair);
                if (f.Glasses)
                {
                    kit.Box("RimTop", t, new Vector3(x, 0.047f, -0.118f), new Vector3(0.068f, 0.006f, 0.006f), dark);
                    kit.Box("RimBottom", t, new Vector3(x, 0.001f, -0.118f), new Vector3(0.068f, 0.006f, 0.006f), dark);
                    kit.Box("RimL", t, new Vector3(x - 0.032f, 0.024f, -0.118f), new Vector3(0.006f, 0.05f, 0.006f), dark);
                    kit.Box("RimR", t, new Vector3(x + 0.032f, 0.024f, -0.118f), new Vector3(0.006f, 0.05f, 0.006f), dark);
                }
            }
            if (reptile) { Shine(true); return; }
            if (f.Mustache)
                kit.Box("Mustache", t, new Vector3(0, -0.053f, -0.102f), new Vector3(0.07f, 0.016f, 0.016f), hair);

            // 0 짧은 머리, 1 단발, 2 긴 머리, 3 모자
            if (f.HairStyle == 3)
            {
                Material cap = kit.Mat("Cap", new Color(0.13f, 0.19f, 0.24f));
                kit.Shape(PrimitiveType.Sphere, "Cap", t, new Vector3(0, 0.085f, 0.005f), new Vector3(0.235f, 0.15f, 0.245f), cap);
                kit.Box("Brim", t, new Vector3(0, 0.082f, -0.14f), new Vector3(0.16f, 0.012f, 0.09f), cap);
                return;
            }
            kit.Shape(PrimitiveType.Sphere, "Hair", t, new Vector3(0, 0.075f, 0.02f), new Vector3(0.235f, 0.2f, 0.235f), hair);
            if (f.HairStyle == 0) return;
            float length = f.HairStyle == 1 ? 0.2f : 0.4f;
            foreach (int s in new[] { -1, 1 })
                kit.Box("Side", t, new Vector3(s * 0.108f, 0.06f - length / 2, 0.02f), new Vector3(0.03f, length, 0.13f), hair);
            kit.Box("BackHair", t, new Vector3(0, 0.06f - length / 2, 0.1f), new Vector3(0.21f, length, 0.04f), hair);
        }

        void BuildBody(Kit kit, Face f)
        {
            Material coat = kit.Mat("Coat" + (f.Skin + f.HairColor) % 4, Coats[(f.Skin + f.HairColor) % 4]);
            Material skin = kit.Mat("Skin" + f.Skin, SkinTones[f.Skin]);
            kit.Shape(PrimitiveType.Cylinder, "Neck", transform, new Vector3(0, -0.17f, 0.01f), new Vector3(0.09f, 0.06f, 0.09f), skin);
            kit.Shape(PrimitiveType.Capsule, "Torso", transform, new Vector3(0, -0.55f, 0.04f), new Vector3(0.44f, 0.37f, 0.27f), coat);
            foreach (int s in new[] { -1, 1 })
                kit.Shape(PrimitiveType.Capsule, "Leg", transform, new Vector3(s * 0.1f, -1.22f, 0.04f), new Vector3(0.16f, 0.42f, 0.16f), kit.Mat("Trousers", new Color(0.10f, 0.10f, 0.13f)));
            foreach (int s in new[] { -1, 1 })
                kit.Shape(PrimitiveType.Capsule, "Arm", transform, new Vector3(s * 0.25f, -0.5f, 0), new Vector3(0.12f, 0.29f, 0.12f), coat);
        }

        /// <summary>조수석 창틀 위에 손을 얹는다. 좌표는 parent 기준이다.</summary>
        public void PutHandsOnSill(Kit kit, Transform parent, Vector3 sill, Face f)
        {
            Material skin = kit.Mat("Skin" + f.Skin, SkinTones[f.Skin]);
            Transform root = Kit.Group("Hands", parent, sill);
            hands = root.gameObject;
            for (int h = 0; h < 2; h++)
            {
                int fingers = tell == Tell.ThreeFingers ? 3 : 5;
                float z = h == 0 ? -0.2f : 0.2f;
                kit.Box("Palm", root, new Vector3(0.04f, 0.02f, z), new Vector3(0.08f, 0.03f, 0.11f), skin);
                for (int i = 0; i < fingers; i++)
                    kit.Box("Finger", root, new Vector3(-0.035f, -0.012f, z + (i - (fingers - 1) / 2f) * 0.12f / fingers), new Vector3(0.017f, 0.075f, 0.075f / fingers + 0.002f), skin);
            }
        }

        public void HideHands() { if (hands != null) Destroy(hands); }

        /// <summary>손전등이 얼굴에 닿았을 때만 동공이 갈라지는 개체가 드러난다.</summary>
        public void SetLit(bool lit) => Shine(lit && tell == Tell.SlitPupils);

        /// <summary>경적에 움찔하며 눈을 감는다. 위장이 약한 개체는 그 순간 본모습이 드러난다.</summary>
        public void Flinch()
        {
            flinchUntil = Time.time + 0.45f;
            ShowTrueFace(true);
        }

        void ShowTrueFace(bool on)
        {
            if (trueFace == null || trueFace.activeSelf == on) return;
            trueFace.SetActive(on);
            foreach (Renderer r in disguise) r.enabled = !on;
        }

        public bool Breathes => tell != Tell.NoBreath;

        // 맨눈에는 사람이, 거울에는 겹쳐 둔 본모습이 보인다.
        void WearDisguise(Kit kit)
        {
            SetLayer(Car.UnreflectedLayer);
            Build(kit, transform, Reptile, Tell.None).SetLayer(Car.MirrorOnlyLayer);
        }

        void SetLayer(int layer)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        public void Shine(bool on)
        {
            foreach (Renderer r in pupils)
            {
                r.sharedMaterial = on ? pupilShine : pupilDark;
                r.transform.localScale = on ? new Vector3(0.007f, 0.028f, 0.014f) : new Vector3(0.018f, 0.02f, 0.014f);
            }
        }

        void Update()
        {
            bool flinching = Time.time < flinchUntil;
            if (!flinching) ShowTrueFace(false);
            Vector3 jolt = flinching ? new Vector3(0, -0.03f, 0.07f) : Vector3.zero;
            transform.position += transform.rotation * (jolt - joltNow);
            joltNow = jolt;
            bool sideways = tell == Tell.SidewaysBlink && !flinching;
            float length = sideways ? 0.5f : 0.14f;
            bool closed = flinching || Time.time > nextBlink;
            for (int i = 0; i < 2; i++)
            {
                if (lids[i].gameObject.activeSelf != closed) lids[i].gameObject.SetActive(closed);
                float cover = sideways ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.time - nextBlink) / length)) : 1f;
                float outer = (i == 0 ? -1f : 1f) * 0.025f * (1f - cover);
                Vector3 at = lids[i].localPosition;
                lids[i].localPosition = new Vector3((i == 0 ? -1f : 1f) * eyeGap + outer, at.y, at.z);
                lids[i].localScale = new Vector3(0.05f * Mathf.Max(0.02f, cover), 0.036f, 0.04f);
            }
            if (Time.time > nextBlink + length) nextBlink = Time.time + Random.Range(1.8f, 4f);
        }

        void OnDestroy() => HideHands();
    }
}
