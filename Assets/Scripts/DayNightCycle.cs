using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

public class DayNightCycle : MonoBehaviour
{
    [Header("Pengaturan Cahaya & Cuaca")]
    public Light2D cahayaGlobal;
    public Gradient transisiWarnaLangit;
    public SpriteRenderer rainOverlayRenderer;
    public SpriteRenderer parkRainOverlayRenderer;
    public bool isRainActive = false;

    [Header("Langit Dinamis Jendela Kamar")]
    public SpriteRenderer roomSkyUpper;
    public SpriteRenderer roomSkyHorizon;
    public SpriteRenderer roomCelestial;
    public SpriteRenderer roomStars;
    public SpriteRenderer roomCloudLeft;
    public SpriteRenderer roomCloudRight;

    [Header("Langit Dinamis Taman")]
    public SpriteRenderer parkSkyUpper;
    public SpriteRenderer parkSkyHorizon;
    public SpriteRenderer parkCelestial;
    public SpriteRenderer parkStars;
    public SpriteRenderer parkCloudLeft;
    public SpriteRenderer parkCloudRight;

    [Header("Pengaturan Waktu (Real-Time + Aktivitas)")]
    [Range(0, 24)] public float waktuSekarang = 7f;
    public float kecepatanWaktu = 0.08f; // jam game per detik (~1 menit game tiap 0.75s)
    public float transitionDuration = 0.45f;

    [Header("UI Jam & 4 Fase Harian")]
    public TMP_Text teksUIJam;
    public TMP_Text teksFaseHarian;
    public Image[] phaseSlotHighlights; // 4 slot: Pagi, Siang, Sore, Malam

    private Coroutine advanceRoutine;
    private DailyTimePhase currentDailyPhase = DailyTimePhase.Pagi;
    private Vector3 roomCloudLeftBase;
    private Vector3 roomCloudRightBase;
    private Vector3 parkCloudLeftBase;
    private Vector3 parkCloudRightBase;
    private bool cloudBasesCached = false;
    private float rainScrollTimer = 0f;

    public DailyTimePhase CurrentDailyPhase => currentDailyPhase;
    public bool IsNightOrLate => waktuSekarang >= 20f || waktuSekarang < 7f;
    public bool IsLateNight => waktuSekarang >= 1f && waktuSekarang < 5f;

    private void Start()
    {
        CacheCloudBases();
        if (rainOverlayRenderer != null) isRainActive = rainOverlayRenderer.gameObject.activeSelf;
        SetRainActive(isRainActive);
        ApplyLightingAndUI();
    }

    private void CacheCloudBases()
    {
        if (cloudBasesCached) return;
        if (roomCloudLeft != null) roomCloudLeftBase = roomCloudLeft.transform.localPosition;
        if (roomCloudRight != null) roomCloudRightBase = roomCloudRight.transform.localPosition;
        if (parkCloudLeft != null) parkCloudLeftBase = parkCloudLeft.transform.localPosition;
        if (parkCloudRight != null) parkCloudRightBase = parkCloudRight.transform.localPosition;
        cloudBasesCached = true;
    }

    private void Update()
    {
        if (advanceRoutine == null && kecepatanWaktu > 0f && Time.timeScale > 0f)
        {
            waktuSekarang = Mathf.Repeat(waktuSekarang + Time.deltaTime * kecepatanWaktu, 24f);
        }
        ApplyLightingAndUI();
    }

    public bool IsAdvancing => advanceRoutine != null;

    public void SetHourImmediate(float hour)
    {
        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
        }
        waktuSekarang = Mathf.Repeat(hour, 24f);
        ApplyLightingAndUI();
    }

    private void OnDisable()
    {
        if (advanceRoutine != null)
        {
            StopCoroutine(advanceRoutine);
            advanceRoutine = null;
        }
    }

    public void AdvanceHoursSmooth(float hours, System.Action onComplete = null)
    {
        if (advanceRoutine != null) StopCoroutine(advanceRoutine);
        advanceRoutine = StartCoroutine(CoAdvanceHours(hours, onComplete));
    }

    private IEnumerator CoAdvanceHours(float hours, System.Action onComplete)
    {
        float start = waktuSekarang;
        float elapsed = 0f;
        float dur = Mathf.Max(0.15f, transitionDuration);

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
            waktuSekarang = Mathf.Repeat(start + hours * t, 24f);
            ApplyLightingAndUI();
            yield return null;
        }

        waktuSekarang = Mathf.Repeat(start + hours, 24f);
        ApplyLightingAndUI();
        advanceRoutine = null;
        onComplete?.Invoke();
    }

    public void SetRainActive(bool active)
    {
        isRainActive = active;
        if (rainOverlayRenderer != null) rainOverlayRenderer.gameObject.SetActive(active);
        if (parkRainOverlayRenderer != null) parkRainOverlayRenderer.gameObject.SetActive(active);
        ApplySkyVisuals();
    }

    public void ApplyLightingAndUI()
    {
        CacheCloudBases();
        DailyTimePhaseInfo info = DailyTimePhaseInfo.FromHour(waktuSekarang);
        currentDailyPhase = info.phase;

        if (cahayaGlobal != null)
        {
            Color targetLight = isRainActive
                ? Color.Lerp(info.lightColor, new Color(0.62f, 0.70f, 0.82f, 1f), 0.45f)
                : info.lightColor;
            float targetIntensity = isRainActive ? Mathf.Max(0.62f, info.intensity - 0.16f) : info.intensity;

            cahayaGlobal.color = Color.Lerp(cahayaGlobal.color, targetLight, Time.unscaledDeltaTime * 6f);
            if (Time.timeScale == 0f || !Application.isPlaying) cahayaGlobal.color = targetLight;
            cahayaGlobal.intensity = targetIntensity;
        }

        ApplySkyVisuals();

        if (teksUIJam != null)
        {
            int jam = Mathf.FloorToInt(waktuSekarang);
            int menit = Mathf.FloorToInt((waktuSekarang - jam) * 60f);
            teksUIJam.text = $"{jam:00}:{menit:00}";
        }

        if (teksFaseHarian != null)
        {
            teksFaseHarian.text = isRainActive ? $"{info.displayName} • HUJAN" : info.displayName;
            teksFaseHarian.color = isRainActive ? new Color(0.56f, 0.78f, 0.96f, 1f) : info.accentColor;
        }

        if (phaseSlotHighlights != null && phaseSlotHighlights.Length >= 4)
        {
            int activeIdx = (int)info.phase - 1;
            for (int i = 0; i < 4; i++)
            {
                if (phaseSlotHighlights[i] == null) continue;
                bool active = (i == activeIdx);
                phaseSlotHighlights[i].color = active
                    ? info.accentColor
                    : new Color(0.24f, 0.28f, 0.36f, 0.72f);
                var lbl = phaseSlotHighlights[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.color = active
                        ? new Color(0.11f, 0.12f, 0.17f, 1f)
                        : new Color(0.88f, 0.91f, 0.96f, 1f);
                }
            }
        }
    }

    private void ApplySkyVisuals()
    {
        float h = Mathf.Repeat(waktuSekarang, 24f);
        ComputeSkyPalette(h, out Color upperCol, out Color horizonCol, out Color celestialCol, out float starAlpha, out Color cloudCol);

        if (isRainActive)
        {
            upperCol = Color.Lerp(upperCol, new Color(0.24f, 0.31f, 0.40f, 1f), 0.68f);
            horizonCol = Color.Lerp(horizonCol, new Color(0.39f, 0.47f, 0.56f, 1f), 0.65f);
            celestialCol.a *= 0.25f;
            starAlpha = 0f;
            cloudCol = Color.Lerp(cloudCol, new Color(0.55f, 0.62f, 0.70f, 0.92f), 0.75f);
        }

        if (roomSkyUpper != null) roomSkyUpper.color = upperCol;
        if (roomSkyHorizon != null) roomSkyHorizon.color = horizonCol;
        if (parkSkyUpper != null) parkSkyUpper.color = upperCol;
        if (parkSkyHorizon != null) parkSkyHorizon.color = horizonCol;

        // Celestial arc: Sun (06..19), Moon (19..06)
        bool isDay = (h >= 6f && h < 19.5f);
        float arcT = isDay
            ? Mathf.InverseLerp(6f, 19.5f, h)
            : Mathf.Repeat(h >= 19.5f ? (h - 19.5f) / 10.5f : (h + 4.5f) / 10.5f, 1f);

        float arcY = Mathf.Sin(arcT * Mathf.PI);

        if (roomCelestial != null)
        {
            roomCelestial.color = celestialCol;
            float x = Mathf.Lerp(-2.05f, 2.05f, arcT);
            float y = Mathf.Lerp(2.85f, 3.82f, arcY);
            roomCelestial.transform.localPosition = new Vector3(x, y, 0f);
        }

        if (parkCelestial != null)
        {
            parkCelestial.color = celestialCol;
            float x = Mathf.Lerp(-6.0f, 6.0f, arcT);
            float y = Mathf.Lerp(3.35f, 4.30f, arcY);
            parkCelestial.transform.localPosition = new Vector3(x, y, 0f);
        }

        float twinkle = Application.isPlaying ? (0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * 2.4f)) : 1f;
        Color stCol = new Color(1f, 0.98f, 0.90f, starAlpha * twinkle);
        if (roomStars != null) roomStars.color = stCol;
        if (parkStars != null) parkStars.color = stCol;

        float drift = Application.isPlaying ? Time.unscaledTime : 0f;
        if (roomCloudLeft != null)
        {
            roomCloudLeft.color = cloudCol;
            roomCloudLeft.transform.localPosition = roomCloudLeftBase + new Vector3(Mathf.Sin(drift * 0.18f) * 0.35f, 0f, 0f);
        }
        if (roomCloudRight != null)
        {
            roomCloudRight.color = cloudCol;
            roomCloudRight.transform.localPosition = roomCloudRightBase + new Vector3(Mathf.Cos(drift * 0.14f) * 0.32f, 0f, 0f);
        }
        if (parkCloudLeft != null)
        {
            parkCloudLeft.color = cloudCol;
            parkCloudLeft.transform.localPosition = parkCloudLeftBase + new Vector3(Mathf.Sin(drift * 0.16f) * 0.9f, 0f, 0f);
        }
        if (parkCloudRight != null)
        {
            parkCloudRight.color = cloudCol;
            parkCloudRight.transform.localPosition = parkCloudRightBase + new Vector3(Mathf.Cos(drift * 0.13f) * 0.85f, 0f, 0f);
        }

        // Subtle animated rain shimmer
        if (isRainActive && Application.isPlaying)
        {
            rainScrollTimer += Time.unscaledDeltaTime;
            float rAlpha = 0.65f + 0.15f * Mathf.Sin(rainScrollTimer * 9f);
            float rOffY = -Mathf.Repeat(rainScrollTimer * 1.4f, 0.35f);
            if (rainOverlayRenderer != null)
            {
                rainOverlayRenderer.color = new Color(0.85f, 0.93f, 1f, rAlpha);
                rainOverlayRenderer.transform.localPosition = new Vector3(0f, rOffY, 0f);
            }
            if (parkRainOverlayRenderer != null)
            {
                parkRainOverlayRenderer.color = new Color(0.85f, 0.93f, 1f, rAlpha);
                parkRainOverlayRenderer.transform.localPosition = new Vector3(0f, rOffY, 0f);
            }
        }
    }

    private static void ComputeSkyPalette(float h, out Color upper, out Color horizon, out Color celestial, out float starAlpha, out Color cloud)
    {
        // Key colors
        Color nightU = new Color(0.09f, 0.14f, 0.25f, 1f);
        Color nightH = new Color(0.20f, 0.30f, 0.45f, 1f);
        Color nightMoon = new Color(0.96f, 0.88f, 0.64f, 1f);
        Color nightCloud = new Color(0.42f, 0.50f, 0.64f, 0.45f);

        Color dawnU = new Color(0.46f, 0.72f, 0.90f, 1f);
        Color dawnH = new Color(0.98f, 0.76f, 0.58f, 1f);
        Color dawnSun = new Color(1.00f, 0.84f, 0.48f, 1f);
        Color dawnCloud = new Color(1.00f, 0.91f, 0.82f, 0.88f);

        Color dayU = new Color(0.32f, 0.66f, 0.90f, 1f);
        Color dayH = new Color(0.69f, 0.88f, 0.97f, 1f);
        Color daySun = new Color(1.00f, 0.95f, 0.62f, 1f);
        Color dayCloud = new Color(1.00f, 0.99f, 0.96f, 0.94f);

        Color duskU = new Color(0.36f, 0.30f, 0.52f, 1f);
        Color duskH = new Color(0.94f, 0.56f, 0.38f, 1f);
        Color duskSun = new Color(1.00f, 0.62f, 0.32f, 1f);
        Color duskCloud = new Color(0.96f, 0.70f, 0.58f, 0.86f);

        if (h >= 5.5f && h < 8f)
        {
            float t = Mathf.InverseLerp(5.5f, 8f, h);
            upper = Color.Lerp(nightU, dawnU, t);
            horizon = Color.Lerp(nightH, dawnH, t);
            celestial = Color.Lerp(nightMoon, dawnSun, t);
            starAlpha = Mathf.Lerp(0.85f, 0f, t);
            cloud = Color.Lerp(nightCloud, dawnCloud, t);
        }
        else if (h >= 8f && h < 11f)
        {
            float t = Mathf.InverseLerp(8f, 11f, h);
            upper = Color.Lerp(dawnU, dayU, t);
            horizon = Color.Lerp(dawnH, dayH, t);
            celestial = Color.Lerp(dawnSun, daySun, t);
            starAlpha = 0f;
            cloud = Color.Lerp(dawnCloud, dayCloud, t);
        }
        else if (h >= 11f && h < 15.5f)
        {
            upper = dayU;
            horizon = dayH;
            celestial = daySun;
            starAlpha = 0f;
            cloud = dayCloud;
        }
        else if (h >= 15.5f && h < 18.5f)
        {
            float t = Mathf.InverseLerp(15.5f, 18.5f, h);
            upper = Color.Lerp(dayU, duskU, t);
            horizon = Color.Lerp(dayH, duskH, t);
            celestial = Color.Lerp(daySun, duskSun, t);
            starAlpha = Mathf.Lerp(0f, 0.25f, t);
            cloud = Color.Lerp(dayCloud, duskCloud, t);
        }
        else if (h >= 18.5f && h < 20.5f)
        {
            float t = Mathf.InverseLerp(18.5f, 20.5f, h);
            upper = Color.Lerp(duskU, nightU, t);
            horizon = Color.Lerp(duskH, nightH, t);
            celestial = Color.Lerp(duskSun, nightMoon, t);
            starAlpha = Mathf.Lerp(0.25f, 0.92f, t);
            cloud = Color.Lerp(duskCloud, nightCloud, t);
        }
        else
        {
            upper = nightU;
            horizon = nightH;
            celestial = nightMoon;
            starAlpha = 0.92f;
            cloud = nightCloud;
        }
    }
}
