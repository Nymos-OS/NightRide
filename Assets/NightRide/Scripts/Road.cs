using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    /// <summary>고정된 트럭 옆으로 도로와 사막을 흘려보낸다.</summary>
    public sealed class Road : MonoBehaviour
    {
        const float Behind = -45f, Length = 140f, Shoulder = -0.115f;
        const int Segments = 7, Poles = 4, Plants = 330;
        readonly List<Transform> moving = new List<Transform>();

        public static Road Build(Kit kit)
        {
            var r = new GameObject("Road").AddComponent<Road>();
            for (int i = 0; i < Segments; i++) r.Add(kit, "Ground" + i, 0f, 0f, Behind + i * Length / Segments, false);
            for (int i = 0; i < Poles; i++) r.Add(kit, "Pole", -9.2f, 0f, Behind + i * Length / Poles, true);
            for (int i = 0; i < Plants; i++) r.Grow(kit, Behind + i * Length / Plants);
            return r;
        }

        Transform Add(Kit kit, string name, float x, float y, float z, bool shadows)
        {
            Transform t = kit.Art.Place(name, transform, new Vector3(x, y, z), shadows).transform;
            moving.Add(t);
            return t;
        }

        void Grow(Kit kit, float z)
        {
            // 길에서 멀수록 드물게 심는다.
            bool right = Random.value < 0.55f;
            float away = -Mathf.Log(1f - 0.97f * Random.value) * 11f;
            float x = right ? 3.6f + away : -6.8f - away;
            float roll = Random.value, size;
            string name;
            if (roll < 0.50f) { name = "Sage" + Random.Range(0, 3); size = 1.05f; }
            else if (roll < 0.82f) { name = "Dry" + Random.Range(0, 2); size = 0.85f; }
            else if (roll < 0.92f || away < 5f) { name = "Rock" + Random.Range(0, 3); size = 0.32f; }
            else { name = "Joshua" + Random.Range(0, 3); size = 1.1f; }
            Transform t = Add(kit, name, x, Shoulder - 0.03f, z, name[0] == 'J' || name[0] == 'R');
            t.localScale = Vector3.one * size * Random.Range(0.65f, 1.25f);
            t.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }

        /// <summary>비상등을 켠 채 갓길에 버려진 차.</summary>
        public static Transform BrokenCar(Kit kit, Transform parent, int color, float z)
        {
            Color[] paints = { new Color(0.62f, 0.05f, 0.04f), new Color(0.06f, 0.17f, 0.62f), new Color(0.90f, 0.52f, 0.01f),
                new Color(0.80f, 0.82f, 0.85f), new Color(0.03f, 0.30f, 0.09f) };
            Transform c = PaintedCar(kit, parent, "Sedan", new Vector3(3.55f, Shoulder, z), "SedanPaint" + color, paints[color]);
            foreach (int s in new[] { -1, 1 })
                Kit.AddLight(LightType.Point, c, new Vector3(s * 0.9f, 0.7f, -2.8f), new Color(1f, 0.45f, 0.08f), 0.7f, 5f);
            return c;
        }

        static Transform PaintedCar(Kit kit, Transform parent, string model, Vector3 at, string paintName, Color paint)
        {
            Transform c = kit.Art.Place(model, parent, at).transform;
            var r = c.GetComponent<MeshRenderer>();
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i].name == "SedanPaint") mats[i] = kit.Tinted(mats[i], paintName, paint);
            r.sharedMaterials = mats;
            return c;
        }

        /// <summary>옆 차선의 검은 차. sameWay면 같은 방향, 아니면 마주 온다. lamps를 끄면 불이 모두 꺼진다.</summary>
        public static Transform MovingCar(Kit kit, Transform parent, float x, float z, bool sameWay, out GameObject lamps)
        {
            // 고장 난 차의 색과 헷갈리지 않게 검게 칠한다.
            Transform c = PaintedCar(kit, parent, "SedanDrive", new Vector3(x, 0f, z), "SedanPaintBlack", new Color(0.03f, 0.03f, 0.035f));
            c.localRotation = Quaternion.Euler(0f, sameWay ? 0f : 180f, 0f);
            Transform group = Kit.Group("Lamps", c, Vector3.zero);
            Material white = kit.Mat("HeadLamp", new Color(1f, 0.92f, 0.76f), 9f), red = kit.Mat("RearLamp", new Color(1f, 0.05f, 0.03f), 3f);
            foreach (int s in new[] { -1, 1 })
            {
                kit.Shape(PrimitiveType.Sphere, "Head", group, new Vector3(s * 0.68f, 0.60f, 2.50f), new Vector3(0.19f, 0.19f, 0.06f), white);
                kit.Box("Rear", group, new Vector3(s * 0.66f, 0.62f, -2.50f), new Vector3(0.38f, 0.12f, 0.02f), red);
            }
            Light beam = Kit.AddLight(LightType.Spot, group, new Vector3(0f, 0.65f, 2.65f), new Color(1f, 0.90f, 0.72f), 70f, 60f);
            beam.spotAngle = 60f;
            beam.innerSpotAngle = 20f;
            beam.transform.localRotation = Quaternion.Euler(3f, 0f, 0f);
            Kit.AddLight(LightType.Point, group, new Vector3(0f, 0.65f, -2.9f), new Color(1f, 0.08f, 0.04f), 0.8f, 5f);
            lamps = group.gameObject;
            return c;
        }

        /// <summary>주유소가 들어설 오른쪽 자리를 비운다. 치운 것은 한 바퀴 돌아오면 다시 나타난다.</summary>
        public void ClearRightSide(float fromZ, float toZ)
        {
            foreach (Transform t in moving)
            {
                Vector3 p = t.localPosition;
                if (p.x > 2f && p.x < 14f && p.z > fromZ && p.z < toZ) t.gameObject.SetActive(false);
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
