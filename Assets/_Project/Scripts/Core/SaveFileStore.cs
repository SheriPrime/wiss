using System;
using System.IO;
using UnityEngine;

public static class SaveFileStore
{
    [Serializable]
    class SaveHeader { public int version = 0; }

    public static bool TryRead(string path, out SaveData data) => TryRead(path, out data, out _);

    public static bool TryRead(string path, out SaveData data, out bool newerVersion)
    {
        data = null;
        newerVersion = false;
        if (!File.Exists(path)) return false;
        string json;
        try { json = File.ReadAllText(path); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        { Debug.LogWarning($"Could not read save: {e.Message}"); return false; }
        if (TryDeserialize(json, out data)) return true;
        // A newer format may no longer have inventoryItems or any other current fields.
        try { newerVersion = JsonUtility.FromJson<SaveHeader>(json)?.version > SaveData.CurrentVersion; }
        catch (ArgumentException) { /* Malformed JSON can still recover from backup. */ }
        return false;
    }

    public static bool TryDeserialize(string json, out SaveData data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"inventoryItems\"")) return false;
        try
        {
            var candidate = JsonUtility.FromJson<SaveData>(json);
            if (candidate == null || candidate.version > SaveData.CurrentVersion || candidate.version < 0 || candidate.inventoryItems == null || candidate.coins < 0) return false;
            bool legacy = !json.Contains("\"version\"") || candidate.version < 2;
            if (candidate.scenes == null) candidate.scenes = new System.Collections.Generic.List<SceneSaveData>();
            if (legacy)
            {
                candidate.scenes.Add(new SceneSaveData { scene = "EnterLobby", playerPosition = candidate.playerPosition, boundaryId = candidate.mapBoundary });
                foreach (var entry in candidate.inventoryItems) if (entry != null && entry.quantity <= 0) entry.quantity = 1;
            }
            foreach (var scene in candidate.scenes)
            {
                if (scene == null || string.IsNullOrEmpty(scene.scene) || !Finite(scene.playerPosition)) return false;
                scene.crops ??= new System.Collections.Generic.List<CropSaveData>();
                scene.removedTrees ??= new System.Collections.Generic.List<string>();
                scene.pickups ??= new System.Collections.Generic.List<WorldPickupData>();
            }
            candidate.milkMoon ??= new MilkMoon.MoonSaveData();
            // JsonUtility can serialize a null run as an empty record with a return point at (0, 0).
            if (string.IsNullOrEmpty(candidate.milkMoon.active?.runId)) candidate.milkMoon.active = null;
            candidate.milkMoon.results ??= new System.Collections.Generic.List<MilkMoon.RunRecord>();
            candidate.milkMoon.pending ??= new System.Collections.Generic.List<MilkMoon.PendingItem>();
            candidate.storm ??= new StormRoofRun.StormSave();
            candidate.storm.completed ??= new System.Collections.Generic.List<string>();
            candidate.worldClock = DayNight.WorldClockSave.Migrate(
                json.Contains("\"worldClock\"") ? candidate.version : 3, candidate.worldClock, candidate.birthdayOpeningSeen);
            if (!float.IsFinite(candidate.worldClock.cycleSeconds) || candidate.worldClock.cycleSeconds < 0 || candidate.worldClock.day < 0) return false;
            if (candidate.version < 5 || candidate.sunrise == null) candidate.sunrise = new SunriseNest.SunriseSave();
            candidate.sunrise.completed ??= new System.Collections.Generic.List<string>();
            if (candidate.sunrise.pending < 0) return false;
            if (candidate.version < 6) candidate.birthdayFinaleSeen = false;
            candidate.version = SaveData.CurrentVersion;
            data = candidate;
            return true;
        }
        catch (ArgumentException) { return false; }
    }

    public static bool Finite(Vector3 value) => !(float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsNaN(value.z) || float.IsInfinity(value.x) || float.IsInfinity(value.y) || float.IsInfinity(value.z));

    public static bool Write(string path, SaveData data) => Write(path, data, archived: false);

    internal static bool Write(string path, SaveData data, bool archived)
    {
        string temporary = path + ".tmp";
        try
        {
            // Recheck here in case another version replaced the file after this session loaded.
            bool valid = TryRead(path, out _, out bool newerVersion);
            if (newerVersion && !archived) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            // Never replace a healthy backup with a corrupt primary file.
            if (valid) File.Copy(path, path + ".bak", true);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
        { Debug.LogError($"Save failed; previous save was retained: {e.Message}"); return false; }
    }
}
