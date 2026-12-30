using System.Collections;
using UnityEngine;

public class AreaTransitionController : MonoBehaviour
{
    public enum AreaType { Room, Park }

    [Header("Root Area Dalam Satu Scene")]
    public GameObject roomRoot;
    public GameObject parkRoot;

    [Header("Titik Spawn")]
    public Transform roomSpawnPoint;
    public Transform parkSpawnPoint;
    public Vector3 defaultRoomSpawn = new Vector3(5.6f, -2.35f, 0f);
    public Vector3 defaultParkSpawn = new Vector3(-5.1f, -2.35f, 0f);

    [Header("Batas Aman Gerak per Area")]
    public Vector2 roomMin = new Vector2(-7.35f, -4.35f);
    public Vector2 roomMax = new Vector2(7.35f, -0.45f);
    public Vector2 parkMin = new Vector2(-7.30f, -4.25f);
    public Vector2 parkMax = new Vector2(7.30f, -0.85f);

    [Header("Efek Fade")]
    public CanvasGroup fadeCanvasGroup;
    public float fadeDuration = 0.22f;

    [Header("Referensi Pemain & Sistem")]
    public PlayerMovement playerMovement;
    public PlayerInteract playerInteract;
    public NPCAdiAI npcAdi;

    public AreaType CurrentArea { get; private set; } = AreaType.Room;
    public bool IsTransitioning { get; private set; } = false;

    private Coroutine transitionRoutine;

    private void Awake()
    {
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
            fadeCanvasGroup.interactable = false;
        }
    }

    private void Start()
    {
        if (playerMovement == null) playerMovement = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        if (playerInteract == null) playerInteract = Object.FindAnyObjectByType<PlayerInteract>(FindObjectsInactive.Include);
        if (npcAdi == null) npcAdi = Object.FindAnyObjectByType<NPCAdiAI>(FindObjectsInactive.Include);

        ApplyAreaImmediate(AreaType.Room, false);
    }

    public void GoToPark()
    {
        if (IsTransitioning || CurrentArea == AreaType.Park) return;
        StartTransition(AreaType.Park);
    }

    public void GoToRoom()
    {
        if (IsTransitioning || CurrentArea == AreaType.Room) return;
        StartTransition(AreaType.Room);
    }

    public void ApplyAreaImmediate(AreaType area, bool movePlayer)
    {
        CurrentArea = area;
        if (roomRoot != null) roomRoot.SetActive(area == AreaType.Room);
        if (parkRoot != null) parkRoot.SetActive(area == AreaType.Park);

        if (playerMovement != null)
        {
            if (area == AreaType.Park)
                playerMovement.SetAreaBounds(parkMin.x, parkMax.x, parkMin.y, parkMax.y);
            else
                playerMovement.SetAreaBounds(roomMin.x, roomMax.x, roomMin.y, roomMax.y);
        }

        if (movePlayer && playerMovement != null)
        {
            playerMovement.ExitPose();
            Vector3 targetPos = area == AreaType.Park
                ? (parkSpawnPoint != null ? parkSpawnPoint.position : defaultParkSpawn)
                : (roomSpawnPoint != null ? roomSpawnPoint.position : defaultRoomSpawn);
            playerMovement.transform.position = targetPos;
            var rb = playerMovement.rb != null ? playerMovement.rb : playerMovement.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = targetPos;
        }

        if (playerInteract != null) playerInteract.ClearNearbyTriggers();

        if (ChronosAudioFX.Instance != null)
        {
            var dnc = Object.FindAnyObjectByType<DayNightCycle>(FindObjectsInactive.Include);
            bool raining = dnc != null && dnc.isRainActive;
            ChronosAudioFX.Instance.UpdateAmbience(area == AreaType.Park, raining);
        }
    }

    private void StartTransition(AreaType targetArea)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(CoTransition(targetArea));
    }

    private IEnumerator CoTransition(AreaType targetArea)
    {
        IsTransitioning = true;
        if (playerMovement != null)
        {
            playerMovement.ExitPose();
            playerMovement.SetMovementLocked(true);
        }

        if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayDoor();

        yield return FadeTo(1f, fadeDuration);

        ApplyAreaImmediate(targetArea, true);
        if (targetArea == AreaType.Park && npcAdi != null && npcAdi.gameObject.activeInHierarchy)
        {
            npcAdi.OnPlayerEnteredPark();
        }

        yield return new WaitForSecondsRealtime(0.06f);
        yield return FadeTo(0f, fadeDuration);

        if (playerMovement != null) playerMovement.SetMovementLocked(false);
        IsTransitioning = false;
        transitionRoutine = null;
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (fadeCanvasGroup == null) yield break;
        float start = fadeCanvasGroup.alpha;
        float elapsed = 0f;
        float dur = Mathf.Max(0.05f, duration);
        fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.05f;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            fadeCanvasGroup.alpha = Mathf.Lerp(start, targetAlpha, t);
            yield return null;
        }

        fadeCanvasGroup.alpha = targetAlpha;
        fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.5f;
    }
}
