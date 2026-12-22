using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds TitleScene.unity (logo intro and title screen) from the art in UI/Title, wires TitleScreenController,
// and makes it the first scene in the build list, so the game opens with it.
// Run from the menu: Lazulite > Build Title Scene. Running it again rebuilds the scene from scratch.
static class TitleSceneBuilder
{
    const string ScenePath = "Assets/Scenes/TitleScene.unity";
    const string Art = "Assets/Scenes/Assets/UI/Title/";
    const string ClickSound = "Assets/Audio/SFX/SFX_UI_Confirm.wav";

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Color Navy = new Color(0.05f, 0.19f, 0.28f);

    // Measured in the title art, in its own pixels from the top-left corner.
    static readonly Vector2 ArtSize = new Vector2(3840f, 2160f);
    static readonly Rect Word = new Rect(48f, 1008f, 816f, 144f); // title_word.png; same as BOX in Tools/cut_title_word.py
    const float WhiteStripLeft = 3170f;

    [MenuItem("Lazulite/Build Title Scene")]
    static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !LazuliteAutoBuild.Dialog("Title Scene", ScenePath + " already exists. Rebuild it from scratch?", "Rebuild", "Cancel"))
            return;
        if (PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            StageUtility.GoToMainStage();
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Before the new scene, so missing art stops the build with nothing changed.
        Sprite citySprite = Load("title_city"), logoSprite = Load("title_logo"), wordSprite = Load("title_word");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        var camera = cameraGo.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        var canvasGo = new GameObject("TitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0f;
        Transform canvas = canvasGo.transform;

        // The title art with the intro's black over it. The word is on top of both and anchored to its spot
        // in the art, so it lands there on any screen shape.
        RectTransform stage = Stretch(NewRect("Stage", canvas));
        // Two pieces that together are the title art, so each can fly out on its own. The strip starts a little
        // under the city, so there's never a gap between them.
        const float seam = WhiteStripLeft - 8f;
        RectTransform strip = NewRect("WhiteStrip", stage);
        Place(strip, new Vector2(seam / ArtSize.x, 0f), Vector2.one, Center, Vector2.zero, Vector2.zero);
        AddImage(strip, null, Color.white);
        RectTransform city = NewRect("City", stage);
        Place(city, Vector2.zero, new Vector2(WhiteStripLeft / ArtSize.x, 1f), Center, Vector2.zero, Vector2.zero);
        AddImage(city, citySprite, Color.white);
        Image black = AddImage(Stretch(NewRect("Black", stage)), null, Color.black);
        RectTransform wordRect = NewRect("Word", stage);
        Place(wordRect, new Vector2(Word.xMin / ArtSize.x, 1f - Word.yMax / ArtSize.y),
            new Vector2(Word.xMax / ArtSize.x, 1f - Word.yMin / ArtSize.y), Center, Vector2.zero, Vector2.zero);
        Image word = AddImage(wordRect, wordSprite, Color.white);

        // LAZELITE shows up just below it: Word Under Logo on TitleScreenController. Move the two together.
        RectTransform logoRect = NewRect("Logo", canvas);
        Place(logoRect, Center, Center, Center, new Vector2(0f, 68f), new Vector2(396f, 396f));
        Image logo = AddImage(logoRect, logoSprite, Color.white);
        logo.preserveAspect = true;

        // At the bottom of the art's white strip.
        RectTransform promptRect = NewRect("Prompt", canvas);
        Place(promptRect, new Vector2(WhiteStripLeft / ArtSize.x, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            new Vector2(-3f, 30f), new Vector2(-54f, 48f));
        var prompt = promptRect.gameObject.AddComponent<TextMeshProUGUI>();
        prompt.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ArtFontSetup.LabelFontAsset) ?? TMP_Settings.defaultFontAsset;
        prompt.text = "PRESS ANY KEY";
        prompt.color = Navy;
        prompt.alignment = TextAlignmentOptions.Right;
        prompt.textWrappingMode = TextWrappingModes.NoWrap;
        prompt.raycastTarget = false;
        prompt.enableAutoSizing = true;
        prompt.fontSizeMin = 20f;
        prompt.fontSizeMax = 34f;

        Image flash = AddImage(Stretch(NewRect("Flash", canvas)), null, new Color(1f, 1f, 1f, 0f));

        var swap = canvasGo.AddComponent<TitleMenuSwap>();
        var swapSo = new SerializedObject(swap);
        swapSo.FindProperty("city").objectReferenceValue = city;
        swapSo.FindProperty("whiteStrip").objectReferenceValue = strip;
        swapSo.FindProperty("clickSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSound);
        swapSo.ApplyModifiedPropertiesWithoutUndo();

        var so = new SerializedObject(canvasGo.AddComponent<TitleScreenController>());
        so.FindProperty("menuSwap").objectReferenceValue = swap;
        so.FindProperty("stage").objectReferenceValue = stage;
        so.FindProperty("black").objectReferenceValue = black.gameObject;
        so.FindProperty("logo").objectReferenceValue = logo;
        so.FindProperty("word").objectReferenceValue = word;
        so.FindProperty("prompt").objectReferenceValue = prompt;
        so.FindProperty("flash").objectReferenceValue = flash;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        PutFirstInBuild();
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("Title scene built: " + ScenePath + ". It's now the first scene of the game: press Play to see the intro.");
    }

    static void PutFirstInBuild()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------- Helpers ----------

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static RectTransform Stretch(RectTransform rt)
    {
        Place(rt, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);
        return rt;
    }

    static Image AddImage(RectTransform rt, Sprite sprite, Color color)
    {
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Sprite Load(string file)
    {
        string path = Art + file + ".png";
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) throw new System.Exception("No sprite at " + path + ". Is it imported as a Sprite?");
        return sprite;
    }
}
