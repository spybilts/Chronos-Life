using System;

[Serializable]
public struct StatDelta
{
    public int wealth;
    public int mental;
    public int physical;
    public int chronos;
    public int stress;

    public StatDelta(int wealth, int mental, int physical, int chronos, int stress = 0)
    {
        this.wealth = wealth;
        this.mental = mental;
        this.physical = physical;
        this.chronos = chronos;
        this.stress = stress;
    }

    public static StatDelta operator +(StatDelta a, StatDelta b)
    {
        return new StatDelta(
            a.wealth + b.wealth,
            a.mental + b.mental,
            a.physical + b.physical,
            a.chronos + b.chronos,
            a.stress + b.stress
        );
    }

    public static string FormatSigned(int value)
    {
        if (value > 0) return "+" + value;
        return value.ToString();
    }
}

[Serializable]
public struct DailyAllocation
{
    public const int TotalHoursPerDay = 24;

    public int karier;
    public int perawatanMental;
    public int kebugaran;
    public int investigasiTemporal;

    public int TotalHours => karier + perawatanMental + kebugaran + investigasiTemporal;
    public int RemainingHours => TotalHoursPerDay - TotalHours;
    public bool IsValid =>
        karier >= 0 &&
        perawatanMental >= 0 &&
        kebugaran >= 0 &&
        investigasiTemporal >= 0 &&
        TotalHours == TotalHoursPerDay;

    public static DailyAllocation DefaultBalanced()
    {
        return new DailyAllocation
        {
            karier = 8,
            perawatanMental = 6,
            kebugaran = 6,
            investigasiTemporal = 4
        };
    }

    public static DailyAllocation FocusWorkPreset()
    {
        return new DailyAllocation
        {
            karier = 12,
            perawatanMental = 4,
            kebugaran = 4,
            investigasiTemporal = 4
        };
    }

    public static DailyAllocation FocusRestPreset()
    {
        return new DailyAllocation
        {
            karier = 4,
            perawatanMental = 10,
            kebugaran = 8,
            investigasiTemporal = 2
        };
    }

    public StatDelta CalculateDelta()
    {
        int w = karier * 1;
        int m = perawatanMental * 1 + (kebugaran / 2) - (karier / 2) - (investigasiTemporal / 3);
        int p = kebugaran * 1 - (karier / 3);
        int c = investigasiTemporal * 2;
        int s = (karier >= 10 ? 6 : 2) + (investigasiTemporal >= 6 ? 4 : 1) - (perawatanMental / 2) - (kebugaran / 3);
        return new StatDelta(w, m, p, c, s);
    }

    public string FormatSummary()
    {
        return $"Karier {karier}j | Mental {perawatanMental}j | Kebugaran {kebugaran}j | Investigasi {investigasiTemporal}j";
    }
}
