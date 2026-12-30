using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DailyScheduleController : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public GameManager gameManager;
    public PlayerStats playerStats;

    [Header("Header, Fase & Validasi")]
    public TMP_Text headerText;
    public TMP_Text phaseBadgeText;
    public Image topAccentImage;
    public TMP_Text totalHoursText;
    public TMP_Text previewDeltaText;

    [Header("Readout Jam per Kategori")]
    public TMP_Text karierHoursText;
    public TMP_Text mentalHoursText;
    public TMP_Text kebugaranHoursText;
    public TMP_Text investigasiHoursText;

    [Header("Tombol Aksi")]
    public Button confirmButton;
    public TMP_Text confirmButtonLabel;

    [Header("Data Alokasi Saat Ini")]
    public DailyAllocation currentAllocation = DailyAllocation.DefaultBalanced();

    private static readonly Color ValidColor = new Color(0.22f, 0.75f, 0.50f, 1f);
    private static readonly Color WarningColor = new Color(0.92f, 0.70f, 0.20f, 1f);
    private static readonly Color DangerColor = new Color(0.92f, 0.35f, 0.35f, 1f);
    private static readonly Color AmberBtn = new Color(0.953f, 0.659f, 0.310f, 1f);
    private static readonly Color DisabledSlate = new Color(0.24f, 0.28f, 0.36f, 1f);

    private int activeDay = 1;
    private int maxDays = 7;
    private bool isPhaseTransition = false;
    private CampaignPhaseInfo activePhase = CampaignPhaseInfo.FromDay(1);

    private void Awake()
    {
        if (currentAllocation.TotalHours == 0)
        {
            currentAllocation = DailyAllocation.DefaultBalanced();
        }
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    public void OpenForDay(int dayNumber)
    {
        OpenForDay(dayNumber, false);
    }

    public void OpenForDay(int dayNumber, bool phaseTransition)
    {
        activeDay = Mathf.Max(1, dayNumber);
        maxDays = gameManager != null ? Mathf.Max(1, gameManager.maxHari) : ChronosGameMode.TargetDays;
        activePhase = CampaignPhaseInfo.FromDay(activeDay, maxDays);
        isPhaseTransition = phaseTransition;
        currentAllocation = DailyAllocation.DefaultBalanced();
        RefreshUI();
    }

    public void AdjustKarier(int delta)
    {
        currentAllocation.karier = Mathf.Clamp(currentAllocation.karier + delta, 0, DailyAllocation.TotalHoursPerDay);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshUI();
    }

    public void AdjustMental(int delta)
    {
        currentAllocation.perawatanMental = Mathf.Clamp(currentAllocation.perawatanMental + delta, 0, DailyAllocation.TotalHoursPerDay);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshUI();
    }

    public void AdjustKebugaran(int delta)
    {
        currentAllocation.kebugaran = Mathf.Clamp(currentAllocation.kebugaran + delta, 0, DailyAllocation.TotalHoursPerDay);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshUI();
    }

    public void AdjustInvestigasi(int delta)
    {
        currentAllocation.investigasiTemporal = Mathf.Clamp(currentAllocation.investigasiTemporal + delta, 0, DailyAllocation.TotalHoursPerDay);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshUI();
    }

    public void ResetBalanced()
    {
        currentAllocation = DailyAllocation.DefaultBalanced();
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshUI();
    }

    public void CloseWithoutApplying()
    {
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        if (gameManager != null) gameManager.TutupPanelJadwal();
    }

    public void ConfirmSchedule()
    {
        if (!currentAllocation.IsValid)
        {
            RefreshUI();
            return;
        }

        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayConfirm();
        if (gameManager != null)
        {
            gameManager.MulaiHariDenganAlokasi(currentAllocation);
        }
    }

    public void RefreshUI()
    {
        maxDays = gameManager != null ? Mathf.Max(1, gameManager.maxHari) : ChronosGameMode.TargetDays;
        activePhase = CampaignPhaseInfo.FromDay(activeDay, maxDays);

        if (headerText != null)
        {
            headerText.text = $"RENCANA HARI {activeDay} / {maxDays}  —  ALOKASI 24 JAM";
        }

        if (phaseBadgeText != null)
        {
            if (isPhaseTransition)
            {
                phaseBadgeText.text =
                    $"<b>▲ FASE BARU: {activePhase.displayName} ({activePhase.dayRangeLabel})</b>  •  {activePhase.shortDescription}";
            }
            else
            {
                phaseBadgeText.text =
                    $"<b>FASE {activePhase.phaseNumber}/4: {activePhase.displayName}</b>  ({activePhase.dayRangeLabel})  •  {activePhase.shortDescription}";
            }
            phaseBadgeText.color = activePhase.accentColor;
        }

        if (topAccentImage != null)
        {
            topAccentImage.color = activePhase.accentColor;
        }

        if (karierHoursText != null) karierHoursText.text = $"{currentAllocation.karier} jam";
        if (mentalHoursText != null) mentalHoursText.text = $"{currentAllocation.perawatanMental} jam";
        if (kebugaranHoursText != null) kebugaranHoursText.text = $"{currentAllocation.kebugaran} jam";
        if (investigasiHoursText != null) investigasiHoursText.text = $"{currentAllocation.investigasiTemporal} jam";

        int total = currentAllocation.TotalHours;
        int remaining = currentAllocation.RemainingHours;
        bool isValid = currentAllocation.IsValid;

        if (totalHoursText != null)
        {
            if (isValid)
            {
                totalHoursText.text = $"Total: {total} / 24 jam   •   Siap dijalankan";
                totalHoursText.color = ValidColor;
            }
            else if (remaining > 0)
            {
                totalHoursText.text = $"Total: {total} / 24 jam   •   Kurang {remaining} jam lagi";
                totalHoursText.color = WarningColor;
            }
            else
            {
                totalHoursText.text = $"Total: {total} / 24 jam   •   Kelebihan {-remaining} jam";
                totalHoursText.color = DangerColor;
            }
        }

        if (previewDeltaText != null)
        {
            StatDelta baseDelta = currentAllocation.CalculateDelta();
            StatDelta pressure = activePhase.GetDailyPressureDelta();
            int netW = baseDelta.wealth + pressure.wealth;
            int netM = baseDelta.mental + pressure.mental;
            int netP = baseDelta.physical + pressure.physical;
            int netC = baseDelta.chronos + pressure.chronos;
            int netS = baseDelta.stress + pressure.stress;

            string pressureNote = activePhase.dailyStressPressure > 0
                ? $"  <color={activePhase.accentHex}>(fase +{activePhase.dailyStressPressure} Stress)</color>"
                : "";

            previewDeltaText.text =
                $"Estimasi:  W {FormatColoredDelta(netW)}  |  M {FormatColoredDelta(netM)}  |  " +
                $"P {FormatColoredDelta(netP)}  |  C {FormatColoredDelta(netC)}  |  Stress {FormatColoredStress(netS)}{pressureNote}";
        }

        if (confirmButton != null)
        {
            confirmButton.interactable = isValid;
            Image img = confirmButton.GetComponent<Image>();
            if (img != null)
            {
                img.color = isValid ? AmberBtn : DisabledSlate;
            }
        }

        if (confirmButtonLabel != null)
        {
            confirmButtonLabel.text = isValid ? $"Terapkan Rencana Hari {activeDay}" : $"Atur Total ke 24 Jam ({total}/24)";
        }
    }

    private static string FormatColoredDelta(int value)
    {
        if (value > 0) return $"<color=#68D391>+{value}</color>";
        if (value < 0) return $"<color=#FC8181>{value}</color>";
        return "<color=#CBD5E0>0</color>";
    }

    private static string FormatColoredStress(int value)
    {
        if (value > 0) return $"<color=#FC8181>+{value}</color>";
        if (value < 0) return $"<color=#68D391>{value}</color>";
        return "<color=#CBD5E0>0</color>";
    }
}
