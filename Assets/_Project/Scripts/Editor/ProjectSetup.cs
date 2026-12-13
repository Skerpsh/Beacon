using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Beacon.EditorTools
{
    /// <summary>
    /// One-click (or command line) project setup: renderer and player settings, generated art, the prototype scene.
    /// Command line: Unity -batchmode -projectPath . -executeMethod Beacon.EditorTools.ProjectSetup.Run -quit
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("District 7/Rebuild Prototype Scene")]
        public static void Run()
        {
            ConfigureRendering();
            ConfigurePlayer();
            PrototypeSceneBuilder.Build(ArtLibrary.Build());
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PrototypeSceneBuilder.ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Beacon] Project setup complete.");
        }

        static void ConfigureRendering()
        {
            if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset)
                throw new System.InvalidOperationException("Beacon needs a URP asset assigned in Project Settings > Graphics.");

            // RetroLit iterates additional lights the Forward way, so every renderer must use Forward.
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                renderer.renderingMode = RenderingMode.Forward;
                EditorUtility.SetDirty(renderer);
            }

            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 1;
                pipeline.renderScale = 1f;
                pipeline.shadowDistance = 70f;
                pipeline.maxAdditionalLightsCount = 8;
                EditorUtility.SetDirty(pipeline);
            }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = "District 7"; // also the save folder; SaveGame adopts the one from when it was "Beacon"
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }
    }
}
