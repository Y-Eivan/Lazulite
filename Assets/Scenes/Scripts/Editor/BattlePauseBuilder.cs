using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Gives the battle the same pause screen as the map and the events (17 Dec): puts the shared HUD
// (Prefabs/SharedGameHUD.prefab) in BattleScene and deletes the battle's own pause panel, the one with
// Resume / Restart / Main Menu. The top-bar pause icon, Esc and P open the shared one (BattleUIController).
// The HUD gets its own canvas layer above the battle UI, so the comic pop-ups the battle adds to its
// canvas while it runs can't draw over the pause screen. Safe to run again: it replaces what it added.
static class BattlePauseBuilder
{
    const string ScenePath = "Assets/Scenes/BattleScene.unity";
    const string HudPath = "Assets/Scenes/Prefabs/SharedGameHUD.prefab";
    const string OldPauseName = "PauseScreenPanel";
    const int HudSortingOrder = 100; // above the battle canvas (0), below the loading screen (32000)

    [MenuItem("Lazulite/Use Shared Pause in Battle")]
    static void Build()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPath);
        if (hudPrefab == null)
        {
            EditorUtility.DisplayDialog("Shared pause in battle", "No HUD prefab at " + HudPath + ".", "OK");
            return;
        }

        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string result = Run(scene, hudPrefab);
        if (result == null)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            result = "BattleScene now uses the shared pause screen (pause icon, Esc or P). The old battle pause with Restart was deleted.";
        }
        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        EditorUtility.DisplayDialog("Shared pause in battle", result, "OK");
    }

    // Returns null when it worked, otherwise what went wrong.
    static string Run(Scene scene, GameObject hudPrefab)
    {
        var battleUi = Object.FindFirstObjectByType<BattleUIController>(FindObjectsInactive.Include);
        if (battleUi == null) return "BattleScene has no BattleUIController. Nothing was changed.";
        Canvas canvas = battleUi.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            canvas = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true))
                .FirstOrDefault(c => c.isRootCanvas);
        if (canvas == null) return "BattleScene has no canvas. Nothing was changed.";
        canvas = canvas.rootCanvas;

        // The battle's own pause screen (built by Lazulite > Setup Battle UI before 17 Dec).
        foreach (Transform old in canvas.GetComponentsInChildren<Transform>(true).Where(t => t.name == OldPauseName).ToArray())
            Object.DestroyImmediate(old.gameObject);

        // A HUD from an earlier run of this tool.
        foreach (SharedGameHUD old in scene.GetRootGameObjects()
                     .SelectMany(r => r.GetComponentsInChildren<SharedGameHUD>(true)).ToArray())
        {
            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(old.gameObject) ?? old.gameObject;
            Object.DestroyImmediate(root);
        }

        var hud = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvas.transform);
        var rect = (RectTransform)hud.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.SetAsLastSibling();

        // Own layer above the battle UI, with its own raycaster so its buttons get clicks first.
        var layer = hud.AddComponent<Canvas>();
        layer.overrideSorting = true;
        layer.sortingOrder = HudSortingOrder;
        hud.AddComponent<GraphicRaycaster>();
        return null;
    }
}
