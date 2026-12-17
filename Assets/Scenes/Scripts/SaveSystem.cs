using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Everything needed to continue a run. GameSession builds one at each "safe point" (arriving on the
// map, finishing or leaving a stop, winning a fight) and writes it to disk by itself after each finished
// stage and each won fight. A run continued after quitting mid-event resumes on the map before that
// event, which stops rewards from being claimed twice by quitting and reloading.
[Serializable]
public class RunSave
{
    public int version = SaveSystem.Version;
    public string savedAt;

    public int runSeed;
    public int chapter = 1;
    public int stage = 1;
    public int stagesPerChapter = 4;
    public int gold;
    public List<HeroState> party = new();
    public List<string> itemIds = new();
    public List<RunBuff> buffs = new();
    public bool metAntley; // missing in older saves = false: the greeting shows once more

    public MapData map;
    public int currentNodeId = -1;
    public int activeNodeId = -1;
    public List<int> visitedNodeIds = new();

    // Only set while a fight reward is waiting (resume in LootScene); otherwise resume on the map.
    public string activeStageScene;
    public bool battleRewardPending;
    public bool bossRewardPending;

    public string ResumeScene => string.IsNullOrEmpty(activeStageScene) ? GameSession.MapScene : activeStageScene;
}

// One save slot, stored as JSON in Application.persistentDataPath
// (Windows: %USERPROFILE%\AppData\LocalLow\<company>\<product>\lazulite_save.json).
public static class SaveSystem
{
    public const int Version = 1;
    const string FileName = "lazulite_save.json";

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
    public static bool HasSave => File.Exists(FilePath);

    // Writes the session's last safe point. Returns false (with a reason) if it couldn't be written.
    public static bool Save(GameSession session, out RunSave saved, out string error)
    {
        saved = null;
        error = null;
        if (session == null) { error = "There is no run to save."; return false; }

        saved = session.CheckpointCopy();
        saved.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        string temp = FilePath + ".tmp";
        try
        {
            // Write to a temporary file first so a crash mid-write can't corrupt the existing save.
            File.WriteAllText(temp, JsonUtility.ToJson(saved, true));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
            else File.Move(temp, FilePath);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("Save failed: " + exception.Message);
            error = "The game could not be saved.";
            return false;
        }
    }

    // Returns null if there's no save or it can't be read.
    public static RunSave Load()
    {
        if (!HasSave) return null;
        try
        {
            RunSave save = JsonUtility.FromJson<RunSave>(File.ReadAllText(FilePath));
            if (save == null || save.version != Version || save.runSeed <= 0 || save.chapter < 1) return null;
            if (!Application.CanStreamedLevelBeLoaded(save.ResumeScene)) return null;
            return save;
        }
        catch (Exception exception)
        {
            Debug.LogError("Loading the save failed: " + exception.Message);
            return null;
        }
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
    }
}
