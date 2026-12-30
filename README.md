# Chronos Life

**Chronos Life** adalah game simulasi kehidupan naratif 2D (*cozy life-sim*) berbasis **Unity 6 (`6000.0.57f1`)** tentang **Aethel**, yang berusaha menyeimbangkan ritme kerja, riset anomali temporal, kesehatan fisik, ketahanan mental, dan hubungan dengan sahabatnya **Adi** sebelum *burnout*.

> **Orisinalitas Aset:** Seluruh visual permainan dibuat **100% tanpa aset hasil generate AI** — ilustrasi dunia, karakter, pose aktivitas, dan langit dinamis dibuat di **Krita** (**53 PNG**), sedangkan seluruh antarmuka menu, HUD, dan modal dirancang di **FigCraft** (**41 PNG**). Efek foley dan ambience disintesis secara prosedural (PCM) langsung di kode.

---

## Cuplikan Layar

| Main Menu (`Lanjutkan`) | Onboarding Hari Pertama |
|---|---|
| ![Main Menu](Docs/Screenshots/01_main_menu.png) | ![Onboarding](Docs/Screenshots/02_onboarding.png) |

| Kamar Pagi & HUD | Taman Hujan & Dialog Reaktif Adi |
|---|---|
| ![Kamar Pagi](Docs/Screenshots/03_room_morning.png) | ![Taman Hujan & Adi](Docs/Screenshots/04_park_adi_rain.png) |

| Pause Menu | Pengaturan Audio & Gerak |
|---|---|
| ![Pause Menu](Docs/Screenshots/05_pause_menu.png) | ![Audio & Gerak](Docs/Screenshots/06_audio_settings.png) |

---

## Fitur Utama

- **Simulasi rutinitas yang responsif:** 11 aktivitas beranimasi di dua area (`Room` ↔ `Park`) dengan siklus 4 fase kampanye (*Seeding*, *Acceleration*, *Fracture*, *Plateau*) dan 4 fase harian (*Pagi*, *Siang*, *Sore*, *Malam*), pencahayaan dinamis, serta cuaca hujan yang memengaruhi dunia dan dialog.
- **Cerita personal lewat sistem sederhana:** dialog reaktif Adi (8 variasi fase + 4 respons kondisional: hujan, penolakan kemarin, *stress* tinggi, *mental* rendah), pelacakan relasi (`adiTrust`), serta 6 refleksi **Journal** kontekstual setiap akhir hari.
- **Save/Load Campaign atomik:** otomatis menyimpan progres ke `chronos_save.json` (tulis file `.tmp` lalu ganti atomik agar save lama aman bila gagal), dengan tombol **Lanjutkan** di Main Menu, indikator *Tersimpan*, validasi versi skema, dan dialog konfirmasi sebelum menimpa save.
- **Kenyamanan bermain (UX & Aksesibilitas):**
  - Dua mode: **Sprint 7 Hari** (demo cepat) & **Campaign 90 Hari**.
  - **Pause Menu** (`Esc` / `P` / ikon `Ⅱ`) lengkap dengan `Ulangi Hari` berbasis *snapshot* & konfirmasi.
  - **Kontrol Audio & Gerak** lintas scene (`Musik`, `Efek Suara`, `Bisukan`, `Gerak Minim`) tersimpan di `PlayerPrefs`.
  - **Onboarding Hari Pertama** 1 kartu ringkas (bisa dibuka ulang dari `Pause → Panduan`).
  - **Foley SFX & Ambience prosedural** (langkah kayu/rumput/batu, ketikan keyboard, tuang kopi, balik halaman buku, pintu kayu, siram tanaman, alarm lembut, hujan interior/eksterior, angin & kicau taman).

---

## Kontrol

| Tombol | Fungsi |
|---|---|
| `WASD` / `Arrow Keys` | Bergerak (juga tersedia D-Pad opsional) |
| `E` | Interaksi utama / bangun / keluar dari aktivitas |
| `F` | Interaksi sekunder (mis. *Power Nap* di kasur, *Riset Anomali* di meja kerja) |
| `Tab` | Membuka / menutup **Rencana 24 Jam** |
| `Esc` / `P` | Menutup modal / membuka **Pause Menu** |

---

## Struktur Teknis

- **Engine:** Unity `6000.0.57f1` (URP 2D, TextMesh Pro, 16:9 orthographic)
- **Scene:** `MainMenu.unity` (index `0`), `MainScene.unity` (index `1`, single-scene `RoomRoot` ↔ `ParkRoot`)
- **Script Inti (`Assets/Scripts/`):**
  - `GameManager.cs` — orkestrasi hari, 4 fase, aktivitas, ending, Pause, Onboarding, auto-save
  - `ChronosSaveSystem.cs` — persistensi JSON atomik (`schemaVersion = 1`)
  - `ChronosNarrativeEvents.cs` — bank dialog reaktif Adi & refleksi Journal
  - `ChronosAudioFX.cs` & `ChronosAudioSettingsUI.cs` — foley PCM, ambience adaptif & persistensi audio
  - `DayNightCycle.cs`, `StressOverlayFX.cs`, `PlayerMovement.cs`, `PlayerInteract.cs`, `AreaTransitionController.cs`, `NPC Adi AI.cs`
- **Kredit Audio:** lihat [`Assets/bgm/AUDIO_CREDITS.md`](Assets/bgm/AUDIO_CREDITS.md).

---

## Future Scope (Arah Pengembangan)

Ide dari rancangan GDD awal terkait **segmentasi audiens, kampanye pemasaran, anggaran Rp5 juta, dan *funnel* analitik** sengaja diposisikan sebagai **Future Scope** di luar *vertical slice* inti ini agar kualitas *life-sim* naratif tetap fokus dan selesai. Tahap pengembangan berikutnya yang direncanakan:
1. Validasi audiens & pengujian *playtest* pada Campaign 90 Hari.
2. Prototipe mekanik proyek personal/kampanye ringan yang menyatu dengan anggaran waktu, uang, dan *stress*.
3. Penambahan variasi *ending* berbasis cabang keputusan relasi serta evaluasi metrik retensi.
