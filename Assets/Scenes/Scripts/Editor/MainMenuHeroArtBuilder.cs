using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Puts a hero close-up (menu_shard_<id>.png) inside the main menu's dark blue polygon, as in
// ArtReference/main_menu.png. The polygon (DarkBluePanel, pictureMask.png) gets a Mask so the art is cut to
// its shape; the dark blue still shows wherever the art doesn't reach. A random hero is shown each time.
// Run from Lazulite > Rebuild 16 Dec Screens. Safe to run again.
static class MainMenuHeroArtBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenuScene.unity";
    const string Art = "Assets/Scenes/Assets/UI/MainMenu/";
    static readonly string[] HeroIds = { "raven", "yves", "nero", "lumi" };

    // Where the shard covers the whole polygon (fitted against pictureMask.png), in the panel's units
    // from its top left corner. The top and bottom of the art are cut a little.
    static readonly Vector2 ShardPosition = new Vector2(0, 84);
    static readonly Vector2 ShardSize = new Vector2(1321, 1222);

    public static void Run()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform panel = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(t => t.name == "DarkBluePanel");
        if (panel == null) throw new System.Exception("DarkBluePanel not found in " + ScenePath);

        if (!panel.TryGetComponent(out Mask mask)) mask = panel.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        Transform old = panel.Find("HeroShard");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var shard = new GameObject("HeroShard", typeof(RectTransform));
        shard.layer = panel.gameObject.layer;
        var rt = (RectTransform)shard.transform;
        rt.SetParent(panel, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = ShardPosition;
        rt.sizeDelta = ShardSize;

        Sprite[] sprites = HeroIds.Select(id => Load(Art + "menu_shard_" + id + ".png")).ToArray();
        var image = shard.AddComponent<Image>();
        image.sprite = sprites[0]; // Raven in the editor, as in the mockup
        image.raycastTarget = false;
        var picker = shard.AddComponent<MainMenuHeroShard>();
        var so = new SerializedObject(picker);
        so.FindProperty("target").objectReferenceValue = image;
        SerializedProperty array = so.FindProperty("shards");
        array.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MainMenuHeroArtBuilder: hero art added to the main menu's polygon in " + ScenePath);
    }

    static Sprite Load(string path)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite at " + path + ". Is it imported as a Sprite?");
        return sprite;
    }
}
