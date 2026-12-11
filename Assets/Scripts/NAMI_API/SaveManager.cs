using System;
using System.IO;
using UnityEngine;

/// <summary>JSON save at shift boundaries (not a mid-processing checkpoint).</summary>
public class SaveManager : MonoBehaviour
{
    [Serializable]
    public class SaveData
    {
        public int schemaVersion = 1;
        public int nextDay = 1;
        public ResourceSnapshot resources;
        public int promptsAccepted;
        public int promptsRejected;
        public int promptsCompleted;
        public int customersTimedOut;
    }

    [SerializeField] public string filename = "nami_save.json";
    public string SavePath => Path.Combine(Application.persistentDataPath, filename);
    public bool HasSave => TryLoad(out _);

    public bool TrySave(SaveData data)
    {
        if (!IsValid(data)) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            string temporaryPath = SavePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
            if (File.Exists(SavePath)) File.Replace(temporaryPath, SavePath, null);
            else File.Move(temporaryPath, SavePath);
            Debug.Log("NAMI save written: " + SavePath);
            return true;
        }
        catch (Exception ex) { Debug.LogError("Save failed: " + ex.Message); return false; }
    }

    public bool TryLoad(out SaveData data)
    {
        data = null;
        if (!File.Exists(SavePath)) return false;
        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (!IsValid(data))
            {
                Debug.LogWarning("Invalid or incompatible save file.");
                data = null;
                return false;
            }
            return true;
        }
        catch (Exception ex) { Debug.LogError("Load failed: " + ex.Message); return false; }
    }

    public static bool IsValid(SaveData data)
    {
        return data != null && data.schemaVersion == 1 && data.nextDay >= 1 && data.nextDay <= 7 &&
            data.resources.water >= 0 && data.resources.water <= 100 &&
            data.resources.happiness >= 0 && data.resources.happiness <= 100 &&
            data.resources.social >= 0 && data.resources.social <= 100 &&
            data.resources.waterUsedTotal >= 0 && data.promptsAccepted >= 0 &&
            data.promptsCompleted >= 0 && data.promptsRejected >= 0 && data.customersTimedOut >= 0 &&
            data.promptsCompleted <= data.promptsAccepted;
    }

    public void DeleteSave()
    {
        try { if (File.Exists(SavePath)) File.Delete(SavePath); }
        catch (Exception ex) { Debug.LogError("Could not delete save: " + ex.Message); }
    }
}
