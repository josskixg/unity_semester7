# AR Android Lab · Unity 6 + Vuforia Engine

![Unity](https://img.shields.io/badge/Unity-6000.0.85f2-000000?logo=unity&logoColor=white)
![URP](https://img.shields.io/badge/URP-17.0.4-2C2C2C)
![Vuforia](https://img.shields.io/badge/Vuforia%20Engine-11.4.4-00A3E0)
![Android](https://img.shields.io/badge/Platform-Android-3DDC84?logo=android&logoColor=white)
![ARCore](https://img.shields.io/badge/ARCore-Ground%20Plane-4285F4?logo=google&logoColor=white)

Kumpulan **empat proyek Augmented Reality (AR) Android** yang dibangun dengan **Unity 6 (`6000.0.85f2`)**, **Universal Render Pipeline (URP `17.0.4`)**, dan **PTC Vuforia Engine (`11.4.4`)**. Setiap sub-folder (`tugasar1`, `tugasar2`, `tugasar3`, `historiaft`) adalah **proyek Unity yang berdiri sendiri** dan harus dibuka satu per satu dari Unity Hub.

---

## 📦 Ringkasan Proyek

| Proyek | Tema | Metode Pelacakan | Scene di Build Settings | Min SDK |
| :--- | :--- | :--- | :--- | :---: |
| [`tugasar1/`](./tugasar1) | Pengenalan dasar Image Target | Image Target (Vuforia database) | `SampleScene.unity` | API 23 |
| [`tugasar2/`](./tugasar2) | AR edukasi Tata Surya | Multi Image Target + panel deskripsi UI | `SampleScene.unity` | API 23 |
| [`tugasar3/`](./tugasar3) | Ground Plane 3D & Video AR | Markerless (Ground Plane/ARCore) + runtime Image Target | `Markerless.unity`, `VideoAR.unity` | API 29 |
| [`historiaft/`](./historiaft) | HISTORIA FT — AR sejarah Fakultas Teknik Untirta | Multi Image Target (4 gedung) + mode tanpa AR | `MenuUtama.unity`, `PindaiMarker.unity`, `Eksplorasi.unity`, `TurSejarah.unity` | API 29 |

---

## 🧰 Stack Teknis

Dipakai bersama oleh keempat proyek (lihat `ProjectSettings/` dan `Packages/manifest.json`):

| Komponen | Versi / Konfigurasi |
| :--- | :--- |
| Unity Editor | `6000.0.85f2` (Unity 6) |
| Render Pipeline | URP `17.0.4` (`com.unity.render-pipelines.universal`) |
| AR SDK | Vuforia Engine `11.4.4` — dipasang dari tarball lokal `Packages/com.ptc.vuforia.engine-11.4.4.tgz` |
| Input System | `com.unity.inputsystem` `1.20.0` (`activeInputHandler: 1`) |
| glTF Loader | `com.unity.cloud.gltfast` `6.21.0` *(hanya tugasar3)* |
| Scripting Backend Android | IL2CPP |
| Serialisasi Aset | Force Text |
| Paket tambahan | `com.unity.pipeline` `1.0.1` *(hanya tugasar3)* |

---

## 🔍 Detail Proyek

### 1. `tugasar1` — Image Target Dasar

Proyek pengenalan satu gambar marker dengan objek 3D sederhana.

- **Scene:** `Assets/Scenes/SampleScene.unity` berisi `ARCamera`, `ImageTarget`, `Cube`, `Directional Light`, dan `Global Volume`.
- **Database Vuforia:** `Assets/StreamingAssets/Vuforia/tugas_ar.xml` + `tugas_ar.dat` (1 target: `photo_2026-11-16_10-25-05`).
- **Tekstur target (Editor):** `Assets/Editor/Vuforia/ImageTargetTextures/tugas_ar/photo_2026-11-16_10-25-05_scaled.jpg`.
- **Script tambahan:** `Assets/Editor/Migration/AddVuforiaEnginePackage.cs` (helper migrasi paket Vuforia).

### 2. `tugasar2` — AR Tata Surya Interaktif

Menampilkan model 3D planet beserta panel nama + deskripsi saat marker terdeteksi.

- **Database Vuforia:** `Assets/StreamingAssets/Vuforia/TataSurya.xml` + `.dat` dengan **12 target** (`0.10 × 0.10` m):
  `matahari`, `merkurius`, `venus`, `bumi`, `bulan`, `mars`, `jupiter`, `saturnus`, `uranus`, `neptunus`, `cincin-saturnus`, `bumi-dan-bulan`.
- **Aset 3D:** `Assets/ModelPlanet/` — model `.fbx` tiap planet + tekstur 2K (`2k_*.jpg`, `2k_saturn_ring_alpha.png`, normal/specular map Bumi) dan material URP di `Materials/`.
- **Script runtime (`Assets/Script/`):**
  - `TracableAR.cs` → turunan `DefaultObserverEventHandler`; menyimpan status marker (`getMarker()`) dari `OnTrackingFound()` / `OnTrackingLost()`.
  - `AturDeskripsi.cs` → mengatur model & UI: memusatkan model di viewport (`CakupanModel = 0.43`, `JarakModel = 0.8`), animasi rotasi (`24°/detik`), efek melayang sinusoidal (amplitudo `0.015`, periode `4` detik), memulihkan transform saat marker hilang, serta menampilkan/menyembunyikan `Canvas` berisi `txtNama` dan `txtDeskripsi`.
- **Editor tool:** `Assets/Editor/PasangModelPlanet.cs` → menu **`Tools > Tata Surya > Pasang Model pada Semua Marker`** untuk membuat `ImageTarget` ke-12 planet, meng-instance `.fbx`, membuat material URP (termasuk alpha untuk cincin Saturnus), menormalisasi ukuran, dan mengisi list `ar`, `nama`, `deskripsi` pada `AturDeskripsi`.

### 3. `tugasar3` — Markerless Ground Plane & Video AR

Dua mode AR dengan UI overlay programatik yang mengikuti `Screen.safeArea`.

- **Scene (Build Settings):**
  1. **`Assets/Scenes/Markerless.unity`** (`videoMode = false`) — memakai Vuforia `Plane Finder`, `Ground Plane Stage`, dan `DevicePoseBehaviour` untuk menempatkan model bangunan glTF (`Assets/Sources/object_0.glb`) di permukaan datar. Menampilkan panduan status sensor (`INITIALIZING`, `EXCESSIVE_MOTION`, `INSUFFICIENT_LIGHT`, `INSUFFICIENT_FEATURES`, dst.) dan tombol **Video AR**.
  2. **`Assets/Scenes/VideoAR.unity`** (`videoMode = true`) — mendaftarkan Image Target secara runtime via `ObserverFactory.CreateImageTarget` menggunakan `Assets/VideoAR/MarkerBangunan.png` (wajib *Read/Write Enabled*), membuat plane video otomatis mengikuti rasio `Assets/VideoAR/Resources/VideoBangunan.mp4` (shader URP Unlit, properti `_BaseMap`), plus kontrol **Putar / Jeda / Berhenti** dan tombol **Kembali**.
- **Script utama:** `Assets/VideoAR/ArVideoExperience.cs` (~480 baris) menangani seluruh alur di atas: inisialisasi Ground Plane, status sensor, pendaftaran marker runtime, `VideoPlayer`, dan pembuatan UI.
- **Aset pendukung:** `Assets/TextMesh Pro/`, `Assets/Sources/object_0.glb`.

### 4. `historiaft` — HISTORIA FT

Aplikasi AR pengenalan sejarah Fakultas Teknik Untirta melalui empat lokasi kampus (Aula, Dekanat, Kompleks CoE, dan Letter U).

- **Scene:** `Assets/Scenes/MenuUtama.unity` (utama), `PindaiMarker.unity`, `Eksplorasi.unity`, dan `TurSejarah.unity`.
- **Fitur:** pindai 4 foto gedung untuk melihat miniatur 3D, dokumentasi, dan narasi otomatis; paspor stempel gedung; tur 14 momen sejarah 1982–2026; kuis; serta mode **Tanpa AR**.
- **Marker:** `Markers/HISTORIA-FT-Marker.pdf` (versi UAS dua marker: `Markers/HISTORIA-FT-UAS.pdf`).
- **Script utama:** `Assets/Historia/Scripts/` (`CampusView.cs`, `CampusNarration.cs`, `CampusPassport.cs`, `BuildingDetails.cs`, `HistoriaMenu.cs`, `HistoriaScan.cs`, `HistoriaPage.cs`).
- **Paket Vuforia:** tarball `Packages/com.ptc.vuforia.engine-11.4.4.tgz` dikelola via **Git LFS** — jalankan `git lfs pull` setelah clone.
- **Dokumentasi lengkap:** [`historiaft/README.md`](./historiaft/README.md).

---

## 🗂️ Struktur Repositori

```text
ANDROID/
├── .gitignore          # Aturan ignore aman untuk multi-proyek Unity 6 + Android + Vuforia
├── README.md
├── tugasar1/           # Proyek Unity 1
│   ├── Assets/
│   ├── Packages/       # manifest.json & packages-lock.json (.tgz di-ignore)
│   └── ProjectSettings/
├── tugasar2/           # Proyek Unity 2
│   ├── Assets/
│   ├── Packages/
│   └── ProjectSettings/
├── tugasar3/           # Proyek Unity 3
│   ├── Assets/
│   ├── Packages/
│   └── ProjectSettings/
└── historiaft/         # Proyek Unity 4 (HISTORIA FT)
    ├── Assets/
    ├── Markers/
    ├── Packages/       # Vuforia .tgz via Git LFS
    └── ProjectSettings/
```

> Folder `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Obj/`, dan `QCAR/` adalah cache hasil generate Unity/Vuforia. Semuanya di-ignore dan **tidak boleh** di-commit. Unity akan membuatnya ulang otomatis saat proyek dibuka.

---

## 🚀 Membuka Proyek di Unity

1. **Prasyarat**
   - Unity Hub + **Unity Editor `6000.0.85f2`** (atau versi Unity 6 yang kompatibel).
   - Modul **Android Build Support** (Android SDK & NDK Tools + OpenJDK) terpasang di versi Unity tersebut.
   - Untuk `tugasar3` mode Markerless: HP Android perlu **Google Play Services for AR (ARCore)**.
2. **Siapkan Paket Vuforia Engine `11.4.4` (Setelah `git clone`)**
   - Untuk `historiaft`, tarball `com.ptc.vuforia.engine-11.4.4.tgz` sudah dikelola via **Git LFS** — jalankan `git lfs pull` di folder proyek.
   - Untuk `tugasar1`, `tugasar2`, dan `tugasar3`, file `com.ptc.vuforia.engine-11.4.4.tgz` (`~131,9 MiB`) tidak ikut disimpan di Git agar repo tetap ringan. Unduh paket **Vuforia Engine `11.4.4` for Unity** dari PTC Vuforia Developer Portal (atau salin file lokal yang sudah Anda miliki) ke `Packages/com.ptc.vuforia.engine-11.4.4.tgz` di proyek yang ingin dibuka.
3. **Import**
   - Buka Unity Hub → **Add → Add project from disk**.
   - Pilih folder **salah satu sub-proyek** (`tugasar1`, `tugasar2`, `tugasar3`, atau `historiaft`) — **bukan** folder root `ANDROID/` (root bukan proyek Unity).
   - Saat pertama dibuka, Unity akan membangun ulang `Library/` dan mengimpor Vuforia dari `Packages/com.ptc.vuforia.engine-11.4.4.tgz`.
4. **Cek sebelum build**
   - Vuforia License Key ada di `Assets/Resources/VuforiaConfiguration.asset` (dibuka via **Window → Vuforia Configuration**). Key yang sudah terpasang bisa dipakai, tapi sebaiknya ganti dengan key milik akun Vuforia Developer Anda sendiri.
   - `File → Build Profiles` (Android): pastikan scene target sudah tercentang (lihat tabel ringkasan).

---

## 📱 Build ke Android

1. **File → Build Profiles → Android** (pindahkan platform ke Android bila perlu, bisa via `File → Build Profiles → Switch Platform`).
2. Pastikan **Player Settings**:
   - `AndroidMinSdkVersion` sesuai proyek (23 / 23 / 29 / 29).
   - Scripting backend **IL2CPP**.
3. Klik **Build** (atau **Build And Run** dengan HP terhubung via USB debugging).

---

## 🧹 Git & `.gitignore`

File [`.gitignore`](./.gitignore) dirancang khusus untuk struktur multi-proyek Unity agar **tidak menimbulkan error saat clone/import ulang**:

- **Di-ignore (cache/generate & paket besar):** `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`, `Recordings/`, `.utmp/`, `.gradle/`, `QCAR/`, file `.sln`/`.csproj`/IDE, `*.apk`/`*.aab`/`*.obb`. Tarball `*.tgz` di-ignore di repo root untuk `tugasar1`–`tugasar3`; `historiaft/.gitignore` mengecualikan tarball Vuforia-nya agar ter-track via **Git LFS**.
- **Tetap dilacak (WAJIB):**
  - Semua file **`.meta`** → menjaga GUID agar scene, prefab, material, dan script tidak jadi *Missing Script/Missing Reference*.
  - `Packages/manifest.json` dan `Packages/packages-lock.json` → menjaga daftar & versi paket tetap konsisten.
  - `ProjectSettings/` dan seluruh isi `Assets/` (termasuk `StreamingAssets/Vuforia/*.xml` & `*.dat`).
- Pola folder di-anchor ke root dan satu level sub-proyek (`*/Library/`), jadi folder aset di dalam `Assets/` tidak ikut ter-ignore.

> 💡 **Catatan LFS:** `historiaft` menyimpan tarball Vuforia (`~131,9 MiB`) via Git LFS (`git lfs pull` setelah clone); `tugasar1`–`tugasar3` tidak menyertakan tarball tersebut.

---

## 🛠️ Troubleshooting

| Masalah | Penyebab | Solusi |
| :--- | :--- | :--- |
| **Missing Script / Missing (Mono Script)** | File `.meta` tidak ikut ter-clone atau script di-ignore | Pastikan `.meta` dilacak; `git status` tidak boleh menampilkan `.meta` sebagai ignored |
| Material **pink/magenta** | Shader URP tidak ditemukan | Pastikan paket URP terpasang dan `ProjectSettings/GraphicsSettings.asset` merujuk URP asset |
| **Vuforia Engine not found** | Tarball `Packages/*.tgz` belum disalin/diunduh setelah clone | Untuk `historiaft` jalankan `git lfs pull`; untuk proyek lain salin `com.ptc.vuforia.engine-11.4.4.tgz` ke folder `Packages/` lalu buka ulang di Unity |
| Ground Plane tidak jalan (`tugasar3`) | Perangkat tanpa ARCore / Anchors tidak didukung | Pasang **Google Play Services for AR** dan beri izin kamera |
| Video AR tidak muncul | `MarkerBangunan.png` tidak *Read/Write Enabled* atau clip hilang | Set Texture Type Read/Write Enabled; pastikan `VideoBangunan.mp4` ada di `Assets/VideoAR/Resources/` |
| Proyek error setelah pindah versi Unity | `Library/` stale | Tutup Unity, hapus folder `Library/`, buka proyek lagi |
| Build Android gagal (SDK/NDK) | Modul Android Build Support belum terpasang | Install via Unity Hub → Installs → Add modules |

---

## 📄 Catatan

Repositori ini berisi proyek pembelajaran/praktikum AR, termasuk HISTORIA FT untuk pengenalan sejarah Fakultas Teknik Untirta. Aset model planet, model KayKit, dan Vuforia database berasal dari sumber masing-masing; periksa lisensinya sebelum dipublikasikan ulang.
