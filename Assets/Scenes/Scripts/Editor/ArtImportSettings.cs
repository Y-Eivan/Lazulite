using UnityEditor;
using UnityEngine;

// Gives the art team's files the right import settings the first time Unity sees them,
// so nobody has to set them by hand: PNGs in the UI and item-icon folders become UI sprites,
// and music streams from disk. Only new files are touched; changes made later in the Inspector stay.
public class ArtImportSettings : AssetPostprocessor
{
    static readonly string[] SpriteFolders =
    {
        "Assets/Scenes/Assets/UI/",
        "Assets/Resources/ItemIcons/",
    };

    const string MusicFolder = "Assets/Resources/Music/"; // MusicPlayer loads tracks from here by name

    void OnPreprocessTexture()
    {
        if (!assetImporter.importSettingsMissing || !InFolder(SpriteFolders)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 2048; // the main menu shards are 4720 px; 2048 is plenty on screen
    }

    void OnPreprocessAudio()
    {
        if (!assetImporter.importSettingsMissing || !assetPath.StartsWith(MusicFolder)) return;

        var importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.Streaming;
        importer.defaultSampleSettings = settings;
    }

    bool InFolder(string[] folders)
    {
        foreach (string folder in folders)
            if (assetPath.StartsWith(folder)) return true;
        return false;
    }
}
