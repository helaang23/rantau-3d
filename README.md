# Rantau 3D

Potongan pertama yang bisa dimainkan: kelas 12 Raka di Bandung, dari semester ganjil sampai pengumuman SNBP/SNBT.

## Membuka di Unity
1. Buka folder ini dengan Unity 6 (6000.0 LTS) yang punya modul Android Build Support.
2. Jalankan menu **Rantau > 1. Setup Project** (membuat aset URP, material, scene Main, setelan Android).
3. Tutup dan buka lagi proyek sekali agar Input System aktif, lalu buka `Assets/Scenes/Main` dan tekan Play.
4. **Rantau > 3. Build APK** menghasilkan `Builds/Rantau3D.apk`.

Setelah menarik pembaruan, jalankan lagi **Setup Project**. Aset yang sudah ada tidak ditimpa.

## Kontrol
| Aksi | Layar sentuh | Editor |
|---|---|---|
| Jalan / lari | Joystick kiri bawah, dorong sedikit / penuh | WASD |
| Sprint | Tarik joystick jauh melewati cincin | Shift |
| Lompat, atau dash saat sprint | Tombol kanan bawah | Spasi |
| Putar kamera | Geser sisi kanan | Geser mouse di sisi kanan |
| Interaksi | Tombol yang muncul di dekat objek | E |
| Naik / turun motor | Tombol Naik motor | V |
| Buka HP / kembali | Tombol HP / Back Android | Tab / Esc |

Waktu maju lewat aktivitas (ujian, obrolan langsung, istirahat, pergi ke kota lain), bukan jam nyata.

## Uji logika tanpa Unity
    dotnet test Tools/LogicTests

## Status modul
| Modul | Ada | Belum |
|---|---|---|
| Core | GameManager, TimeSystem (4 fase, semester, tahun ajaran), save v2 | |
| Player | Jalan, lari, sprint, lompat, dash, motor bebek/matic, kamera orbit | AnimationBridge, CostumeAlmetManager |
| World | 3 kota greybox dari JSON, siang-malam per kota, lampu neon | Aset 3D, additive scene, lalu lintas, LOD, cuaca |
| Relationship | Afinitas, dialog bercabang, chat | AnimatedScenePlayer, SecretRevealTracker |
| Education | Ujian, IRT, rapor, SNBP/SNBT | Pemilihan mapel, kehidupan kampus |
| UI | HUD safe area, panel cerita, HP (Peta, Status, Chat, Kalender, Dompet) | Portal SNPMB di HP |
| Organizations, CareerAndLife | | Semuanya |

## Yang perlu dicek sebelum rilis
- `snpmb_rules.json`: dari berita, belum dicocokkan dengan dokumen snpmb.id. Aturan pilihan prodi 2027 masih memakai aturan 2026.
- `calendar.json`: baris bersumber "Asumsi game" bukan jadwal resmi.
- `programs.json`: ambang `gameMinSnbp` dan `gameMinUtbk` adalah angka keseimbangan game, bukan data kampus.
