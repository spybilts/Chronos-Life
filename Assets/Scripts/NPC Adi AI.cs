using UnityEngine;

public class NPCAdiAI : MonoBehaviour
{
    public enum StateNPC { Tunggu, JalanKePemain, Ngobrol, Pulang }

    [Header("Status AI FSM")]
    public StateNPC statusSaatIni = StateNPC.Tunggu;

    [Header("Pengaturan Gerakan")]
    public float kecepatan = 2.6f;
    public float jamDistraksiMuncul = 2.5f;
    public float walkAnimSpeed = 11f;
    public float walkTiltDegrees = 5.5f;
    public float walkStretchAmount = 0.05f;
    public bool alreadyTalkedToday = false;

    private float timer = 0f;
    private float walkAnimTimer = 0f;
    private Vector3 posisiAwal;
    private Vector3 baseScale;
    private bool posisiAwalTersimpan = false;

    [Header("Referensi Objek")]
    public Transform targetPemain;
    public GameManager gameManager;
    public AreaTransitionController areaController;
    [TextArea(3, 5)]
    public string kalimatDialog = "Eh Aethel! Baru mulai nih, santai bentar di taman yuk biar kepala adem!";

    [Header("Aset Gambar Arah (Sprite)")]
    public Sprite hadapDepan;
    public Sprite hadapBelakang;
    public Sprite hadapKanan;
    public Sprite hadapKiri;

    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        SimpanPosisiAwal();
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    void Start()
    {
        SimpanPosisiAwal();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (gameManager == null) gameManager = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (areaController == null) areaController = Object.FindAnyObjectByType<AreaTransitionController>(FindObjectsInactive.Include);
        if (targetPemain == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) targetPemain = playerObj.transform;
        }
    }

    private void SimpanPosisiAwal()
    {
        if (!posisiAwalTersimpan)
        {
            posisiAwal = transform.position;
            posisiAwalTersimpan = true;
        }
    }

    public void OnPlayerEnteredPark()
    {
        if (alreadyTalkedToday) return;
        statusSaatIni = StateNPC.Tunggu;
        timer = 0f;
    }

    public void TriggerDirectTalk()
    {
        if (alreadyTalkedToday)
        {
            if (gameManager != null)
            {
                gameManager.ShowToast("Adi: \"Hari ini kita udah ngobrol! Besok lanjut lagi ya.\"", new Color(0.95f, 0.85f, 0.55f, 1f));
            }
            return;
        }

        statusSaatIni = StateNPC.Ngobrol;
        alreadyTalkedToday = true;
        if (targetPemain != null) GantiArahSprite(targetPemain.position - transform.position);
        if (gameManager != null)
        {
            kalimatDialog = gameManager.GetReactiveAdiDialogue();
            gameManager.TampilkanDialogAdi(kalimatDialog);
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (areaController != null && (areaController.CurrentArea != AreaTransitionController.AreaType.Park || areaController.IsTransitioning))
            return;

        bool isWalking = false;

        switch (statusSaatIni)
        {
            case StateNPC.Tunggu:
                if (!alreadyTalkedToday)
                {
                    timer += Time.deltaTime;
                    if (timer >= jamDistraksiMuncul)
                    {
                        statusSaatIni = StateNPC.JalanKePemain;
                    }
                }
                break;

            case StateNPC.JalanKePemain:
                if (targetPemain != null && !alreadyTalkedToday)
                {
                    isWalking = true;
                    Bergerak(targetPemain.position);

                    if (Vector2.Distance(transform.position, targetPemain.position) < 1.6f)
                    {
                        TriggerDirectTalk();
                        isWalking = false;
                    }
                }
                break;

            case StateNPC.Ngobrol:
                break;

            case StateNPC.Pulang:
                isWalking = true;
                Bergerak(posisiAwal);

                if (Vector2.Distance(transform.position, posisiAwal) < 0.12f)
                {
                    ResetTransformAnim();
                    statusSaatIni = StateNPC.Tunggu;
                    if (spriteRenderer != null && hadapDepan != null) spriteRenderer.sprite = hadapDepan;
                    return;
                }
                break;
        }

        UpdateWalkAnimation(isWalking);
    }

    private void UpdateWalkAnimation(bool isWalking)
    {
        if (isWalking)
        {
            walkAnimTimer += Time.deltaTime * walkAnimSpeed;
            float sway = Mathf.Sin(walkAnimTimer);
            float hop = Mathf.Abs(Mathf.Sin(walkAnimTimer));
            transform.localRotation = Quaternion.Euler(0f, 0f, sway * walkTiltDegrees);
            transform.localScale = new Vector3(
                baseScale.x * (1f - hop * walkStretchAmount * 0.6f),
                baseScale.y * (1f + hop * walkStretchAmount),
                baseScale.z);
        }
        else
        {
            walkAnimTimer += Time.deltaTime * 2f;
            float breath = Mathf.Sin(walkAnimTimer) * 0.012f;
            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 14f);
            Vector3 target = new Vector3(baseScale.x, baseScale.y * (1f + breath), baseScale.z);
            transform.localScale = Vector3.Lerp(transform.localScale, target, Time.deltaTime * 12f);
        }
    }

    private void ResetTransformAnim()
    {
        walkAnimTimer = 0f;
        transform.localRotation = Quaternion.identity;
        transform.localScale = baseScale;
    }

    public void ResetForNewDay(CampaignPhaseInfo phaseInfo)
    {
        SimpanPosisiAwal();
        alreadyTalkedToday = false;
        transform.position = posisiAwal;
        ResetTransformAnim();
        statusSaatIni = StateNPC.Tunggu;
        timer = 0f;
        kalimatDialog = gameManager != null ? gameManager.GetReactiveAdiDialogue() : phaseInfo.GetAdiDialogue();

        if (spriteRenderer != null && hadapDepan != null)
        {
            spriteRenderer.sprite = hadapDepan;
        }
    }

    void Bergerak(Vector3 targetPos)
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, kecepatan * Time.deltaTime);
        Vector2 arahJalan = targetPos - transform.position;
        GantiArahSprite(arahJalan);
    }

    void GantiArahSprite(Vector2 arah)
    {
        if (spriteRenderer == null) return;
        if (arah.magnitude > 0.01f)
        {
            if (Mathf.Abs(arah.x) > Mathf.Abs(arah.y))
            {
                if (arah.x > 0 && hadapKanan != null) spriteRenderer.sprite = hadapKanan;
                else if (arah.x < 0 && hadapKiri != null) spriteRenderer.sprite = hadapKiri;
            }
            else
            {
                if (arah.y > 0 && hadapBelakang != null) spriteRenderer.sprite = hadapBelakang;
                else if (arah.y < 0 && hadapDepan != null) spriteRenderer.sprite = hadapDepan;
            }
        }
    }

    public void SuruhPulang()
    {
        statusSaatIni = StateNPC.Pulang;
    }
}
