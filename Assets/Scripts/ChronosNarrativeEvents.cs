using UnityEngine;

public static class ChronosNarrativeEvents
{
    public const string AdiAcceptReply =
        "Senang kamu mau ikut. Kita jalan sebentar aja, habis itu lihat nanti mau ngapain.";

    public const string AdiDeclineReply =
        "Gak apa-apa, kok. Makasih udah bilang. Istirahat dulu aja—nanti kita cari waktu lain.";

    public const int AdiAcceptTrustBonus = 3;

    private static readonly string[] SeedingLines =
    {
        "Aku baru mulai nyusun jadwal minggu ini. Masih berantakan sih, tapi kalau dicicil kayaknya bisa.",
        "Ada beberapa hal yang pengin kucoba minggu ini. Belum tahu bakal cocok atau nggak, tapi ya… mulai dulu aja."
    };

    private static readonly string[] AccelerationLines =
    {
        "Minggu ini lumayan padat. Rasanya baru duduk sebentar, tahu-tahu udah sore.",
        "Banyak yang mulai jalan barengan. Seru juga, cuma aku lagi belajar biar nggak keburu-buru."
    };

    private static readonly string[] FractureLines =
    {
        "Belakangan kepalaku penuh terus. Aku pengin beresin semuanya, tapi kayaknya perlu milih satu-satu.",
        "Ada hari-hari yang rasanya nggak sesuai rencana. Aku coba nggak terlalu keras sama diri sendiri dulu."
    };

    private static readonly string[] PlateauLines =
    {
        "Minggu ini tenang. Nggak banyak kejutan, dan ternyata aku lumayan butuh ritme kayak gini.",
        "Rasanya aku mulai nemu tempo yang pas. Nggak selalu produktif banget, tapi lebih enak dijalanin."
    };

    // Prioritas: hujan -> penolakan kemarin -> stress >= 60 -> mental < 40 -> variasi fase tanpa ulang berurutan
    public static string PickAdiDialogue(
        CampaignPhase phase,
        int stress,
        int mental,
        bool lastDayRefusedAdi,
        bool isRainActive,
        ref int lastPhaseLineIdx)
    {
        if (isRainActive)
            return "Wah, hujannya turun juga. Kita bisa neduh dulu sambil ngobrol—nggak usah buru-buru ke mana-mana.";

        if (lastDayRefusedAdi)
            return "Soal kemarin, santai aja. Aku ngerti kamu lagi butuh waktu sendiri. Kalau hari ini pengin ngobrol, aku ada.";

        if (stress >= 60)
            return "Kelihatan kamu lagi bawa banyak hal. Mau duduk sebentar? Nggak perlu cerita kalau belum pengin.";

        if (mental < 40)
            return "Hari ini rasanya berat, ya? Aku bisa nemenin sebentar. Kita cari udara juga boleh.";

        string[] pool = phase switch
        {
            CampaignPhase.Seeding => SeedingLines,
            CampaignPhase.Acceleration => AccelerationLines,
            CampaignPhase.Fracture => FractureLines,
            _ => PlateauLines
        };

        int idx = 0;
        if (pool.Length > 1)
        {
            idx = lastPhaseLineIdx == 0 ? 1 : 0;
            if (lastPhaseLineIdx < 0) idx = Random.Range(0, pool.Length);
        }
        lastPhaseLineIdx = idx;
        return pool[idx];
    }

    // 6 Refleksi Jurnal Akhir Hari berdasarkan prioritas kondisi hari itu
    public static string PickJournalReflection(
        int workHours,
        bool hadRecovery,
        int researchHours,
        int stressFromLate,
        bool isRainActive,
        bool hungOutWithAdi)
    {
        if (workHours >= 4 && !hadRecovery)
            return "Aku menyelesaikan banyak hal hari ini, tapi hampir nggak berhenti sama sekali. Besok aku mau ingat buat ambil jeda.";

        if (researchHours >= 3)
            return "Riset anomali menyita pikiranku lebih lama dari perkiraan. Ada banyak yang belum kupahami, tapi setidaknya sekarang aku punya petunjuk baru.";

        if (stressFromLate > 0)
            return "Aku tidur terlalu larut lagi. Beberapa hal memang selesai, tapi rasanya tubuhku minta dibayar dulu.";

        if (isRainActive && workHours <= 4)
            return "Hujan bikin hari ini terasa lebih pelan. Aku nggak menyelesaikan banyak hal, tapi pikiranku sempat tenang.";

        if (hungOutWithAdi)
            return "Ngobrol sama Adi tadi bikin hari terasa lebih ringan. Ternyata nggak semua hal harus kupikirkan sendirian.";

        return "Hari ini cukup seimbang: ada yang kuselesaikan, ada waktu buat istirahat. Aku ingin coba menjaga ritme ini.";
    }
}
