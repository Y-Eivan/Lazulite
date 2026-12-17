using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Puts the pause screen's Settings page (Prefabs/SettingsPage.prefab) into the main menu and connects the
// menu's SETTINGS button to it (MainMenuController.settingsButton / settingsPage). The page is a prefab
// instance, so changes to the prefab show up in both places. Safe to run again: it replaces the old copy.
static class MainMenuSettingsBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenuScene.unity";
    const string PagePath = "Assets/Scenes/Prefabs/SettingsPage.prefab";

    [MenuItem("Lazulite/Add Settings Page to Main Menu")]
    static void Run()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Stop Play mode first, then run Lazulite > Add Settings Page to Main Menu.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var pageAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PagePath);
        if (pageAsset == null) throw new System.Exception(PagePath + " not found. Run Lazulite > Build Settings Page first.");

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToList();

        MainMenuController menu = all.Select(t => t.GetComponent<MainMenuController>()).FirstOrDefault(c => c != null);
        if (menu == null) throw new System.Exception("No MainMenuController in " + ScenePath);
        Button settingsButton = all.FirstOrDefault(t => t.name == "SettingsButton")?.GetComponent<Button>();
        if (settingsButton == null) throw new System.Exception("No SettingsButton in " + ScenePath);
        Canvas canvas = settingsButton.GetComponentInParent<Canvas>(true)?.rootCanvas;
        if (canvas == null) throw new System.Exception("SettingsButton isn't under a Canvas.");

        foreach (Transform old in all.Where(t => t != null && t.name == "SettingsPage" && t.GetComponent<SettingsPageUI>() != null))
            Object.DestroyImmediate(old.gameObject);

        var page = (GameObject)PrefabUtility.InstantiatePrefab(pageAsset, canvas.transform);
        page.name = "SettingsPage";
        page.transform.SetAsLastSibling(); // drawn above the menu
        var rect = (RectTransform)page.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        page.SetActive(false);

        settingsButton.interactable = true;
        var so = new SerializedObject(menu);
        SerializedProperty buttonField = so.FindProperty("settingsButton");
        SerializedProperty pageField = so.FindProperty("settingsPage");
        if (buttonField == null || pageField == null)
            throw new System.Exception("MainMenuController has no settingsButton/settingsPage field yet. Let Unity recompile, then run this again.");
        buttonField.objectReferenceValue = settingsButton;
        pageField.objectReferenceValue = page.GetComponent<SettingsPageUI>();
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MainMenuSettingsBuilder: Settings page added to " + ScenePath + " and connected to the SETTINGS button.");
    }
}
