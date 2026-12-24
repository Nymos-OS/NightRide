using UnityEngine;

namespace NightRide
{
    /// <summary>추운 밤공기에 하얗게 보이는 입김.</summary>
    public sealed class Breath : MonoBehaviour
    {
        const float Period = 3.2f, Length = 1.9f;
        static readonly Color Tint = new Color(0.85f, 0.9f, 0.95f, 1f);

        Material mat;
        Texture2D cloud;
        Renderer body;
        float start, strength;

        /// <summary>head는 머리 중심이고 로컬 -Z가 정면이다.</summary>
        public static void Attach(Kit kit, Transform head, float strength = 1f)
        {
            var b = Kit.Group("Breath", head, Vector3.zero).gameObject.AddComponent<Breath>();
            b.start = Time.time;
            b.strength = strength;
            b.cloud = Cloud();
            kit.Mat("Breath", Tint, 0.12f);
            b.mat = new Material(kit.Transparent("Breath", Tint));
            b.mat.mainTexture = b.cloud;
            b.body = kit.Shape(PrimitiveType.Quad, "Puff", b.transform, Vector3.zero, Vector3.one, b.mat).GetComponent<Renderer>();
            b.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.Update();
        }

        public static void Detach(Transform head)
        {
            Breath b = head.GetComponentInChildren<Breath>();
            if (b != null) Destroy(b.gameObject);
        }

        // 가장자리로 갈수록 옅어지는 얼룩진 구름
        static Texture2D Cloud()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                float a = Mathf.Clamp01(1f - r);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a) * (0.45f + 0.75f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f))));
            }
            t.Apply();
            return t;
        }

        void Update()
        {
            float p = Mathf.Repeat(Time.time - start, Period) / Length;
            body.enabled = p < 1f;
            if (p >= 1f) return;
            // 입에서 나와 앞으로 퍼지며 떠오른다.
            Transform puff = body.transform;
            puff.localPosition = new Vector3(0.03f * p, -0.05f + 0.10f * p, -0.14f - 0.14f * p);
            puff.localRotation = Quaternion.Euler(25f, 0f, 40f * p);
            puff.localScale = Vector3.one * Mathf.Lerp(0.07f, 0.34f, Mathf.Sqrt(p));
            Color c = Tint;
            c.a = 0.55f * strength * Mathf.Clamp01(p * 8f) * (1f - p);
            mat.color = c;
        }

        void OnDestroy()
        {
            Destroy(mat);
            Destroy(cloud);
        }
    }
}
