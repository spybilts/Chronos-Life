using System;
using UnityEngine;

public enum CampaignPhase
{
    Seeding = 1,
    Acceleration = 2,
    Fracture = 3,
    Plateau = 4
}

public enum DailyTimePhase
{
    Pagi = 1,
    Siang = 2,
    Sore = 3,
    Malam = 4
}

public static class ChronosGameMode
{
    public static int TargetDays = 7;
    public static bool IsSprint => TargetDays <= 7;
    public static bool ReducedMotion = false;
    public static bool ShowDpad = false;
    public static bool PendingLoadSave = false;

    public static void SetSprint7()
    {
        TargetDays = 7;
        PendingLoadSave = false;
    }

    public static void SetCampaign90()
    {
        TargetDays = 90;
        PendingLoadSave = false;
    }
}

public struct CampaignPhaseInfo
{
    public CampaignPhase phase;
    public int phaseNumber;
    public string displayName;
    public string dayRangeLabel;
    public string shortDescription;
    public string accentHex;
    public Color accentColor;
    public int dailyStressPressure;
    public int dailyMentalPressure;
    public int dailyPhysicalPressure;

    public static CampaignPhaseInfo FromDay(int day)
    {
        return FromDay(day, ChronosGameMode.TargetDays);
    }

    public static CampaignPhaseInfo FromDay(int day, int maxDays)
    {
        bool isSprint = maxDays <= 7;
        int d = Mathf.Max(1, day);

        bool p1 = isSprint ? d <= 2 : d <= 22;
        bool p2 = isSprint ? d <= 4 : d <= 45;
        bool p3 = isSprint ? d <= 6 : d <= 68;

        if (p1)
        {
            return new CampaignPhaseInfo
            {
                phase = CampaignPhase.Seeding,
                phaseNumber = 1,
                displayName = "SEEDING",
                dayRangeLabel = isSprint ? "Hari 1–2" : "Hari 1–22",
                shortDescription = "Bangun ritme harian (+0 Stress fase).",
                accentHex = "#F3C982",
                accentColor = new Color(0.953f, 0.788f, 0.510f, 1f),
                dailyStressPressure = 0,
                dailyMentalPressure = 0,
                dailyPhysicalPressure = 0
            };
        }

        if (p2)
        {
            return new CampaignPhaseInfo
            {
                phase = CampaignPhase.Acceleration,
                phaseNumber = 2,
                displayName = "ACCELERATION",
                dayRangeLabel = isSprint ? "Hari 3–4" : "Hari 23–45",
                shortDescription = "Ritme memadat (+2 Stress jika tanpa pemulihan).",
                accentHex = "#F6AD55",
                accentColor = new Color(0.965f, 0.678f, 0.333f, 1f),
                dailyStressPressure = 2,
                dailyMentalPressure = 0,
                dailyPhysicalPressure = 0
            };
        }

        if (p3)
        {
            return new CampaignPhaseInfo
            {
                phase = CampaignPhase.Fracture,
                phaseNumber = 3,
                displayName = "FRACTURE",
                dayRangeLabel = isSprint ? "Hari 5–6" : "Hari 46–68",
                shortDescription = "Retakan temporal (+4 Stress jika tanpa pemulihan).",
                accentHex = "#63B3ED",
                accentColor = new Color(0.388f, 0.702f, 0.929f, 1f),
                dailyStressPressure = 4,
                dailyMentalPressure = 0,
                dailyPhysicalPressure = 0
            };
        }

        return new CampaignPhaseInfo
        {
            phase = CampaignPhase.Plateau,
            phaseNumber = 4,
            displayName = "PLATEAU",
            dayRangeLabel = isSprint ? "Hari 7" : "Hari 69–90",
            shortDescription = "Puncak tekanan (+6 Stress jika tanpa pemulihan).",
            accentHex = "#FC8181",
            accentColor = new Color(0.988f, 0.506f, 0.506f, 1f),
            dailyStressPressure = 6,
            dailyMentalPressure = 0,
            dailyPhysicalPressure = 0
        };
    }

    public StatDelta GetDailyPressureDelta()
    {
        return new StatDelta(0, -dailyMentalPressure, -dailyPhysicalPressure, 0, dailyStressPressure);
    }

    public string GetAdiDialogue()
    {
        switch (phase)
        {
            case CampaignPhase.Seeding:
                return "Eh Aethel! Baru mulai nih, santai bentar main di taman yuk biar kepala adem!";
            case CampaignPhase.Acceleration:
                return "Woy, jadwalmu makin padat aja. Yuk ngobrol bentar sebelum stres naik terus!";
            case CampaignPhase.Fracture:
                return "Langit sore ini aneh banget ya… Istirahat sebentar yuk di bangku taman?";
            default:
                return "Tinggal dikit lagi! Jangan tumbang di garis akhir—rehat bentar yuk sama aku!";
        }
    }
}

public struct DailyTimePhaseInfo
{
    public DailyTimePhase phase;
    public string displayName;
    public Color lightColor;
    public Color accentColor;
    public float intensity;

    public static DailyTimePhaseInfo FromHour(float hour)
    {
        float h = Mathf.Repeat(hour, 24f);
        if (h >= 7f && h < 11f)
        {
            return new DailyTimePhaseInfo
            {
                phase = DailyTimePhase.Pagi,
                displayName = "PAGI",
                lightColor = new Color(0.98f, 0.90f, 0.75f, 1f),
                accentColor = new Color(0.953f, 0.788f, 0.510f, 1f),
                intensity = 1.05f
            };
        }
        if (h >= 11f && h < 16f)
        {
            return new DailyTimePhaseInfo
            {
                phase = DailyTimePhase.Siang,
                displayName = "SIANG",
                lightColor = new Color(0.99f, 0.96f, 0.89f, 1f),
                accentColor = new Color(0.961f, 0.898f, 0.773f, 1f),
                intensity = 1.12f
            };
        }
        if (h >= 16f && h < 20f)
        {
            return new DailyTimePhaseInfo
            {
                phase = DailyTimePhase.Sore,
                displayName = "SORE",
                lightColor = new Color(0.92f, 0.70f, 0.58f, 1f),
                accentColor = new Color(0.851f, 0.573f, 0.447f, 1f),
                intensity = 0.92f
            };
        }
        return new DailyTimePhaseInfo
        {
            phase = DailyTimePhase.Malam,
            displayName = "MALAM",
            lightColor = new Color(0.45f, 0.54f, 0.68f, 1f),
            accentColor = new Color(0.56f, 0.68f, 0.85f, 1f),
            intensity = 0.72f
        };
    }
}

[Serializable]
public struct DailyRecord
{
    public int hari;
    public CampaignPhase fase;
    public DailyAllocation alokasi;
}
