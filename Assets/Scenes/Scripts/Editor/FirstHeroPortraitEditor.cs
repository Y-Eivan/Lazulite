using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Buttons to bring up one hero (and select them, ready to move or resize) or all of them at once.
[CustomEditor(typeof(FirstHeroPortrait))]
class FirstHeroPortraitEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var target = (FirstHeroPortrait)this.target;

        // Inside a VN canvas or scene this is a copy: open the shared prefab, so a change reaches every scene.
        if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabInstance(target))
        {
            EditorGUILayout.HelpBox("Every VN scene shares these characters.", MessageType.Info);
            if (GUILayout.Button("Adjust the characters"))
            {
                OpenShared(target);
                GUIUtility.ExitGUI();
            }
        }
        else if (!Application.isPlaying)
        {
            EditorGUILayout.LabelField("Show for adjusting", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (FirstHeroPortrait.HeroPortrait portrait in target.Portraits)
                    if (portrait.art != null && GUILayout.Button(portrait.art.name)) Show(target, portrait.art);
                if (GUILayout.Button("All")) Show(target, null);
            }
            EditorGUILayout.HelpBox("The game shows the hero in the first party slot, whoever is showing here.", MessageType.Info);
        }

        DrawDefaultInspector();
    }

    // Opens the prefab with the screen it stands on still visible around it.
    static void OpenShared(FirstHeroPortrait target)
    {
        string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target);
        PrefabStage stage = PrefabStageUtility.OpenPrefab(path, PrefabUtility.GetNearestPrefabInstanceRoot(target));
        if (stage != null) Selection.activeGameObject = stage.prefabContentsRoot;
    }

    // only = null shows everyone.
    static void Show(FirstHeroPortrait target, GameObject only)
    {
        foreach (FirstHeroPortrait.HeroPortrait portrait in target.Portraits)
        {
            if (portrait.art == null) continue;
            Undo.RecordObject(portrait.art, "Show portrait");
            portrait.art.SetActive(only == null || portrait.art == only);
        }
        if (only != null) Selection.activeGameObject = only;
    }
}
