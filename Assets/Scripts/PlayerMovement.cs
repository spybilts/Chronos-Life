using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public enum PoseState
    {
        Normal,
        Sleeping,
        PowerNapping,
        Sitting,
        Researching,
        Stretching,
        Reading,
        BenchSitting,
        BrewingCoffee,
        WateringPlant,
        GazingWindow,
        ChattingAdi
    }

    [Header("Pergerakan")]
    public float moveSpeed = 5f;
    public Rigidbody2D rb;
    private Vector2 movement;
    private Vector2 dpadInput;

    [Header("Batas Area Aman (Fallback selain Collider)")]
    public bool useBoundsClamp = true;
    public float boundMinX = -7.35f;
    public float boundMaxX = 7.35f;
    public float boundMinY = -4.15f;
    public float boundMaxY = -0.35f;

    [Header("Aset Gambar Hadap Aethel")]
    public Sprite gambarAtas;
    public Sprite gambarBawah;
    public Sprite gambarKiri;
    public Sprite gambarKanan;

    [Header("Aset Pose Khusus (Krita)")]
    public Sprite gambarTidur;
    public Sprite gambarTidurMalam;
    public Sprite gambarPowerNap;
    public Sprite gambarDuduk;
    public Sprite gambarDudukKetik;
    public Sprite gambarDudukSlump;
    public Sprite gambarRiset;
    public Sprite gambarStretch;
    public Sprite gambarStretchRileks;
    public Sprite gambarDudukTaman;
    public Sprite gambarSeduhKopi;
    public Sprite gambarSiramTanaman;
    public Sprite gambarTatapKota;
    public Sprite gambarNgobrolAdi;

    [Header("Frame Animasi Membaca Buku (Krita)")]
    public Sprite gambarBacaTutup;
    public Sprite gambarBacaBukaSetengah;
    public Sprite gambarBacaTerbuka;
    public Sprite gambarBacaBalikHalaman;

    [Header("Animasi Jalan & Pose")]
    public float walkAnimSpeed = 12f;
    public float walkTiltDegrees = 6.5f;
    public float walkStretchAmount = 0.06f;
    public float sleepBreathSpeed = 1.8f;
    public float sitTypeSpeed = 7.5f;
    public float readBreathSpeed = 1.6f;

    [Header("Status Pose Saat Ini")]
    public PoseState currentState = PoseState.Normal;

    private SpriteRenderer spriteRenderer;
    private Transform groundShadow;
    private Collider2D playerCollider;
    private Vector3 baseScale;
    private Vector3 savedExitPos;
    private Vector2 prevFixedPos;
    private float actualSpeed = 0f;
    private int defaultSortingOrder = 10;
    private float animTimer = 0f;
    private float lastStepCycle = 0f;
    private float moveInputGrace = 0f;
    private AreaTransitionController cachedArea;
    private bool lockMovement = false;
    private bool currentSitSlump = false;
    private Coroutine poseRoutine;
    private Coroutine propBounceRoutine;
    private ParticleSystem fxParticles;

    public bool IsNormal => currentState == PoseState.Normal;
    public bool IsSleeping => currentState == PoseState.Sleeping;
    public bool IsPowerNapping => currentState == PoseState.PowerNapping;
    public bool IsSitting => currentState == PoseState.Sitting;
    public bool IsResearching => currentState == PoseState.Researching;
    public bool IsStretching => currentState == PoseState.Stretching;
    public bool IsReading => currentState == PoseState.Reading;
    public bool IsBenchSitting => currentState == PoseState.BenchSitting;
    public bool IsBrewingCoffee => currentState == PoseState.BrewingCoffee;
    public bool IsWateringPlant => currentState == PoseState.WateringPlant;
    public bool IsGazingWindow => currentState == PoseState.GazingWindow;
    public bool IsChattingAdi => currentState == PoseState.ChattingAdi;
    public float ActualSpeed => actualSpeed;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        groundShadow = transform.Find("GroundShadow");
        baseScale = transform.localScale;
        if (spriteRenderer != null) defaultSortingOrder = spriteRenderer.sortingOrder;
        if (rb != null) prevFixedPos = rb.position;
        EnsureParticleFX();
    }

    void Start()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null) prevFixedPos = rb.position;
    }

    public void SetAreaBounds(float minX, float maxX, float minY, float maxY)
    {
        useBoundsClamp = true;
        boundMinX = minX;
        boundMaxX = maxX;
        boundMinY = minY;
        boundMaxY = maxY;
    }

    public void SetDpadInput(Vector2 dir)
    {
        dpadInput = Vector2.ClampMagnitude(dir, 1f);
    }

    public void SetMovementLocked(bool locked)
    {
        lockMovement = locked;
        if (locked && rb != null) rb.linearVelocity = Vector2.zero;
        if (locked) actualSpeed = 0f;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || lockMovement) return;

        Vector2 kb = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        movement = (kb.sqrMagnitude > 0.01f ? kb : dpadInput).normalized;

        bool hasInput = movement.sqrMagnitude > 0.01f;

        if (currentState != PoseState.Normal)
        {
            if (moveInputGrace > 0f)
            {
                moveInputGrace -= Time.deltaTime;
            }
            else if (hasInput)
            {
                ExitPose();
                return;
            }

            UpdatePoseIdleAnimation();
            return;
        }

        if (spriteRenderer != null && hasInput)
        {
            if (Mathf.Abs(movement.x) >= Mathf.Abs(movement.y))
            {
                if (movement.x < 0 && gambarKiri != null) spriteRenderer.sprite = gambarKiri;
                else if (movement.x > 0 && gambarKanan != null) spriteRenderer.sprite = gambarKanan;
            }
            else
            {
                if (movement.y > 0 && gambarAtas != null) spriteRenderer.sprite = gambarAtas;
                else if (movement.y < 0 && gambarBawah != null) spriteRenderer.sprite = gambarBawah;
            }
        }

        // Anti-moonwalk: animasi jalan hanya menyala jika posisi benar-benar berpindah
        bool actuallyWalking = hasInput && actualSpeed > 0.25f;
        UpdateWalkAnimation(actuallyWalking);
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        Vector2 currentPos = rb.position;
        actualSpeed = ((currentPos - prevFixedPos) / Time.fixedDeltaTime).magnitude;
        prevFixedPos = currentPos;

        if (currentState != PoseState.Normal || lockMovement)
        {
            rb.linearVelocity = Vector2.zero;
            actualSpeed = 0f;
            return;
        }

        Vector2 nextPos = currentPos + movement * moveSpeed * Time.fixedDeltaTime;
        if (useBoundsClamp)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, boundMinX, boundMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, boundMinY, boundMaxY);
        }

        rb.MovePosition(nextPos);
    }

    private void UpdateWalkAnimation(bool isWalking)
    {
        if (isWalking)
        {
            animTimer += Time.deltaTime * walkAnimSpeed;
            float sway = Mathf.Sin(animTimer);
            float hop = Mathf.Abs(Mathf.Sin(animTimer));
            transform.localRotation = Quaternion.Euler(0f, 0f, sway * walkTiltDegrees);
            transform.localScale = new Vector3(
                baseScale.x * (1f - hop * walkStretchAmount * 0.6f),
                baseScale.y * (1f + hop * walkStretchAmount),
                baseScale.z);

            // Sync footstep foley to stride cycle (wood in Room, grass/stone in Park)
            float stepCycle = Mathf.Floor(animTimer / Mathf.PI);
            if (stepCycle != lastStepCycle)
            {
                lastStepCycle = stepCycle;
                if (ChronosAudioFX.Instance != null)
                {
                    if (cachedArea == null) cachedArea = Object.FindAnyObjectByType<AreaTransitionController>(FindObjectsInactive.Include);
                    bool inPark = cachedArea != null && cachedArea.CurrentArea == AreaTransitionController.AreaType.Park;
                    bool onStone = inPark && transform.position.y > -2.55f && transform.position.y < -1.85f;
                    ChronosAudioFX.Instance.PlayFootstep(inPark, onStone);
                }
            }
        }
        else
        {
            lastStepCycle = Mathf.Floor(animTimer / Mathf.PI);
            animTimer += Time.deltaTime * 2.2f;
            float breath = Mathf.Sin(animTimer) * 0.015f;
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 14f);
            Vector3 targetScale = new Vector3(baseScale.x, baseScale.y * (1f + breath), baseScale.z);
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 12f);
        }
    }

    private void UpdatePoseIdleAnimation()
    {
        switch (currentState)
        {
            case PoseState.Sleeping:
                animTimer += Time.deltaTime * sleepBreathSpeed;
                {
                    float breath = Mathf.Sin(animTimer) * 0.025f;
                    transform.localRotation = Quaternion.identity;
                    transform.localScale = new Vector3(baseScale.x * (1f + breath * 0.4f), baseScale.y * (1f + breath), baseScale.z);
                }
                break;

            case PoseState.PowerNapping:
                animTimer += Time.deltaTime * (sleepBreathSpeed * 1.45f);
                {
                    float breath = Mathf.Sin(animTimer) * 0.03f;
                    float nod = Mathf.Sin(animTimer * 0.6f) * 1.8f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, nod);
                    transform.localScale = new Vector3(baseScale.x * (1f + breath * 0.35f), baseScale.y * (1f + breath), baseScale.z);
                }
                break;

            case PoseState.Sitting:
                if (currentSitSlump)
                {
                    animTimer += Time.deltaTime * 2.4f;
                    float weary = Mathf.Sin(animTimer) * 0.02f;
                    float sway = Mathf.Sin(animTimer * 0.7f) * 2.6f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, sway);
                    transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f - Mathf.Abs(weary)), baseScale.z);
                }
                else
                {
                    animTimer += Time.deltaTime * sitTypeSpeed;
                    float typeBounce = Mathf.Abs(Mathf.Sin(animTimer)) * 0.022f;
                    float headTilt = Mathf.Sin(animTimer * 0.5f) * 1.8f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, headTilt);
                    transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f - typeBounce), baseScale.z);
                }
                break;

            case PoseState.Researching:
                animTimer += Time.deltaTime * 2.8f;
                {
                    float lean = Mathf.Sin(animTimer * 0.8f) * 2.2f;
                    float pulse = Mathf.Sin(animTimer) * 0.022f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, lean);
                    transform.localScale = new Vector3(baseScale.x * (1f + pulse * 0.3f), baseScale.y * (1f + pulse), baseScale.z);
                }
                break;

            case PoseState.Stretching:
                animTimer += Time.deltaTime * 3.8f;
                {
                    float stretch = Mathf.Sin(animTimer) * 0.045f;
                    transform.localRotation = Quaternion.identity;
                    transform.localScale = new Vector3(baseScale.x * (1f - stretch * 0.35f), baseScale.y * (1f + stretch), baseScale.z);
                }
                break;

            case PoseState.Reading:
                animTimer += Time.deltaTime * readBreathSpeed;
                {
                    float breath = Mathf.Sin(animTimer) * 0.018f;
                    float nod = Mathf.Sin(animTimer * 0.6f) * 1.1f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, nod);
                    transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + breath), baseScale.z);
                }
                break;

            case PoseState.BenchSitting:
                animTimer += Time.deltaTime * 1.4f;
                {
                    float breath = Mathf.Sin(animTimer) * 0.02f;
                    float breeze = Mathf.Sin(animTimer * 0.55f) * 1.3f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, breeze);
                    transform.localScale = new Vector3(baseScale.x * (1f - breath * 0.2f), baseScale.y * (1f + breath), baseScale.z);
                }
                break;

            case PoseState.BrewingCoffee:
                animTimer += Time.deltaTime * 3.6f;
                {
                    float pourTilt = Mathf.Sin(animTimer) * 3.0f;
                    float bob = Mathf.Sin(animTimer * 1.5f) * 0.018f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, pourTilt);
                    transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + bob), baseScale.z);
                }
                break;

            case PoseState.WateringPlant:
                animTimer += Time.deltaTime * 3.2f;
                {
                    float dip = Mathf.Sin(animTimer) * 3.2f;
                    float bob = Mathf.Abs(Mathf.Sin(animTimer)) * 0.025f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, dip);
                    transform.localScale = new Vector3(baseScale.x * (1f + bob * 0.4f), baseScale.y * (1f - bob), baseScale.z);
                }
                break;

            case PoseState.GazingWindow:
                animTimer += Time.deltaTime * 1.25f;
                {
                    float gaze = Mathf.Sin(animTimer * 0.65f) * 1.5f;
                    float breath = Mathf.Sin(animTimer) * 0.016f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, gaze);
                    transform.localScale = new Vector3(baseScale.x, baseScale.y * (1f + breath), baseScale.z);
                }
                break;

            case PoseState.ChattingAdi:
                animTimer += Time.deltaTime * 5.2f;
                {
                    float wave = Mathf.Sin(animTimer) * 3.2f;
                    float hop = Mathf.Abs(Mathf.Sin(animTimer)) * 0.032f;
                    transform.localRotation = Quaternion.Euler(0f, 0f, wave);
                    transform.localScale = new Vector3(baseScale.x * (1f - hop * 0.35f), baseScale.y * (1f + hop), baseScale.z);
                }
                break;
        }
    }

    public void EnterSleep(Vector3 bedAnchorPos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sleepSp = gambarTidurMalam != null ? gambarTidurMalam : gambarTidur;
        EnterPoseCommon(PoseState.Sleeping, bedAnchorPos, exitPos, sleepSp, 5, false);
        PlayAmbientParticles(new Color(0.95f, 0.80f, 0.48f, 0.88f), 0.25f, -0.14f, 1.8f, new Vector3(0.45f, 1.55f, 0f), new Vector3(0.65f, 0.25f, 0f));
    }

    public void EnterPowerNap(Vector3 bedAnchorPos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite napSp = gambarPowerNap != null ? gambarPowerNap : gambarTidur;
        EnterPoseCommon(PoseState.PowerNapping, bedAnchorPos, exitPos, napSp, 5, false);
        PlayAmbientParticles(new Color(0.48f, 0.78f, 0.98f, 0.82f), 0.28f, -0.16f, 2.2f, new Vector3(0.35f, 1.45f, 0f), new Vector3(0.45f, 0.2f, 0f));
        poseRoutine = StartCoroutine(CoAutoEndPose(PoseState.PowerNapping, 2.6f, true));
    }

    public void EnterSit(Vector3 chairAnchorPos, Vector3 exitPos, bool stressedSlump = false)
    {
        StopPoseRoutine();
        currentSitSlump = stressedSlump;
        Sprite sitSprite = (stressedSlump && gambarDudukSlump != null) ? gambarDudukSlump : gambarDuduk;
        EnterPoseCommon(PoseState.Sitting, chairAnchorPos, exitPos, sitSprite, 6, false);
        poseRoutine = StartCoroutine(CoLaptopTypeSequence(stressedSlump));
    }

    public void EnterResearch(Vector3 chairAnchorPos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sp = gambarRiset != null ? gambarRiset : gambarDuduk;
        EnterPoseCommon(PoseState.Researching, chairAnchorPos, exitPos, sp, 6, false);
        PlayAmbientParticles(new Color(0.39f, 0.70f, 0.93f, 0.90f), 0.45f, -0.22f, 3.2f, new Vector3(0.25f, 1.45f, 0f), new Vector3(0.75f, 0.35f, 0f));
        poseRoutine = StartCoroutine(CoResearchPulseSequence());
    }

    public void EnterStretch(Vector3 pos)
    {
        StopPoseRoutine();
        EnterPoseCommon(PoseState.Stretching, pos, pos, gambarStretch, defaultSortingOrder, true);
        poseRoutine = StartCoroutine(CoStretchSequence());
    }

    public void EnterBenchSit(Vector3 benchSeatPos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sp = gambarDudukTaman != null ? gambarDudukTaman : gambarBawah;
        EnterPoseCommon(PoseState.BenchSitting, benchSeatPos, exitPos, sp, 6, false);
        PlayAmbientParticles(new Color(0.55f, 0.78f, 0.45f, 0.85f), 0.35f, 0.14f, 1.4f, new Vector3(0f, 1.8f, 0f), new Vector3(3.2f, 0.4f, 0f));
    }

    public void EnterBrewCoffee(Vector3 pos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sp = gambarSeduhKopi != null ? gambarSeduhKopi : gambarAtas;
        EnterPoseCommon(PoseState.BrewingCoffee, pos, exitPos, sp, defaultSortingOrder, true);
        PlayAmbientParticles(new Color(0.95f, 0.91f, 0.84f, 0.80f), 0.38f, -0.28f, 4.2f, new Vector3(-0.18f, 0.92f, 0f), new Vector3(0.25f, 0.12f, 0f));
        poseRoutine = StartCoroutine(CoAutoEndPose(PoseState.BrewingCoffee, 2.4f, false));
    }

    public void EnterWaterPlant(Vector3 pos, Vector3 exitPos, Transform potTransform)
    {
        StopPoseRoutine();
        Sprite sp = gambarSiramTanaman != null ? gambarSiramTanaman : gambarBawah;
        bool faceLeft = potTransform != null && potTransform.position.x < pos.x;
        EnterPoseCommon(PoseState.WateringPlant, pos, exitPos, sp, defaultSortingOrder, true);
        if (spriteRenderer != null) spriteRenderer.flipX = faceLeft;
        float nozzleX = faceLeft ? -0.50f : 0.50f;
        PlayAmbientParticles(new Color(0.38f, 0.76f, 0.98f, 0.92f), 0.72f, 0.52f, 7.0f, new Vector3(nozzleX, 0.72f, 0f), new Vector3(0.18f, 0.1f, 0f));
        if (potTransform != null)
        {
            if (propBounceRoutine != null) StopCoroutine(propBounceRoutine);
            propBounceRoutine = StartCoroutine(CoBounceProp(potTransform));
        }
        poseRoutine = StartCoroutine(CoAutoEndPose(PoseState.WateringPlant, 2.4f, false));
    }

    public void EnterWindowGaze(Vector3 pos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sp = gambarTatapKota != null ? gambarTatapKota : gambarAtas;
        EnterPoseCommon(PoseState.GazingWindow, pos, exitPos, sp, defaultSortingOrder, true);
        PlayAmbientParticles(new Color(0.95f, 0.82f, 0.52f, 0.78f), 0.18f, -0.05f, 1.8f, new Vector3(0f, 1.65f, 0f), new Vector3(1.8f, 0.45f, 0f));
    }

    public void EnterChatAdi(Vector3 pos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite sp = gambarNgobrolAdi != null ? gambarNgobrolAdi : gambarKanan;
        EnterPoseCommon(PoseState.ChattingAdi, pos, exitPos, sp, defaultSortingOrder, true);
        PlayAmbientParticles(new Color(0.96f, 0.66f, 0.56f, 0.90f), 0.42f, -0.22f, 2.4f, new Vector3(0.28f, 1.45f, 0f), new Vector3(0.55f, 0.25f, 0f));
    }

    public void EnterRead(Vector3 pos, Vector3 exitPos)
    {
        StopPoseRoutine();
        Sprite startSp = gambarBacaTutup != null ? gambarBacaTutup : gambarBawah;
        EnterPoseCommon(PoseState.Reading, pos, exitPos, startSp, defaultSortingOrder, true);
        poseRoutine = StartCoroutine(CoReadBookSequence());
    }

    private IEnumerator CoAutoEndPose(PoseState expectedState, float waitSeconds, bool playAlarm)
    {
        yield return new WaitForSecondsRealtime(waitSeconds);
        if (currentState != expectedState) yield break;
        if (playAlarm && ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayAlarm();
        ExitPose();
    }

    private IEnumerator CoBounceProp(Transform prop)
    {
        if (prop == null) yield break;
        Vector3 orig = prop.localScale;
        float t = 0f;
        while (t < 1.2f && prop != null)
        {
            t += Time.unscaledDeltaTime;
            float s = Mathf.Sin(t * 9f) * Mathf.Exp(-t * 2.2f) * 0.12f;
            prop.localScale = new Vector3(orig.x * (1f - s * 0.5f), orig.y * (1f + s), orig.z);
            yield return null;
        }
        if (prop != null) prop.localScale = orig;
        propBounceRoutine = null;
    }

    private IEnumerator CoLaptopTypeSequence(bool slump)
    {
        if (slump)
        {
            PlayAmbientParticles(new Color(0.96f, 0.50f, 0.48f, 0.72f), 0.24f, -0.10f, 1.4f, new Vector3(0.25f, 1.45f, 0f), new Vector3(0.35f, 0.18f, 0f));
            yield break;
        }

        PlayAmbientParticles(new Color(0.45f, 0.78f, 0.98f, 0.85f), 0.48f, -0.18f, 2.8f, new Vector3(0f, 1.35f, 0f), new Vector3(0.65f, 0.2f, 0f));
        bool toggle = false;
        while (currentState == PoseState.Sitting)
        {
            yield return new WaitForSecondsRealtime(0.55f);
            if (currentState != PoseState.Sitting) yield break;
            toggle = !toggle;
            if (spriteRenderer != null)
            {
                Sprite next = (toggle && gambarDudukKetik != null) ? gambarDudukKetik : gambarDuduk;
                if (next != null) spriteRenderer.sprite = next;
            }
            if (toggle && ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayTypeTick();
        }
    }

    private IEnumerator CoResearchPulseSequence()
    {
        while (currentState == PoseState.Researching)
        {
            EmitBurst(new Color(0.95f, 0.82f, 0.50f, 0.92f), 6, new Vector3(0.32f, 1.15f, 0f), 0.65f);
            yield return new WaitForSecondsRealtime(1.1f);
            if (currentState != PoseState.Researching) yield break;
            if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlaySparkle();
            yield return new WaitForSecondsRealtime(0.9f);
        }
    }

    private IEnumerator CoStretchSequence()
    {
        bool relaxed = false;
        while (currentState == PoseState.Stretching)
        {
            if (spriteRenderer != null)
            {
                Sprite sp = (relaxed && gambarStretchRileks != null) ? gambarStretchRileks : gambarStretch;
                if (sp != null) spriteRenderer.sprite = sp;
            }
            if (relaxed)
            {
                EmitBurst(new Color(0.52f, 0.88f, 0.82f, 0.88f), 4, new Vector3(0f, 1.25f, 0f), 0.45f);
            }
            relaxed = !relaxed;
            yield return new WaitForSecondsRealtime(0.75f);
        }
    }

    private IEnumerator CoReadBookSequence()
    {
        if (spriteRenderer != null && gambarBacaTutup != null)
            spriteRenderer.sprite = gambarBacaTutup;
        yield return new WaitForSecondsRealtime(0.28f);

        if (currentState != PoseState.Reading) yield break;
        if (spriteRenderer != null && gambarBacaBukaSetengah != null)
            spriteRenderer.sprite = gambarBacaBukaSetengah;
        PlayPageSparkBurst();
        yield return new WaitForSecondsRealtime(0.26f);

        while (currentState == PoseState.Reading)
        {
            if (spriteRenderer != null && gambarBacaTerbuka != null)
                spriteRenderer.sprite = gambarBacaTerbuka;
            yield return new WaitForSecondsRealtime(1.65f);

            if (currentState != PoseState.Reading) yield break;
            if (spriteRenderer != null && gambarBacaBalikHalaman != null)
                spriteRenderer.sprite = gambarBacaBalikHalaman;
            PlayPageSparkBurst();
            if (ChronosAudioFX.Instance != null) ChronosAudioFX.Instance.PlayClick();
            yield return new WaitForSecondsRealtime(0.24f);
        }
    }

    private void StopPoseRoutine()
    {
        if (poseRoutine != null)
        {
            StopCoroutine(poseRoutine);
            poseRoutine = null;
        }
        if (fxParticles != null) fxParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void EnsureParticleFX()
    {
        Transform existing = transform.Find("PoseFXParticles");
        if (existing != null)
        {
            fxParticles = existing.GetComponent<ParticleSystem>();
            return;
        }

        GameObject go = new GameObject("PoseFXParticles");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        fxParticles = go.AddComponent<ParticleSystem>();
        var main = fxParticles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 24;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        var emission = fxParticles.emission;
        emission.enabled = false;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sortingOrder = 18;
        rend.material = new Material(Shader.Find("Sprites/Default"));
    }

    private void PlayPageSparkBurst()
    {
        EmitBurst(new Color(0.98f, 0.90f, 0.68f, 0.92f), 5, new Vector3(0f, 1.0f, 0f), 0.6f);
    }

    private void EmitBurst(Color col, int count, Vector3 localOffset, float speed)
    {
        EnsureParticleFX();
        if (fxParticles == null) return;
        fxParticles.transform.localPosition = localOffset;
        var main = fxParticles.main;
        main.startColor = col;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
        main.gravityModifier = -0.18f;
        var shape = fxParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;
        fxParticles.Emit(count);
    }

    private void PlayAmbientParticles(Color col, float speed, float gravity, float rate, Vector3 localOffset, Vector3 boxScale)
    {
        EnsureParticleFX();
        if (fxParticles == null) return;
        fxParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        fxParticles.transform.localPosition = localOffset;
        var main = fxParticles.main;
        main.loop = true;
        main.startColor = col;
        main.startSpeed = speed;
        main.gravityModifier = gravity;
        var emission = fxParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = rate;
        var shape = fxParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxScale;
        fxParticles.Play();
    }

    private void EnterPoseCommon(PoseState state, Vector3 targetPos, Vector3 exitPos, Sprite poseSprite, int sortOrder, bool keepCollider)
    {
        savedExitPos = exitPos;
        currentState = state;
        moveInputGrace = 0.35f;
        animTimer = 0f;
        movement = Vector2.zero;
        actualSpeed = 0f;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = targetPos;
            prevFixedPos = targetPos;
        }
        if (playerCollider != null) playerCollider.enabled = keepCollider;
        if (groundShadow != null) groundShadow.gameObject.SetActive(keepCollider);

        transform.position = targetPos;
        transform.localRotation = Quaternion.identity;
        transform.localScale = baseScale;

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = false;
            if (poseSprite != null) spriteRenderer.sprite = poseSprite;
            spriteRenderer.sortingOrder = sortOrder;
        }
    }

    public void ExitPose()
    {
        if (currentState == PoseState.Normal) return;

        StopPoseRoutine();
        currentState = PoseState.Normal;
        currentSitSlump = false;
        animTimer = 0f;
        actualSpeed = 0f;

        if (rb != null)
        {
            rb.position = savedExitPos;
            prevFixedPos = savedExitPos;
        }
        transform.position = savedExitPos;
        transform.localRotation = Quaternion.identity;
        transform.localScale = baseScale;

        if (playerCollider != null) playerCollider.enabled = true;
        if (groundShadow != null) groundShadow.gameObject.SetActive(true);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = false;
            spriteRenderer.sortingOrder = defaultSortingOrder;
            if (gambarBawah != null) spriteRenderer.sprite = gambarBawah;
        }
    }
}
