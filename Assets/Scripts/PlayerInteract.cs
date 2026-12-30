using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class PlayerInteract : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public PlayerMovement playerMovement;
    public PlayerStats playerStats;
    public DayNightCycle sistemWaktu;
    public GameManager gameManager;
    public AreaTransitionController areaController;
    public NPCAdiAI npcAdi;

    [Header("Titik Pose Interaksi")]
    public Transform bedAnchor;
    public Transform chairAnchor;
    public Transform benchAnchor;
    public Transform bookshelfAnchor;
    public Transform coffeeAnchor;
    public Transform potAnchor;
    public Transform windowAnchor;
    public Transform matAnchor;

    public Vector3 bedPositionOffset = new Vector3(0.05f, 1.00f, 0f);
    public Vector3 bedExitOffset = new Vector3(1.90f, 0.30f, 0f);
    public Vector3 chairPositionOffset = new Vector3(0f, 0.30f, 0f);
    public Vector3 chairExitOffset = new Vector3(-1.45f, 0.15f, 0f);
    public Vector3 benchPositionOffset = new Vector3(-0.08f, -0.02f, 0f);
    public Vector3 benchExitOffset = new Vector3(0f, -1.25f, 0f);
    public Vector3 bookshelfPositionOffset = new Vector3(0.05f, -0.95f, 0f);
    public Vector3 bookshelfExitOffset = new Vector3(0.05f, -0.95f, 0f);
    public Vector3 coffeePositionOffset = new Vector3(-0.95f, -0.55f, 0f);
    public Vector3 potPositionOffset = new Vector3(0.95f, -0.15f, 0f);
    public Vector3 windowPositionOffset = new Vector3(0f, -0.78f, 0f);
    public Vector3 matPositionOffset = new Vector3(0f, -0.25f, 0f);

    [Header("UI Prompt Interaksi")]
    public GameObject promptPanel;
    public TMP_Text promptText;

    private readonly HashSet<string> nearNames = new HashSet<string>();

    private void Start()
    {
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (playerStats == null) playerStats = GetComponent<PlayerStats>();
        if (sistemWaktu == null) sistemWaktu = Object.FindAnyObjectByType<DayNightCycle>(FindObjectsInactive.Include);
        if (gameManager == null) gameManager = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (areaController == null) areaController = Object.FindAnyObjectByType<AreaTransitionController>(FindObjectsInactive.Include);
        if (npcAdi == null) npcAdi = Object.FindAnyObjectByType<NPCAdiAI>(FindObjectsInactive.Include);

        ResolveAnchors();
        UpdatePrompt();
    }

    public void ResolveAnchors()
    {
        if (bedAnchor == null) bedAnchor = FindInRoom("Kasur");
        if (chairAnchor == null) chairAnchor = FindInRoom("Bangku");
        if (bookshelfAnchor == null) bookshelfAnchor = FindInRoom("Bookshelf");
        if (coffeeAnchor == null) coffeeAnchor = FindInRoom("Kopi");
        if (potAnchor == null) potAnchor = FindInRoom("Pot") ?? FindInRoom("Plant");
        if (windowAnchor == null) windowAnchor = FindInRoom("Jendela");
        if (matAnchor == null) matAnchor = FindInRoom("Matras");

        if (benchAnchor == null && areaController != null && areaController.parkRoot != null)
        {
            benchAnchor = areaController.parkRoot.transform.Find("BangkuTaman");
        }
    }

    private Transform FindInRoom(string objName)
    {
        if (areaController != null && areaController.roomRoot != null)
        {
            var t = areaController.roomRoot.transform.Find(objName);
            if (t != null) return t;
        }
        var go = GameObject.Find(objName);
        return go != null ? go.transform : null;
    }

    public void ClearNearbyTriggers()
    {
        nearNames.Clear();
        UpdatePrompt();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || (areaController != null && areaController.IsTransitioning))
        {
            if (promptPanel != null) promptPanel.SetActive(false);
            return;
        }

        UpdatePrompt();

        if (Input.GetKeyDown(KeyCode.E))
        {
            HandleInteract();
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            HandleSecondaryInteract();
        }
        else if (Input.GetMouseButtonDown(0))
        {
            HandleMouseClickInteract();
        }
    }

    private void HandleMouseClickInteract()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(Input.mousePosition);
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
        if (hits == null || hits.Length == 0) return;

        foreach (Collider2D h in hits)
        {
            if (h == null) continue;
            string objName = h.name == "SolidCollider" && h.transform.parent != null ? h.transform.parent.name : h.name;
            if (!IsInteractableName(objName)) continue;

            if (playerMovement != null && !playerMovement.IsNormal)
            {
                playerMovement.ExitPose();
                UpdatePrompt();
                return;
            }

            if (IsNear(objName) || (objName == "Bangku" && IsNear("MejaKerja")) || (objName == "MejaKerja" && IsNear("Bangku")) || (objName == "Plant" && IsNear("Pot")))
            {
                HandleInteract();
                return;
            }

            if (gameManager != null)
            {
                gameManager.ShowToast($"Dekati {GetFriendlyName(objName)} dengan WASD lalu tekan E atau klik lagi.", new Color(0.953f, 0.788f, 0.510f, 1f));
            }
            return;
        }
    }

    private static bool IsInteractableName(string n)
    {
        return n == "Kasur" || n == "MejaKerja" || n == "Bangku" || n == "Bookshelf"
            || n == "Kopi" || n == "Matras" || n == "Pot" || n == "Plant"
            || n == "Jendela" || n == "PintuKeTaman" || n == "PintuKeKamar"
            || n == "BangkuTaman" || n == "NPC_Adi";
    }

    private static string GetFriendlyName(string n)
    {
        switch (n)
        {
            case "Kasur": return "Kasur";
            case "MejaKerja":
            case "Bangku": return "Meja Kerja";
            case "Bookshelf": return "Rak Buku";
            case "Kopi": return "Meja Kopi";
            case "Matras": return "Matras Olahraga";
            case "Pot":
            case "Plant": return "Tanaman";
            case "Jendela": return "Jendela";
            case "PintuKeTaman": return "Pintu ke Taman";
            case "PintuKeKamar": return "Pintu ke Kamar";
            case "BangkuTaman": return "Bangku Taman";
            case "NPC_Adi": return "Adi";
            default: return n;
        }
    }

    public void HandleInteract()
    {
        if (playerMovement == null || gameManager == null) return;
        if (areaController != null && areaController.IsTransitioning) return;

        if (!playerMovement.IsNormal)
        {
            playerMovement.ExitPose();
            UpdatePrompt();
            return;
        }

        if (IsNear("PintuKeTaman"))
        {
            if (areaController != null) areaController.GoToPark();
            return;
        }
        if (IsNear("PintuKeKamar"))
        {
            if (areaController != null) areaController.GoToRoom();
            return;
        }
        if (IsNear("NPC_Adi"))
        {
            Vector3 chatPos = playerMovement.transform.position;
            if (npcAdi != null)
            {
                chatPos = new Vector3(npcAdi.transform.position.x - 1.15f, npcAdi.transform.position.y, 0f);
                playerMovement.EnterChatAdi(chatPos, chatPos);
                npcAdi.TriggerDirectTalk();
            }
            else
            {
                playerMovement.EnterChatAdi(chatPos, chatPos);
                gameManager.TampilkanDialogAdi(CampaignPhaseInfo.FromDay(gameManager.hariSaatIni, gameManager.maxHari).GetAdiDialogue());
            }
            return;
        }
        if (IsNear("BangkuTaman"))
        {
            ResolveAnchors();
            if (benchAnchor != null)
            {
                playerMovement.EnterBenchSit(benchAnchor.position + benchPositionOffset, benchAnchor.position + benchExitOffset);
            }
            gameManager.ExecuteActivity(ChronosActivityId.BangkuTaman, null);
            return;
        }
        if (IsNear("Kasur"))
        {
            ResolveAnchors();
            if (bedAnchor != null)
            {
                playerMovement.EnterSleep(bedAnchor.position + bedPositionOffset, bedAnchor.position + bedExitOffset);
            }
            gameManager.ExecuteActivity(ChronosActivityId.TidurMalam, null);
            return;
        }
        if (IsNear("MejaKerja") || IsNear("Bangku"))
        {
            ResolveAnchors();
            if (chairAnchor != null)
            {
                bool slump = playerStats != null && playerStats.IsStressedForWork;
                playerMovement.EnterSit(chairAnchor.position + chairPositionOffset, chairAnchor.position + chairExitOffset, slump);
            }
            gameManager.ExecuteActivity(ChronosActivityId.KerjaLaptop, null);
            return;
        }
        if (IsNear("Kopi"))
        {
            ResolveAnchors();
            Vector3 pos = coffeeAnchor != null ? coffeeAnchor.position + coffeePositionOffset : playerMovement.transform.position;
            playerMovement.EnterBrewCoffee(pos, pos);
            gameManager.ExecuteActivity(ChronosActivityId.SeduhKopi, null);
            return;
        }
        if (IsNear("Matras"))
        {
            ResolveAnchors();
            Vector3 pos = matAnchor != null ? matAnchor.position + matPositionOffset : playerMovement.transform.position;
            playerMovement.EnterStretch(pos);
            gameManager.ExecuteActivity(ChronosActivityId.Stretch, null);
            return;
        }
        if (IsNear("Bookshelf"))
        {
            ResolveAnchors();
            Vector3 readPos = bookshelfAnchor != null
                ? bookshelfAnchor.position + bookshelfPositionOffset
                : playerMovement.transform.position;
            Vector3 exitPos = bookshelfAnchor != null
                ? bookshelfAnchor.position + bookshelfExitOffset
                : playerMovement.transform.position;
            playerMovement.EnterRead(readPos, exitPos);
            gameManager.ExecuteActivity(ChronosActivityId.JurnalRefleksi, null);
            return;
        }
        if (IsNear("Pot") || IsNear("Plant"))
        {
            ResolveAnchors();
            Vector3 pos = potAnchor != null ? potAnchor.position + potPositionOffset : playerMovement.transform.position;
            playerMovement.EnterWaterPlant(pos, pos, potAnchor);
            gameManager.ExecuteActivity(ChronosActivityId.RawatTanaman, null);
            return;
        }
        if (IsNear("Jendela"))
        {
            ResolveAnchors();
            Vector3 pos = windowAnchor != null ? windowAnchor.position + windowPositionOffset : playerMovement.transform.position;
            playerMovement.EnterWindowGaze(pos, pos);
            gameManager.ExecuteActivity(ChronosActivityId.TatapKota, null);
            return;
        }
    }

    public void HandleSecondaryInteract()
    {
        if (playerMovement == null || gameManager == null || !playerMovement.IsNormal) return;
        if (areaController != null && areaController.IsTransitioning) return;

        if (IsNear("Kasur"))
        {
            ResolveAnchors();
            if (bedAnchor != null)
            {
                playerMovement.EnterPowerNap(bedAnchor.position + bedPositionOffset, bedAnchor.position + bedExitOffset);
            }
            gameManager.ExecuteActivity(ChronosActivityId.PowerNap, null);
        }
        else if (IsNear("MejaKerja") || IsNear("Bangku"))
        {
            ResolveAnchors();
            if (chairAnchor != null)
            {
                playerMovement.EnterResearch(chairAnchor.position + chairPositionOffset, chairAnchor.position + chairExitOffset);
            }
            gameManager.ExecuteActivity(ChronosActivityId.RisetAnomali, null);
        }
    }

    private bool IsNear(string key) => nearNames.Contains(key);

    private void UpdatePrompt()
    {
        if (promptPanel == null || promptText == null || playerMovement == null) return;

        if (!playerMovement.IsNormal)
        {
            promptPanel.SetActive(true);
            string label;
            if (playerMovement.IsSleeping) label = "Bangun dari kasur";
            else if (playerMovement.IsPowerNapping) label = "Bangun dari power nap";
            else if (playerMovement.IsResearching) label = "Selesai riset anomali";
            else if (playerMovement.IsStretching) label = "Selesai peregangan";
            else if (playerMovement.IsReading) label = "Tutup buku & selesai membaca";
            else if (playerMovement.IsBenchSitting) label = "Berdiri dari bangku taman";
            else if (playerMovement.IsBrewingCoffee) label = "Selesai menyeduh kopi";
            else if (playerMovement.IsWateringPlant) label = "Selesai menyiram tanaman";
            else if (playerMovement.IsGazingWindow) label = "Beranjak dari jendela";
            else if (playerMovement.IsChattingAdi) label = "Selesai mengobrol";
            else label = "Berdiri dari bangku";
            promptText.text = $"<b>[ E / WASD ]</b>  {label}";
            return;
        }

        string msg = BuildPromptMessage();
        bool show = !string.IsNullOrEmpty(msg);
        promptPanel.SetActive(show);
        if (show) promptText.text = msg;
    }

    private string BuildPromptMessage()
    {
        if (IsNear("PintuKeTaman"))
            return "<b>[ E ]</b>  Keluar ke <b>Taman Kota</b>  <color=#F3C982>(Santai & Adi)</color>";
        if (IsNear("PintuKeKamar"))
            return "<b>[ E ]</b>  Kembali ke <b>Kamar Aethel</b>";
        if (IsNear("NPC_Adi"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.HangoutAdi);
            return $"<b>[ E ]</b>  Ngobrol dengan <b>Adi</b>  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        if (IsNear("BangkuTaman"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.BangkuTaman);
            return $"<b>[ E ]</b>  Duduk di Bangku Taman  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        if (IsNear("Kasur"))
        {
            var night = ChronosActivityDef.Get(ChronosActivityId.TidurMalam);
            var nap = ChronosActivityDef.Get(ChronosActivityId.PowerNap);
            return $"<b>[ E ]</b>  Tidur Malam · {night.durationHours:0}j ({night.FormatDeltaPreview()})   |   <b>[ F ]</b>  Power Nap · {nap.durationHours:0}j";
        }
        if (IsNear("MejaKerja") || IsNear("Bangku"))
        {
            var work = ChronosActivityDef.Get(ChronosActivityId.KerjaLaptop);
            var res = ChronosActivityDef.Get(ChronosActivityId.RisetAnomali);
            string slumpWarn = (playerStats != null && playerStats.IsStressedForWork) ? " <color=#FC8181>[SLUMP]</color>" : "";
            return $"<b>[ E ]</b>  Kerja Laptop{slumpWarn} · {work.durationHours:0}j ({work.FormatDeltaPreview()})   |   <b>[ F ]</b>  Riset · {res.durationHours:0}j";
        }
        if (IsNear("Kopi"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.SeduhKopi);
            string nightNote = (sistemWaktu != null && (sistemWaktu.waktuSekarang >= 18f || sistemWaktu.waktuSekarang < 5f)) ? " <color=#FC8181>+2 Stress malam</color>" : "";
            return $"<b>[ E ]</b>  {d.displayName}  ·  {d.durationHours:0}j ({d.FormatDeltaPreview()}){nightNote}";
        }
        if (IsNear("Matras"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.Stretch);
            return $"<b>[ E ]</b>  {d.displayName}  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        if (IsNear("Bookshelf"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.JurnalRefleksi);
            return $"<b>[ E ]</b>  Buka & Baca Buku Refleksi  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        if (IsNear("Pot") || IsNear("Plant"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.RawatTanaman);
            return $"<b>[ E ]</b>  {d.displayName}  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        if (IsNear("Jendela"))
        {
            var d = ChronosActivityDef.Get(ChronosActivityId.TatapKota);
            return $"<b>[ E ]</b>  {d.displayName}  ·  {d.durationHours:0}j  <color=#A3E635>({d.FormatDeltaPreview()})</color>";
        }
        return "";
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision != null) nearNames.Add(collision.name);
        UpdatePrompt();
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision != null) nearNames.Remove(collision.name);
        UpdatePrompt();
    }
}
