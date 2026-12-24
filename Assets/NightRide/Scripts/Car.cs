using UnityEngine;

namespace NightRide
{
    /// <summary>트럭 운전실과 거울. 트럭은 제자리에 고정되고 도로가 움직인다.</summary>
    public sealed class Car : MonoBehaviour
    {
        /// <summary>운전실 바닥이 땅에서 더 올라간 높이. 아래 좌표는 모두 운전실 기준이다.</summary>
        public const float Lift = 0.35f;
        public static readonly Vector3 Eye = new Vector3(-0.5f, 2.1f, 0f);
        public static readonly Vector3 Mirror = new Vector3(0f, 2.36f, 0.66f);
        /// <summary>조수석 쪽으로 몸을 기울여 창밖을 내려다볼 때의 눈.</summary>
        public static readonly Vector3 LeanEye = new Vector3(0.15f, 2.3f, 0f);
        /// <summary>침대칸에 앉은 사람의 얼굴.</summary>
        public static readonly Vector3 BackSeat = new Vector3(0.1f, 2.12f, -1.25f);

        /// <summary>거울 카메라가 그리지 않는 레이어.</summary>
        public const int UnreflectedLayer = 8;
        /// <summary>거울 카메라만 그리는 레이어.</summary>
        public const int MirrorOnlyLayer = 9;
        static readonly Vector3 SideMirror = new Vector3(1.36f, 1.98f, 0.81f);

        readonly System.Collections.Generic.List<RenderTexture> images = new System.Collections.Generic.List<RenderTexture>();
        readonly Light[] heads = new Light[2];
        Light dome, dash;
        Transform glass;

        /// <summary>조수석 문밖 땅에 선 사람의 얼굴(월드 좌표). height는 머리에서 발까지.</summary>
        public static Vector3 OutsideFace(float height) => new Vector3(2.05f, height - 0.02f, 0.12f);

        public static Car Build(Kit kit)
        {
            var c = new GameObject("Car").AddComponent<Car>();
            c.transform.position = new Vector3(0f, Lift, 0f);
            c.BuildBody(kit);
            c.BuildMirrors(kit);
            c.BuildWindow(kit);
            c.SetDome(false);
            return c;
        }

        void BuildBody(Kit kit)
        {
            Transform t = transform;
            kit.Art.Place("Car", t, Vector3.zero);
            foreach (int s in new[] { -1, 1 })
            {
                Light head = Kit.AddLight(LightType.Spot, t, new Vector3(s * 0.85f, 1.05f, 3.15f), new Color(1f, 0.86f, 0.64f), 95f, 85f);
                head.spotAngle = 64f;
                head.innerSpotAngle = 22f;
                head.shadows = LightShadows.Soft;
                head.transform.localRotation = Quaternion.LookRotation(new Vector3(s * 1.4f, -1.40f, 17f));
                heads[(s + 1) / 2] = head;
            }
            // 천장등, 계기판 불빛, 침대칸의 작은 전구
            dome = Kit.AddLight(LightType.Point, t, new Vector3(0.35f, 2.45f, 0.1f), new Color(1f, 0.90f, 0.70f), 1.1f, 2.6f);
            dash = Kit.AddLight(LightType.Point, t, new Vector3(-0.35f, 1.80f, 0.38f), new Color(1f, 0.6f, 0.3f), DashGlow, 2.4f);
            Kit.AddLight(LightType.Point, t, new Vector3(0.55f, 2.42f, -1.15f), new Color(1f, 0.72f, 0.42f), 0.07f, 2.2f);
        }

        void BuildMirrors(Kit kit)
        {
            AddMirror(kit, "RoomMirror", Mirror, new Vector2(0.40f, 0.13f), new Vector3(0f, 2.34f, 0.42f), Quaternion.Euler(9f, 180f, 0), 36f, 960, 312);
            // 사이드미러는 문밖에 선 사람의 옆모습을 비춘다.
            Vector3 lens = SideMirror + new Vector3(0.02f, 0.02f, -0.06f);
            AddMirror(kit, "SideMirror", SideMirror, new Vector2(0.20f, 0.36f), lens, Quaternion.LookRotation(OutsideFace(1.5f) - new Vector3(0f, Lift, 0f) - lens), 46f, 400, 720);
            // 거울 속 사람이 희미하게 보일 만큼만 밝힌다.
            Kit.AddLight(LightType.Point, transform, new Vector3(1.75f, 2.1f, 0.95f), new Color(1f, 0.75f, 0.5f), 0.2f, 2.6f);
        }

        void BuildWindow(Kit kit)
        {
            glass = kit.Box("Glass", transform, Vector3.zero, new Vector3(0.012f, 0.93f, 1.50f), kit.Transparent("WindowGlass", new Color(0.55f, 0.65f, 0.7f, 0.08f))).transform;
            glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetWindow(0f);
        }

        /// <summary>0은 닫힘, 1은 내려감.</summary>
        public void SetWindow(float open) => glass.localPosition = new Vector3(0.985f, 1.985f - 0.95f * open, 0.08f);

        const float DashGlow = 0.05f;

        /// <summary>전기가 흔들리는 것처럼 계기판 불빛을 껌뻑인다. 흔들림의 세기(0~1)를 돌려준다. strength가 작을수록 드물고 약하다.</summary>
        public float Flicker(float strength = 1f)
        {
            float wave = Mathf.PerlinNoise(Time.time * 9f, 0.5f) * Mathf.PerlinNoise(Time.time * 0.9f, 7.5f);
            float burst = strength * Mathf.Clamp01(wave * 4f - 0.6f - 0.7f * (1f - strength));
            dash.intensity = DashGlow * (1f + 9f * burst);
            return burst;
        }

        public void Steady() => dash.intensity = DashGlow;

        public void SetHeadlights(bool on)
        {
            foreach (Light head in heads) head.enabled = on;
        }

        public void SetDome(bool on) => dome.enabled = on;

        void AddMirror(Kit kit, string name, Vector3 pos, Vector2 size, Vector3 lens, Quaternion aim, float fov, int width, int height)
        {
            Transform frame = Kit.Group(name, transform, pos);
            frame.localRotation = Quaternion.LookRotation(pos - Eye);
            kit.Box("Frame", frame, new Vector3(0, 0, 0.02f), new Vector3(size.x + 0.03f, size.y + 0.02f, 0.02f), kit.Mat("Dark", Color.black));

            var image = new RenderTexture(width, height, 24);
            images.Add(image);
            Camera c = Kit.Group(name + "Cam", transform, lens).gameObject.AddComponent<Camera>();
            c.transform.localRotation = aim;
            c.fieldOfView = fov;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = 60f;
            c.cullingMask = ~(1 << UnreflectedLayer);
            c.clearFlags = CameraClearFlags.Skybox;
            c.targetTexture = image;
            kit.Shape(PrimitiveType.Quad, "Glass", frame, Vector3.zero, new Vector3(size.x, size.y, 1f), kit.Screen(image));
        }

        void OnDestroy()
        {
            foreach (RenderTexture image in images) image.Release();
        }
    }
}
