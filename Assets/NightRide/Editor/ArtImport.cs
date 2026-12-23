using UnityEditor;
using UnityEngine;

namespace NightRide.EditorTools
{
    /// <summary>Resources/Art/Tex의 그림에 맞는 가져오기 설정을 넣는다. 이름이 _n으로 끝나면 노멀맵이다.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("NightRide/Resources/Art/Tex/")) return;
            var t = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            t.maxTextureSize = 2048;
            if (name == "sky")
            {
                t.maxTextureSize = 4096;
                t.mipmapEnabled = false;
                t.wrapModeV = TextureWrapMode.Clamp;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
            }
            else if (name.EndsWith("_n"))
            {
                t.textureType = TextureImporterType.NormalMap;
            }
            else if (t.DoesSourceTextureHaveAlpha())
            {
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = 0.35f;
            }
        }
    }
}
