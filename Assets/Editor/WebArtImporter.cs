using System;
using UnityEditor;
using UnityEngine;

namespace DefenceGame.EditorTools
{
    /// <summary>
    /// Resources/Sprites 아래로 들여온 웹 프로토타입(v21) 아트를 UI에서 바로 쓸 수 있게 Sprite로 임포트한다.
    /// 파일을 넣기만 하면 규칙이 자동 적용되므로, 손으로 임포트 설정을 바꾸지 않아도 된다.
    /// </summary>
    public sealed class WebArtImporter : AssetPostprocessor
    {
        private const string SpriteRoot = "Assets/Resources/Sprites/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(SpriteRoot, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
        }
    }
}
