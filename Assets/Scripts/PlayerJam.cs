using UnityEngine;

public class PlayerJam : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public DayNightCycle sistemWaktu;
    public PlayerStats playerStats;
    public GameManager gameManager;

    [Header("Penalti Begadang (Terkendali, Bukan Insta-Death)")]
    public int maxLateStressPerDay = 12;
    public int lateStressPerHour = 3;
    public int lateStressAppliedToday = 0;

    [Header("Status Lama (Kompatibilitas)")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    private bool warnedFiveAM = false;

    public void ResetForNewDay()
    {
        lateStressAppliedToday = 0;
        warnedFiveAM = false;
        if (playerStats != null) currentHealth = playerStats.physical;
    }

    public int ApplyLateNightActivityPenalty(float startHour, float durationHours)
    {
        int addedStress = 0;
        int steps = Mathf.CeilToInt(durationHours);
        for (int i = 0; i < steps; i++)
        {
            float sampleHour = Mathf.Repeat(startHour + i + 0.5f, 24f);
            if (sampleHour >= 1f && sampleHour < 5f && lateStressAppliedToday < maxLateStressPerDay)
            {
                int add = Mathf.Min(lateStressPerHour, maxLateStressPerDay - lateStressAppliedToday);
                lateStressAppliedToday += add;
                addedStress += add;
            }
        }

        if (addedStress > 0 && playerStats != null)
        {
            playerStats.ApplyStatDelta(new StatDelta(0, -1, -2, 0, addedStress));
            currentHealth = playerStats.physical;
        }

        if (!warnedFiveAM && sistemWaktu != null && sistemWaktu.waktuSekarang >= 4.5f && sistemWaktu.waktuSekarang < 7f)
        {
            warnedFiveAM = true;
            if (gameManager != null)
            {
                gameManager.ShowToast("Hampir pagi! Sebaiknya tidur agar tidak Burnout.", new Color(0.99f, 0.55f, 0.45f, 1f));
            }
        }

        return addedStress;
    }
}
