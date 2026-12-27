using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public const int CurrentVersion = 6;
    public int version = CurrentVersion;
    public SunriseNest.SunriseSave sunrise = new SunriseNest.SunriseSave();
    public DayNight.WorldClockSave worldClock = new DayNight.WorldClockSave();
    public CocoaCave.CocoaSaveData cocoaCave = new CocoaCave.CocoaSaveData();
    public MilkMoon.MoonSaveData milkMoon = new MilkMoon.MoonSaveData();
    public StormRoofRun.StormSave storm = new StormRoofRun.StormSave();
    public int coins;
    public bool birthdayOpeningSeen;
    public bool birthdayFinaleSeen;
    public bool bulletinRead;
    public bool furnaceLit;
    public long cakeReadyUtcTicks;
    public List<InventorySaveData> inventoryItems = new List<InventorySaveData>();
    public List<SceneSaveData> scenes = new List<SceneSaveData>();
    // Retained so existing versionless saves can be migrated.
    public Vector3 playerPosition;
    public string mapBoundary;
}

[System.Serializable]
public class SceneSaveData
{
    public string scene;
    public Vector3 playerPosition;
    public string boundaryId;
    public List<CropSaveData> crops = new List<CropSaveData>();
    public List<string> removedTrees = new List<string>();
    public List<WorldPickupData> pickups = new List<WorldPickupData>();
    public bool hasWorldSnapshot;
}

[System.Serializable]
public class CropSaveData
{
    public Vector3Int cell;
    public string cropId;
    public int stage;
    public float secondsRemaining;
}

[System.Serializable]
public class WorldPickupData
{
    public int itemID;
    public int quantity;
    public Vector3 position;
}
