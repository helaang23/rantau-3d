# Rantau 3D

Potongan pertama yang bisa dimainkan: kelas 12 Raka di Bandung, dari semester ganjil sampai pengumuman SNBP/SNBT.

## Membuka di Unity
1. Buka folder ini dengan Unity 6 (6000.0 LTS) yang punya modul Android Build Support.
2. Jalankan menu **Rantau > 1. Setup Project** (membuat aset URP, material, scene Main, setelan Android).
3. Tutup dan buka lagi proyek sekali agar Input System aktif, lalu buka `Assets/Scenes/Main` dan tekan Play.
4. **Rantau > 3. Build APK** menghasilkan `Builds/Rantau3D.apk`.

Kontrol: paruh kiri layar joystick, paruh kanan memutar kamera, tombol kanan bawah interaksi. Di Editor: WASD dan mouse.

## Uji logika tanpa Unity
    dotnet test Tools/LogicTests

## Status modul
| Modul | Ada | Belum |
|---|---|---|
| Core | GameManager, kalender dan slot waktu, save | |
| Player | Kontrol, kamera orbit, interaksi | AnimationBridge, CostumeAlmetManager |
| World | Kota greybox dari JSON, siklus cahaya | Aset 3D, additive scene, lalu lintas, LOD, cuaca |
| Relationship | Afinitas, dialog bercabang | AnimatedScenePlayer, SecretRevealTracker |
| Education | Ujian, IRT, rapor, SNBP/SNBT | Pemilihan mapel, kehidupan kampus |
| UI | HUD safe area, panel dialog/ujian/portal | SmartphoneUI |
| Organizations, CareerAndLife | | Semuanya |

## Yang perlu dicek sebelum rilis
- `snpmb_rules.json`: dari berita, belum dicocokkan dengan dokumen snpmb.id. Aturan pilihan prodi 2027 masih memakai aturan 2026.
- `calendar.json`: baris bersumber "Asumsi game" bukan jadwal resmi.
- `programs.json`: ambang `gameMinSnbp` dan `gameMinUtbk` adalah angka keseimbangan game, bukan data kampus.
