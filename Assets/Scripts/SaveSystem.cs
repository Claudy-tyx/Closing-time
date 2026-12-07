
using System;
using System.IO;
using UnityEngine;

// Saves and loads long-term progress (coins, metres, upgrades, unlocks,
// bartender milestones, run counts, playtime).
//
// Desktop: a JSON file in the player's app-data folder
//   (Application.persistentDataPath/save.json).
// Web builds: browser storage via PlayerPrefs, because files there aren't
//   reliably kept between visits.
public static class SaveSystem
{
    private const string FileName = "save.json";
    private const string WebSaveKey = "SaveData";

    public static string SavePath =>
        Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return PlayerPrefs.HasKey(WebSaveKey);
#else
            return File.Exists(SavePath);
#endif
        }
    }

    // runInProgress: true while a run is under way, so a crash mid-run
    // can be counted as a loss on the next launch.
    public static void Save(RunData data, bool runInProgress = false)
    {
        if (data == null)
            return;

        RunData.SaveData save = data.CreateSaveData();
        save.runInProgress = runInProgress;

        string json = JsonUtility.ToJson(save, true);

        try
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebSaveKey, json);
            PlayerPrefs.Save();
#else
            // Write a temporary file first, so a crash mid-save can't
            // leave a half-written save behind.
            string tempPath = SavePath + ".tmp";
            File.WriteAllText(tempPath, json);

            if (File.Exists(SavePath))
                File.Replace(tempPath, SavePath, null);
            else
                File.Move(tempPath, SavePath);
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: couldn't save progress. {e.Message}");
        }
    }

    // Applies the save to the data. Returns false if there's no save, or
    // it can't be read (the data is then left as it was).
    // runWasInProgress: the game closed mid-run without a normal exit.
    public static bool Load(RunData data, out bool runWasInProgress)
    {
        runWasInProgress = false;

        if (data == null)
            return false;

        try
        {
            string json;

#if UNITY_WEBGL && !UNITY_EDITOR
            if (!PlayerPrefs.HasKey(WebSaveKey))
                return false;

            json = PlayerPrefs.GetString(WebSaveKey);
#else
            if (!File.Exists(SavePath))
                return false;

            json = File.ReadAllText(SavePath);
#endif

            RunData.SaveData save =
                JsonUtility.FromJson<RunData.SaveData>(json);

            if (save == null)
                return false;

            data.ApplySaveData(save);
            runWasInProgress = save.runInProgress;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                $"SaveSystem: couldn't read the save, starting fresh. {e.Message}"
            );

            return false;
        }
    }

    // Deletes all saved progress, including the bus pass.
    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"SaveSystem: couldn't delete the save. {e.Message}");
        }

        PlayerPrefs.DeleteKey(WebSaveKey);
        PlayerPrefs.Save();

        GameSaveData.ClearBusPass();
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Closing Time/Delete Save")]
    private static void DeleteSaveFromMenu()
    {
        bool confirmed = UnityEditor.EditorUtility.DisplayDialog(
            "Delete save?",
            "This deletes all saved progress, including the bus pass. " +
            "The next time you press Play, you start a new game.",
            "Delete",
            "Cancel"
        );

        if (confirmed)
            DeleteSave();
    }

    [UnityEditor.MenuItem("Tools/Closing Time/Open Save Folder")]
    private static void OpenSaveFolderFromMenu()
    {
        UnityEditor.EditorUtility.RevealInFinder(
            Application.persistentDataPath
        );
    }
#endif
}
