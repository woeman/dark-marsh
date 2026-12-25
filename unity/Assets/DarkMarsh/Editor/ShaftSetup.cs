using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace DarkMarsh.EditorTools
{
    /// <summary>Creates and opens the standalone Shaft scene from the menu bar without altering the Hollow.</summary>
    public static class ShaftSetup
    {
        const string ScenePath = "Assets/DarkMarsh/Scenes/TheShaft.unity";
        const string PipelinePath = "Assets/DarkMarsh/Settings/DarkMarshHDRP.asset";
        const string ResourcesFolder = "Assets/DarkMarsh/Resources";

        [MenuItem("Dark Marsh/Open The Shaft")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Prepare();
            OpenOrCreateScene();
        }

        static void Prepare()
        {
            bool changed = EnsurePipeline();
            changed |= EnsureTemplate("HollowLit", "HDRP/Lit", false);
            changed |= EnsureTemplate("HollowUnlit", "HDRP/Unlit", true);
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            if (changed) AssetDatabase.SaveAssets();
        }

        static bool EnsurePipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
            bool changed = asset == null;
            if (changed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PipelinePath));
                asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset, PipelinePath);
            }
            RenderPipelineSettings settings = asset.currentPlatformRenderPipelineSettings;
            if (!settings.supportWater || !settings.supportVolumetrics)
            {
                settings.supportWater = true;
                settings.supportVolumetrics = true;
                asset.currentPlatformRenderPipelineSettings = settings;
                EditorUtility.SetDirty(asset);
                changed = true;
            }
            if (GraphicsSettings.defaultRenderPipeline != asset)
            {
                GraphicsSettings.defaultRenderPipeline = asset;
                changed = true;
            }
            QualitySettings.ForEach(() => QualitySettings.renderPipeline = null);
            return changed;
        }

        static bool EnsureTemplate(string name, string shaderName, bool transparent)
        {
            string path = ResourcesFolder + "/" + name + ".mat";
            if (File.Exists(path)) return false;
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("Dark Marsh: " + shaderName + " is missing. Check that the HDRP package installed.");
                return false;
            }
            Directory.CreateDirectory(ResourcesFolder);
            var material = new Material(shader);
            HDMaterial.SetSurfaceType(material, transparent);
            AssetDatabase.CreateAsset(material, path);
            return true;
        }

        static void OpenOrCreateScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Shaft").AddComponent<ShaftScene>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("Dark Marsh: made " + ScenePath + ". Press Play to enter the Shaft.");
            }
            if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
    }
}
