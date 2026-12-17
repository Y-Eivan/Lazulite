using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// One look for the game's text (17 Dec feedback: "keep it consistent"):
//  - Novecento Bold for every label, button, title and number, as the battle screen already had.
//  - Montserrat SemiBold for text people read: dialogue, choices, item descriptions, loading tips and the old
//    text panels. Novecento has no lowercase letters (it draws everything in capitals), so it can't do dialogue.
//    Montserrat (SIL Open Font License, github.com/JulietaUla/Montserrat) is a free, similar wide geometric font.
// Until now only the battle used Novecento; every other screen was on TextMesh Pro's default (LiberationSans)
// because its builder never set a font. This goes through every scene and prefab in Assets/Scenes, and makes
// Novecento Bold the TextMesh Pro default so texts made from now on start in it.
// Safe to run again, e.g. after rebuilding a screen.
static class ArtFontSetup
{
    public const string LabelFontAsset = "Assets/Fonts/Novecento Bold SDF.asset";
    public const string BodyFontAsset = "Assets/Fonts/Montserrat SemiBold SDF.asset";
    const string BodyTtf = "Assets/Fonts/Montserrat SemiBold.ttf";

    // Font assets an earlier version of this tool made from the art team's Novecento DemiBold and Normal.
    // Deleted once their texts have moved over.
    static readonly string[] Retired =
    {
        "Assets/Fonts/Novecento DemiBold SDF.asset", "Assets/Fonts/Novecento Normal SDF.asset",
    };

    // Reading texts found by object name: the old Party/Bag/Log text panels' body.
    static readonly string[] BodyTextNames = { "PanelBody" };

    // Every character the game's text uses today.
    const string StartingCharacters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~…‘’“”–—•";

    [MenuItem("Lazulite/Apply Fonts (Novecento labels, Montserrat dialogue)")]
    static void Apply()
    {
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) StageUtility.GoToMainStage();
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();

        TMP_FontAsset label = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LabelFontAsset);
        if (label == null)
        {
            EditorUtility.DisplayDialog("Fonts", "Can't find " + LabelFontAsset + ".", "OK");
            return;
        }
        TMP_FontAsset body = GetOrCreate(BodyTtf, BodyFontAsset);
        int changed = 0;

        // Prefabs inside other prefabs first (the choice panel sits in both dialogue canvases), so the outer
        // ones simply inherit the change instead of recording it as their own.
        IEnumerable<string> prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Scenes/Prefabs" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => AssetDatabase.GetDependencies(path, true).Count(p => p.EndsWith(".prefab")));
        foreach (string path in prefabs)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int count = ApplyTo(root, label, body);
                if (count == 0) continue;
                changed += count;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        IEnumerable<string> scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => Path.GetDirectoryName(path)?.Replace('\\', '/') == "Assets/Scenes");
        foreach (string path in scenes)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int count = scene.GetRootGameObjects().Sum(root => ApplyTo(root, label, body));
            if (count == 0) continue;
            changed += count;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (previous.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(previous);
        SetTextMeshProDefault(label);
        foreach (string path in Retired)
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.SaveAssets();

        Debug.Log($"ArtFontSetup: {changed} texts changed font.");
        EditorUtility.DisplayDialog("Fonts",
            $"{changed} texts changed. Labels, buttons and titles are Novecento Bold; dialogue, choices, item descriptions and tips are Montserrat SemiBold.",
            "OK");
    }

    // Sets the fonts on the texts under this object. Returns how many it changed.
    static int ApplyTo(GameObject root, TMP_FontAsset label, TMP_FontAsset body)
    {
        var reading = new HashSet<TMP_Text>();
        foreach (VNDialogueUI ui in root.GetComponentsInChildren<VNDialogueUI>(true)) reading.Add(ui.dialogueText);
        foreach (ExplorationUI ui in root.GetComponentsInChildren<ExplorationUI>(true)) reading.Add(ui.dialogueText);
        foreach (PauseBagScreen bag in root.GetComponentsInChildren<PauseBagScreen>(true))
            reading.Add(Field<TMP_Text>(bag, "infoBody"));
        foreach (ShopController shop in root.GetComponentsInChildren<ShopController>(true))
        {
            reading.Add(Field<TMP_Text>(shop, "infoBody"));
            reading.Add(Field<TMP_Text>(shop, "greetingText"));
        }
        foreach (LoadingScreenUI loading in root.GetComponentsInChildren<LoadingScreenUI>(true))
            reading.Add(Field<TMP_Text>(loading, "tipText"));
        foreach (Transform list in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "ChoiceList"))
            reading.UnionWith(list.GetComponentsInChildren<TMP_Text>(true));

        int changed = 0;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (reading.Contains(text) || BodyTextNames.Contains(text.name))
                changed += Set(text, body, dropBold: true); // SemiBold is the weight; no extra fake bold on top
            else if (text.font != body)
                changed += Set(text, label, dropBold: false);
        }
        return changed;
    }

    static int Set(TMP_Text text, TMP_FontAsset font, bool dropBold)
    {
        bool fontChanges = text.font != font;
        bool boldChanges = dropBold && (text.fontStyle & FontStyles.Bold) != 0;
        if (!fontChanges && !boldChanges) return 0;
        Undo.RecordObject(text, "Set font");
        if (fontChanges) text.font = font; // also switches to the font's own material
        if (boldChanges) text.fontStyle &= ~FontStyles.Bold;
        EditorUtility.SetDirty(text);
        PrefabUtility.RecordPrefabInstancePropertyModifications(text);
        return 1;
    }

    static T Field<T>(Object owner, string field) where T : Object =>
        new SerializedObject(owner).FindProperty(field)?.objectReferenceValue as T;

    static void SetTextMeshProDefault(TMP_FontAsset font)
    {
        TMP_Settings settings = TMP_Settings.instance;
        if (settings == null) return;
        var serialized = new SerializedObject(settings);
        SerializedProperty property = serialized.FindProperty("m_defaultFontAsset");
        if (property == null || property.objectReferenceValue == font) return;
        property.objectReferenceValue = font;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
    }

    public static TMP_FontAsset GetOrCreate(string ttfPath, string assetPath)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (font == null) throw new System.Exception("No font at " + ttfPath);

        // 72 pt samples with 7 px padding fit the whole character set in one 1024 atlas.
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 72, 7, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        asset.name = Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(asset, assetPath);
        // The atlas texture and material have to be saved inside the font asset.
        asset.atlasTextures[0].name = asset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
        asset.material.name = asset.name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        asset.TryAddCharacters(StartingCharacters, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"{asset.name} has no glyph for: {missing}");
        // Fixed from here on, so the asset doesn't change on disk every time the game runs. A character outside
        // the set shows in TextMesh Pro's fallback font; to add one, add it above, delete the asset and run again.
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(asset.atlasTextures[0]);
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        return asset;
    }
}
