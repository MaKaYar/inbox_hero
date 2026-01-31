#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Ensures UI/Default shader is in Always Include Shaders so runtime-created UI (RunView) is not magenta in builds.</summary>
public static class EnsureUIShaderInBuild
{
    private const string UI_DEFAULT_SHADER_NAME = "UI/Default";
    private const string GraphicsSettingsPath = "ProjectSettings/GraphicsSettings.asset";

    [MenuItem("Inbox Hero/Ensure UI Shader in Build")]
    public static void EnsureUIShaderIncluded()
    {
        var shader = Shader.Find(UI_DEFAULT_SHADER_NAME);
        if (shader == null)
        {
            Debug.LogWarning($"[EnsureUIShader] Shader '{UI_DEFAULT_SHADER_NAME}' not found. Add it manually: Edit > Project Settings > Graphics > Always Include Shaders.");
            return;
        }

        var assets = AssetDatabase.LoadAllAssetsAtPath(GraphicsSettingsPath);
        if (assets == null || assets.Length == 0)
        {
            Debug.LogWarning("[EnsureUIShader] Could not load GraphicsSettings.");
            return;
        }

        var so = new SerializedObject(assets[0]);
        var prop = so.FindProperty("m_AlwaysIncludedShaders");
        if (prop == null) { Debug.LogWarning("[EnsureUIShader] m_AlwaysIncludedShaders not found."); return; }

        for (int i = 0; i < prop.arraySize; i++)
        {
            if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
            {
                Debug.Log("[EnsureUIShader] UI/Default already in Always Include Shaders.");
                return;
            }
        }

        prop.arraySize++;
        prop.GetArrayElementAtIndex(prop.arraySize - 1).objectReferenceValue = shader;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("[EnsureUIShader] Added UI/Default to Always Include Shaders. Rebuild the game to fix magenta UI in build.");
    }
}
#endif
