using UnityEngine;

namespace NightRide
{
    /// <summary>길가의 무인 주유소. 정차 지점에 붙어서 도로와 함께 움직인다.</summary>
    public sealed class Station : MonoBehaviour
    {
        Light tube;
        GameObject watcher;
        float nextFlicker;

        public static Station Build(Kit kit, Transform spot, bool withWatcher)
        {
            Transform root = Kit.Group("Station", spot, new Vector3(4.6f, 0, 2.5f));
            var s = root.gameObject.AddComponent<Station>();
            s.BuildShape(kit, root);
            if (withWatcher)
            {
                // 두 번째 주유소에는 가게 옆에 누가 서 있다. 주유를 시작하면 사라진다.
                Person p = Person.Build(kit, root, Person.Reptile, Tell.None);
                p.transform.localPosition = new Vector3(1.6f, 1.75f, 3.4f);
                p.transform.rotation = Quaternion.LookRotation(p.transform.localPosition + root.localPosition - Car.Eye);
                s.watcher = p.gameObject;
            }
            return s;
        }

        void BuildShape(Kit kit, Transform t)
        {
            Material white = kit.Mat("StationWhite", new Color(0.62f, 0.60f, 0.54f));
            Material red = kit.Mat("StationRed", new Color(0.55f, 0.08f, 0.06f));
            Material concrete = kit.Mat("Concrete", new Color(0.32f, 0.31f, 0.29f));
            Material glow = kit.Mat("StationGlow", new Color(0.85f, 1f, 0.92f), 1.6f);
            Material window = kit.Mat("StationWindow", new Color(0.75f, 0.62f, 0.32f), 0.5f);
            Material dark = kit.Mat("Dark", Color.black);

            kit.Box("Pad", t, new Vector3(2f, 0.01f, 1f), new Vector3(8f, 0.03f, 12f), concrete);
            kit.Box("Canopy", t, new Vector3(0.6f, 3.6f, 0), new Vector3(5f, 0.3f, 5f), white);
            kit.Box("Stripe", t, new Vector3(0.6f, 3.6f, 0), new Vector3(5.05f, 0.1f, 5.05f), red);
            kit.Box("Tube", t, new Vector3(0.2f, 3.43f, 0), new Vector3(2f, 0.05f, 0.25f), glow);
            foreach (int s in new[] { -1, 1 })
                kit.Box("Column", t, new Vector3(1.6f, 1.75f, s * 2f), new Vector3(0.18f, 3.5f, 0.18f), white);

            for (int i = 0; i < 2; i++)
            {
                Transform pump = Kit.Group("Pump", t, new Vector3(-0.4f, 0, i * 1.6f - 1.6f));
                kit.Box("Body", pump, new Vector3(0, 0.75f, 0), new Vector3(0.4f, 1.5f, 0.6f), red);
                kit.Box("Meter", pump, new Vector3(-0.21f, 1.2f, 0), new Vector3(0.02f, 0.25f, 0.42f), glow);
                kit.Box("Hose", pump, new Vector3(-0.1f, 0.7f, 0.33f), new Vector3(0.05f, 0.9f, 0.05f), dark);
            }

            kit.Box("Shop", t, new Vector3(5f, 1.4f, 3f), new Vector3(4f, 2.8f, 6f), white);
            kit.Box("ShopWindow", t, new Vector3(2.98f, 1.5f, 1.6f), new Vector3(0.04f, 1.1f, 2.2f), window);
            kit.Box("ShopDoor", t, new Vector3(2.98f, 1.05f, 4.4f), new Vector3(0.04f, 2.1f, 0.95f), dark);

            tube = Kit.AddLight(LightType.Point, t, new Vector3(0.2f, 3.1f, 0), new Color(0.82f, 1f, 0.90f), 3f, 9f);
        }

        public void HideWatcher()
        {
            if (watcher == null) return;
            Destroy(watcher);
            tube.enabled = false;            // 불이 나갔다 들어오면 없다
            nextFlicker = Time.time + 0.5f;
        }

        void Update()
        {
            if (Time.time < nextFlicker) return;
            tube.enabled = !tube.enabled || Random.value > 0.25f;
            nextFlicker = Time.time + (tube.enabled ? Random.Range(0.3f, 3f) : 0.07f);
        }
    }
}
