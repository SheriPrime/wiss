using System;
using System.IO;
using UnityEngine;

public static class GameSession
{
    private static SaveData data;
    private static bool canWrite = true;
    public static bool NewerSave { get; private set; }
    public static event Action<int> CoinsChanged;
    public static string SavePath
    {
        get
        {
#if UNITY_EDITOR
            // Native Play Mode checks use a separate save, never the player's file.
            string testPath = UnityEditor.SessionState.GetString("Wissgame.TestSavePath", "");
            if (!string.IsNullOrEmpty(testPath)) return testPath;
#endif
            return Path.Combine(Application.persistentDataPath, "savefile.json");
        }
    }
    public static SaveData Data { get { EnsureLoaded(); return data; } }
    public static int Coins => Data.coins;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { data = null; canWrite = true; NewerSave = false; CoinsChanged = null; }

    static bool TryLoadExisting(out SaveData loaded)
    {
        string path = SavePath;
        bool valid = SaveFileStore.TryRead(path, out loaded, out bool newerVersion);
        NewerSave = newerVersion;
        if (valid) return true;
        if (newerVersion)
        {
            canWrite = false;
            return false;
        }
        // A deleted save starts a new game. Only recover a damaged primary.
        if (!File.Exists(path) || !SaveFileStore.TryRead(path + ".bak", out loaded)) return false;
        Debug.LogWarning("Recovered save from backup.");
        return true;
    }

    static void EnsureLoaded()
    {
        if (data != null || TryLoadExisting(out data)) return;
        canWrite = !File.Exists(SavePath);
        data = new SaveData();
        if (NewerSave) Debug.LogWarning("This save requires a newer version of the game. Both files are preserved.");
        else if (!canWrite) Debug.LogError("Save and backup could not be loaded. Original files are preserved; automatic disk saves are disabled for this session.");
    }

    public static void StartFromMenu()
    {
        // Startup services may have cached the save before the player clicked Play.
        if (!File.Exists(SavePath))
        {
            data = new SaveData();
            canWrite = true;
            NewerSave = false;
        }
        EnsureLoaded();
    }

    public static bool CanContinue
    {
        get { EnsureLoaded(); return canWrite && !data.birthdayFinaleSeen && File.Exists(SavePath); }
    }

    public static bool StartNewGame()
    {
        string path = SavePath;
        bool archived = File.Exists(path);
        if (archived)
        {
            // Keep an independent copy after the rolling .bak changes.
            string archive = path + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".previous";
            try
            {
                File.Copy(path, archive);
                if (File.Exists(path + ".bak")) File.Copy(path + ".bak", archive + ".bak");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not archive previous game: {e.Message}");
                return false;
            }
        }
        var fresh = new SaveData();
        if (!SaveFileStore.Write(path, fresh, archived)) return false;
        data = fresh;
        canWrite = true;
        NewerSave = false;
        return true;
    }

    public static bool AddCoins(int amount)
    {
        if (amount <= 0 || (long)Coins + amount > int.MaxValue) return false;
        Data.coins += amount; CoinsChanged?.Invoke(Coins); return true;
    }
    public static bool TrySpendCoins(int amount)
    {
        if (amount < 0 || Coins < amount) return false;
        Data.coins -= amount; CoinsChanged?.Invoke(Coins); return true;
    }
    public static void SetCoins(int amount) { Data.coins = Mathf.Max(0, amount); CoinsChanged?.Invoke(Coins); }
    public static bool Save() { EnsureLoaded(); return !BirthdayFinale.BirthdayFinale.Preview && canWrite && SaveFileStore.Write(SavePath, data); }
    public static bool Reload()
    {
        if (!TryLoadExisting(out var loaded)) return false;
        data = loaded; canWrite = true; CoinsChanged?.Invoke(Coins); return true;
    }
}
