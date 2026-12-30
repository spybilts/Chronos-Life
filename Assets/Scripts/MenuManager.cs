using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Panel Audio & Gerak (FigCraft)")]
    public GameObject panelAudioSettings;
    public Image audioIconImage;
    public Sprite spriteAudioOn;
    public Sprite spriteAudioMuted;

    [Header("Save/Load — Tombol Lanjutkan & Konfirmasi Game Baru")]
    public GameObject tombolContinue;
    public TMP_Text continueLabelText;
    public TMP_Text saveStatusText;
    public GameObject panelConfirmNewGame;

    private int pendingNewGameDays = 7;

    private void Start()
    {
        Time.timeScale = 1f;
        ChronosAudioFX.LoadReducedMotionPref();
        EnsureAudioSystem();
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (panelConfirmNewGame != null) panelConfirmNewGame.SetActive(false);
        RefreshAudioIcon();
        RefreshContinueUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (panelConfirmNewGame != null && panelConfirmNewGame.activeSelf)
                BatalGameBaru();
            else if (panelAudioSettings != null && panelAudioSettings.activeSelf)
                TutupAudioSettings();
        }
    }

    private void OnEnable()
    {
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.OnAudioSettingsChanged += RefreshAudioIcon;
    }

    private void OnDisable()
    {
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.OnAudioSettingsChanged -= RefreshAudioIcon;
    }

    private void EnsureAudioSystem()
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
            ChronosAudioFX.Instance.UpdateAmbience(false, false);
        }

        if (ChronosAudioFX.Instance != null)
        {
            ChronosAudioFX.Instance.OnAudioSettingsChanged -= RefreshAudioIcon;
            ChronosAudioFX.Instance.OnAudioSettingsChanged += RefreshAudioIcon;
        }
    }

    public void RefreshContinueUI()
    {
        if (!ChronosSaveSystem.HasSaveFile())
        {
            if (tombolContinue != null) tombolContinue.SetActive(false);
            if (saveStatusText != null) saveStatusText.gameObject.SetActive(false);
            return;
        }

        if (ChronosSaveSystem.TryLoad(out ChronosSaveData data, out string err))
        {
            if (tombolContinue != null) tombolContinue.SetActive(true);
            if (continueLabelText != null)
                continueLabelText.text = $"Lanjutkan  (Hari {data.day}/{data.maxHari} · {data.FormatModeLabel()})";
            if (saveStatusText != null)
            {
                saveStatusText.gameObject.SetActive(true);
                saveStatusText.text = $"● Tersimpan — {data.FormatModeLabel()} Hari {data.day}/{data.maxHari}";
                saveStatusText.color = new Color(0.56f, 0.85f, 0.66f, 1f);
            }
        }
        else
        {
            // File rusak / versi tidak didukung: jangan timpa otomatis!
            if (tombolContinue != null) tombolContinue.SetActive(false);
            if (saveStatusText != null)
            {
                saveStatusText.gameObject.SetActive(true);
                saveStatusText.text = $"⚠ {err} Pilih mode untuk mulai baru.";
                saveStatusText.color = new Color(0.96f, 0.68f, 0.45f, 1f);
            }
        }
    }

    public void KlikLanjutkan()
    {
        if (!ChronosSaveSystem.TryLoad(out ChronosSaveData data, out _))
        {
            RefreshContinueUI();
            return;
        }
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayConfirm();
        ChronosGameMode.TargetDays = data.maxHari;
        ChronosGameMode.PendingLoadSave = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainScene");
    }

    public void RefreshAudioIcon()
    {
        if (audioIconImage == null) return;
        bool muted = ChronosAudioFX.Instance != null
            ? ChronosAudioFX.Instance.isMuted
            : PlayerPrefs.GetInt(ChronosAudioFX.PrefAudioMuted, 0) == 1;
        if (muted && spriteAudioMuted != null) audioIconImage.sprite = spriteAudioMuted;
        else if (!muted && spriteAudioOn != null) audioIconImage.sprite = spriteAudioOn;
    }

    public void ToggleAudioSettings()
    {
        if (panelAudioSettings == null) return;
        bool next = !panelAudioSettings.activeSelf;
        panelAudioSettings.SetActive(next);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        RefreshAudioIcon();
    }

    public void TutupAudioSettings()
    {
        if (panelAudioSettings != null) panelAudioSettings.SetActive(false);
        if (ChronosAudioFX.Instance != null)
        {
            ChronosAudioFX.Instance.SaveAudioSettings();
            ChronosAudioFX.Instance.PlayClick();
        }
        RefreshAudioIcon();
    }

    public void KlikPlay() => KlikSprint7();

    public void KlikSprint7()
    {
        RequestNewGame(7);
    }

    public void KlikCampaign90()
    {
        RequestNewGame(90);
    }

    private void RequestNewGame(int targetDays)
    {
        if (ChronosSaveSystem.HasSaveFile() && panelConfirmNewGame != null)
        {
            pendingNewGameDays = targetDays;
            panelConfirmNewGame.SetActive(true);
            if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
            return;
        }

        StartFreshGame(targetDays, false);
    }

    public void KonfirmasiGameBaru()
    {
        if (panelConfirmNewGame != null) panelConfirmNewGame.SetActive(false);
        StartFreshGame(pendingNewGameDays, true);
    }

    public void BatalGameBaru()
    {
        if (panelConfirmNewGame != null) panelConfirmNewGame.SetActive(false);
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    private void StartFreshGame(int targetDays, bool deleteExistingSave)
    {
        if (deleteExistingSave) ChronosSaveSystem.DeleteSave();
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayConfirm();
        if (targetDays <= 7) ChronosGameMode.SetSprint7();
        else ChronosGameMode.SetCampaign90();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainScene");
    }

    public void KlikToggleReducedMotion()
    {
        ChronosGameMode.ReducedMotion = !ChronosGameMode.ReducedMotion;
        ChronosAudioFX.SaveReducedMotionPref();
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
    }

    public void KlikExit()
    {
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        Debug.Log("Game Keluar!");
        Application.Quit();
    }
}
