using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChronosAudioSettingsUI : MonoBehaviour
{
    [Header("Kontrol Audio")]
    public Slider bgmSlider;
    public Slider sfxSlider;
    public Toggle muteToggle;
    public TMP_Text bgmValueText;
    public TMP_Text sfxValueText;
    public TMP_Text muteLabelText;

    [Header("Kontrol Gerak Minim (Opsional)")]
    public Toggle reducedMotionToggle;
    public TMP_Text reducedMotionLabelText;

    [Header("Ikon Status Audio di HUD / Menu (Opsional)")]
    public Image[] audioStatusIcons;
    public Sprite spriteAudioOn;
    public Sprite spriteAudioMuted;

    private bool isSyncing = false;

    private void OnEnable()
    {
        BindListeners(true);
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.OnAudioSettingsChanged += RefreshFromSystem;
        RefreshFromSystem();
    }

    private void OnDisable()
    {
        BindListeners(false);
        if (ChronosAudioFX.Instance != null)
        {
            ChronosAudioFX.Instance.OnAudioSettingsChanged -= RefreshFromSystem;
            ChronosAudioFX.Instance.SaveAudioSettings();
        }
    }

    private void BindListeners(bool add)
    {
        if (bgmSlider != null)
        {
            bgmSlider.onValueChanged.RemoveListener(HandleBgmChanged);
            if (add) bgmSlider.onValueChanged.AddListener(HandleBgmChanged);
        }
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(HandleSfxChanged);
            if (add) sfxSlider.onValueChanged.AddListener(HandleSfxChanged);
        }
        if (muteToggle != null)
        {
            muteToggle.onValueChanged.RemoveListener(HandleMuteChanged);
            if (add) muteToggle.onValueChanged.AddListener(HandleMuteChanged);
        }
        if (reducedMotionToggle != null)
        {
            reducedMotionToggle.onValueChanged.RemoveListener(HandleReducedMotionChanged);
            if (add) reducedMotionToggle.onValueChanged.AddListener(HandleReducedMotionChanged);
        }
    }

    public void RefreshFromSystem()
    {
        isSyncing = true;
        float bgm = ChronosAudioFX.Instance != null
            ? ChronosAudioFX.Instance.bgmVolume
            : PlayerPrefs.GetFloat(ChronosAudioFX.PrefBgmVolume, ChronosAudioFX.DefaultBgmVolume);
        float sfx = ChronosAudioFX.Instance != null
            ? ChronosAudioFX.Instance.sfxVolume
            : PlayerPrefs.GetFloat(ChronosAudioFX.PrefSfxVolume, ChronosAudioFX.DefaultSfxVolume);
        bool muted = ChronosAudioFX.Instance != null
            ? ChronosAudioFX.Instance.isMuted
            : PlayerPrefs.GetInt(ChronosAudioFX.PrefAudioMuted, 0) == 1;

        if (bgmSlider != null) bgmSlider.value = bgm;
        if (sfxSlider != null) sfxSlider.value = sfx;
        if (muteToggle != null) muteToggle.isOn = muted;
        if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
        if (muteLabelText != null) muteLabelText.text = muted ? "Bisukan: ON" : "Bisukan: OFF";

        if (reducedMotionToggle != null) reducedMotionToggle.isOn = ChronosGameMode.ReducedMotion;
        if (reducedMotionLabelText != null)
            reducedMotionLabelText.text = ChronosGameMode.ReducedMotion ? "Gerak Minim: ON" : "Gerak Minim: OFF";

        UpdateStatusIcons(muted);
        isSyncing = false;
    }

    public void UpdateStatusIcons(bool muted)
    {
        if (audioStatusIcons == null) return;
        foreach (Image img in audioStatusIcons)
        {
            if (img == null) continue;
            if (muted && spriteAudioMuted != null) img.sprite = spriteAudioMuted;
            else if (!muted && spriteAudioOn != null) img.sprite = spriteAudioOn;
        }
    }

    private void HandleBgmChanged(float value)
    {
        if (isSyncing) return;
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.SetBgmVolume(value);
        else
        {
            PlayerPrefs.SetFloat(ChronosAudioFX.PrefBgmVolume, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
        if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void HandleSfxChanged(float value)
    {
        if (isSyncing) return;
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.SetSfxVolume(value);
        else
        {
            PlayerPrefs.SetFloat(ChronosAudioFX.PrefSfxVolume, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void HandleMuteChanged(bool muted)
    {
        if (isSyncing) return;
        if (ChronosAudioFX.Instance != null)
            ChronosAudioFX.Instance.SetMuted(muted);
        else
        {
            PlayerPrefs.SetInt(ChronosAudioFX.PrefAudioMuted, muted ? 1 : 0);
            PlayerPrefs.Save();
        }
        if (muteLabelText != null) muteLabelText.text = muted ? "Bisukan: ON" : "Bisukan: OFF";
        UpdateStatusIcons(muted);
    }

    private void HandleReducedMotionChanged(bool reduced)
    {
        if (isSyncing) return;
        ChronosGameMode.ReducedMotion = reduced;
        ChronosAudioFX.SaveReducedMotionPref();
        var overlay = UnityEngine.Object.FindAnyObjectByType<StressOverlayFX>(FindObjectsInactive.Include);
        if (overlay != null) overlay.ForceRefreshNow();
        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
        if (reducedMotionLabelText != null)
            reducedMotionLabelText.text = reduced ? "Gerak Minim: ON" : "Gerak Minim: OFF";
    }
}
