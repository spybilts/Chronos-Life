using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerStats : MonoBehaviour
{
    [Header("Statistik Chronos Life (0 - 100)")]
    [Range(0, 100)] public int wealth = 50;
    [Range(0, 100)] public int mental = 70;
    [Range(0, 100)] public int physical = 80;
    [Range(0, 100)] public int chronosAffinity = 15;
    [Range(0, 100)] public int stress = 15;

    [Header("Streak Stress Kritis")]
    public int consecutiveCriticalStressDays = 0;

    [Header("UI Teks Statistik")]
    public TMP_Text wealthText;
    public TMP_Text mentalText;
    public TMP_Text physicalText;
    public TMP_Text chronosText;
    public TMP_Text stressText;

    [Header("UI Progress Bars (FigCraft)")]
    public Image wealthBarFill;
    public Image mentalBarFill;
    public Image physicalBarFill;
    public Image chronosBarFill;
    public Image stressBarFill;

    [Header("Statistik Lama (Tersinkron Otomatis)")]
    public int health = 80;
    public int productivity = 50;
    public int happiness = 70;

    [Header("UI Lama (Opsional)")]
    public TMP_Text healthText;
    public TMP_Text productivityText;
    public TMP_Text happinessText;

    public bool IsBurnout => physical <= 0 || mental <= 0 || consecutiveCriticalStressDays >= 2;
    public bool IsStressedForWork => stress >= 60;

    public string GetStressLabel()
    {
        if (stress <= 34) return "Tenang";
        if (stress <= 59) return "Tegang";
        if (stress <= 79) return "Kewalahan";
        return "Kritis";
    }

    public Color GetStressColor()
    {
        if (stress <= 34) return new Color(0.41f, 0.83f, 0.57f, 1f);
        if (stress <= 59) return new Color(0.95f, 0.79f, 0.51f, 1f);
        if (stress <= 79) return new Color(0.96f, 0.55f, 0.35f, 1f);
        return new Color(0.99f, 0.45f, 0.45f, 1f);
    }

    public float CalculateScore()
    {
        return 0.30f * wealth + 0.25f * mental + 0.25f * physical + 0.20f * chronosAffinity - 0.20f * stress;
    }

    public string GetGradeFromScore(float score)
    {
        if (score >= 70f) return "S";
        if (score >= 58f) return "A";
        if (score >= 46f) return "B";
        if (score >= 34f) return "C";
        return "D";
    }

    public bool MeetsBalancedWinCriteria()
    {
        return mental >= 45 && physical >= 45 && stress < 80 && chronosAffinity >= 35;
    }

    private void Awake()
    {
        ClampStats();
        SyncLegacyFields();
    }

    private void Start()
    {
        RefreshUI();
    }

    public void ApplyStatDelta(StatDelta delta)
    {
        wealth = Mathf.Clamp(wealth + delta.wealth, 0, 100);
        mental = Mathf.Clamp(mental + delta.mental, 0, 100);
        physical = Mathf.Clamp(physical + delta.physical, 0, 100);
        chronosAffinity = Mathf.Clamp(chronosAffinity + delta.chronos, 0, 100);
        stress = Mathf.Clamp(stress + delta.stress, 0, 100);

        SyncLegacyFields();
        RefreshUI();
    }

    public void ClampStats()
    {
        wealth = Mathf.Clamp(wealth, 0, 100);
        mental = Mathf.Clamp(mental, 0, 100);
        physical = Mathf.Clamp(physical, 0, 100);
        chronosAffinity = Mathf.Clamp(chronosAffinity, 0, 100);
        stress = Mathf.Clamp(stress, 0, 100);
    }

    public void SyncLegacyFields()
    {
        health = physical;
        productivity = wealth;
        happiness = mental;
    }

    public void RefreshUI()
    {
        if (wealthText != null) wealthText.text = FormatStatLine("Wealth", wealth, "#63B3ED");
        if (mentalText != null) mentalText.text = FormatStatLine("Mental", mental, mental < 30 ? "#FC8181" : "#B794F4");
        if (physicalText != null) physicalText.text = FormatStatLine("Physical", physical, physical < 30 ? "#FC8181" : "#68D391");
        if (chronosText != null) chronosText.text = FormatStatLine("Chronos", chronosAffinity, "#F3C982");

        if (stressText != null)
        {
            string sHex = ColorUtility.ToHtmlStringRGB(GetStressColor());
            stressText.text = $"<color=#CBD5E0>Stress</color>  <color=#{sHex}><b>{stress}%</b></color> <color=#94A3B8>({GetStressLabel()})</color>";
        }

        UpdateBar(wealthBarFill, wealth, new Color(0.388f, 0.702f, 0.929f, 1f));
        UpdateBar(mentalBarFill, mental, mental < 30 ? new Color(0.988f, 0.506f, 0.506f, 1f) : new Color(0.718f, 0.580f, 0.957f, 1f));
        UpdateBar(physicalBarFill, physical, physical < 30 ? new Color(0.988f, 0.506f, 0.506f, 1f) : new Color(0.408f, 0.827f, 0.569f, 1f));
        UpdateBar(chronosBarFill, chronosAffinity, new Color(0.953f, 0.788f, 0.510f, 1f));
        UpdateBar(stressBarFill, stress, GetStressColor());

        if (healthText != null) healthText.text = "Physical: " + physical;
        if (productivityText != null) productivityText.text = "Wealth: " + wealth;
        if (happinessText != null) happinessText.text = "Mental: " + mental;
    }

    private static void UpdateBar(Image img, int value, Color tint)
    {
        if (img == null) return;
        img.fillAmount = Mathf.Clamp01(value / 100f);
        img.color = tint;
    }

    private static string FormatStatLine(string label, int value, string valueHex)
    {
        return $"<color=#E2E8F0>{label}</color>  <color={valueHex}><b>{value}</b></color><color=#718096>/100</color>";
    }

    public void LakukanAktivitas(string namaObjek)
    {
        if (namaObjek == "MejaKerja")
        {
            ApplyStatDelta(ChronosActivityDef.Get(ChronosActivityId.KerjaLaptop).delta);
        }
        else if (namaObjek == "Kasur")
        {
            ApplyStatDelta(ChronosActivityDef.Get(ChronosActivityId.PowerNap).delta);
        }
    }
}
