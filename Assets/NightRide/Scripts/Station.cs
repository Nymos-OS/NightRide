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
            Transform root = Kit.Group("Station", spot, new Vector3(3.9f, -0.03f, 2.5f));
            var s = root.gameObject.AddComponent<Station>();
            kit.Art.Place("Station", root, Vector3.zero);
            s.tube = Kit.AddLight(LightType.Point, root, new Vector3(0.4f, 3.2f, -0.4f), new Color(0.82f, 1f, 0.90f), 5f, 13f);
            Kit.AddLight(LightType.Point, root, new Vector3(3.0f, 1.7f, 1.9f), new Color(1f, 0.72f, 0.38f), 1.2f, 6f);
            if (withWatcher)
            {
                // 두 번째 주유소에는 가게 옆에 누가 서 있다. 주유를 시작하면 사라진다.
                Person p = Person.Build(kit, root, new Face { Who = Random.Range(0, Person.Cast.Length) }, Tell.None, Person.Pose.Stand, true);
                p.transform.localPosition = new Vector3(1.6f, p.Height + 0.03f, 3.4f);
                Vector3 away = p.transform.localPosition + root.localPosition - Car.Eye;
                p.transform.rotation = Quaternion.LookRotation(new Vector3(away.x, 0, away.z));
                p.Shine(true);
                s.watcher = p.gameObject;
            }
            return s;
        }

        /// <summary>서 있던 것을 치운다. 방금 사라졌으면 true.</summary>
        public bool HideWatcher()
        {
            if (watcher == null) return false;
            Destroy(watcher);
            tube.enabled = false;            // 불이 나갔다 들어오면 없다
            nextFlicker = Time.time + 0.5f;
            watcher = null;
            return true;
        }

        void Update()
        {
            if (Time.time < nextFlicker) return;
            tube.enabled = !tube.enabled || Random.value > 0.25f;
            nextFlicker = Time.time + (tube.enabled ? Random.Range(0.3f, 3f) : 0.07f);
        }
    }
}
