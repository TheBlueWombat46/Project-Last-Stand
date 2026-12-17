using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastStand.Editor
{
    /// <summary>
    /// One-time project configuration (W-6). Safe to run again: it only sets values and creates the
    /// render pipeline assets when they are missing.
    /// Batch mode: Unity.exe -batchmode -quit -projectPath . -executeMethod LastStand.Editor.ProjectSetup.Apply
    /// </summary>
    public static class ProjectSetup
    {
        private const string RenderingFolder = "Assets/_Project/Settings/Rendering";
        private const string RendererPath = RenderingFolder + "/Renderer2D.asset";
        private const string PipelinePath = RenderingFolder + "/URP-2D.asset";

        [MenuItem("Last Stand/Apply Project Setup")]
        public static void Apply()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            SetActiveInputHandler(1); // 0 = old Input Manager, 1 = Input System package, 2 = both

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                EnsureFolder(RenderingFolder);
                Renderer2DData renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Applied: Force Text, Visible Meta Files, Input System only, Linear, URP 2D renderer.");
        }

        private static void SetActiveInputHandler(int value)
        {
            Object[] objects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (objects == null || objects.Length == 0) { Debug.LogError("[ProjectSetup] ProjectSettings.asset not found"); return; }
            SerializedObject so = new SerializedObject(objects[0]);
            SerializedProperty prop = so.FindProperty("activeInputHandler");
            if (prop == null) { Debug.LogError("[ProjectSetup] activeInputHandler property not found"); return; }
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
