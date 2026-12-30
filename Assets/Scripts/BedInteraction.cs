using UnityEngine;

// Dipertahankan untuk kompatibilitas referensi scene lama.
// Logika tidur & prompt sekarang ditangani terpadu oleh PlayerInteract
// agar tidak terjadi eksekusi ganda saat menekan tombol E di dekat kasur.
public class BedInteraction : MonoBehaviour
{
    [Header("Referensi Sistem")]
    public DayNightCycle sistemWaktu;
    public GameManager gameManager;
}
