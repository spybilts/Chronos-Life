using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ChronosAudioFX : MonoBehaviour
{
    public static ChronosAudioFX Instance { get; private set; }

    public const string PrefBgmVolume = "BGMVolume";
    public const string PrefSfxVolume = "SFXVolume";
    public const string PrefAudioMuted = "AudioMuted";
    public const string PrefReducedMotion = "ReducedMotion";
    public const string PrefOnboardingSeen = "OnboardingSeen";

    public const float DefaultBgmVolume = 0.35f;
    public const float DefaultSfxVolume = 0.70f;

    [Header("Volume Audio (Tersimpan di PlayerPrefs)")]
    [Range(0f, 1f)] public float bgmVolume = DefaultBgmVolume;
    [Range(0f, 1f)] public float sfxVolume = DefaultSfxVolume;
    public bool isMuted = false;

    [Header("Kompatibilitas Field Lama")]
    [Range(0f, 1f)] public float masterVolume = DefaultSfxVolume;

    public event Action OnAudioSettingsChanged;

    private AudioSource sfxSource;
    private AudioSource bgmSource;
    private AudioSource rainSource;
    private AudioSource breezeSource;

    private bool currentInPark = false;
    private bool currentRain = false;
    private float nextChirpTimer = 5f;

    private AudioClip clipClick;
    private AudioClip clipConfirm;
    private AudioClip clipAlarm;
    private AudioClip clipDoor;
    private AudioClip clipCoffee;
    private AudioClip clipSparkle;
    private AudioClip clipStretch;
    private AudioClip clipPageFlip;
    private AudioClip clipWaterPlant;
    private AudioClip clipPhaseShift;
    private AudioClip clipWin;
    private AudioClip clipBurnout;
    private AudioClip[] clipsStepWood;
    private AudioClip[] clipsStepGrass;
    private AudioClip[] clipsStepStone;
    private AudioClip[] clipsKeyTap;
    private AudioClip[] clipsBirdChirp;
    private AudioClip clipRainIndoor;
    private AudioClip clipRainOutdoor;
    private AudioClip clipParkBreeze;

    private const int SampleRate = 22050;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Instance.RefreshAndApplySceneBgm();
            // IMPORTANT: Destroy ONLY this duplicate component, NEVER destroy the host GameObject
            // (in MainScene, ChronosAudioFX shares the [GameManager] GameObject!).
            Destroy(this);
            return;
        }
        Instance = this;
        // Only mark DontDestroyOnLoad if this GameObject is dedicated to ChronosAudioFX
        // (never make MainScene's [GameManager] persistent across scenes!).
        if (GetComponent<GameManager>() == null && GetComponent<AreaTransitionController>() == null)
        {
            DontDestroyOnLoad(gameObject);
        }

        LoadAudioSettings();

        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null || sfxSource.clip != null)
            sfxSource = gameObject.AddComponent<AudioSource>();
        ConfigureOneShotSource(sfxSource);

        rainSource = gameObject.AddComponent<AudioSource>();
        ConfigureLoopSource(rainSource);

        breezeSource = gameObject.AddComponent<AudioSource>();
        ConfigureLoopSource(breezeSource);

        BuildProceduralAudio();
        RefreshAndApplySceneBgm();
        ApplyAmbienceTargets();
    }

    private static void ConfigureOneShotSource(AudioSource src)
    {
        src.playOnAwake = false;
        src.loop = false;
        src.ignoreListenerPause = true;
        src.spatialBlend = 0f;
    }

    private static void ConfigureLoopSource(AudioSource src)
    {
        src.playOnAwake = false;
        src.loop = true;
        src.ignoreListenerPause = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshAndApplySceneBgm();
        if (scene.name == "MainMenu")
        {
            UpdateAmbience(false, false);
        }
    }

    private void Update()
    {
        if (isMuted || sfxVolume <= 0.01f) return;

        // Subtle rare park bird chirps when outdoors and dry
        if (currentInPark && !currentRain && Time.timeScale > 0f && clipsBirdChirp != null && clipsBirdChirp.Length > 0)
        {
            nextChirpTimer -= Time.deltaTime;
            if (nextChirpTimer <= 0f)
            {
                nextChirpTimer = UnityEngine.Random.Range(4.8f, 11.5f);
                var chirp = clipsBirdChirp[UnityEngine.Random.Range(0, clipsBirdChirp.Length)];
                Play(chirp, 0.14f, UnityEngine.Random.Range(0.92f, 1.08f));
            }
        }
    }

    public static void LoadReducedMotionPref()
    {
        if (PlayerPrefs.HasKey(PrefReducedMotion))
            ChronosGameMode.ReducedMotion = PlayerPrefs.GetInt(PrefReducedMotion, 0) == 1;
    }

    public static void SaveReducedMotionPref()
    {
        PlayerPrefs.SetInt(PrefReducedMotion, ChronosGameMode.ReducedMotion ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void LoadAudioSettings()
    {
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolume, DefaultBgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, DefaultSfxVolume));
        isMuted = PlayerPrefs.GetInt(PrefAudioMuted, 0) == 1;
        masterVolume = sfxVolume;
        LoadReducedMotionPref();
    }

    public void SaveAudioSettings()
    {
        PlayerPrefs.SetFloat(PrefBgmVolume, bgmVolume);
        PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
        PlayerPrefs.SetInt(PrefAudioMuted, isMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetBgmVolume(float value)
    {
        bgmVolume = Mathf.Clamp01(value);
        ApplyBgmVolume();
        SaveAudioSettings();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        masterVolume = sfxVolume;
        ApplyAmbienceTargets();
        SaveAudioSettings();
        OnAudioSettingsChanged?.Invoke();
    }

    public void SetMuted(bool muted)
    {
        isMuted = muted;
        ApplyBgmVolume();
        ApplyAmbienceTargets();
        SaveAudioSettings();
        OnAudioSettingsChanged?.Invoke();
    }

    public void ToggleMute() => SetMuted(!isMuted);

    public void UpdateAmbience(bool inPark, bool isRain)
    {
        currentInPark = inPark;
        currentRain = isRain;
        ApplyAmbienceTargets();
    }

    private void ApplyAmbienceTargets()
    {
        if (rainSource != null)
        {
            AudioClip desiredRain = currentInPark ? clipRainOutdoor : clipRainIndoor;
            if (rainSource.clip != desiredRain)
            {
                rainSource.clip = desiredRain;
                if (desiredRain != null && currentRain) rainSource.Play();
            }

            float targetRain = (isMuted || !currentRain) ? 0f : sfxVolume * (currentInPark ? 0.34f : 0.22f);
            rainSource.volume = targetRain;
            rainSource.mute = isMuted;
            if (currentRain && targetRain > 0.001f && !rainSource.isPlaying && rainSource.clip != null)
                rainSource.Play();
            else if (!currentRain && rainSource.isPlaying)
                rainSource.Stop();
        }

        if (breezeSource != null)
        {
            if (breezeSource.clip != clipParkBreeze)
                breezeSource.clip = clipParkBreeze;

            float targetBreeze = (isMuted || !currentInPark) ? 0f : sfxVolume * (currentRain ? 0.12f : 0.18f);
            breezeSource.volume = targetBreeze;
            breezeSource.mute = isMuted;
            if (currentInPark && targetBreeze > 0.001f && !breezeSource.isPlaying && breezeSource.clip != null)
                breezeSource.Play();
            else if (!currentInPark && breezeSource.isPlaying)
                breezeSource.Stop();
        }
    }

    public void RegisterBgmSource(AudioSource source)
    {
        if (source == null || source == sfxSource || source == rainSource || source == breezeSource) return;
        bgmSource = source;
        bgmSource.loop = true;
        bgmSource.ignoreListenerPause = true;
        ApplyBgmVolume();
        if (bgmSource.clip != null && !bgmSource.isPlaying)
            bgmSource.Play();
    }

    public void RefreshAndApplySceneBgm()
    {
        if (bgmSource == null)
        {
            AudioSource[] all = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (AudioSource src in all)
            {
                if (src == null || src == sfxSource || src == rainSource || src == breezeSource) continue;
                if (src.clip != null)
                {
                    RegisterBgmSource(src);
                    break;
                }
            }
        }
        else
        {
            bgmSource.loop = true;
            bgmSource.ignoreListenerPause = true;
            ApplyBgmVolume();
        }
    }

    private void ApplyBgmVolume()
    {
        if (bgmSource != null)
        {
            bgmSource.mute = isMuted;
            bgmSource.volume = isMuted ? 0f : bgmVolume;
        }
        AudioListener.pause = false;
    }

    private void BuildProceduralAudio()
    {
        // UI & musical stings (warm soft envelopes)
        clipClick = CreateWoodTap("ui_click", 520f, 0.042f, 0.24f);
        clipConfirm = CreateToneSequence("ui_confirm", new float[] { 440f, 554.37f }, 0.075f, 0.22f, false);
        clipAlarm = CreateSoftAlarm("sfx_alarm");
        clipStretch = CreateToneSequence("sfx_stretch", new float[] { 330f, 392f, 493.88f }, 0.095f, 0.16f, false);
        clipSparkle = CreateToneSequence("sfx_sparkle", new float[] { 659.25f, 880f, 1174.66f }, 0.07f, 0.14f, false);
        clipPhaseShift = CreateToneSequence("sfx_phase", new float[] { 293.66f, 369.99f, 440f, 587.33f }, 0.14f, 0.20f, false);
        clipWin = CreateToneSequence("sfx_win", new float[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.15f, 0.25f, false);
        clipBurnout = CreateToneSequence("sfx_burnout", new float[] { 261.63f, 233.08f, 196f, 146.83f }, 0.19f, 0.22f, false);

        // Foley SFX (layered filtered noise + resonance)
        clipDoor = CreateDoorWood("sfx_door_wood");
        clipCoffee = CreateCoffeePour("sfx_coffee_pour");
        clipPageFlip = CreatePageFlip("sfx_page_flip");
        clipWaterPlant = CreateWaterPlant("sfx_water_plant");

        clipsStepWood = new AudioClip[]
        {
            CreateFootstepWood("step_wood_0", 140f, 1001),
            CreateFootstepWood("step_wood_1", 158f, 1002),
            CreateFootstepWood("step_wood_2", 128f, 1003)
        };
        clipsStepGrass = new AudioClip[]
        {
            CreateFootstepGrass("step_grass_0", 2001),
            CreateFootstepGrass("step_grass_1", 2002),
            CreateFootstepGrass("step_grass_2", 2003)
        };
        clipsStepStone = new AudioClip[]
        {
            CreateFootstepStone("step_stone_0", 3001),
            CreateFootstepStone("step_stone_1", 3002)
        };
        clipsKeyTap = new AudioClip[]
        {
            CreateKeyTap("key_tap_0", 4001),
            CreateKeyTap("key_tap_1", 4002),
            CreateKeyTap("key_tap_2", 4003)
        };
        clipsBirdChirp = new AudioClip[]
        {
            CreateBirdChirp("bird_0", 2450f, 2980f),
            CreateBirdChirp("bird_1", 2720f, 3250f)
        };

        // Long crossfaded ambience loops (4 seconds)
        clipRainIndoor = CreateRainLoop("amb_rain_indoor", 4.0f, 0.055f, 0.22f, 5001);
        clipRainOutdoor = CreateRainLoop("amb_rain_outdoor", 4.0f, 0.16f, 0.34f, 5002);
        clipParkBreeze = CreateBreezeLoop("amb_park_breeze", 4.5f, 5003);
    }

    private static AudioClip CreateWoodTap(string name, float freq, float dur, float amp)
    {
        int n = Mathf.RoundToInt(SampleRate * dur);
        float[] d = new float[n];
        var rng = new System.Random(101);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.04f) * Mathf.Pow(1f - norm, 3.0f);
            float body = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.22f;
            d[i] = (body + lp * 0.35f) * env * amp;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateFootstepWood(string name, float baseFreq, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.095f);
        float[] d = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.05f) * Mathf.Pow(1f - norm, 2.8f);
            float thud = Mathf.Sin(2f * Mathf.PI * (baseFreq - 35f * norm) * t) * 0.78f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.16f;
            d[i] = (thud + lp * 0.45f) * env * 0.32f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateFootstepGrass(string name, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.13f);
        float[] d = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f, hpPrev = 0f;
        for (int i = 0; i < n; i++)
        {
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.15f) * Mathf.Pow(1f - norm, 2.1f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.28f;
            float band = lp - hpPrev;
            hpPrev += (lp - hpPrev) * 0.05f;
            d[i] = band * env * 0.48f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateFootstepStone(string name, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.08f);
        float[] d = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.03f) * Mathf.Pow(1f - norm, 3.6f);
            float click = Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.45f;
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.42f;
            d[i] = (click + lp * 0.65f) * env * 0.28f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateKeyTap(string name, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.045f);
        float[] d = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.06f) * Mathf.Pow(1f - norm, 4.0f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.48f;
            d[i] = lp * env * 0.30f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateDoorWood(string name)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.42f);
        float[] d = new float[n];
        var rng = new System.Random(7001);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.10f;

            // Low creak 0.0..0.24s
            float creak = 0f;
            if (t < 0.24f)
            {
                float cn = t / 0.24f;
                float cEnv = Mathf.Sin(cn * Mathf.PI) * 0.45f;
                creak = (Mathf.Sin(2f * Mathf.PI * (145f + 22f * Mathf.Sin(cn * 12f)) * t) + lp * 0.8f) * cEnv * 0.24f;
            }
            // Muted wooden thud latch 0.24..0.42s
            float thud = 0f;
            if (t >= 0.24f)
            {
                float tn = (t - 0.24f) / 0.18f;
                float tEnv = Mathf.Clamp01(tn / 0.06f) * Mathf.Pow(1f - tn, 3.2f);
                thud = (Mathf.Sin(2f * Mathf.PI * (115f - 40f * tn) * t) + lp * 0.6f) * tEnv * 0.42f;
            }
            d[i] = creak + thud;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateCoffeePour(string name)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.65f);
        float[] d = new float[n];
        var rng = new System.Random(7002);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.08f) * Mathf.Pow(1f - norm, 1.3f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.34f;
            lp2 += (lp - lp2) * 0.18f;
            float stream = (lp - lp2 * 0.65f) * env * 0.34f;
            // Subtle ceramic drip at end
            float drip = 0f;
            if (t > 0.48f && t < 0.56f)
            {
                float dn = (t - 0.48f) / 0.08f;
                drip = Mathf.Sin(2f * Mathf.PI * (760f + 220f * dn) * t) * Mathf.Sin(dn * Mathf.PI) * 0.09f;
            }
            d[i] = stream + drip;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreatePageFlip(string name)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.28f);
        float[] d = new float[n];
        var rng = new System.Random(7003);
        float lp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float norm = i / (float)n;
            float env = Mathf.Sin(Mathf.Pow(norm, 0.75f) * Mathf.PI);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.42f;
            float band = lp - prev;
            prev += (lp - prev) * 0.14f;
            d[i] = band * env * 0.42f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateWaterPlant(string name)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.55f);
        float[] d = new float[n];
        var rng = new System.Random(7004);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float norm = i / (float)n;
            float env = Mathf.Clamp01(norm / 0.08f) * Mathf.Pow(1f - norm, 1.5f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.30f;
            float patter = (rng.NextDouble() < 0.008 ? 1.8f : 1.0f);
            d[i] = lp * env * patter * 0.22f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateSoftAlarm(string name)
    {
        float[] notes = new float[] { 587.33f, 0f, 659.25f, 0f, 880f };
        int noteLen = Mathf.RoundToInt(SampleRate * 0.14f);
        float[] d = new float[noteLen * notes.Length];
        for (int k = 0; k < notes.Length; k++)
        {
            float f = notes[k];
            if (f <= 0f) continue;
            for (int i = 0; i < noteLen; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)noteLen;
                float env = Mathf.Clamp01(norm / 0.18f) * Mathf.Pow(1f - norm, 1.6f);
                float ramp = Mathf.Lerp(0.55f, 1.0f, k / (float)notes.Length);
                d[k * noteLen + i] = (Mathf.Sin(2f * Mathf.PI * f * t) + 0.14f * Mathf.Sin(4f * Mathf.PI * f * t)) * env * ramp * 0.20f;
            }
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateBirdChirp(string name, float fStart, float fEnd)
    {
        int n = Mathf.RoundToInt(SampleRate * 0.16f);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float norm = i / (float)n;
            float freq = Mathf.Lerp(fStart, fEnd, Mathf.Sin(norm * Mathf.PI));
            float env = Mathf.Sin(norm * Mathf.PI);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.16f;
        }
        return MakeClip(name, d);
    }

    private static AudioClip CreateRainLoop(string name, float seconds, float lpAlpha, float amp, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * seconds);
        float[] rawBuf = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f, lpSlow = 0f;
        for (int i = 0; i < n; i++)
        {
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * lpAlpha;
            lpSlow += (lp - lpSlow) * 0.04f;
            float drop = rng.NextDouble() < 0.0022 ? (float)(rng.NextDouble() * 0.55) : 0f;
            rawBuf[i] = (lp - lpSlow * 0.25f + drop * lpAlpha * 2f) * amp;
        }
        ApplyCrossfadeLoop(rawBuf, Mathf.RoundToInt(SampleRate * 0.35f));
        return MakeClip(name, rawBuf);
    }

    private static AudioClip CreateBreezeLoop(string name, float seconds, int seed)
    {
        int n = Mathf.RoundToInt(SampleRate * seconds);
        float[] buf = new float[n];
        var rng = new System.Random(seed);
        float lp = 0f, slow = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float swell = 0.58f + 0.42f * Mathf.Sin(2f * Mathf.PI * (t / seconds));
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (raw - lp) * 0.06f;
            slow += (lp - slow) * 0.015f;
            buf[i] = (lp - slow * 0.5f) * swell * 0.38f;
        }
        ApplyCrossfadeLoop(buf, Mathf.RoundToInt(SampleRate * 0.45f));
        return MakeClip(name, buf);
    }

    private static void ApplyCrossfadeLoop(float[] buf, int fadeLen)
    {
        int n = buf.Length;
        fadeLen = Mathf.Min(fadeLen, n / 4);
        for (int i = 0; i < fadeLen; i++)
        {
            float t = i / (float)fadeLen;
            buf[n - fadeLen + i] = buf[n - fadeLen + i] * (1f - t) + buf[i] * t;
        }
    }

    private static AudioClip CreateToneSequence(string name, float[] freqs, float noteDur, float amp, bool softPulse)
    {
        int noteSamples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * noteDur));
        float[] data = new float[noteSamples * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            if (freq <= 0f) continue;
            int offset = n * noteSamples;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)noteSamples;
                float env = Mathf.Clamp01(norm / 0.10f) * Mathf.Pow(1f - norm, softPulse ? 2.2f : 1.5f);
                data[offset + i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.15f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * amp;
            }
        }
        return MakeClip(name, data);
    }

    private static AudioClip MakeClip(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Play(AudioClip clip, float scale = 1f, float pitch = 1f)
    {
        if (isMuted || sfxSource == null || clip == null) return;
        float vol = Mathf.Clamp01(sfxVolume * scale);
        if (vol <= 0.001f) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, vol);
    }

    public void PlayClick() => Play(clipClick, 0.7f, UnityEngine.Random.Range(0.95f, 1.05f));
    public void PlayConfirm() => Play(clipConfirm, 0.85f);
    public void PlayAlarm() => Play(clipAlarm, 0.72f);
    public void PlayDoor() => Play(clipDoor, 0.82f, UnityEngine.Random.Range(0.96f, 1.04f));
    public void PlayCoffee() => Play(clipCoffee, 0.76f);
    public void PlayPageFlip() => Play(clipPageFlip, 0.70f, UnityEngine.Random.Range(0.94f, 1.08f));
    public void PlayWaterPlant() => Play(clipWaterPlant, 0.72f);
    public void PlaySparkle() => Play(clipSparkle, 0.65f);
    public void PlayStretch() => Play(clipStretch, 0.72f);
    public void PlayTypeTick()
    {
        if (clipsKeyTap == null || clipsKeyTap.Length == 0) return;
        var c = clipsKeyTap[UnityEngine.Random.Range(0, clipsKeyTap.Length)];
        Play(c, 0.56f, UnityEngine.Random.Range(0.88f, 1.15f));
    }
    public void PlayFootstep(bool inPark, bool onStone = false)
    {
        AudioClip[] pool = inPark ? (onStone ? clipsStepStone : clipsStepGrass) : clipsStepWood;
        if (pool == null || pool.Length == 0) return;
        var c = pool[UnityEngine.Random.Range(0, pool.Length)];
        Play(c, inPark ? 0.50f : 0.62f, UnityEngine.Random.Range(0.88f, 1.12f));
    }
    public void PlayPhaseShift() => Play(clipPhaseShift, 0.90f);
    public void PlayWin() => Play(clipWin, 0.95f);
    public void PlayBurnout() => Play(clipBurnout, 0.90f);
    public void PlayRainToggle() => Play(clipClick, 0.55f);
}
