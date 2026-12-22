using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs Lazulite menu items without anyone clicking them (Claude uses this). Write their names, one per line, to
// Temp/lazulite_build.txt while Unity is open: it imports and compiles what changed, runs them in order and
// writes what happened to Temp/lazulite_build_result.txt. An empty file only imports and compiles.
//
// It waits while the game is playing, and runs nothing if a scene or prefab has unsaved changes. Builders that
// ask before rebuilding a scene from scratch are answered No, unless the file has the line "allow scene rebuild".
[InitializeOnLoad]
public static class LazuliteAutoBuild
{
    const string RequestPath = "Temp/lazulite_build.txt";
    const string RunningPath = "Temp/lazulite_build_running.txt"; // still there after the compile reloads this class
    const string ResultPath = "Temp/lazulite_build_result.txt";
    const string AllowRebuild = "allow scene rebuild";
    const double CheckSeconds = 1.0;

    static double nextCheck;
    static bool running, allowRebuild;
    static readonly List<string> report = new List<string>();

    static LazuliteAutoBuild()
    {
        nextCheck = EditorApplication.timeSinceStartup + CheckSeconds;
        EditorApplication.update += Check;
    }

    // ---------- Pop-ups, used by the builders ----------

    // Shows a message, or only notes it down during an automatic run.
    public static void Dialog(string title, string message, string ok)
    {
        if (running) report.Add($"{title}: {message}");
        else EditorUtility.DisplayDialog(title, message, ok);
    }

    // Asks before rebuilding something from scratch.
    public static bool Dialog(string title, string message, string ok, string cancel)
    {
        if (!running) return EditorUtility.DisplayDialog(title, message, ok, cancel);
        report.Add($"{title}: {message} -> {(allowRebuild ? ok : cancel)}");
        return allowRebuild;
    }

    // ---------- Automatic runs ----------

    static void Check()
    {
        if (running || EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + CheckSeconds;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        if (File.Exists(RunningPath))
        {
            string[] lines = File.ReadAllLines(RunningPath);
            File.Delete(RunningPath); // first, so a run that goes wrong isn't repeated
            Run(lines);
        }
        else if (File.Exists(RequestPath))
        {
            File.Delete(ResultPath);
            File.Move(RequestPath, RunningPath);
            AssetDatabase.Refresh(); // the items run at a later check, once any compile is done
            nextCheck = EditorApplication.timeSinceStartup + CheckSeconds;
        }
    }

    static void Run(string[] lines)
    {
        string[] items = lines.Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
        allowRebuild = items.Contains(AllowRebuild);
        items = items.Where(l => l != AllowRebuild).ToArray();
        report.Clear();
        bool ok = true;

        string problem = EditorUtility.scriptCompilationFailed ? "The scripts have compile errors."
            : items.Length > 0 && HasUnsavedChanges() ? "A scene or prefab has unsaved changes." : null;
        if (problem != null)
        {
            ok = false;
            report.Add(problem + " Nothing was run.");
            items = Array.Empty<string>();
        }

        running = true;
        Application.logMessageReceived += NoteErrors;
        try
        {
            foreach (string item in items)
            {
                int errors = errorCount;
                bool found = item.StartsWith("Lazulite/") && EditorApplication.ExecuteMenuItem(item);
                bool worked = found && errorCount == errors;
                ok &= worked;
                report.Add($"{(worked ? "DONE" : found ? "ERRORS" : "NOT FOUND")}: {item}");
                if (!worked) break;
            }
        }
        catch (Exception e)
        {
            ok = false;
            report.Add("ERROR: " + e);
        }
        finally
        {
            Application.logMessageReceived -= NoteErrors;
            running = allowRebuild = false;
        }

        report.Insert(0, ok ? "OK" : "FAILED");
        File.WriteAllLines(ResultPath, report);
        Debug.Log("Lazulite automatic build: " + string.Join("\n", report));
    }

    static int errorCount;

    static void NoteErrors(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errorCount++;
        report.Add("ERROR: " + message);
    }

    static bool HasUnsavedChanges()
    {
        PrefabStage prefab = PrefabStageUtility.GetCurrentPrefabStage();
        if (prefab != null && prefab.scene.isDirty) return true;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) return true;
        return false;
    }
}
