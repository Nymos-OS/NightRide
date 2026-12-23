using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    /// <summary>고정된 차 옆으로 도로와 사막을 흘려보낸다.</summary>
    public sealed class Road : MonoBehaviour
    {
        const float Behind = -25f, Length = 100f;
        readonly List<Transform> moving = new List<Transform>();

        public static Road Build(Kit kit)
        {
            var r = new GameObject("Road").AddComponent<Road>();
            Transform t = r.transform;
            float mid = Behind + Length / 2;
            kit.Box("Ground", t, new Vector3(0, -0.1f, mid), new Vector3(80f, 0.1f, Length), kit.Mat("Sand", new Color(0.27f, 0.20f, 0.13f), 0f, Kit.Noise(0.5f), new Vector2(30, 40)));
            kit.Box("Asphalt", t, new Vector3(-1.6f, -0.05f, mid), new Vector3(7.4f, 0.1f, Length), kit.Mat("Asphalt", new Color(0.15f, 0.15f, 0.16f), 0f, Kit.Noise(0.6f), new Vector2(4, 50)));
            Material paint = kit.Mat("Paint", new Color(0.75f, 0.70f, 0.45f));
            Material bark = kit.Mat("Bark", new Color(0.13f, 0.10f, 0.08f));
            Material leaf = kit.Mat("Leaf", new Color(0.12f, 0.17f, 0.10f));
            Material post = kit.Mat("Post", new Color(0.70f, 0.70f, 0.66f));

            for (int i = 0; i < 20; i++)
                r.moving.Add(kit.Box("Dash", t, new Vector3(-1.6f, 0.005f, Behind + i * 5f), new Vector3(0.13f, 0.01f, 2.2f), paint).transform);
            for (int i = 0; i < 10; i++)
                r.moving.Add(kit.Box("Post", t, new Vector3(2.4f, 0.4f, Behind + i * 10f), new Vector3(0.09f, 0.8f, 0.09f), post).transform);
            for (int i = 0; i < 5; i++) r.moving.Add(UtilityPole(kit, t, Behind + i * 20f, bark));
            for (int i = 0; i < 46; i++)
            {
                bool right = i % 2 == 0;
                float x = right ? Random.Range(5f, 22f) : Random.Range(-28f, -8f);
                Transform prop = Kit.Group("Desert", t, new Vector3(x, 0, Behind + i * Length / 46f));
                if (i % 5 == 0) Cactus(kit, prop, leaf);
                else if (i % 5 == 1) kit.Shape(PrimitiveType.Sphere, "Rock", prop, Vector3.zero, new Vector3(Random.Range(0.6f, 2f), Random.Range(0.4f, 1.2f), 1.2f), bark);
                else kit.Shape(PrimitiveType.Sphere, "Brush", prop, new Vector3(0, 0.15f, 0), new Vector3(0.8f, 0.5f, 0.8f), leaf);
                r.moving.Add(prop);
            }
            return r;
        }

        /// <summary>비상등을 켠 채 갓길에 버려진 차.</summary>
        public static Transform BrokenCar(Kit kit, int color, float z)
        {
            Color[] paints = { new Color(0.65f, 0.05f, 0.04f), new Color(0.05f, 0.14f, 0.62f), new Color(0.80f, 0.62f, 0.05f) };
            Material paint = kit.Mat("CarPaint" + color, paints[color]);
            Material dark = kit.Mat("Dark", Color.black);
            Material amber = kit.Mat("Hazard", new Color(1f, 0.5f, 0.05f), 2.2f);
            Transform c = Kit.Group("BrokenCar", null, new Vector3(3.5f, 0, z));
            kit.Box("Body", c, new Vector3(0, 0.62f, 0), new Vector3(1.8f, 0.6f, 4.3f), paint);
            kit.Box("Cabin", c, new Vector3(0, 1.15f, -0.1f), new Vector3(1.55f, 0.5f, 2.1f), dark);
            kit.Box("Roof", c, new Vector3(0, 1.43f, -0.1f), new Vector3(1.6f, 0.08f, 2.1f), paint);
            kit.Box("OpenHood", c, new Vector3(0, 1.3f, 1.3f), new Vector3(1.6f, 0.05f, 1.1f), paint).transform.localRotation = Quaternion.Euler(-50f, 0, 0);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Box("HazardLamp", c, new Vector3(s * 0.75f, 0.7f, -2.16f), new Vector3(0.22f, 0.12f, 0.04f), amber);
                foreach (int e in new[] { -1, 1 })
                    kit.Shape(PrimitiveType.Cylinder, "Wheel", c, new Vector3(s * 0.85f, 0.33f, e * 1.35f), new Vector3(0.66f, 0.1f, 0.66f), dark)
                        .transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            return c;
        }

        static Transform UtilityPole(Kit kit, Transform parent, float z, Material wood)
        {
            Transform p = Kit.Group("UtilityPole", parent, new Vector3(-7.5f, 0, z));
            kit.Shape(PrimitiveType.Cylinder, "Pole", p, new Vector3(0, 4f, 0), new Vector3(0.22f, 4f, 0.22f), wood);
            kit.Box("Arm", p, new Vector3(0, 7.3f, 0), new Vector3(2f, 0.12f, 0.12f), wood);
            foreach (int s in new[] { -1, 1 })
                kit.Box("Wire", p, new Vector3(s * 0.9f, 7.35f, 10f), new Vector3(0.025f, 0.025f, 20f), wood);
            return p;
        }

        static void Cactus(Kit kit, Transform p, Material green)
        {
            float h = Random.Range(1.8f, 3.2f);
            kit.Shape(PrimitiveType.Capsule, "Stem", p, new Vector3(0, h / 2, 0), new Vector3(0.4f, h / 2, 0.4f), green);
            foreach (int s in new[] { -1, 1 })
            {
                float y = h * (s < 0 ? 0.45f : 0.6f);
                kit.Box("Elbow", p, new Vector3(s * 0.35f, y, 0), new Vector3(0.5f, 0.2f, 0.2f), green);
                kit.Shape(PrimitiveType.Capsule, "Arm", p, new Vector3(s * 0.6f, y + 0.35f, 0), new Vector3(0.22f, 0.45f, 0.22f), green);
            }
        }

        /// <summary>주유소가 들어설 오른쪽 자리를 비운다. 치운 것은 한 바퀴 돌아오면 다시 나타난다.</summary>
        public void ClearRightSide(float fromZ, float toZ)
        {
            foreach (Transform t in moving)
            {
                Vector3 p = t.localPosition;
                if (p.x > 2f && p.z > fromZ && p.z < toZ) t.gameObject.SetActive(false);
            }
        }

        public void Advance(float distance)
        {
            foreach (Transform t in moving)
            {
                Vector3 p = t.localPosition;
                p.z = Behind + Mathf.Repeat(p.z - distance - Behind, Length);
                if (p.z > t.localPosition.z) t.gameObject.SetActive(true);
                t.localPosition = p;
            }
        }
    }
}
