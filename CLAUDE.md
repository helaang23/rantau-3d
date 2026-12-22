# Project: RANTAU 3D — Indonesian Open-World Life Simulator (Android)

## Core Vision & Tech Stack
- **Engine:** Unity 6 (URP Mobile), C# (.NET Standard), New Input System (Touchscreen + Virtual Joystick + Camera Orbit Touch Zone + Interact/Action Buttons).
- **Target:** Android (ARM64, 60 FPS target di chipset mid-range, 30 FPS fallback), grafis 3D stylized HD dengan dynamic lighting (Pagi/Siang/Sore/Malam), LOD groups, GPU Instancing, Occlusion Culling.
- **Genre:** Story-based Open-World Life Simulator + Visual Novel Animated Scenes + Educational & Job Minigames.
- **Data-Driven Design:** Seluruh konten cerita, profil NPC, soal ujian, daftar kampus/akreditasi, harga item, dan flag ending WAJIB disimpan dalam format JSON eksternal atau ScriptableObject di `Assets/GameData/` — dilarang meng-hardcode teks cerita atau bank soal di dalam script C#.

## Arsitektur Modul (`Assets/Scripts/`)
1. `Core/` — GameManager, TimeSystem (Slot: Pagi, Siang, Sore, Malam, Kalender Akademik), SaveLoadSystem (JSON + enkripsi ringan).
2. `Player/` — ThirdPersonMobileController, CameraOrbitController, AnimationBridge, CostumeAlmetManager.
3. `World/` — CitySceneManager (Additive Scene Loading untuk kota Jakarta, Bandung, Yogyakarta, Surabaya, dll.), LandmarkTrigger, TrafficAndNPCScheduler, WeatherDayNightCycle.
4. `Relationship/` — AffinitySystem, DialogueRunner (Ink-style / JSON Node Tree), AnimatedScenePlayer (Spine/2D Cutscene atau Cinemachine 3D Camera + ekspresi), SecretRevealTracker.
5. `Education/` — CurriculumExamEngine (Formatif/ASTS/ASAS/TKA/UTBK IRT), SubjectSelectionSystem (Fase F SMA), SNPMBRulesValidator (Akreditasi A/B/C, e-Rapor, kuota, aturan provinsi SNBP, aturan kombinasi S1/D4/D3 SNBT), CampusLifeManager (KRS/SKS, UKT, Skripsi, Sidang).
6. `Organizations/` — OSISQuestSystem, HIMABEMSystem (Rapat, Proposal, LPJ, Event Kampus, Aksi/Advokasi & Demo dengan moral/reputasi meter).
7. `CareerAndLife/` — PartTimeMinigame (Kafe Kalcer, Minimarket/Kasir, Ojol, Freelance), EconomyAndBills, RomanceMarriageChildSystem, HousingAndProperty, InheritanceDisputeArc.
8. `UI/` — ResponsiveMobileHUD (safe area notch support), SmartphoneUI (WA-style Chat, Kalender, Portal SNPMB in-game, Dompet/M-Banking, Peta Kota).

## Aturan Penulisan Soal Ujian (STRICT ANTI-CHEAT / ANTI-TEBAK-POLA)
Setiap kali menghasilkan atau memvalidasi file JSON soal ujian:
1. Semua opsi (A-D untuk SD, A-E untuk SMP/SMA) WAJIB memiliki panjang karakter seimbang (selisih maksimal ±20% antara opsi terpanjang dan terpendek).
2. Struktur tata bahasa, nada kalimat (positif/negatif), dan tingkat kedetailan teknis antar opsi WAJIB seragam. Dilarang membuat jawaban benar paling rinci/positif sendiri.
3. Pengecoh (distractor) harus masuk akal secara konseptual (berbasis miskonsepsi umum siswa Indonesia).
4. Wajib mendistribusikan kunci jawaban secara merata (hindari pola dominan di satu huruf).
5. Nilai benar/salah dihitung oleh server/engine lokal secara deterministik dan langsung memengaruhi nilai rapor, status eligible, dan konsekuensi cerita.

## Coding Standards
- Setelah setiap perubahan besar, cek Console Unity melalui Unity MCP/CLI dan perbaiki compiler error sebelum melanjutkan.
- Gunakan object pooling untuk NPC/kendaraan jalanan di perangkat mobile.
- Semua UI harus mendukung resolusi rasio 16:9 hingga 21:9 dengan Safe Area Canvas.
- Hindari placeholder dummy untuk logika inti; selalu buat struktur JSON valid beserta minimal 3 contoh nyata per modul.

## Konvensi repo
- Kode di `<Modul>/Logic/` dilarang memakai UnityEngine, supaya bisa diuji tanpa Unity: `dotnet test Tools/LogicTests`.
- Alur permainan ada di `Core/Logic/GameSession.cs`; UI hanya menggambar `ScreenContent`.
- File ujian dan dialog baru harus didaftarkan di `Assets/GameData/Resources/GameData/manifest.json`.
