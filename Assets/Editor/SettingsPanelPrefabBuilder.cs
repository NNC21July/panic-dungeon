using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build once after import. Later Inspector edits to the prefab are never overwritten.
[InitializeOnLoad]
public static class SettingsPanelPrefabBuilder
{
    private const string prefabPath = "Assets/Resources/SettingsPanel.prefab";

    static SettingsPanelPrefabBuilder()
    {
        EditorApplication.delayCall += CreateIfMissing;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += CreateIfMissing;
        };
    }

    private static void CreateIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            return;
        Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/SettingsPanelBackground.png");
        if (background == null)
            return;

        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject container = null;
        try
        {
            container = new GameObject("SettingsPrefabContainer", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(container, previewScene);
            SettingsPanelUI view = SettingsPanelBuilder.Build(container.transform);
            view.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(view.gameObject, prefabPath);
        }
        finally
        {
            if (container != null)
                Object.DestroyImmediate(container);
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
    }

    [MenuItem("Tools/Panic Dungeon/Edit Settings Panel Prefab")]
    private static void EditPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Settings Panel", "Exit Play Mode before editing the settings prefab.", "OK");
            return;
        }
        CreateIfMissing();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
            AssetDatabase.OpenAsset(prefab);
    }
}
