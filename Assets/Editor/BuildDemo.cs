using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sunspire.Editor
{
    class PixelImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/", StringComparison.Ordinal)) return;
            var settings=(TextureImporter)assetImporter;
            settings.textureType=TextureImporterType.Default;
            settings.npotScale=TextureImporterNPOTScale.None;
            settings.isReadable=true;
            settings.mipmapEnabled=false;
            settings.filterMode=FilterMode.Point;
            settings.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
    public static class BuildDemo
    {
        [MenuItem("SD wizard/Build Windows demo")]
        public static void Windows()
        {
            const string scene="Assets/Arena.unity";
            PlayerSettings.productName="SD wizard";
            PlayerSettings.companyName="Sunspire";
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,
                new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Blue.png")},IconKind.Application);
            var report=BuildPipeline.BuildPlayer(new[]{scene},"Build/Unity/SD wizard.exe",
                BuildTarget.StandaloneWindows64,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed. See the Editor log.");
        }
    }
}
