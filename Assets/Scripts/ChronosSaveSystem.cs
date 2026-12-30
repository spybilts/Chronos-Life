using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class ChronosSaveData
{
    public int schemaVersion = 1;
    public string saveId;
    public string savedAtUtc;
    public string campaignId = "campaign-01";
    public int maxHari = 90;
    public int day = 1;
    public float hour = 7f;
    public string areaId = "Room";
    public float playerX = 5.6f;
    public float playerY = -2.35f;

    public int wealth = 50;
    public int mental = 70;
    public int physical = 80;
    public int chronos = 15;
    public int stress = 15;
    public int consecutiveCriticalStressDays = 0;

    public int adiTrust = 20;
    public bool lastDayRefusedAdi = false;
    public int lastAdiPhaseLineIdx = -1;
    public bool isRainActive = false;

    public List<string> activitiesDone = new List<string>();
    public bool sudahAlokasiHariIni = false;
    public bool sudahDialogAdiHariIni = false;
    public bool hadRecoveryToday = false;
    public bool hadEnoughSleepToday = false;
    public bool hungOutWithAdiToday = false;
    public int workHoursToday = 0;
    public int researchHoursToday = 0;

    public int stressFromWork = 0;
    public int stressFromResearch = 0;
    public int stressFromLate = 0;
    public int stressFromPhase = 0;
    public int stressFromNoRecovery = 0;
    public int stressFromRecovery = 0;
    public string lastReflection = "";

    public List<DailyRecord> riwayatHarian = new List<DailyRecord>();
    public List<ActivityLogEntry> logHariIni = new List<ActivityLogEntry>();
    public int rngSeed = 123456;

    public string FormatModeLabel() => maxHari <= 7 ? "Sprint" : "Campaign";
}

public static class ChronosSaveSystem
{
    public const int CurrentSchemaVersion = 1;
    private const string SaveFileName = "chronos_save.json";

    public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
    public static string TempPath => Path.Combine(Application.persistentDataPath, SaveFileName + ".tmp");

    public static bool HasSaveFile() => File.Exists(SavePath);

    public static bool TrySave(ChronosSaveData data, out string error)
    {
        error = null;
        if (data == null)
        {
            error = "Data save kosong.";
            return false;
        }

        try
        {
            data.schemaVersion = CurrentSchemaVersion;
            if (string.IsNullOrEmpty(data.saveId))
                data.saveId = Guid.NewGuid().ToString("N");
            data.savedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

            string dir = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(TempPath, json);

            if (File.Exists(SavePath))
            {
                string backup = SavePath + ".bak";
                try
                {
                    File.Replace(TempPath, SavePath, backup, true);
                    if (File.Exists(backup)) File.Delete(backup);
                }
                catch
                {
                    File.Copy(TempPath, SavePath, true);
                    File.Delete(TempPath);
                }
            }
            else
            {
                File.Move(TempPath, SavePath);
            }

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ChronosSaveSystem] Gagal menyimpan: {ex.Message}");
            try { if (File.Exists(TempPath)) File.Delete(TempPath); } catch { }
            error = "Gagal menyimpan. Save sebelumnya tetap aman.";
            return false;
        }
    }

    public static bool TryLoad(out ChronosSaveData data, out string error)
    {
        data = null;
        error = null;
        if (!File.Exists(SavePath))
        {
            error = "Tidak ada save.";
            return false;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "File save kosong atau rusak.";
                return false;
            }

            var parsed = JsonUtility.FromJson<ChronosSaveData>(json);
            if (parsed == null)
            {
                error = "Format save tidak valid.";
                return false;
            }

            if (parsed.schemaVersion != CurrentSchemaVersion)
            {
                error = $"Versi save ({parsed.schemaVersion}) tidak didukung.";
                return false;
            }

            if (parsed.maxHari < 1 || parsed.day < 1 || parsed.day > parsed.maxHari)
            {
                error = "Nilai hari pada save tidak valid.";
                return false;
            }

            parsed.wealth = Mathf.Clamp(parsed.wealth, 0, 100);
            parsed.mental = Mathf.Clamp(parsed.mental, 0, 100);
            parsed.physical = Mathf.Clamp(parsed.physical, 0, 100);
            parsed.chronos = Mathf.Clamp(parsed.chronos, 0, 100);
            parsed.stress = Mathf.Clamp(parsed.stress, 0, 100);
            parsed.adiTrust = Mathf.Clamp(parsed.adiTrust, 0, 100);
            parsed.hour = Mathf.Repeat(parsed.hour, 24f);
            if (parsed.activitiesDone == null) parsed.activitiesDone = new List<string>();
            if (parsed.riwayatHarian == null) parsed.riwayatHarian = new List<DailyRecord>();
            if (parsed.logHariIni == null) parsed.logHariIni = new List<ActivityLogEntry>();

            data = parsed;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ChronosSaveSystem] Gagal membaca save: {ex.Message}");
            error = "File save rusak atau tidak dapat dibaca.";
            return false;
        }
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ChronosSaveSystem] Gagal menghapus save: {ex.Message}");
        }
    }
}
