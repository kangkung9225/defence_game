using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace DefenceGame.EditorTools
{
    /// <summary>
    /// TMP Essential Resources를 가져오고, 저장소에 포함한 한글 폰트에서
    /// 동적(dynamic) TMP 폰트 에셋을 만든다. 에셋은 Resources에 있어 런타임이 이름으로 찾는다.
    /// 사용: unity run &lt;project&gt; -- -executeMethod DefenceGame.EditorTools.TmpKoreanFontSetup.Setup
    /// </summary>
    public static class TmpKoreanFontSetup
    {
        private const string SourceFontPath = "Assets/Resources/Fonts/NanumGothic-Regular.ttf";
        private const string FontAssetPath = "Assets/Resources/Fonts/NanumGothic SDF.asset";
        private const string FontAssetName = "NanumGothic SDF";

        [MenuItem("Tools/DefenceGame/Setup TMP Korean Font")]
        public static void SetupFromMenu()
        {
            Setup();
        }

        public static void Setup()
        {
            if (!EnsureEssentials())
            {
                Debug.LogWarning("TMP Essential Resources import를 먼저 완료해야 합니다. 한 번 더 실행하세요.");
                return;
            }

            ConfigureSourceFont();
            CreateDynamicFontAsset();
            CreateUiAtlas();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("TMP Korean font setup complete: " + FontAssetPath);
        }

        private static bool EnsureEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0)
            {
                return true;
            }

            string packageRoot = FindUguiPackageRoot();
            if (packageRoot == null)
            {
                Debug.LogError("com.unity.ugui 패키지 경로를 찾지 못했습니다.");
                return false;
            }

            string packagePath = Path.Combine(
                packageRoot,
                "Package Resources",
                "TMP Essential Resources.unitypackage");

            if (!File.Exists(packagePath))
            {
                Debug.LogError("TMP Essential Resources.unitypackage를 찾지 못했습니다: " + packagePath);
                return false;
            }

            UnityEditor.AssetPackage.Package.Import(packagePath, true);
            AssetDatabase.Refresh();
            return AssetDatabase.FindAssets("t:TMP_Settings").Length > 0;
        }

        private static string FindUguiPackageRoot()
        {
            string cache = Path.GetFullPath("Library/PackageCache");
            if (!Directory.Exists(cache))
            {
                return null;
            }

            return Directory.GetDirectories(cache, "com.unity.ugui@*")
                .OrderByDescending(path => path)
                .FirstOrDefault();
        }

        private static void ConfigureSourceFont()
        {
            var importer = AssetImporter.GetAtPath(SourceFontPath) as TrueTypeFontImporter;
            if (importer == null)
            {
                Debug.LogError("한글 폰트를 찾지 못했습니다: " + SourceFontPath);
                return;
            }

            if (importer.includeFontData)
            {
                return;
            }

            importer.includeFontData = true;
            importer.SaveAndReimport();
        }

        // 기본 UI는 처음 렌더링할 때 동적 아틀라스가 채워지는 시점에 의존하지 않는다.
        private static void CreateUiAtlas()
        {
            const string path = "Assets/Resources/Fonts/Korean UI.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;

            var characters = new SortedSet<char>("·×…★☆");
            for (char c = ' '; c <= '~'; c++) characters.Add(c);
            foreach (string file in Directory.GetFiles("Assets/Scripts/UI", "*.cs", SearchOption.TopDirectoryOnly))
                foreach (char c in File.ReadAllText(file))
                    if (c >= '가' && c <= '힣') characters.Add(c);

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            var font = TMP_FontAsset.CreateFontAsset(source, 54, 6, GlyphRenderMode.SDFAA, 2048, 1024,
                AtlasPopulationMode.Dynamic, false);
            string repertoire = new string(characters.ToArray());
            if (!font.TryAddCharacters(repertoire, out string missing))
                throw new InvalidOperationException("UI 아틀라스에서 빠진 글자: " + missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.fallbackFontAssetTable = new List<TMP_FontAsset> {
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath)
            };
            font.name = "Korean UI";
            font.material.name = font.name + " Material";
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            EditorUtility.SetDirty(font.atlasTexture);
            EditorUtility.SetDirty(font);
        }

        private static void CreateDynamicFontAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath) != null)
            {
                return;
            }

            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (source == null)
            {
                Debug.LogError("한글 폰트를 로드하지 못했습니다: " + SourceFontPath);
                return;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(source);
            if (fontAsset == null)
            {
                Debug.LogError("TMP 폰트 에셋 생성에 실패했습니다. Include Font Data 설정을 확인하세요.");
                return;
            }

            fontAsset.name = FontAssetName;
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.isMultiAtlasTexturesEnabled = true;

            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            if (fontAsset.material != null)
            {
                fontAsset.material.name = FontAssetName + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D texture = fontAsset.atlasTextures[i];
                    if (texture == null)
                    {
                        continue;
                    }

                    texture.name = FontAssetName + " Atlas " + i;
                    AssetDatabase.AddObjectToAsset(texture, fontAsset);
                }
            }

            EditorUtility.SetDirty(fontAsset);
        }
    }
}
