using System;

public enum ChronosActivityId
{
    KerjaLaptop,
    RisetAnomali,
    TidurMalam,
    PowerNap,
    SeduhKopi,
    Stretch,
    JurnalRefleksi,
    RawatTanaman,
    TatapKota,
    BangkuTaman,
    HangoutAdi
}

[Serializable]
public struct ActivityLogEntry
{
    public string label;
    public DailyTimePhase phase;
    public float startHour;
    public float durationHours;
    public StatDelta delta;
}

public struct ChronosActivityDef
{
    public ChronosActivityId id;
    public string displayName;
    public string shortVerb;
    public string location;
    public float durationHours;
    public StatDelta delta;
    public bool oncePerDay;
    public bool isRecovery;
    public bool endsDay;
    public string reflection;

    public static ChronosActivityDef Get(ChronosActivityId id)
    {
        switch (id)
        {
            case ChronosActivityId.KerjaLaptop:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Kerja Laptop",
                    shortVerb = "Kerja",
                    location = "Room",
                    durationHours = 4f,
                    delta = new StatDelta(8, -3, -2, 0, 8),
                    isRecovery = false,
                    reflection = "Fokus di depan layar—progres naik, tapi bahu mulai tegang."
                };
            case ChronosActivityId.RisetAnomali:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Riset Anomali Chronos",
                    shortVerb = "Riset",
                    location = "Room",
                    durationHours = 3f,
                    delta = new StatDelta(2, -2, -1, 8, 6),
                    isRecovery = false,
                    reflection = "Catatan temporal terbuka; pola waktu makin terasa jelas."
                };
            case ChronosActivityId.TidurMalam:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Tidur Malam (Akhiri Hari)",
                    shortVerb = "Tidur",
                    location = "Room",
                    durationHours = 8f,
                    delta = new StatDelta(0, 5, 12, 0, -18),
                    isRecovery = true,
                    endsDay = true,
                    reflection = "Tidur cukup meredam kebisingan temporal dan memulihkan tenaga."
                };
            case ChronosActivityId.PowerNap:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Power Nap",
                    shortVerb = "Nap",
                    location = "Room",
                    durationHours = 2f,
                    delta = new StatDelta(0, 3, 5, 0, -8),
                    isRecovery = true,
                    reflection = "Pejam sejenak—kepala terasa jauh lebih ringan."
                };
            case ChronosActivityId.SeduhKopi:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Seduh Kopi / Teh",
                    shortVerb = "Kopi",
                    location = "Room",
                    durationHours = 1f,
                    delta = new StatDelta(0, 4, 0, 0, -4),
                    oncePerDay = true,
                    isRecovery = true,
                    reflection = "Aroma hangat menemani jeda singkat di antara kesibukan."
                };
            case ChronosActivityId.Stretch:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Stretch & Olahraga Ringan",
                    shortVerb = "Stretch",
                    location = "Room",
                    durationHours = 2f,
                    delta = new StatDelta(0, 2, 8, 0, -6),
                    isRecovery = true,
                    reflection = "Tubuh kembali lentur setelah berjam-jam duduk."
                };
            case ChronosActivityId.JurnalRefleksi:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Baca & Jurnal Refleksi",
                    shortVerb = "Jurnal",
                    location = "Room",
                    durationHours = 2f,
                    delta = new StatDelta(0, 7, 0, 1, -7),
                    isRecovery = true,
                    reflection = "Menulis membantu merapikan pikiran yang sempat kusut."
                };
            case ChronosActivityId.RawatTanaman:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Siram Tanaman",
                    shortVerb = "Tanaman",
                    location = "Room",
                    durationHours = 1f,
                    delta = new StatDelta(0, 3, 1, 0, -3),
                    oncePerDay = true,
                    isRecovery = true,
                    reflection = "Daun hijau yang segar selalu memberi ketenangan kecil."
                };
            case ChronosActivityId.TatapKota:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Tatap Kota dari Jendela",
                    shortVerb = "Jendela",
                    location = "Room",
                    durationHours = 1f,
                    delta = new StatDelta(0, 4, 0, 1, -5),
                    isRecovery = true,
                    reflection = "Lampu kota berkelip pelan—waktu terasa berjalan lebih lembut."
                };
            case ChronosActivityId.BangkuTaman:
                return new ChronosActivityDef
                {
                    id = id,
                    displayName = "Santai di Bangku Taman",
                    shortVerb = "Taman",
                    location = "Park",
                    durationHours = 2f,
                    delta = new StatDelta(0, 8, 1, 0, -10),
                    isRecovery = true,
                    reflection = "Angin taman menyegarkan kembali suasana hati hari ini."
                };
            default:
                return new ChronosActivityDef
                {
                    id = ChronosActivityId.HangoutAdi,
                    displayName = "Hangout bersama Adi",
                    shortVerb = "Adi",
                    location = "Park",
                    durationHours = 3f,
                    delta = new StatDelta(-2, 10, 1, 0, -8),
                    oncePerDay = true,
                    isRecovery = true,
                    reflection = "Tawa singkat bersama sahabat meringankan beban 90 hari."
                };
        }
    }

    public string FormatDeltaPreview()
    {
        string s = "";
        if (delta.wealth != 0) s += $"W{StatDelta.FormatSigned(delta.wealth)} ";
        if (delta.mental != 0) s += $"M{StatDelta.FormatSigned(delta.mental)} ";
        if (delta.physical != 0) s += $"P{StatDelta.FormatSigned(delta.physical)} ";
        if (delta.chronos != 0) s += $"C{StatDelta.FormatSigned(delta.chronos)} ";
        if (delta.stress != 0) s += $"Stress{StatDelta.FormatSigned(delta.stress)}";
        return s.Trim();
    }
}
