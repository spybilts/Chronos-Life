using UnityEngine;
using UnityEngine.UI;

public class StressOverlayFX : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public PlayerStats playerStats;
    public Image fogOverlayImage;
    public Image edgeDesatTintImage;
    public Camera targetCamera;

    [Header("Pengaturan Efek (Panel 2)")]
    public float lerpSpeed = 4f;
    public float maxSwayUnits = 0.03f;
    public float swayFrequency = 5.5f;

    private Vector3 baseCamPos;
    private bool camCached = false;
    private float currentAlpha = 0f;

    private void Start()
    {
        if (playerStats == null) playerStats = Object.FindAnyObjectByType<PlayerStats>(FindObjectsInactive.Include);
        if (targetCamera == null) targetCamera = Camera.main;
        CacheCameraPosition();
        ApplyOverlay(true);
    }

    private void CacheCameraPosition()
    {
        if (targetCamera != null && !camCached)
        {
            baseCamPos = targetCamera.transform.position;
            camCached = true;
        }
    }

    private void LateUpdate()
    {
        ApplyOverlay(false);
    }

    public void ForceRefreshNow()
    {
        ApplyOverlay(true);
    }

    private void ApplyOverlay(bool instant)
    {
        if (playerStats == null) return;

        int stress = playerStats.stress;
        float targetAlpha = 0f;
        float tintAlpha = 0f;

        if (stress <= 34)
        {
            targetAlpha = 0f;
            tintAlpha = 0f;
        }
        else if (stress <= 59)
        {
            float t = (stress - 34f) / 25f;
            targetAlpha = Mathf.Lerp(0.08f, 0.22f, t);
            tintAlpha = Mathf.Lerp(0.01f, 0.04f, t);
        }
        else if (stress <= 79)
        {
            float t = (stress - 59f) / 20f;
            targetAlpha = Mathf.Lerp(0.26f, 0.40f, t);
            tintAlpha = Mathf.Lerp(0.05f, 0.10f, t);
        }
        else
        {
            float t = (stress - 79f) / 21f;
            float pulse = Mathf.Sin(Time.unscaledTime * 2.2f) * 0.04f;
            targetAlpha = Mathf.Clamp(Mathf.Lerp(0.44f, 0.58f, t) + pulse, 0.38f, 0.62f);
            tintAlpha = Mathf.Lerp(0.11f, 0.17f, t);
        }

        currentAlpha = instant ? targetAlpha : Mathf.Lerp(currentAlpha, targetAlpha, Time.unscaledDeltaTime * lerpSpeed);

        if (fogOverlayImage != null)
        {
            Color c = new Color(0.90f, 0.92f, 0.96f, currentAlpha);
            if (stress >= 80) c = Color.Lerp(c, new Color(0.86f, 0.82f, 0.86f, currentAlpha), 0.25f);
            fogOverlayImage.color = c;
            fogOverlayImage.raycastTarget = false;
        }

        if (edgeDesatTintImage != null)
        {
            edgeDesatTintImage.color = new Color(0.55f, 0.58f, 0.66f, tintAlpha);
            edgeDesatTintImage.raycastTarget = false;
        }

        if (targetCamera != null && camCached)
        {
            bool allowSway = stress >= 60 && Time.timeScale > 0f && !ChronosGameMode.ReducedMotion;
            if (allowSway)
            {
                float strength = Mathf.InverseLerp(60f, 100f, stress) * maxSwayUnits;
                float ox = Mathf.Sin(Time.unscaledTime * swayFrequency) * strength;
                float oy = Mathf.Cos(Time.unscaledTime * (swayFrequency * 0.83f)) * strength * 0.65f;
                targetCamera.transform.position = new Vector3(baseCamPos.x + ox, baseCamPos.y + oy, baseCamPos.z);
            }
            else
            {
                targetCamera.transform.position = baseCamPos;
            }
        }
    }
}
