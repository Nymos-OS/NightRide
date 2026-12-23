using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace NightRide
{
    /// <summary>Resources/Art의 메시와 재질을 읽는다. 메시 형식은 Mesh()가 읽는 순서 그대로다.</summary>
    public sealed class Art
    {
        const uint Magic = 0x314D524E;   // "NRM1"

        public sealed class Model
        {
            public Mesh Mesh;
            public string[] Materials;
            /// <summary>사람은 머리 중심에서 발바닥까지의 거리.</summary>
            public float Height;
        }

        [System.Serializable]
        public sealed class Entry
        {
            public string name, tex, normal, slit;
            public float r, g, b, smooth, metal, glow;
            public int glowtex;
            public bool cutout, twoSided;
        }

        [System.Serializable]
        sealed class Table { public Entry[] items = new Entry[0]; }

        readonly Material template;
        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public Art(Material template)
        {
            this.template = template;
            var json = Resources.Load<TextAsset>("Art/Materials");
            if (json == null) { Debug.LogError("Resources/Art/Materials.json이 없습니다."); return; }
            foreach (Entry e in JsonUtility.FromJson<Table>(json.text).items) entries[e.name] = e;
        }

        public static Texture2D Texture(string name) => Resources.Load<Texture2D>("Art/Tex/" + name);

        public Entry Info(string name) => entries.TryGetValue(name, out Entry e) ? e : null;

        /// <summary>메시를 렌더러와 함께 놓는다.</summary>
        public GameObject Place(string name, Transform parent, Vector3 pos, bool shadows = true)
        {
            Model model = Load(name);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = MaterialsOf(model);
            if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public Material[] MaterialsOf(Model model)
        {
            var list = new Material[model.Materials.Length];
            for (int i = 0; i < list.Length; i++) list[i] = Mat(model.Materials[i]);
            return list;
        }

        public Material Mat(string name)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            m = new Material(template) { name = name };
            materials[name] = m;
            Entry e = Info(name);
            if (e == null) return m;

            // 표의 색은 선형값이고 색 속성은 감마값을 받는다.
            m.color = new Color(Mathf.LinearToGammaSpace(e.r), Mathf.LinearToGammaSpace(e.g), Mathf.LinearToGammaSpace(e.b));
            m.SetFloat("_Smoothness", e.smooth);
            m.SetFloat("_Metallic", e.metal);
            if (e.tex != "") m.mainTexture = Texture(e.tex);
            if (e.normal != "")
            {
                m.SetTexture("_BumpMap", Texture(e.normal));
                m.EnableKeyword("_NORMALMAP");
            }
            if (e.glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", new Color(e.r, e.g, e.b) * e.glow);
                if (e.glowtex != 0) m.SetTexture("_EmissionMap", m.mainTexture);
            }
            if (e.cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.35f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = 2450;
            }
            if (e.twoSided)
            {
                m.SetFloat("_Cull", 0f);
                m.doubleSidedGI = true;
            }
            return m;
        }

        public Model Load(string name)
        {
            if (models.TryGetValue(name, out Model model)) return model;
            var asset = Resources.Load<TextAsset>("Art/Mesh/" + name);
            if (asset == null) throw new FileNotFoundException("Resources/Art/Mesh/" + name + ".bytes가 없습니다.");
            model = Parse(name, asset.bytes);
            models[name] = model;
            return model;
        }

        static Model Parse(string name, byte[] packed)
        {
            byte[] raw;
            using (var zip = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress))
            using (var all = new MemoryStream())
            {
                zip.CopyTo(all);
                raw = all.ToArray();
            }
            using (var r = new BinaryReader(new MemoryStream(raw)))
            {
                if (r.ReadUInt32() != Magic) throw new InvalidDataException(name + ": 메시 형식이 다릅니다.");
                int n = r.ReadInt32();
                var model = new Model { Height = r.ReadSingle() };
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };

                Vector3 lo = Vec(r), span = Vec(r) - lo;
                var pos = new Vector3[n];
                for (int i = 0; i < n; i++)
                    pos[i] = lo + new Vector3(r.ReadUInt16() * span.x, r.ReadUInt16() * span.y, r.ReadUInt16() * span.z) / 65535f;
                var nor = new Vector3[n];
                for (int i = 0; i < n; i++)
                    nor[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
                var uvLo = new Vector2(r.ReadSingle(), r.ReadSingle());
                Vector2 uvSpan = new Vector2(r.ReadSingle(), r.ReadSingle()) - uvLo;
                var uv = new Vector2[n];
                for (int i = 0; i < n; i++)
                    uv[i] = uvLo + new Vector2(r.ReadUInt16() * uvSpan.x, r.ReadUInt16() * uvSpan.y) / 65535f;
                mesh.vertices = pos;
                mesh.normals = nor;
                mesh.uv = uv;

                int parts = r.ReadInt32();
                mesh.subMeshCount = parts;
                model.Materials = new string[parts];
                for (int p = 0; p < parts; p++)
                {
                    model.Materials[p] = Str(r);
                    var tri = new int[r.ReadInt32()];
                    for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
                    mesh.SetTriangles(tri, p);
                }
                mesh.RecalculateTangents();

                int shapes = r.ReadInt32();
                for (int s = 0; s < shapes; s++)
                {
                    string shape = Str(r);
                    int count = r.ReadInt32();
                    float scale = r.ReadSingle() / 32767f;
                    var at = new int[count];
                    for (int i = 0; i < count; i++) at[i] = r.ReadInt32();
                    var move = new Vector3[n];
                    var turn = new Vector3[n];
                    for (int i = 0; i < count; i++) move[at[i]] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * scale;
                    for (int i = 0; i < count; i++) turn[at[i]] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 63f;
                    mesh.AddBlendShapeFrame(shape, 100f, move, turn, null);
                }
                mesh.RecalculateBounds();
                model.Mesh = mesh;
                return model;
            }
        }

        static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        static string Str(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
    }
}
