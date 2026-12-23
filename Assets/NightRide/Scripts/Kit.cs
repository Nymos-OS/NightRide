using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    /// <summary>재질과 간단한 도형, 조명을 만드는 도구. 모델은 Art가 읽는다.</summary>
    public sealed class Kit
    {
        readonly Material template;
        readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public Art Art { get; }

        public Kit()
        {
            // 프리미티브의 기본 재질을 복제하면 URP와 Built-in 양쪽에서 동작한다.
            GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            template = new Material(probe.GetComponent<Renderer>().sharedMaterial);
            Object.Destroy(probe);
            Art = new Art(template);
        }

        /// <summary>재질을 복제해 다른 색을 입힌다.</summary>
        public Material Tinted(Material source, string name, Color color)
        {
            if (cache.TryGetValue(name, out Material m)) return m;
            m = new Material(source) { name = name, color = color };
            cache[name] = m;
            return m;
        }

        public Material Mat(string name, Color color, float glow = 0f, Texture2D texture = null, Vector2? tiling = null)
        {
            if (cache.TryGetValue(name, out Material m)) return m;
            m = new Material(template) { name = name, color = color };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            if (texture != null)
            {
                m.mainTexture = texture;
                m.mainTextureScale = tiling ?? Vector2.one;
            }
            if (glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", color * glow);
            }
            cache[name] = m;
            return m;
        }

        /// <summary>반투명 재질. URP와 Built-in의 설정값을 모두 넣는다.</summary>
        public Material Transparent(string name, Color color)
        {
            Material m = Mat(name, color);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Mode", 3f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
            return m;
        }

        public GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
            => Shape(PrimitiveType.Cube, name, parent, pos, size, mat);

        public static Transform Group(string name, Transform parent, Vector3 pos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static Light AddLight(LightType type, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            Light l = Group("Light", parent, pos).gameObject.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.renderMode = LightRenderMode.ForcePixel;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>카메라 화면을 거울처럼 좌우로 뒤집어 보여주는 재질.</summary>
        public Material Screen(RenderTexture source)
        {
            var m = new Material(template) { name = "Mirror", color = Color.black };
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetTexture("_EmissionMap", source);
            m.SetColor("_EmissionColor", Color.white);
            m.mainTextureScale = new Vector2(-1f, 1f);
            m.mainTextureOffset = new Vector2(1f, 0f);
            return m;
        }
    }
}
