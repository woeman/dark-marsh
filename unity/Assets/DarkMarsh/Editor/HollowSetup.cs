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
    /// <summary>
    /// First-open setup: makes the HDRP asset with water on, saves template materials so builds keep the shaders,
    /// and creates and opens the Hollow scene. After that, pressing Play is all it takes.
    /// </summary>
    [InitializeOnLoad]
    public static class HollowSetup
    {
        const string ScenePath = "Assets/DarkMarsh/Scenes/TheHollow.unity";
        const string PipelinePath = "Assets/DarkMarsh/Settings/DarkMarshHDRP.asset";
        const string ResourcesFolder = "Assets/DarkMarsh/Resources";

        static HollowSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                Prepare();
                if (string.IsNullOrEmpty(SceneManager.GetActiveScene().path) && !AnyDirty()) OpenOrCreateScene();
            };
        }

        [MenuItem("Dark Marsh/Open The Hollow")]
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
            // Quality levels without their own pipeline use the default one above.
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

        static bool AnyDirty() => Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty);

        static void OpenOrCreateScene()
        {
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Hollow").AddComponent<Hollow>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("Dark Marsh: made " + ScenePath + ". Press Play to build the Hollow.");
            }
            if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Prepend(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
    }
}
