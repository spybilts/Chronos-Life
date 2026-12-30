using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Sistem Hari & 4 Fase Kampanye")]
    public int hariSaatIni = 1;
    public int maxHari = 7;
    public CampaignPhase faseSaatIni = CampaignPhase.Seeding;
    public TMP_Text teksHari;
    public TMP_Text teksFase;
    public PlayerStats statusBudi;

    [Header("Riwayat Harian & Jurnal Chronos")]
    public List<DailyRecord> riwayatHarian = new List<DailyRecord>();
    public List<ActivityLogEntry> logHariIni = new List<ActivityLogEntry>();

    [Header("Sistem Waktu, Area & Audio")]
    public DayNightCycle sistemWaktu;
    public PlayerJam playerJam;
    public PlayerMovement playerMovement;
    public AreaTransitionController areaController;
    public NPCAdiAI npcAdi;
    public StressOverlayFX stressOverlay;

    [Header("UI Plan Schedule (Opsional via Tombol/Tab)")]
    public GameObject panelJadwal;
    public DailyScheduleController scheduleController;
    public DailyAllocation alokasiHariIni;
    public bool sudahAlokasiHariIni = false;

    [Header("UI Jurnal Chronos (Ringkasan Akhir Hari)")]
    public GameObject panelJournal;
    public TMP_Text journalTitleText;
    public TMP_Text journalPhaseText;
    public TMP_Text journalBodyText;
    public TMP_Text journalStressText;
    public TMP_Text journalReflectionText;
    public TMP_Text journalButtonLabel;

    [Header("UI Result Screen (Panel 4 WIN / SURVIVED)")]
    public GameObject panelHasilAkhir;
    public TMP_Text teksJudulHasil;
    public TMP_Text teksGradeAkhir;
    public TMP_Text teksSkorAkhir;
    public Image portraitHasil;
    public Sprite spriteWinPortrait;

    [Header("UI Game Over (Panel 4 LOSE / Burnout)")]
    public GameObject panelGameOver;
    public TMP_Text teksPenyebabBurnout;
    public TMP_Text teksStatBurnout;
    public Image portraitBurnout;
    public Sprite spriteBurnoutPortrait;

    [Header("UI NPC Adi Speech Bubble (Panel 3)")]
    public GameObject panelDialogAdi;
    public TMP_Text teksAdi;

    [Header("UI Toast, D-Pad & Cuaca")]
    public GameObject toastPanel;
    public TMP_Text toastText;
    public GameObject dpadObject;
    public TMP_Text rainButtonLabel;
    public TMP_Text motionButtonLabel;
    public TMP_Text dpadButtonLabel;

    [Header("UI Quick Wins: Pause, Audio, Onboarding & Konfirmasi")]
    public GameObject panelPause;
    public GameObject panelAudioSettings;
    public GameObject panelOnboarding;
    public GameObject panelConfirm;
    public TMP_Text confirmTitleText;
    public TMP_Text confirmBodyText;
    public TMP_Text confirmYesLabel;
    public Image hudAudioIconImage;
    public Sprite spriteAudioOn;
    public Sprite spriteAudioMuted;

    private readonly HashSet<ChronosActivityId> doneToday = new HashSet<ChronosActivityId>();
    private bool sudahDialogAdiHariIni = false;
    private bool baruPindahFase = false;
    private bool isGameBerakhir = false;
    private bool isRainActive = false;
    private bool activityBusy = false;
    private bool isPaused = false;
    private bool subPanelOpenedFromPause = false;
    private Action pendingConfirmAction;

    [Header("Relasi & Narasi Adi")]
    public int adiTrust = 20;
    public bool lastDayRefusedAdi = false;
    private int lastAdiPhaseLineIdx = -1;
    private bool hungOutWithAdiToday = false;
    private int workHoursToday = 0;
    private int researchHoursToday = 0;

    [Header("Save/Load State")]
    private string activeSaveId;
    private int activeRngSeed = 123456;
    private bool pendingDeleteSaveOnExit = false;

    private bool hadRecoveryToday = false;
    private bool hadEnoughSleepToday = false;
    private int stressFromWork = 0;
    private int stressFromResearch = 0;
    private int stressFromLate = 0;
    private int stressFromPhase = 0;
    private int stressFromNoRecovery = 0;
    private int stressFromRecovery = 0;
    private string lastReflection = "Hari baru dimulai pukul 07:00 AM. Pilih ritme terbaikmu.";

    // Snapshot awal hari untuk tombol "Ulangi Hari"
    private int snapWealth = 50;
    private int snapMental = 70;
    private int snapPhysical = 80;
    private int snapChronos = 15;
    private int snapStress = 15;
    private int snapCritStreak = 0;
    private bool snapRain = false;
    private int snapAdiTrust = 20;
    private bool snapRefusedAdi = false;

    private Coroutine toastRoutine;

    void Start()
    {
        Time.timeScale = 1f;
        maxHari = ChronosGameMode.TargetDays;
        activeRngSeed = UnityEngine.Random.Range(100000, 999999);

        if (panelHasilAkhir != null) panelHasilAkhir.SetActive(false);
        if (panelGameOver != null) panelGameOver.SetActive(false);
        if (panelDialogAdi != null) panelDialogAdi.SetActive(false);
        if (panelJournal != null) panelJournal.SetActive(false);
        if (panelJadwal != null) panelJadwal.SetActive(false);
        if (panelPause != null) panelPause.SetActive(false);
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (panelOnboarding != null) panelOnboarding.SetActive(false);
        if (panelConfirm != null) panelConfirm.SetActive(false);
        if (toastPanel != null) toastPanel.SetActive(false);

        EnsureAudioManager();
        ChronosAudioFX.LoadReducedMotionPref();

        if (scheduleController == null && panelJadwal != null)
            scheduleController = panelJadwal.GetComponent<DailyScheduleController>();
        if (npcAdi == null) npcAdi = UnityEngine.Object.FindAnyObjectByType<NPCAdiAI>(FindObjectsInactive.Include);
        if (sistemWaktu == null) sistemWaktu = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>(FindObjectsInactive.Include);
        if (playerJam == null) playerJam = UnityEngine.Object.FindAnyObjectByType<PlayerJam>(FindObjectsInactive.Include);
        if (playerMovement == null) playerMovement = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (areaController == null) areaController = UnityEngine.Object.FindAnyObjectByType<AreaTransitionController>(FindObjectsInactive.Include);
        if (stressOverlay == null) stressOverlay = UnityEngine.Object.FindAnyObjectByType<StressOverlayFX>(FindObjectsInactive.Include);

        if (dpadObject != null) dpadObject.SetActive(ChronosGameMode.ShowDpad);

        bool loadedFromSave = false;
        if (ChronosGameMode.PendingLoadSave)
        {
            ChronosGameMode.PendingLoadSave = false;
            loadedFromSave = TryApplyLoadedSave();
        }

        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        faseSaatIni = phaseInfo.phase;

        if (!loadedFromSave)
        {
            if (sistemWaktu != null)
            {
                sistemWaktu.SetHourImmediate(7f);
                sistemWaktu.SetRainActive(isRainActive);
            }
            if (npcAdi != null) npcAdi.ResetForNewDay(phaseInfo);
            if (playerJam != null) playerJam.ResetForNewDay();
            CaptureDayStartSnapshot();
        }

        UpdateHariUI();
        UpdateUtilityLabels();
        RefreshHudAudioIcon();
        SyncAmbience();
        if (statusBudi != null) statusBudi.RefreshUI();
        if (stressOverlay != null) stressOverlay.ForceRefreshNow();

        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayAlarm();

        if (loadedFromSave)
        {
            ShowToast($"● Dilanjutkan — Hari {hariSaatIni}/{maxHari} ({phaseInfo.displayName})", new Color(0.56f, 0.85f, 0.66f, 1f));
        }
        else
        {
            bool seenOnboarding = PlayerPrefs.GetInt(ChronosAudioFX.PrefOnboardingSeen, 0) == 1;
            if (!seenOnboarding && panelOnboarding != null)
            {
                subPanelOpenedFromPause = false;
                panelOnboarding.SetActive(true);
                Time.timeScale = 0f;
            }
            else
            {
                ShowToast("Mulai dari meja kerja: tekan E untuk melihat rencana harimu.", phaseInfo.accentColor);
            }
        }
    }

    private bool HasSessionProgress()
    {
        return hariSaatIni > 1
            || doneToday.Count > 0
            || logHariIni.Count > 0
            || sudahAlokasiHariIni
            || sudahDialogAdiHariIni
            || (areaController != null && areaController.CurrentArea == AreaTransitionController.AreaType.Park);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && !isGameBerakhir && !activityBusy && !pendingDeleteSaveOnExit && HasSessionProgress())
        {
            AutoSave(false);
        }
    }

    private void OnApplicationQuit()
    {
        if (!isGameBerakhir && !activityBusy && !pendingDeleteSaveOnExit && HasSessionProgress())
        {
            AutoSave(false);
        }
    }

    public string GetReactiveAdiDialogue()
    {
        CampaignPhaseInfo info = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        int stress = statusBudi != null ? statusBudi.stress : 15;
        int mental = statusBudi != null ? statusBudi.mental : 70;
        return ChronosNarrativeEvents.PickAdiDialogue(
            info.phase, stress, mental, lastDayRefusedAdi, isRainActive, ref lastAdiPhaseLineIdx);
    }

    private void SyncAmbience()
    {
        if (ChronosAudioFX.Instance == null) return;
        bool inPark = areaController != null && areaController.CurrentArea == AreaTransitionController.AreaType.Park;
        ChronosAudioFX.Instance.UpdateAmbience(inPark, isRainActive);
    }

    public ChronosSaveData BuildSaveData()
    {
        var doneList = new List<string>();
        foreach (var act in doneToday) doneList.Add(act.ToString());

        var areaStr = (areaController != null && areaController.CurrentArea == AreaTransitionController.AreaType.Park)
            ? "Park" : "Room";
        Vector3 pPos = playerMovement != null ? playerMovement.transform.position : new Vector3(5.6f, -2.35f, 0f);

        return new ChronosSaveData
        {
            schemaVersion = ChronosSaveSystem.CurrentSchemaVersion,
            saveId = string.IsNullOrEmpty(activeSaveId) ? Guid.NewGuid().ToString("N") : activeSaveId,
            campaignId = ChronosGameMode.IsSprint ? "sprint-07" : "campaign-90",
            maxHari = maxHari,
            day = hariSaatIni,
            hour = sistemWaktu != null ? sistemWaktu.waktuSekarang : 7f,
            areaId = areaStr,
            playerX = pPos.x,
            playerY = pPos.y,
            wealth = statusBudi != null ? statusBudi.wealth : 50,
            mental = statusBudi != null ? statusBudi.mental : 70,
            physical = statusBudi != null ? statusBudi.physical : 80,
            chronos = statusBudi != null ? statusBudi.chronosAffinity : 15,
            stress = statusBudi != null ? statusBudi.stress : 15,
            consecutiveCriticalStressDays = statusBudi != null ? statusBudi.consecutiveCriticalStressDays : 0,
            adiTrust = adiTrust,
            lastDayRefusedAdi = lastDayRefusedAdi,
            lastAdiPhaseLineIdx = lastAdiPhaseLineIdx,
            isRainActive = isRainActive,
            activitiesDone = doneList,
            sudahAlokasiHariIni = sudahAlokasiHariIni,
            sudahDialogAdiHariIni = sudahDialogAdiHariIni,
            hadRecoveryToday = hadRecoveryToday,
            hadEnoughSleepToday = hadEnoughSleepToday,
            hungOutWithAdiToday = hungOutWithAdiToday,
            workHoursToday = workHoursToday,
            researchHoursToday = researchHoursToday,
            stressFromWork = stressFromWork,
            stressFromResearch = stressFromResearch,
            stressFromLate = stressFromLate,
            stressFromPhase = stressFromPhase,
            stressFromNoRecovery = stressFromNoRecovery,
            stressFromRecovery = stressFromRecovery,
            lastReflection = lastReflection,
            riwayatHarian = new List<DailyRecord>(riwayatHarian),
            logHariIni = new List<ActivityLogEntry>(logHariIni),
            rngSeed = activeRngSeed
        };
    }

    public bool AutoSave(bool showFeedback = false)
    {
        if (isGameBerakhir || pendingDeleteSaveOnExit || activityBusy) return false;
        var data = BuildSaveData();
        bool ok = ChronosSaveSystem.TrySave(data, out string err);
        if (ok)
        {
            activeSaveId = data.saveId;
            if (showFeedback)
                ShowToast("● Tersimpan", new Color(0.56f, 0.85f, 0.66f, 1f));
        }
        else if (!string.IsNullOrEmpty(err))
        {
            ShowToast(err, new Color(0.98f, 0.55f, 0.45f, 1f));
        }
        return ok;
    }

    private bool TryApplyLoadedSave()
    {
        if (!ChronosSaveSystem.TryLoad(out ChronosSaveData data, out string err))
        {
            ShowToast($"⚠ {err}", new Color(0.98f, 0.65f, 0.45f, 1f));
            return false;
        }

        activeSaveId = data.saveId;
        activeRngSeed = data.rngSeed;
        maxHari = data.maxHari;
        ChronosGameMode.TargetDays = data.maxHari;
        hariSaatIni = Mathf.Clamp(data.day, 1, maxHari);
        isRainActive = data.isRainActive;
        adiTrust = data.adiTrust;
        lastDayRefusedAdi = data.lastDayRefusedAdi;
        lastAdiPhaseLineIdx = data.lastAdiPhaseLineIdx;

        sudahAlokasiHariIni = data.sudahAlokasiHariIni;
        sudahDialogAdiHariIni = data.sudahDialogAdiHariIni;
        hadRecoveryToday = data.hadRecoveryToday;
        hadEnoughSleepToday = data.hadEnoughSleepToday;
        hungOutWithAdiToday = data.hungOutWithAdiToday;
        workHoursToday = data.workHoursToday;
        researchHoursToday = data.researchHoursToday;
        stressFromWork = data.stressFromWork;
        stressFromResearch = data.stressFromResearch;
        stressFromLate = data.stressFromLate;
        stressFromPhase = data.stressFromPhase;
        stressFromNoRecovery = data.stressFromNoRecovery;
        stressFromRecovery = data.stressFromRecovery;
        lastReflection = string.IsNullOrEmpty(data.lastReflection)
            ? "Hari dilanjutkan dari catatan terakhir."
            : data.lastReflection;

        doneToday.Clear();
        if (data.activitiesDone != null)
        {
            foreach (string s in data.activitiesDone)
            {
                if (Enum.TryParse(s, out ChronosActivityId parsedId)) doneToday.Add(parsedId);
            }
        }
        riwayatHarian = data.riwayatHarian != null ? new List<DailyRecord>(data.riwayatHarian) : new List<DailyRecord>();
        logHariIni = data.logHariIni != null ? new List<ActivityLogEntry>(data.logHariIni) : new List<ActivityLogEntry>();

        if (statusBudi != null)
        {
            statusBudi.wealth = data.wealth;
            statusBudi.mental = data.mental;
            statusBudi.physical = data.physical;
            statusBudi.chronosAffinity = data.chronos;
            statusBudi.stress = data.stress;
            statusBudi.consecutiveCriticalStressDays = data.consecutiveCriticalStressDays;
            statusBudi.ClampStats();
            statusBudi.SyncLegacyFields();
            statusBudi.RefreshUI();
        }

        if (sistemWaktu != null)
        {
            sistemWaktu.SetHourImmediate(data.hour);
            sistemWaktu.SetRainActive(isRainActive);
        }

        var targetArea = data.areaId == "Park"
            ? AreaTransitionController.AreaType.Park
            : AreaTransitionController.AreaType.Room;
        if (areaController != null) areaController.ApplyAreaImmediate(targetArea, false);
        if (playerMovement != null)
        {
            playerMovement.ExitPose();
            Vector3 restored = new Vector3(data.playerX, data.playerY, 0f);
            playerMovement.transform.position = restored;
            if (playerMovement.rb != null) playerMovement.rb.position = restored;
        }

        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        if (npcAdi != null)
        {
            npcAdi.ResetForNewDay(phaseInfo);
            npcAdi.alreadyTalkedToday = sudahDialogAdiHariIni;
        }
        if (playerJam != null) playerJam.ResetForNewDay();

        CaptureDayStartSnapshot();
        return true;
    }

    private void OnEnable()
    {
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.OnAudioSettingsChanged += RefreshHudAudioIcon;
    }

    private void OnDisable()
    {
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.OnAudioSettingsChanged -= RefreshHudAudioIcon;
    }

    private void EnsureAudioManager()
    {
        if (ChronosAudioFX.Instance == null)
        {
            var existing = UnityEngine.Object.FindAnyObjectByType<ChronosAudioFX>(FindObjectsInactive.Include);
            if (existing == null)
            {
                var go = new GameObject("ChronosAudioFX");
                go.AddComponent<ChronosAudioFX>();
            }
        }
        else
        {
            ChronosAudioFX.Instance.RefreshAndApplySceneBgm();
        }

        if (ChronosAudioFX.Instance != null)
        {
            ChronosAudioFX.Instance.OnAudioSettingsChanged -= RefreshHudAudioIcon;
            ChronosAudioFX.Instance.OnAudioSettingsChanged += RefreshHudAudioIcon;
        }
    }

    public void RefreshHudAudioIcon()
    {
        if (hudAudioIconImage == null) return;
        bool muted = ChronosAudioFX.Instance != null
            ? ChronosAudioFX.Instance.isMuted
            : PlayerPrefs.GetInt(ChronosAudioFX.PrefAudioMuted, 0) == 1;
        if (muted && spriteAudioMuted != null) hudAudioIconImage.sprite = spriteAudioMuted;
        else if (!muted && spriteAudioOn != null) hudAudioIconImage.sprite = spriteAudioOn;
    }

    private void CaptureDayStartSnapshot()
    {
        if (statusBudi != null)
        {
            snapWealth = statusBudi.wealth;
            snapMental = statusBudi.mental;
            snapPhysical = statusBudi.physical;
            snapChronos = statusBudi.chronosAffinity;
            snapStress = statusBudi.stress;
            snapCritStreak = statusBudi.consecutiveCriticalStressDays;
        }
        snapRain = isRainActive;
        snapAdiTrust = adiTrust;
        snapRefusedAdi = lastDayRefusedAdi;
    }

    void Update()
    {
        if (isGameBerakhir) return;

        UpdateHariUI();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
            return;
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            if (IsGameplayModalOpen()) return;
            if (isPaused) ResumeGame();
            else if (!IsOverlayOpen()) OpenPauseMenu();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (isPaused || IsOverlayOpen()) return;
            if (panelJadwal != null && panelJadwal.activeSelf) TutupPanelJadwal();
            else if (Time.timeScale > 0f && !IsGameplayModalOpen()) TampilkanPanelJadwal();
        }
    }

    private bool IsGameplayModalOpen()
    {
        return (panelDialogAdi != null && panelDialogAdi.activeSelf)
            || (panelJournal != null && panelJournal.activeSelf);
    }

    private bool IsOverlayOpen()
    {
        return (panelConfirm != null && panelConfirm.activeSelf)
            || (panelAudioSettings != null && panelAudioSettings.activeSelf)
            || (panelOnboarding != null && panelOnboarding.activeSelf);
    }

    private void HandleEscapeKey()
    {
        if (panelConfirm != null && panelConfirm.activeSelf)
        {
            CancelConfirmDialog();
            return;
        }
        if (panelAudioSettings != null && panelAudioSettings.activeSelf)
        {
            CloseAudioSettings();
            return;
        }
        if (panelOnboarding != null && panelOnboarding.activeSelf)
        {
            CloseOnboarding();
            return;
        }
        if (isPaused)
        {
            ResumeGame();
            return;
        }
        if (panelDialogAdi != null && panelDialogAdi.activeSelf)
        {
            return; // Jangan buka Pause di atas Dialog Adi; biarkan pemain memilih
        }
        if (panelJadwal != null && panelJadwal.activeSelf)
        {
            TutupPanelJadwal();
            return;
        }
        if (panelJournal != null && panelJournal.activeSelf)
        {
            return; // Jangan buka Pause di atas Journal akhir hari
        }
        OpenPauseMenu();
    }

    public void OpenPauseMenu()
    {
        if (isGameBerakhir || IsGameplayModalOpen()) return;
        isPaused = true;
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (panelOnboarding != null) panelOnboarding.SetActive(false);
        if (panelConfirm != null) panelConfirm.SetActive(false);
        if (panelPause != null) panelPause.SetActive(true);
        Time.timeScale = 0f;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        UpdateUtilityLabels();
    }

    public void ResumeGame()
    {
        isPaused = false;
        subPanelOpenedFromPause = false;
        if (panelPause != null) panelPause.SetActive(false);
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (panelOnboarding != null) panelOnboarding.SetActive(false);
        if (panelConfirm != null) panelConfirm.SetActive(false);
        if (!IsGameplayModalOpen() && !(panelJadwal != null && panelJadwal.activeSelf))
        {
            Time.timeScale = 1f;
        }
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void OpenOnboardingFromPause()
    {
        if (panelOnboarding == null) return;
        subPanelOpenedFromPause = isPaused;
        if (panelPause != null) panelPause.SetActive(false);
        panelOnboarding.SetActive(true);
        Time.timeScale = 0f;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void CloseOnboarding()
    {
        bool wasFirstRun = PlayerPrefs.GetInt(ChronosAudioFX.PrefOnboardingSeen, 0) == 0;
        PlayerPrefs.SetInt(ChronosAudioFX.PrefOnboardingSeen, 1);
        PlayerPrefs.Save();

        if (panelOnboarding != null) panelOnboarding.SetActive(false);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayConfirm();

        if (subPanelOpenedFromPause && isPaused && panelPause != null)
        {
            panelPause.SetActive(true);
            subPanelOpenedFromPause = false;
        }
        else
        {
            isPaused = false;
            subPanelOpenedFromPause = false;
            if (!IsGameplayModalOpen() && !(panelJadwal != null && panelJadwal.activeSelf))
                Time.timeScale = 1f;
            if (wasFirstRun)
            {
                CampaignPhaseInfo info = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
                ShowToast("Mulai dari meja kerja: tekan E untuk melihat rencana harimu.", info.accentColor);
            }
        }
    }

    public void OpenAudioSettingsFromPause()
    {
        if (panelAudioSettings == null) return;
        subPanelOpenedFromPause = true;
        if (panelPause != null) panelPause.SetActive(false);
        panelAudioSettings.SetActive(true);
        Time.timeScale = 0f;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void ToggleAudioSettingsFromHud()
    {
        if (isGameBerakhir || IsGameplayModalOpen()) return;
        if (panelAudioSettings == null) return;
        if (panelAudioSettings.activeSelf)
        {
            CloseAudioSettings();
            return;
        }
        subPanelOpenedFromPause = false;
        if (panelPause != null) panelPause.SetActive(false);
        if (panelOnboarding != null) panelOnboarding.SetActive(false);
        if (panelConfirm != null) panelConfirm.SetActive(false);
        panelAudioSettings.SetActive(true);
        Time.timeScale = 0f;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void CloseAudioSettings()
    {
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (ChronosAudioFX.Instance != null)
        {
            ChronosAudioFX.Instance.SaveAudioSettings();
            ChronosAudioFX.Instance.PlayClick();
        }
        RefreshHudAudioIcon();
        UpdateUtilityLabels();

        if (subPanelOpenedFromPause && isPaused && panelPause != null)
        {
            panelPause.SetActive(true);
            subPanelOpenedFromPause = false;
        }
        else if (!isPaused && !IsGameplayModalOpen() && !(panelJadwal != null && panelJadwal.activeSelf))
        {
            Time.timeScale = 1f;
        }
    }

    public void RequestRestartDay()
    {
        ShowConfirmDialog(
            "Ulangi Hari Ini?",
            $"Progres Hari {hariSaatIni} akan kembali ke pukul 07:00 AM.",
            "Ulangi Hari",
            ExecuteRestartDay);
    }

    public void RequestRestartGame()
    {
        ShowConfirmDialog(
            "Mulai Ulang Game?",
            "Semua progres sesi ini akan direset ke Hari 1.",
            "Mulai Ulang",
            TombolUlangGame);
    }

    private void ShowConfirmDialog(string title, string body, string yesLabel, Action onConfirm)
    {
        if (panelConfirm == null)
        {
            onConfirm?.Invoke();
            return;
        }
        pendingConfirmAction = onConfirm;
        if (confirmTitleText != null) confirmTitleText.text = title;
        if (confirmBodyText != null) confirmBodyText.text = body;
        if (confirmYesLabel != null) confirmYesLabel.text = yesLabel;
        if (panelPause != null) panelPause.SetActive(false);
        panelConfirm.SetActive(true);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void ConfirmDialogYes()
    {
        if (panelConfirm != null) panelConfirm.SetActive(false);
        Action act = pendingConfirmAction;
        pendingConfirmAction = null;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayConfirm();
        act?.Invoke();
    }

    public void CancelConfirmDialog()
    {
        pendingConfirmAction = null;
        if (panelConfirm != null) panelConfirm.SetActive(false);
        if (isPaused && panelPause != null) panelPause.SetActive(true);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void ExecuteRestartDay()
    {
        isPaused = false;
        subPanelOpenedFromPause = false;
        activityBusy = false;
        if (panelPause != null) panelPause.SetActive(false);
        if (panelConfirm != null) panelConfirm.SetActive(false);

        if (statusBudi != null)
        {
            statusBudi.wealth = snapWealth;
            statusBudi.mental = snapMental;
            statusBudi.physical = snapPhysical;
            statusBudi.chronosAffinity = snapChronos;
            statusBudi.stress = snapStress;
            statusBudi.consecutiveCriticalStressDays = snapCritStreak;
            statusBudi.ClampStats();
            statusBudi.SyncLegacyFields();
            statusBudi.RefreshUI();
        }

        isRainActive = snapRain;
        adiTrust = snapAdiTrust;
        lastDayRefusedAdi = snapRefusedAdi;
        if (sistemWaktu != null)
        {
            sistemWaktu.SetHourImmediate(7f);
            sistemWaktu.SetRainActive(isRainActive);
        }

        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        if (areaController != null) areaController.ApplyAreaImmediate(AreaTransitionController.AreaType.Room, true);
        if (playerMovement != null) playerMovement.ExitPose();
        if (playerJam != null) playerJam.ResetForNewDay();
        if (npcAdi != null) npcAdi.ResetForNewDay(phaseInfo);

        doneToday.Clear();
        logHariIni.Clear();
        sudahAlokasiHariIni = false;
        sudahDialogAdiHariIni = false;
        hadRecoveryToday = false;
        hadEnoughSleepToday = false;
        hungOutWithAdiToday = false;
        workHoursToday = 0;
        researchHoursToday = 0;
        stressFromWork = 0;
        stressFromResearch = 0;
        stressFromLate = 0;
        stressFromPhase = 0;
        stressFromNoRecovery = 0;
        stressFromRecovery = 0;

        UpdateHariUI();
        UpdateUtilityLabels();
        SyncAmbience();
        if (stressOverlay != null) stressOverlay.ForceRefreshNow();
        Time.timeScale = 1f;
        AutoSave(false);
        ShowToast($"Hari {hariSaatIni} diulang dari pukul 07:00 AM.", phaseInfo.accentColor);
    }

    private void UpdateHariUI()
    {
        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        faseSaatIni = phaseInfo.phase;

        if (teksHari != null)
        {
            string modeLabel = ChronosGameMode.IsSprint ? "Sprint" : "Campaign";
            teksHari.text = $"Hari {hariSaatIni}/{maxHari}  <color=#94A3B8>({modeLabel})</color>";
        }

        if (teksFase != null)
        {
            teksFase.text = $"FASE {phaseInfo.phaseNumber}/4  •  {phaseInfo.displayName}";
            teksFase.color = phaseInfo.accentColor;
        }
    }

    private void UpdateUtilityLabels()
    {
        if (rainButtonLabel != null) rainButtonLabel.text = isRainActive ? "Hujan: ON" : "Hujan: OFF";
        if (motionButtonLabel != null) motionButtonLabel.text = ChronosGameMode.ReducedMotion ? "Gerak: Minim" : "Gerak: Penuh";
        if (dpadButtonLabel != null) dpadButtonLabel.text = (dpadObject != null && dpadObject.activeSelf) ? "D-Pad: ON" : "D-Pad: OFF";
    }

    public void ToggleRain()
    {
        isRainActive = !isRainActive;
        if (sistemWaktu != null) sistemWaktu.SetRainActive(isRainActive);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayRainToggle();
        SyncAmbience();
        UpdateUtilityLabels();
    }

    public void ToggleReducedMotion()
    {
        ChronosGameMode.ReducedMotion = !ChronosGameMode.ReducedMotion;
        ChronosAudioFX.SaveReducedMotionPref();
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        if (stressOverlay != null) stressOverlay.ForceRefreshNow();
        UpdateUtilityLabels();
    }

    public void ToggleDpad()
    {
        if (dpadObject == null) return;
        bool next = !dpadObject.activeSelf;
        dpadObject.SetActive(next);
        ChronosGameMode.ShowDpad = next;
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        UpdateUtilityLabels();
    }

    public void ShowToast(string message, Color accent)
    {
        if (toastPanel == null || toastText == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastText.text = message;
        toastText.color = accent;
        toastPanel.SetActive(true);
        toastRoutine = StartCoroutine(CoHideToast(3.4f));
    }

    private IEnumerator CoHideToast(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (toastPanel != null) toastPanel.SetActive(false);
        toastRoutine = null;
    }

    public void ExecuteActivity(ChronosActivityId id, Action onComplete)
    {
        // Safety: sync activityBusy with DayNightCycle coroutine state so it can never deadlock
        if (activityBusy && (sistemWaktu == null || !sistemWaktu.IsAdvancing))
        {
            activityBusy = false;
        }

        if (isGameBerakhir) return;

        if (activityBusy)
        {
            ShowToast("Sebentar, sedang menyelesaikan aktivitas sebelumnya...", new Color(0.95f, 0.79f, 0.51f, 1f));
            return;
        }

        ChronosActivityDef def = ChronosActivityDef.Get(id);
        if (def.oncePerDay && doneToday.Contains(id))
        {
            ShowToast($"{def.shortVerb} sudah dilakukan hari ini. Coba aktivitas lain!", new Color(0.95f, 0.79f, 0.51f, 1f));
            return;
        }

        activityBusy = true;
        if (def.oncePerDay) doneToday.Add(id);
        if (def.isRecovery) hadRecoveryToday = true;

        float startHour = sistemWaktu != null ? sistemWaktu.waktuSekarang : 7f;
        StatDelta applied = def.delta;

        // Nuansa: kopi malam memberi +2 Stress tambahan
        if (id == ChronosActivityId.SeduhKopi && (startHour >= 18f || startHour < 5f))
        {
            applied = new StatDelta(applied.wealth, applied.mental, applied.physical, applied.chronos, applied.stress + 2);
        }

        // Track sumber Stress & statistik refleksi
        if (id == ChronosActivityId.KerjaLaptop)
        {
            stressFromWork += Mathf.Max(0, applied.stress);
            workHoursToday += Mathf.RoundToInt(def.durationHours);
        }
        else if (id == ChronosActivityId.RisetAnomali)
        {
            stressFromResearch += Mathf.Max(0, applied.stress);
            researchHoursToday += Mathf.RoundToInt(def.durationHours);
        }
        else if (applied.stress < 0)
        {
            stressFromRecovery += -applied.stress;
        }

        if (id == ChronosActivityId.HangoutAdi) hungOutWithAdiToday = true;
        if (id == ChronosActivityId.TidurMalam) hadEnoughSleepToday = true;

        if (statusBudi != null) statusBudi.ApplyStatDelta(applied);

        int lateAdded = 0;
        if (playerJam != null && !def.endsDay)
        {
            lateAdded = playerJam.ApplyLateNightActivityPenalty(startHour, def.durationHours);
            stressFromLate += lateAdded;
        }

        logHariIni.Add(new ActivityLogEntry
        {
            label = def.displayName,
            phase = DailyTimePhaseInfo.FromHour(startHour).phase,
            startHour = startHour,
            durationHours = def.durationHours,
            delta = applied
        });
        lastReflection = def.reflection;

        PlayActivitySFX(id);

        string lateNote = lateAdded > 0 ? $" (+{lateAdded} Stress begadang)" : "";
        Color toastCol = def.isRecovery ? new Color(0.45f, 0.85f, 0.60f, 1f) : new Color(0.95f, 0.79f, 0.51f, 1f);
        ShowToast($"{def.displayName} ({def.durationHours:0}j)  •  {def.FormatDeltaPreview()}{lateNote}", toastCol);

        if (sistemWaktu != null)
        {
            sistemWaktu.AdvanceHoursSmooth(def.durationHours, () =>
            {
                activityBusy = false;
                onComplete?.Invoke();
                if (def.endsDay)
                {
                    EndDayAndShowJournal();
                }
                else if (statusBudi != null && (statusBudi.physical <= 0 || statusBudi.mental <= 0))
                {
                    MunculkanBurnout();
                }
                else
                {
                    AutoSave(false);
                }
            });
        }
        else
        {
            activityBusy = false;
            onComplete?.Invoke();
            if (def.endsDay) EndDayAndShowJournal();
            else AutoSave(false);
        }
    }

    private static void PlayActivitySFX(ChronosActivityId id)
    {
        if (ChronosAudioFX.Instance == null) return;
        switch (id)
        {
            case ChronosActivityId.KerjaLaptop:
            case ChronosActivityId.RisetAnomali:
                ChronosAudioFX.Instance.PlayTypeTick();
                break;
            case ChronosActivityId.SeduhKopi:
                ChronosAudioFX.Instance.PlayCoffee();
                break;
            case ChronosActivityId.JurnalRefleksi:
                ChronosAudioFX.Instance.PlayPageFlip();
                break;
            case ChronosActivityId.RawatTanaman:
                ChronosAudioFX.Instance.PlayWaterPlant();
                break;
            case ChronosActivityId.TatapKota:
            case ChronosActivityId.BangkuTaman:
                ChronosAudioFX.Instance.PlaySparkle();
                break;
            case ChronosActivityId.Stretch:
                ChronosAudioFX.Instance.PlayStretch();
                break;
            default:
                ChronosAudioFX.Instance.PlayConfirm();
                break;
        }
    }

    public void TampilkanPanelJadwal()
    {
        if (isGameBerakhir) return;
        Time.timeScale = 0f;
        if (panelJadwal != null) panelJadwal.SetActive(true);
        if (scheduleController != null) scheduleController.OpenForDay(hariSaatIni, baruPindahFase);
    }

    public void TutupPanelJadwal()
    {
        if (panelJadwal != null) panelJadwal.SetActive(false);
        Time.timeScale = 1f;
    }

    public void MulaiHariDenganAlokasi(DailyAllocation alokasi)
    {
        if (!alokasi.IsValid) return;
        if (sudahAlokasiHariIni)
        {
            TutupPanelJadwal();
            return;
        }

        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        faseSaatIni = phaseInfo.phase;
        alokasiHariIni = alokasi;
        sudahAlokasiHariIni = true;
        baruPindahFase = false;

        riwayatHarian.Add(new DailyRecord
        {
            hari = hariSaatIni,
            fase = phaseInfo.phase,
            alokasi = alokasi
        });

        StatDelta baseDelta = alokasi.CalculateDelta();
        stressFromWork += Mathf.Max(0, baseDelta.stress);
        if (alokasi.perawatanMental + alokasi.kebugaran >= 8) hadRecoveryToday = true;

        if (statusBudi != null)
        {
            statusBudi.ApplyStatDelta(baseDelta);
        }

        logHariIni.Add(new ActivityLogEntry
        {
            label = "Rencana 24 Jam (" + alokasi.FormatSummary() + ")",
            phase = DailyTimePhase.Pagi,
            startHour = 7f,
            durationHours = 24f,
            delta = baseDelta
        });

        ShowToast($"Rencana diterapkan! {alokasi.FormatSummary()}", phaseInfo.accentColor);
        TutupPanelJadwal();

        if (statusBudi != null && (statusBudi.physical <= 0 || statusBudi.mental <= 0))
        {
            MunculkanBurnout();
        }
    }

    public void EndDayAndShowJournal()
    {
        if (isGameBerakhir) return;
        Time.timeScale = 0f;

        CampaignPhaseInfo phaseInfo = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
        stressFromPhase = phaseInfo.dailyStressPressure;
        stressFromNoRecovery = hadRecoveryToday ? 0 : 4;
        int sleepBonus = hadEnoughSleepToday ? -4 : 0;

        int endDayStressDelta = stressFromPhase + stressFromNoRecovery + sleepBonus;
        if (statusBudi != null)
        {
            statusBudi.ApplyStatDelta(new StatDelta(0, 0, 0, 0, endDayStressDelta));
            if (statusBudi.stress >= 100) statusBudi.consecutiveCriticalStressDays++;
            else statusBudi.consecutiveCriticalStressDays = 0;
        }

        lastReflection = ChronosNarrativeEvents.PickJournalReflection(
            workHoursToday, hadRecoveryToday, researchHoursToday,
            stressFromLate, isRainActive, hungOutWithAdiToday);

        if (panelJournal != null)
        {
            panelJournal.SetActive(true);
            if (journalTitleText != null)
                journalTitleText.text = $"JURNAL CHRONOS  —  HARI {hariSaatIni} / {maxHari}";
            if (journalPhaseText != null)
            {
                journalPhaseText.text = $"FASE {phaseInfo.phaseNumber}/4: {phaseInfo.displayName}  •  {phaseInfo.dayRangeLabel}";
                journalPhaseText.color = phaseInfo.accentColor;
            }
            if (journalBodyText != null)
            {
                string lines = "";
                if (logHariIni.Count == 0)
                {
                    lines = "• Hari berlalu tenang tanpa catatan aktivitas khusus.";
                }
                else
                {
                    for (int i = 0; i < logHariIni.Count; i++)
                    {
                        var e = logHariIni[i];
                        int sh = Mathf.FloorToInt(e.startHour);
                        lines += $"• [{sh:00}:00 · {e.phase}]  <b>{e.label}</b> ({e.durationHours:0}j)  " +
                                 $"<color=#CBD5E0>W{StatDelta.FormatSigned(e.delta.wealth)} M{StatDelta.FormatSigned(e.delta.mental)} " +
                                 $"P{StatDelta.FormatSigned(e.delta.physical)} C{StatDelta.FormatSigned(e.delta.chronos)}</color>\n";
                    }
                }
                journalBodyText.text = lines.TrimEnd();
            }
            if (journalStressText != null && statusBudi != null)
            {
                journalStressText.text =
                    $"<b>Sumber Stress Hari Ini:</b>  " +
                    $"<color=#FC8181>Kerja +{stressFromWork}</color>  ·  " +
                    $"<color=#F6AD55>Riset +{stressFromResearch}</color>  ·  " +
                    $"<color=#FC8181>Begadang +{stressFromLate}</color>  ·  " +
                    $"<color={phaseInfo.accentHex}>Fase +{stressFromPhase}</color>  ·  " +
                    $"<color=#68D391>Pulih -{stressFromRecovery + (hadEnoughSleepToday ? 4 : 0)}</color>" +
                    (stressFromNoRecovery > 0 ? $"  ·  <color=#FC8181>Tanpa Rehat +{stressFromNoRecovery}</color>" : "") +
                    $"\n<b>Stress Akhir Hari: {statusBudi.stress}% ({statusBudi.GetStressLabel()})</b>   •   <color=#F3C982>Relasi Adi: {adiTrust}/100</color>";
            }
            if (journalReflectionText != null)
            {
                journalReflectionText.text = $"“{lastReflection}”";
            }
            if (journalButtonLabel != null)
            {
                bool willEnd = (statusBudi != null && statusBudi.IsBurnout) || hariSaatIni >= maxHari;
                journalButtonLabel.text = willEnd ? "Lihat Hasil Akhir" : $"Bangun Hari {hariSaatIni + 1} (07:00 AM)";
            }
        }
        else
        {
            LanjutKeBesok();
        }
    }

    public void LanjutKeBesok()
    {
        if (isGameBerakhir) return;
        if (panelJournal != null) panelJournal.SetActive(false);

        if (statusBudi != null && statusBudi.IsBurnout)
        {
            MunculkanBurnout();
            return;
        }

        if (hariSaatIni < maxHari)
        {
            CampaignPhase faseSebelumnya = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari).phase;
            hariSaatIni++;
            CampaignPhaseInfo phaseBaru = CampaignPhaseInfo.FromDay(hariSaatIni, maxHari);
            faseSaatIni = phaseBaru.phase;
            baruPindahFase = (phaseBaru.phase != faseSebelumnya);

            if (areaController != null) areaController.ApplyAreaImmediate(AreaTransitionController.AreaType.Room, true);
            if (playerMovement != null) playerMovement.ExitPose();
            if (sistemWaktu != null) sistemWaktu.SetHourImmediate(7f);
            if (playerJam != null) playerJam.ResetForNewDay();
            if (npcAdi != null) npcAdi.ResetForNewDay(phaseBaru);

            activityBusy = false;
            doneToday.Clear();
            logHariIni.Clear();
            sudahAlokasiHariIni = false;
            sudahDialogAdiHariIni = false;
            hadRecoveryToday = false;
            hadEnoughSleepToday = false;
            hungOutWithAdiToday = false;
            workHoursToday = 0;
            researchHoursToday = 0;
            stressFromWork = 0;
            stressFromResearch = 0;
            stressFromLate = 0;
            stressFromPhase = 0;
            stressFromNoRecovery = 0;
            stressFromRecovery = 0;

            CaptureDayStartSnapshot();
            UpdateHariUI();
            SyncAmbience();
            Time.timeScale = 1f;
            AutoSave(false);

            if (baruPindahFase)
            {
                if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayPhaseShift();
                ShowToast($"▲ FASE BARU {phaseBaru.phaseNumber}/4: {phaseBaru.displayName}! {phaseBaru.shortDescription}", phaseBaru.accentColor);
            }
            else
            {
                if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayAlarm();
                ShowToast($"07:00 AM — Hari {hariSaatIni}/{maxHari} ({phaseBaru.displayName})", phaseBaru.accentColor);
            }
        }
        else
        {
            TampilkanLayarHasil();
        }
    }

    public void TampilkanLayarHasil()
    {
        isGameBerakhir = true;
        pendingDeleteSaveOnExit = true;
        Time.timeScale = 0f;
        if (panelJadwal != null) panelJadwal.SetActive(false);
        if (panelJournal != null) panelJournal.SetActive(false);
        if (panelHasilAkhir != null) panelHasilAkhir.SetActive(true);

        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayWin();
        if (statusBudi == null) return;

        float score = statusBudi.CalculateScore();
        string grade = statusBudi.GetGradeFromScore(score);
        bool isBalancedWin = statusBudi.MeetsBalancedWinCriteria();

        if (portraitHasil != null && spriteWinPortrait != null)
            portraitHasil.sprite = spriteWinPortrait;

        if (teksJudulHasil != null)
            teksJudulHasil.text = isBalancedWin ? "WIN" : "SURVIVED";

        if (teksGradeAkhir != null)
        {
            teksGradeAkhir.text = isBalancedWin
                ? $"Grade: {grade} — Balanced Life!"
                : $"Grade: {grade} — Survived (Belum Seimbang)";
        }

        if (teksSkorAkhir != null)
        {
            string tip = isBalancedWin
                ? "Semua pilar kehidupan terjaga hingga garis akhir!"
                : "Target Balanced: M≥45, P≥45, C≥35, Stress<80.";

            teksSkorAkhir.text =
                $"Wealth: {statusBudi.wealth}%     Mental: {statusBudi.mental}%\n" +
                $"Physical: {statusBudi.physical}%   Chronos: {statusBudi.chronosAffinity}%\n" +
                $"Stress Akhir: {statusBudi.stress}% ({statusBudi.GetStressLabel()})  •  Adi: {adiTrust}/100\n\n" +
                $"<b>Skor Akhir: {score:0.0}</b>\n<color=#5C6B7A>{tip}</color>";
        }
    }

    public void MunculkanBurnout()
    {
        if (isGameBerakhir) return;
        isGameBerakhir = true;
        pendingDeleteSaveOnExit = true;
        Time.timeScale = 0f;
        if (panelJadwal != null) panelJadwal.SetActive(false);
        if (panelJournal != null) panelJournal.SetActive(false);
        if (panelGameOver != null) panelGameOver.SetActive(true);

        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayBurnout();
        if (portraitBurnout != null && spriteBurnoutPortrait != null)
            portraitBurnout.sprite = spriteBurnoutPortrait;

        if (statusBudi != null)
        {
            string cause = "Tekanan berlebih menguras energimu.";
            if (statusBudi.physical <= 0) cause = "Physical mencapai 0% — Tubuhmu kolaps di meja.";
            else if (statusBudi.mental <= 0) cause = "Mental mencapai 0% — Pikiranmu benar-benar kewalahan.";
            else if (statusBudi.consecutiveCriticalStressDays >= 2) cause = "Stress Kritis (100%) selama 2 hari berturut-turut.";

            if (teksPenyebabBurnout != null) teksPenyebabBurnout.text = cause;
            if (teksStatBurnout != null)
            {
                teksStatBurnout.text =
                    $"Hari Tercapai: {hariSaatIni}/{maxHari}\n" +
                    $"Physical: {statusBudi.physical}%  |  Mental: {statusBudi.mental}%\n" +
                    $"Wealth: {statusBudi.wealth}%    |  Stress: {statusBudi.stress}%";
            }
        }
    }

    public void TampilkanDialogAdi(string teks)
    {
        if (isGameBerakhir || sudahDialogAdiHariIni) return;

        Time.timeScale = 0f;
        if (panelDialogAdi != null) panelDialogAdi.SetActive(true);
        if (teksAdi != null) teksAdi.text = teks;
        sudahDialogAdiHariIni = true;
    }

    public void AdiPilihSantai()
    {
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlaySparkle();
        adiTrust = Mathf.Clamp(adiTrust + ChronosNarrativeEvents.AdiAcceptTrustBonus, 0, 100);
        lastDayRefusedAdi = false;
        hungOutWithAdiToday = true;
        TutupDialogAdi();
        ExecuteActivity(ChronosActivityId.HangoutAdi, null);
        ShowToast($"Adi: “{ChronosNarrativeEvents.AdiAcceptReply}”  (Relasi +{ChronosNarrativeEvents.AdiAcceptTrustBonus})", new Color(0.56f, 0.85f, 0.66f, 1f));
        AutoSave(false);
    }

    public void AdiPilihTolak()
    {
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        lastDayRefusedAdi = true;
        if (statusBudi != null)
        {
            statusBudi.ApplyStatDelta(new StatDelta(wealth: 4, mental: -5, physical: 0, chronos: 1, stress: 6));
            stressFromWork += 6;
        }
        ShowToast($"Adi: “{ChronosNarrativeEvents.AdiDeclineReply}”  (W+4 M-5 C+1 Stress+6)", new Color(0.96f, 0.68f, 0.45f, 1f));
        TutupDialogAdi();
        AutoSave(false);
    }

    void TutupDialogAdi()
    {
        if (panelDialogAdi != null) panelDialogAdi.SetActive(false);
        Time.timeScale = 1f;

        if (npcAdi != null) npcAdi.SuruhPulang();
    }

    public void TombolUlangGame()
    {
        ChronosSaveSystem.DeleteSave();
        pendingDeleteSaveOnExit = false;
        ChronosGameMode.PendingLoadSave = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void KeMainMenu()
    {
        if (pendingDeleteSaveOnExit)
        {
            ChronosSaveSystem.DeleteSave();
            pendingDeleteSaveOnExit = false;
        }
        else if (!isGameBerakhir && HasSessionProgress())
        {
            AutoSave(false);
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
