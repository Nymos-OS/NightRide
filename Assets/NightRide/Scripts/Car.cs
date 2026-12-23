using UnityEngine;

namespace NightRide
{
    /// <summary>차 내부와 룸미러. 차는 원점에 고정되고 도로가 움직인다.</summary>
    public sealed class Car : MonoBehaviour
    {
        public static readonly Vector3 Eye = new Vector3(-0.4f, 1.2f, 0f);
        public static readonly Vector3 Mirror = new Vector3(0f, 1.44f, 0.55f);
        public static readonly Vector3 WindowFace = new Vector3(1.22f, 1.2f, 0.12f);
        public static readonly Vector3 Sill = new Vector3(0.84f, 0.955f, 0.12f);
        public static readonly Vector3 BackSeat = new Vector3(0.28f, 1.13f, -1.2f);

        /// <summary>거울 카메라가 그리지 않는 레이어.</summary>
        public const int UnreflectedLayer = 8;
        /// <summary>거울 카메라만 그리는 레이어.</summary>
        public const int MirrorOnlyLayer = 9;
        static readonly Vector3 SideMirror = new Vector3(1.08f, 1.02f, 0.72f);

        readonly System.Collections.Generic.List<RenderTexture> images = new System.Collections.Generic.List<RenderTexture>();
        Light dome;
        Transform glass;
        Renderer fog;
        Material fogMat;

        public static Car Build(Kit kit)
        {
            var c = new GameObject("Car").AddComponent<Car>();
            c.BuildBody(kit);
            c.BuildMirrors(kit);
            c.BuildWindow(kit);
            c.SetDome(false);
            return c;
        }

        void BuildBody(Kit kit)
        {
            Transform t = transform;
            Material shell = kit.Mat("Shell", new Color(0.10f, 0.10f, 0.11f));
            Material seat = kit.Mat("Seat", new Color(0.20f, 0.13f, 0.09f));
            Material dark = kit.Mat("Dark", new Color(0.05f, 0.045f, 0.04f));

            kit.Box("Floor", t, new Vector3(0, 0.25f, -0.4f), new Vector3(1.8f, 0.06f, 3f), shell);
            kit.Box("Roof", t, new Vector3(0, 1.6f, -0.65f), new Vector3(1.8f, 0.05f, 2.3f), shell);
            kit.Box("Dash", t, new Vector3(0, 0.75f, 0.95f), new Vector3(1.8f, 0.32f, 0.5f), shell);
            kit.Box("Hood", t, new Vector3(0, 0.78f, 1.8f), new Vector3(1.7f, 0.1f, 1.3f), shell);
            kit.Box("Rear", t, new Vector3(0, 0.65f, -1.85f), new Vector3(1.8f, 0.8f, 0.06f), shell);
            kit.Box("Radio", t, new Vector3(0, 0.8f, 0.69f), new Vector3(0.26f, 0.1f, 0.02f), kit.Mat("RadioGlow", new Color(1f, 0.55f, 0.15f), 0.9f));

            foreach (int s in new[] { -1, 1 })
            {
                kit.Box("Door", t, new Vector3(s * 0.88f, 0.6f, -0.4f), new Vector3(0.06f, 0.7f, 2.9f), shell);
                kit.Box("PillarA", t, new Vector3(s * 0.88f, 1.28f, 0.72f), new Vector3(0.06f, 0.7f, 0.07f), shell)
                    .transform.localRotation = Quaternion.Euler(-28f, 0, 0);
                kit.Box("PillarB", t, new Vector3(s * 0.88f, 1.28f, -0.5f), new Vector3(0.06f, 0.68f, 0.12f), shell);
                kit.Box("PillarC", t, new Vector3(s * 0.88f, 1.28f, -1.8f), new Vector3(0.06f, 0.68f, 0.12f), shell);
                kit.Box("Cushion", t, new Vector3(s * 0.4f, 0.45f, -0.1f), new Vector3(0.55f, 0.2f, 0.55f), seat);
            }
            // 운전석 등받이는 카메라 뒤라 생략하고, 조수석 등받이는 낮춰서 거울 시야를 비운다.
            kit.Box("SeatBack", t, new Vector3(0.4f, 0.75f, -0.45f), new Vector3(0.5f, 0.5f, 0.13f), seat);
            kit.Box("BackCushion", t, new Vector3(0, 0.45f, -1.2f), new Vector3(1.6f, 0.2f, 0.6f), seat);
            kit.Box("BackRest", t, new Vector3(0, 0.8f, -1.6f), new Vector3(1.6f, 0.6f, 0.15f), seat);

            // 12조각으로 만든 운전대
            Transform wheel = Kit.Group("Wheel", t, new Vector3(-0.4f, 0.86f, 0.52f));
            wheel.localRotation = Quaternion.Euler(25f, 0, 0);
            for (int i = 0; i < 12; i++)
            {
                Quaternion q = Quaternion.Euler(0, 0, i * 30f);
                kit.Box("Rim", wheel, q * new Vector3(0, 0.18f, 0), new Vector3(0.1f, 0.025f, 0.025f), dark).transform.localRotation = q;
            }
            kit.Box("Spoke", wheel, Vector3.zero, new Vector3(0.35f, 0.04f, 0.02f), dark);

            foreach (int s in new[] { -1, 1 })
            {
                Light head = Kit.AddLight(LightType.Spot, t, new Vector3(s * 0.6f, 0.75f, 2.5f), new Color(1f, 0.93f, 0.78f), 9f, 38f);
                head.spotAngle = 62f;
                head.transform.localRotation = Quaternion.Euler(4f, s * 4f, 0);
            }
            dome = Kit.AddLight(LightType.Point, t, new Vector3(0.35f, 1.5f, 0.1f), new Color(1f, 0.90f, 0.70f), 1.1f, 2.6f);
            Kit.AddLight(LightType.Point, t, new Vector3(0, 1.0f, 0.5f), new Color(1f, 0.6f, 0.3f), 0.22f, 2.8f);
        }

        void BuildMirrors(Kit kit)
        {
            AddMirror(kit, "RoomMirror", Mirror, new Vector2(0.37f, 0.12f), new Vector3(0f, 1.38f, 0.35f), Quaternion.Euler(8f, 180f, 0), 34f, 720, 240);
            // 사이드미러는 창가에 선 사람의 옆모습을 비춘다.
            Vector3 lens = new Vector3(1.0f, 1.06f, 0.64f);
            AddMirror(kit, "SideMirror", SideMirror, new Vector2(0.22f, 0.15f), lens, Quaternion.LookRotation(WindowFace + new Vector3(0.05f, -0.08f, 0) - lens), 58f, 480, 320);
            // 거울에 뒷좌석이 희미하게 보일 만큼만 밝힌다.
            Kit.AddLight(LightType.Point, transform, new Vector3(0, 1.45f, -0.7f), new Color(0.5f, 0.62f, 0.8f), 0.3f, 1.8f);
            Kit.AddLight(LightType.Point, transform, new Vector3(1.35f, 1.5f, 0.75f), new Color(1f, 0.75f, 0.5f), 0.25f, 1.6f);
        }

        void BuildWindow(Kit kit)
        {
            glass = kit.Box("Glass", transform, Vector3.zero, new Vector3(0.012f, 0.66f, 1.15f), kit.Transparent("WindowGlass", new Color(0.55f, 0.65f, 0.7f, 0.10f))).transform;
            fogMat = kit.Transparent("BreathFog", new Color(0.85f, 0.9f, 0.95f, 0f));
            fog = kit.Shape(PrimitiveType.Sphere, "BreathFog", transform, new Vector3(0.885f, WindowFace.y - 0.07f, WindowFace.z), new Vector3(0.008f, 0.17f, 0.24f), fogMat).GetComponent<Renderer>();
            SetWindow(0f);
            SetFog(0f);
        }

        /// <summary>0은 닫힘, 1은 내려감.</summary>
        public void SetWindow(float open) => glass.localPosition = new Vector3(0.895f, 1.28f - 0.68f * open, 0.13f);

        /// <summary>유리에 서린 김의 진하기.</summary>
        public void SetFog(float amount)
        {
            fog.enabled = amount > 0.01f;
            fogMat.color = new Color(0.85f, 0.9f, 0.95f, 0.6f * amount);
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
            c.farClipPlane = 30f;
            c.cullingMask = ~(1 << UnreflectedLayer);
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.01f, 0.012f, 0.02f);
            c.targetTexture = image;
            kit.Shape(PrimitiveType.Quad, "Glass", frame, Vector3.zero, new Vector3(size.x, size.y, 1f), kit.Screen(image));
        }

        void OnDestroy()
        {
            foreach (RenderTexture image in images) image.Release();
        }
    }
}
