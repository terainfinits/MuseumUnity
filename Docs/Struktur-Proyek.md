# Struktur Proyek Museum Interaktif 3D

Dokumen ini menjelaskan susunan folder dan file di proyek Unity **MuseumUnity** (Unity `6000.6.11f1`, URP Forward+) menggunakan bahasa sederhana. Setiap folder dan file dijelaskan **kegunaannya**, **efek jika ada**, dan **efek jika tidak ada** (dihapus atau hilang).

---

## Daftar Isi

- [Ringkasan Proyek](#ringkasan-proyek)
- [Pohon Folder dan File Lengkap](#pohon-folder-dan-file-lengkap)
- [File di Root Proyek](#file-di-root-proyek)
- [Assets Museum Script Utama](#assets-museum-script-utama)
- [Assets Museum Editor](#assets-museum-editor)
- [Assets Museum Shaders dan VFX](#assets-museum-shaders-dan-vfx)
- [Assets Models](#assets-models)
- [Assets MuseumEnvironment](#assets-museumenvironment)
- [Assets MuseumGenerated](#assets-museumgenerated)
- [Assets Scenes](#assets-scenes)
- [Assets Settings](#assets-settings)
- [Assets TutorialInfo dan Input](#assets-tutorialinfo-dan-input)
- [Folder Docs](#folder-docs)
- [Folder Packages dan ProjectSettings](#folder-packages-dan-projectsettings)
- [Folder Tools MuseumExport](#folder-tools-museumexport)
- [Folder Otomatis Unity dan IDE](#folder-otomatis-unity-dan-ide)

---

## Ringkasan Proyek

| Informasi | Keterangan |
|---|---|
| Nama Proyek | `MuseumUnity` (Museum Interaktif 3D Nusantara) |
| Versi Unity | `6000.6.11f1` (Unity 6) |
| Render Pipeline | Universal Render Pipeline (URP) `17.6.0` mode Forward+ |
| Paket Kunci | `glTFast` (impor `.glb`), `Input System` (keyboard & mouse), `Meshopt` (dekompresi mesh), `Unity MCP` (koneksi AI ke Unity) |
| Scene Utama | `Assets/Scenes/Museum.unity` |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Pohon Folder dan File Lengkap

*(File `.meta` bawaan Unity dan isi cache `Library/`, `Temp/`, `Logs/` tidak ditampilkan agar pohon tetap rapi.)*

```text
MuseumUnity/
├── .gitattributes
├── .gitignore
├── Assembly-CSharp.csproj
├── Assembly-CSharp-Editor.csproj
├── MuseumUnity.slnx
├── box-eas.blend
├── Assets/
│   ├── InputSystem_Actions.inputactions
│   ├── Readme.asset
│   ├── Models/
│   │   ├── box-eas.glb
│   │   └── pinisi.glb
│   ├── Museum/
│   │   ├── MuseumAmbientAudio.cs
│   │   ├── MuseumAmbientVFX.cs
│   │   ├── MuseumAvatar.cs
│   │   ├── MuseumBushDissolve.cs
│   │   ├── MuseumBushSway.cs
│   │   ├── MuseumCameraFocus.cs
│   │   ├── MuseumCharacterRig.cs
│   │   ├── MuseumData.cs
│   │   ├── MuseumExhibitSpotlights.cs
│   │   ├── MuseumGame.cs
│   │   ├── MuseumGame.Cutscene.cs
│   │   ├── MuseumGame.Effects.cs
│   │   ├── MuseumGame.UI.cs
│   │   ├── MuseumImportPreview.cs
│   │   ├── MuseumInspectBurst.cs
│   │   ├── MuseumInteractable.cs
│   │   ├── MuseumInteractionMarkers.cs
│   │   ├── MuseumInteriorLights.cs
│   │   ├── MuseumLampSwitch.cs
│   │   ├── MuseumLightingModes.cs
│   │   ├── MuseumPerfBenchmark.cs
│   │   ├── MuseumTarget.cs
│   │   ├── MuseumVisitorNPC.cs
│   │   ├── Editor/
│   │   │   ├── MuseumBuilder.cs
│   │   │   ├── MuseumEnvironmentBuilder.cs
│   │   │   └── MuseumVisitVerification.cs
│   │   ├── Shaders/
│   │   │   ├── MuseumFoliageDissolve.shadergraph
│   │   │   ├── MuseumFoliageWind.shadergraph
│   │   │   ├── MuseumLightCone.shadergraph
│   │   │   ├── MuseumPulse.shadergraph
│   │   │   ├── M_InteractionMarker.mat
│   │   │   ├── M_Pulse_AlarmRed.mat
│   │   │   └── M_Pulse_SecretBlue.mat
│   │   └── VFX/
│   │       ├── Mesh_LightCone.asset
│   │       ├── M_BushDissolve_A.mat / B / Flower
│   │       ├── M_LeafParticle.mat
│   │       ├── M_LightCone.mat
│   │       ├── M_ParticleGlowAdditive.mat
│   │       ├── T_Leaf.png
│   │       └── T_SoftGlow.png
│   ├── MuseumEnvironment/
│   │   ├── External/                     (137 file aset eksternal PBR, Mixamo, pohon, HDRI, audio)
│   │   │   ├── README.md
│   │   │   ├── asphalt/, concrete/, grass/, paving/, plaster_in/, plaster_out/, ...
│   │   │   ├── audio/                    (ambience_day.mp3, ambience_night.mp3)
│   │   │   ├── characters/               (Agent, Guard, Visitor FBX + animasi Idle/Walk/Run/Jump/Sit)
│   │   │   ├── hdri_sore/, hdri_malam/   (skybox HDRI 2K sore & malam)
│   │   │   └── models/                   (bench, lamp, nature_megakit, potted_plant, trash_bin)
│   │   ├── Materials/                    (41 material URP taman kota & lingkungan)
│   │   └── Textures/                     (34 tekstur prosedural & lingkungan)
│   ├── MuseumGenerated/
│   │   ├── building.glb, aula.glb, courtyard.glb, facade.glb, door.glb, ...  (11 file .glb)
│   │   ├── museum.json                   (database 8 ruang, 35 koleksi, 3 kuis, collider, lampu)
│   │   ├── MuseumVolume.asset            (post-processing Sore)
│   │   ├── MuseumVolume_Night.asset      (post-processing Malam)
│   │   ├── MuseumSky.mat, sky.png, quiz-map.png, tugas.png, MuseumMono.ttf
│   │   ├── Architecture/                 (4 mesh arsitektur & atap gabungan)
│   │   ├── Audio/
│   │   │   ├── music/                    (24 lagu daerah Nusantara .mp3)
│   │   │   └── sfx/                      (15 efek suara langkah, kuis, klik, dsb.)
│   │   ├── Phase1WorldUV/                (mesh bangunan dengan UV skala dunia)
│   │   ├── Phase3Foliage/                (mesh tanaman/daun fase 3)
│   │   ├── Phase4Characters/             (MuseumCharacter.controller + 68 material/tekstur NPC)
│   │   ├── Phase6Details/                (28 file plakat ruang, sign EXIT, decal dinding/paving, AC/CCTV)
│   │   ├── ReflectionProbes/             (16 cubemap .exr pantulan Sore & Malam)
│   │   └── ZFightFix/                    (47 mesh gabungan pencegah permukaan berkedip)
│   ├── Scenes/
│   │   ├── Museum.unity                  (scene utama permainan)
│   │   ├── MuseumImportTest.unity        (scene uji impor model Pinisi)
│   │   ├── SampleScene.unity             (scene contoh bawaan template Unity)
│   │   ├── Museum_LightingSettings.lighting
│   │   ├── Museum_ProbeBakingSet.asset + *.bytes  (data bake cahaya tidak langsung Sore & Malam)
│   │   └── Museum/
│   │       ├── LightingData.asset        (data pencahayaan ter-bake)
│   │       ├── OcclusionCullingData.asset (data peta objek tersembunyi di balik tembok)
│   │       └── ReflectionProbe-0.exr     (pantulan cahaya utama)
│   ├── Settings/
│   │   ├── PC_RPAsset.asset & PC_Renderer.asset          (setelan grafik PC)
│   │   ├── Mobile_RPAsset.asset & Mobile_Renderer.asset  (setelan grafik Mobile)
│   │   ├── DefaultVolumeProfile.asset & SampleSceneProfile.asset
│   │   └── UniversalRenderPipelineGlobalSettings.asset
│   └── TutorialInfo/                     (file panduan bawaan template URP Unity)
├── Docs/
│   ├── Optimasi.md                       (catatan ringkas hasil benchmark awal)
│   ├── Struktur-Proyek.md                (dokumen ini)
│   ├── Daftar-Optimasi.md                (daftar lengkap teknik optimasi proyek)
│   └── benchmarks/                       (4 file CSV hasil ukur performa F9)
├── Packages/
│   ├── manifest.json                     (daftar paket Unity yang terpasang)
│   └── packages-lock.json                (kunci versi paket agar sama di semua komputer)
├── ProjectSettings/                      (pengaturan proyek: layer, kualitas, input, build)
├── Tools/
│   └── MuseumExport/                     (alat Node.js untuk ekspor aset dari versi web Three.js)
├── .vscode/                              (pengaturan editor VS Code)
├── Library/                              (cache otomatis Unity — tidak di-commit ke Git)
├── Logs/                                 (catatan log otomatis Unity)
├── Temp/                                 (file sementara saat Unity Editor terbuka)
└── UserSettings/                         (tata letak jendela Editor milik masing-masing pengguna)
```

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## File di Root Proyek

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `box-eas.blend` | File sumber 3D Blender untuk peti oranye `SciFi_Crate_v2`. | Model peti mudah diedit ulang di Blender (warna, ukuran, bentuk) lalu diekspor ulang ke `.glb`. | Game di Unity tetap berjalan (karena Unity memakai `Assets/Models/box-eas.glb`), tetapi kamu tidak bisa mengedit ulang sumber Blender-nya. |
| `.gitignore` | Daftar folder/file yang tidak ikut diunggah ke Git (seperti `Library/`, `Temp/`, `Logs/`). | Ukuran repository Git tetap kecil, rapi, dan tidak bentrok antar anggota tim. | Ribuan file cache bergigabita ikut masuk ke Git, membuat push/pull sangat lambat dan sering konflik. |
| `.gitattributes` | Mengatur cara Git menangani file biner besar (Git LFS) seperti `.fbx` dan `.exr`. | File aset 3D/tekstur besar aman disimpan di Git LFS tanpa merusak file atau memperlambat repo. | File besar bisa ditolak GitHub/Git atau membuat ukuran riwayat Git membengkak drastis. |
| `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj`, `MuseumUnity.slnx` | File proyek C# yang dibuat otomatis Unity untuk VS Code / Visual Studio / Rider. | Autocomplete, pengecekan error kode, dan navigasi antar script di editor kode berjalan lancar. | Unity tetap bisa compile normal, dan Unity akan otomatis membuat ulang file ini saat editor kode dibuka. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Museum Script Utama

Folder `Assets/Museum/` berisi seluruh otak permainan (script C# yang berjalan saat game dimainkan).

### Inti Permainan, Data, dan Tampilan UI

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `MuseumGame.cs` | Pengendali utama permainan: gerakan jalan/lari/lompat (`WASD`, `Shift`, `Spasi`), kamera Orang Pertama/Ketiga (`V`), buka pintu, inspeksi koleksi, anti-tembus tembok, SMAA, dan alur progres. | Pemain bisa berjalan, menoleh, berinteraksi dengan koleksi, masuk ruang, dan menyelesaikan kunjungan. | **Game tidak bisa dimainkan sama sekali**; kamera diam, kontrol mati, dan seluruh sistem interaksi tidak berjalan. |
| `MuseumGame.Cutscene.cs` | Cutscene pembuka otomatis penuh (5 adegan tur museum: Fasad, Lobi/Pinisi, Ruang Wastra, Taman Tengah, Aula/Pusaka) dengan teks tutorial tiap area, transisi *fade-to-black*, progress bar emas, dan tombol `Lewati · Esc`. | Pemain langsung disambut tur sinematik keliling museum lengkap dengan panduan kontrol tanpa perlu membaca kotak dialog statis. | **Compile error** (bagian dari `partial class MuseumGame`); cutscene pengenalan awal tidak berjalan. |
| `MuseumGame.UI.cs` | Membangun seluruh antarmuka (UI): tutorial awal, badge `Esc Menu` kiri atas, crosshair, kartu info ruang, panel deskripsi koleksi, peta kuis interaktif, dan menu jeda (`Esc`). | Pemain mendapat panduan jelas, bisa baca info koleksi, main kuis peta, dan atur volume/sensitivitas mouse. | **Compile error** (karena bagian dari `partial class MuseumGame`), serta tidak ada UI, tutorial, maupun menu jeda. |
| `MuseumGame.Effects.cs` | Mengatur musik latar Nusantara, suara langkah kaki sesuai lantai (rumput/kayu/batu), riak kolam teratai, kunang-kunang halaman, kelopak bunga perayaan, dan cahaya prasasti rahasia. | Suasana terasa hidup dengan audio langkah realistis, musik tradisi, air bergerak, dan efek perayaan selesai. | **Compile error** (bagian dari `partial class MuseumGame`); tidak ada musik, suara langkah, maupun animasi riak air. |
| `MuseumData.cs` | Cetakan struktur data C# untuk membaca file `museum.json` (daftar ruang, koleksi, kuis, collider dinding, lampu). | `MuseumGame` dan `MuseumBuilder` dapat membaca seluruh data museum secara otomatis dari JSON. | **Compile error** di seluruh script yang membaca `museum.json`; semua ruangan, collider, dan koleksi gagal dimuat. |
| `MuseumTarget.cs` | Penanda pada collider tiap koleksi agar bisa dibidik kursor/crosshair dan diklik untuk diperiksa. | Saat diarahkan ke koleksi, objek menyala dan muncul prompt `E / Klik Periksa`. | Koleksi dan lukisan tidak bisa disorot, diklik, atau diperiksa sama sekali. |
| `MuseumInteractable.cs` | Kelas induk untuk objek dunia selain koleksi yang bisa dipakai dengan tombol `E` (contohnya sakelar lampu taman). | Sistem mudah memilih objek terdekat di depan pemain untuk memunculkan prompt tombol `E`. | Script turunannya (`MuseumLampSwitch`) akan compile error dan objek interaktif lingkungan tidak bisa dipakai. |
| `MuseumImportPreview.cs` | Memutar penanda sumbu di scene uji `MuseumImportTest.unity`. | Memudahkan pengecekan orientasi impor model 3D pada scene test. | Hanya memengaruhi `MuseumImportTest.unity` (scene utama `Museum.unity` tidak terpengaruh). |

### Karakter Pemain dan NPC Pengunjung

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `MuseumAvatar.cs` | Menggerakkan tubuh karakter pemain (baik model Humanoid/Mixamo maupun rig low-poly cadangan) mengikuti posisi & arah jalan, serta menyembunyikan tubuh di mode First-Person/Inspect. | Di mode Orang Ketiga (`V`), pemain melihat sosok orang yang berjalan, berlari, dan melompat mulus. | Kamera kembali hanya melayang tanpa tubuh karakter saat berganti ke mode Orang Ketiga. |
| `MuseumCharacterRig.cs` | Pembuat karakter low-poly prosedural (kepala, badan, tangan, kaki, ransel + animasi jalan/duduk) sebagai cadangan jika tidak ada model FBX/Animator. | Karakter tetap muncul dan beranimasi meskipun aset FBX karakter belum terpasang. | Jika `MuseumAvatar` atau `MuseumVisitorNPC` tidak menemukan Animator FBX, karakter tidak muncul (dan memicu compile error karena direferensikan). |
| `MuseumVisitorNPC.cs` | Mengatur perilaku NPC pengunjung: berjalan mengikuti rute (waypoint), berhenti sejenak mengamati, atau duduk santai di bangku taman. | Halaman taman dan dalam museum terasa ramai dan hidup dengan pengunjung yang bergerak alami. | Semua NPC di scene berdiri kaku seperti patung atau tidak muncul sama sekali. |

### Pencahayaan, Kamera, Atmosfer, dan Efek Interaktif

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `MuseumLightingModes.cs` | Mengatur perpindahan halus suasana **Sore ↔ Malam** (tombol `L`): matahari/bulan, skybox HDRI, kabut, lampu jalan malam, blending cahaya bake APV, dan swap Reflection Probe. | Pemain bisa ganti suasana sore dan malam dengan mulus, lampu otomatis menyala saat malam dan mati saat sore. | Tombol `L` tidak berfungsi; suasana terkunci di satu waktu saja dan lampu malam tidak terkontrol. |
| `MuseumInteriorLights.cs` | Mengatur lampu-lampu ruangan museum: mematikan lampu yang lebih jauh dari 20 m dan hanya memberi bayangan lembut (*soft shadow*) pada 2 lampu terdekat. | Ruangan tetap terang dan punya bayangan realistis sambil menjaga FPS tetap tinggi. | Semua lampu interior menyala terus bersamaan dengan/tanpa bayangan sehingga ruangan gelap atau FPS anjlok. |
| `MuseumExhibitSpotlights.cs` | Mengatur lampu sorot (*spotlight*) dan kerucut cahaya di atas koleksi utama, mematikan yang jaraknya > 18 m, dan memperkuat efek saat malam. | Koleksi utama tersorot dramatis bak museum sungguhan namun tetap ringan karena ada pembatasan jarak. | Sorotan koleksi tetap menyala dari jarak jauh (boros performa) dan tidak menyesuaikan terang-gelap saat malam. |
| `MuseumCameraFocus.cs` | Mengatur efek blur latar belakang (*Depth of Field*): efek Bokeh saat mengamati koleksi, blur Gaussian saat buka menu jeda, dan mati total saat berjalan biasa. | Tampilan inspeksi koleksi dan menu terlihat sinematik/profesional tanpa membebani performa saat jalan. | Tidak ada efek blur fokus saat melihat koleksi atau membuka menu jeda (tampilan tetap tajam biasa). |
| `MuseumAmbientAudio.cs` | Memutar suara suasana alam sore & malam secara halus, otomatis meredam suara (*low-pass filter*) saat pemain masuk ke dalam gedung, plus partikel daun gugur. | Masuk-keluar ruangan terasa nyata secara akustik (luar terang/jelas, dalam gedung meredam hangat). | Suasana luar dan dalam gedung terasa hening tanpa suara lingkungan sore/malam dan tanpa daun melayang. |
| `MuseumAmbientVFX.cs` | Menghubungkan jumlah partikel kunang-kunang malam ke mode Sore/Malam (nol di siang/sore, aktif di malam). | Taman berkilau hangat oleh kunang-kunang hanya saat malam hari dan hemat performa saat sore. | Kunang-kunang menyala terus di siang hari (terlihat aneh) atau tidak pernah muncul sama sekali. |
| `MuseumBushSway.cs` | Membuat semak taman bergoyang pelan ditiup angin dan sedikit menyingkir alami saat tersenggol tubuh pemain. | Tanaman terasa hidup dan responsif ketika dilewati. | Semak taman diam kaku seperti plastik keras. |
| `MuseumBushDissolve.cs` | Script efek semak larut/hilang lalu tumbuh lagi saat disentuh (versi lama sebelum diganti `MuseumBushSway`). | Tersedia jika ada semak tertentu yang memakai shader `MuseumFoliageDissolve`. | Tidak berdampak pada gameplay utama karena semak utama kini memakai `MuseumBushSway`. |
| `MuseumInspectBurst.cs` | Memainkan efek percikan emas, cincin cahaya, dan kilatan singkat saat suatu koleksi selesai diamati atau lukisan ditemukan. | Pemain mendapat umpan balik visual yang memuaskan setiap kali mencatat koleksi baru. | Tidak ada efek percikan perayaan saat koleksi tercatat (progres tetap berjalan normal). |
| `MuseumInteractionMarkers.cs` | Memunculkan berlian melayang yang berdenyut di atas setiap koleksi, lalu berubah menjadi hijau tenang setelah koleksi dicatat. | Pemain langsung tahu koleksi mana yang bisa diperiksa dan mana yang sudah selesai dicek. | Pemain harus mencari sendiri benda mana yang bisa diklik dan sulit membedakan mana yang sudah diperiksa. |
| `MuseumLampSwitch.cs` | Membuat lampu taman/jalan bisa dinyalakan dan dimatikan oleh pemain dengan tombol `E` lengkap dengan efek kedip lampu neon & suara klik. | Lingkungan sekitar terasa lebih interaktif karena pemain bisa mematikan/menyalakan lampu taman. | Lampu taman hanya jadi pajangan statis, tidak bisa dinyalakan/dimatikan secara manual. |
| `MuseumPerfBenchmark.cs` | Alat pengukur performa otomatis (tekan `F9` di Play Mode): kamera berpindah ke 3 titik tetap lalu menyimpan hasil FPS, draw calls, dan segitiga ke file CSV. | Performa sebelum dan sesudah optimasi bisa diukur secara objektif dan diulang kapan saja. | Game berjalan normal, tetapi kamu tidak punya alat ukur otomatis (`F9`) untuk laporan performa. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Museum Editor

Script di `Assets/Museum/Editor/` **hanya berjalan di dalam Unity Editor** (tidak ikut masuk ke hasil build game).

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `MuseumBuilder.cs` | Menyediakan menu **Museum → Build imported scenes** dan **Capture comparison screenshots** untuk membangun ulang `Museum.unity` dan `MuseumImportTest.unity` dari aset `MuseumGenerated/`. | Scene museum bisa dibangun ulang otomatis dalam 1 klik jika ada ekspor aset baru. | Game yang sudah ada di `Museum.unity` tetap berjalan, tetapi menu build ulang otomatis dari JSON/GLB hilang. |
| `MuseumEnvironmentBuilder.cs` | Membangun Taman Kota Modern (pagar besi, jalan aspal, zebra cross, gedung latar, bangku, pergola), menerapkan perbaikan non-destruktif (zebra cross & sembunyikan loket), dan menempatkan `BoxEAS_Crate` di Taman Tengah. | Lingkungan luar mudah dibangun/diperbarui lewat menu **Museum → ...** tanpa merusak aset manual. | Scene yang sudah tersimpan tetap utuh, tetapi menu pembangun lingkungan & penempatan otomatis `box-eas` tidak tersedia lagi. |
| `MuseumVisitVerification.cs` | Menyediakan menu **Museum → Verify full visit in Play Mode** untuk menguji otomatis seluruh alur game (8 ruang, 17 koleksi, 3 kuis, 18 lukisan, rahasia). | Memudahkan verifikasi bahwa tidak ada bug alur permainan setelah mengubah kode. | Permainan normal tidak terpengaruh, hanya fitur uji otomatis di Editor yang hilang. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Museum Shaders dan VFX

| Folder / File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Shaders/MuseumLightCone.shadergraph` & `VFX/M_LightCone.mat` & `Mesh_LightCone.asset` | Shader & mesh kerucut cahaya sorot (*fake volumetric light*) transparan dengan efek debu melayang di atas koleksi. | Sorotan lampu koleksi tampak dramatis seperti berkas cahaya asli namun sangat ringan di GPU. | Sorotan koleksi berubah merah muda (*missing shader*) atau hilang sama sekali. |
| `Shaders/MuseumPulse.shadergraph` & `M_InteractionMarker.mat`, `M_Pulse_AlarmRed.mat`, `M_Pulse_SecretBlue.mat` | Shader denyut cahaya & kilau tepi (*fresnel rim*) untuk penanda berlian koleksi, lampu indikator, dan penanda rahasia. | Penanda objek interaktif terlihat jelas, modern, dan mudah dikenali pemain. | Penanda koleksi berubah menjadi warna magenta/pink error di Unity. |
| `Shaders/MuseumFoliageWind.shadergraph` | Shader goyangan daun oleh angin langsung di GPU. | Dedaunan pohon/tanaman bergerak lembut oleh angin dengan beban CPU hampir nol. | Dedaunan menjadi diam atau material daun rusak (magenta). |
| `Shaders/MuseumFoliageDissolve.shadergraph` & `VFX/M_BushDissolve_*.mat` | Shader efek larut bertepi cahaya untuk semak interaktif (digunakan oleh `MuseumBushDissolve`). | Efek semak larut bekerja halus jika dipakai pada objek semak. | Material `M_BushDissolve_*` menjadi rusak jika ada objek yang memakainya. |
| `VFX/M_LeafParticle.mat`, `T_Leaf.png`, `M_ParticleGlowAdditive.mat`, `T_SoftGlow.png` | Material dan gambar tekstur untuk partikel daun gugur, kunang-kunang, dan percikan cahaya inspeksi. | Partikel daun berbentuk daun sungguhan dan cahaya kunang-kunang tampak bulat lembut. | Partikel berubah menjadi kotak-kotak putih/pink polos yang mengganggu visual. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Models

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `pinisi.glb` | Model 3D kapal tradisional Pinisi (1,6 MB) yang menjadi pajangan utama di Lobi. | Kapal Pinisi tampil utuh di Lobi maupun scene uji impor. | Pajangan utama di Lobi hilang atau referensi prefab terputus. |
| `box-eas.glb` | Model 3D peti `SciFi_Crate_v2` (0,84 MB) hasil ekspor bersih dari `box-eas.blend` dengan tekstur oranye & garis hazard yang sudah di-bake. | Peti oranye kecil dengan rangka hitam & neon cyan tampil rapi di sudut Taman Tengah (bisa dibuka di Windows & macOS tanpa Blender). | Objek `BoxEAS_Crate` di Taman Tengah menjadi hilang (*Missing Prefab*). |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets MuseumEnvironment

Folder ini menyimpan seluruh aset visual & audio pembentuk **suasana sekitar museum** (Taman Kota Modern & aset realistis eksternal).

| Subfolder | Jumlah | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|---|
| `External/asphalt`, `concrete`, `grass`, `paving`, `plaster_in`, `plaster_out`, `roof_tiles`, `tiles`, `velvet`, `wood_dark`, `wood_floor`, `ceiling` | Tekstur PBR | Tekstur permukaan nyata (warna, normal, roughness/smoothness) untuk dinding museum, genteng, lantai, aspal, rumput, dan trotoar. | Permukaan gedung, jalan, dan lantai terlihat realistis bertekstur, bukan warna datar seperti plastik. | Permukaan dinding/jalan/lantai kehilangan tekstur (jadi polos atau ungu/abu-abu). |
| `External/characters/` | 10 file FBX | Model 3D orang realistis (`Agent`, `Guard`, `Visitor-Male`, `Visitor-Female1/2`) beserta 5 klip animasi (`BreathingIdle`, `Walking`, `Running`, `Jump`, `SittingIdle`). | Karakter pemain dan NPC pengunjung terlihat seperti manusia sungguhan dengan animasi jalan, lari, lompat, dan duduk. | Karakter hilang atau kembali memakai bentuk kotak/low-poly sederhana. |
| `External/models/` | 5 folder model | Model 3D properti taman: `nature_megakit` (16 jenis pohon, palem, semak, bunga), `bench` (bangku), `lamp` (lampu jalan), `potted_plant` (tanaman pot), `trash_bin` (tong sampah). | Taman luar museum terlihat rindang, modern, dan realistis. | Pohon, lampu jalan, bangku, dan tanaman di halaman luar hilang dari scene. |
| `External/hdri_sore/` & `External/hdri_malam/` | 4 file HDRI 2K | Gambar langit 360° resolusi 2K untuk suasana sore berawan dan malam berbintang. | Langit sore & malam tampak nyata dan memantul secara alami pada permukaan kaca/logam. | Langit menjadi kosong/abu-abu standar Unity dan pencahayaan langit hilang. |
| `External/audio/` | 2 file MP3 | Audio suasana alam (`ambience_day.mp3` & `ambience_night.mp3`) yang disetel *Streaming* dari disk. | Terdengar suara suasana sore/malam yang hidup dan otomatis meredam saat masuk gedung. | Tidak ada suara latar suasana alam di luar maupun di dalam museum. |
| `External/README.md` | 1 file | Catatan panduan sumber aset PBR eksternal (Poly Haven / ambientCG, lisensi CC0). | Memudahkan dokumentasi kredit aset dan penggantian tekstur di masa depan. | Tidak memengaruhi game; hanya catatan referensi tim yang hilang. |
| `Materials/` | 41 file `.mat` | Kumpulan material URP untuk taman kota, gedung latar, jalan aspal, pagar besi, bangku, dan lampu jalan. | Seluruh objek luar ruangan punya warna, pantulan, dan nyala lampu yang seragam & hemat memori. | Objek taman kota dan gedung latar berubah warna pink error (*Missing Material*). |
| `Textures/` | 34 file gambar | Tekstur pelengkap lingkungan & tekstur prosedural yang sudah dioptimasi (maks 512 px, mipmap). | Detail visual permukaan lingkungan tampil tajam dan hemat bandwidth GPU. | Material yang memakai tekstur ini kehilangan motif permukaannya. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets MuseumGenerated

Folder ini menyimpan aset inti bangunan museum, koleksi budaya, audio, dan hasil pemrosesan tiap fase peningkatan visual.

| File / Subfolder | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `building.glb`, `aula.glb`, `courtyard.glb`, `facade.glb`, `door.glb`, `exhibits.glb`, `outdoor.glb`, `garden.glb`, `stone.glb`, `booth.glb`, `import-test.glb` | 11 modul 3D utama bangunan museum, pintu berengsel, 35 koleksi pameran, taman tengah, dan batu prasasti. | Seluruh arsitektur museum Joglo/Nusantara dan 35 artefak budaya tampil lengkap. | Bangunan museum, pintu, dan seluruh koleksi pameran hilang dari scene. |
| `museum.json` | Data pusat museum: batas halaman, 8 ruangan, info 35 koleksi, koordinat 3 kuis peta, collider dinding, dan daftar 24 lagu. | Permainan tahu lokasi tiap ruangan, teks deskripsi koleksi, jawaban kuis, dan tembok penghalang. | **Game langsung error saat mulai** (`NullReferenceException` / JSON kosong) — tidak bisa berjalan. |
| `MuseumVolume.asset` & `MuseumVolume_Night.asset` | Profil post-processing URP untuk mode Sore & Malam (Tonemapping ACES, Bloom clamp 4.5, Vignette, Color Adjustments, White Balance). | Warna gambar terlihat sinematik seperti film, lampu berpendar lembut tanpa glitch cahaya putih di Windows. | Visual tampak pucat/mentah tanpa bloom, tanpa koreksi warna sore/malam, dan kontras datar. |
| `quiz-map.png`, `tugas.png`, `MuseumSky.mat`, `sky.png`, `MuseumMono.ttf`, `IBM-Plex-OFL.txt` | Gambar peta Indonesia untuk kuis tebak asal, dokumen rahasia prasasti, skybox dasar, dan font UI. | Peta kuis terbaca jelas, rahasia prasasti bisa dibuka, dan teks UI rapi. | Peta kuis/dokumen rahasia menjadi kotak putih kosong; teks fallback ke font bawaan Unity. |
| `Audio/music/` (24 file `.mp3`) & `Audio/sfx/` (15 file `.mp3`) | 24 lagu daerah Nusantara dan 15 efek suara (langkah rumput/kayu/lantai, blip dialog, jawaban kuis, selesai). | Pengalaman kunjungan terasa kental nuansa Nusantara dan interaktif secara audio. | Museum menjadi sunyi tanpa musik daerah maupun suara langkah kaki. |
| `Architecture/` (4 file `.asset`) | Mesh tambahan hasil fase arsitektur (atap, jembatan jalur, display, detail arsitektur). | Detail atap, bingkai, dan jalur taman tampil lebih kaya dan menyatu. | Bagian arsitektur tambahan di scene kehilangan mesh-nya (tak terlihat). |
| `Phase1WorldUV/` (1 file `.asset`) | Mesh bangunan museum yang UV-nya sudah diskala dunia (1 unit UV = 1 meter). | Tekstur plester dinding & lantai tidak melar/gepeng dan tampil rapi di semua ukuran tembok. | Tembok yang memakai mesh ini hilang atau tekstur kembali melar. |
| `Phase3Foliage/` (1 file `.asset`) | Mesh tanaman/daun gabungan hasil fase foliase. | Tanaman hias dan semak tampil rapi dan ringan. | Sebagian tanaman/foliase di taman menjadi tidak terlihat. |
| `Phase4Characters/` (69 file) | `MuseumCharacter.controller` (mesin animasi Idle/Walk/Run/Jump/Sit) plus material & variasi warna baju/rambut NPC. | Pemain dan NPC bisa berganti animasi mulus dan berpakaian beragam (tidak kembar semua). | Karakter berhenti beranimasi (pose T-pose/kaku) dan material baju berubah pink. |
| `Phase6Details/` (28 file) | Plakat nama 7 ruangan, peta denah lantai (`Museum_FloorPlan`), sign `EXIT`, decal noda tembok/paving, material AC & CCTV. | Interior museum terlihat realistis seperti gedung museum asli yang terawat. | Plakat ruangan, sign EXIT, dan decal noda dinding/lantai hilang atau jadi pink. |
| `ReflectionProbes/` (16 file `.exr`) | Hasil bake pantulan lingkungan untuk 8 area (Lobi, Aula, Galeri, Eksterior, dll.) masing-masing versi Sore & Malam. | Kaca, logam, dan lantai memantulkan ruangan sesuai waktu sore maupun malam tanpa menghitung ulang real-time. | Permukaan kaca/logam kehilangan pantulan akurat dan tampak kusam/gelap. |
| `ZFightFix/` (47 file `.asset`) | Mesh bangunan gabungan yang sudah dirapikan agar tidak ada dua permukaan bertumpuk (*z-fighting*). | Dinding dan lantai bersih, tidak ada garis-garis berkedip saat kamera bergerak. | Bagian dinding/lantai yang merujuk ke mesh ini hilang atau kembali berkedip (*z-fighting*). |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Scenes

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Museum.unity` | Scene utama permainan (12 MB) yang memuat seluruh susunan gedung, taman kota, koleksi, NPC, kamera, lampu, dan `BoxEAS_Crate`. | Inilah dunia museum yang dibuka saat menekan **Play** atau di-build menjadi aplikasi. | Tidak ada scene museum utama untuk dimainkan (harus rebuild dari awal dan penataan manual hilang). |
| `MuseumImportTest.unity` | Scene uji coba skala & arah impor kapal Pinisi. | Bisa dipakai mengetes akurasi impor `.glb` kapan saja. | Scene utama `Museum.unity` sama sekali tidak terpengaruh. |
| `SampleScene.unity` | Scene contoh bawaan saat membuat proyek Unity baru. | Referensi kosong bawaan template. | Tidak berpengaruh sama sekali terhadap game museum. |
| `Museum_LightingSettings.lighting` | Preset pengaturan bake pencahayaan Unity untuk scene `Museum`. | Pengaturan kualitas bake pencahayaan tersimpan rapi jika ingin bake ulang. | Pencahayaan yang sudah di-bake tetap jalan, tetapi kalau mau bake ulang harus atur parameter dari nol. |
| `Museum_ProbeBakingSet.asset` & `*.bytes` (Sore & Malam) | Data bake **Adaptive Probe Volumes (APV)** untuk cahaya pantulan tidak langsung (*indirect lighting*) skenario Sore dan Malam (~14 MB). | Cahaya pantulan di dalam ruangan & luar ruangan terasa lembut, alami, dan bisa beralih Sore↔Malam tanpa lag. | Ruangan dalam menjadi gelap datar/kasar karena kehilangan cahaya pantulan tidak langsung (GI). |
| `Museum/LightingData.asset` | Pengikat data pencahayaan bake ke scene `Museum.unity`. | Unity langsung memuat hasil bake cahaya dan probe saat scene dibuka. | Data bake cahaya & probe tidak terbaca oleh scene (pencahayaan tampak mentah). |
| `Museum/OcclusionCullingData.asset` | Peta data **Occlusion Culling** (836 KB) yang mencatat objek mana saja yang tertutup tembok dari sudut pandang tertentu. | GPU tidak membuang tenaga merender ruangan/koleksi di balik tembok — **FPS naik signifikan**. | Seluruh benda di belakang tembok tetap digambar GPU sehingga draw calls naik & FPS turun. |
| `Museum/ReflectionProbe-0.exr` | Tekstur cubemap pantulan dasar di scene `Museum`. | Memberikan data pantulan cadangan/utama bagi objek mengilap. | Pantulan pada probe tersebut hilang (jadi hitam/skybox polos). |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets Settings

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `PC_RPAsset.asset` | Pengaturan utama pipeline URP untuk PC: Forward+, HDR 64-bit, MSAA Off (pakai SMAA), 3 Shadow Cascade 55 m, SRP Batcher, APV, LOD Cross-Fade. | Grafik tajam, FPS optimal, dan bebas bug titik cahaya putih di Windows. | Unity kehilangan konfigurasi URP PC; tampilan bisa rusak/pink atau jatuh ke kualitas rendah. |
| `PC_Renderer.asset` | Daftar fitur render PC: mode **Forward+**, **SSAO** (bayangan sudut/celah), dan **Decal ScreenSpace**. | Sudut dinding tampak berdimensi (SSAO) dan decal dinding/paving tampil bersih tanpa artefak di Windows. | Tidak ada bayangan sudut (SSAO mati), decal hilang, atau kamera gagal merender. |
| `Mobile_RPAsset.asset` & `Mobile_Renderer.asset` | Pengaturan URP yang lebih ringan jika proyek suatu saat di-build ke perangkat Mobile. | Siap dipakai untuk profil kualitas ringan/mobile. | Tidak memengaruhi PC; hanya profil Mobile yang hilang. |
| `UniversalRenderPipelineGlobalSettings.asset` | Pengaturan global URP (shader default, strip shader, tekstur noise/bayer). | Shader dan fitur standar URP bekerja konsisten di seluruh scene. | Unity akan membuat ulang pengaturan default baru (beberapa setelan global bisa kembali ke awal). |
| `DefaultVolumeProfile.asset` & `SampleSceneProfile.asset` | Profil post-processing cadangan/bawaan template. | Menjadi fallback jika tidak ada Volume khusus di scene. | Scene `Museum.unity` tetap normal karena memakai `MuseumVolume.asset` & `MuseumVolume_Night.asset`. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Assets TutorialInfo dan Input

| File / Folder | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Assets/InputSystem_Actions.inputactions` | Peta aksi tombol bawaan Unity New Input System. | Referensi standar Input System tersedia jika ingin menambah dukungan gamepad/remapping. | Kontrol `MuseumGame` tetap bekerja (karena membaca `Keyboard.current` & `Mouse.current` langsung). |
| `Assets/TutorialInfo/` & `Assets/Readme.asset` | File panduan bawaan template URP Unity 6. | Hanya menampilkan halaman welcome URP di Inspector. | Sama sekali tidak memengaruhi game museum (aman dihapus jika ingin bersih-bersih). |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Folder Docs

| File / Folder | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Docs/Struktur-Proyek.md` | Peta lengkap struktur folder, file, dan fungsi proyek (dokumen ini). | Tim & penguji cepat paham peran tiap file di proyek. | Game tetap jalan, tetapi dokumentasi peta proyek tidak tersedia. |
| `Docs/Daftar-Optimasi.md` | Daftar menyeluruh seluruh teknik optimasi beserta efek ada/tidaknya dan data benchmark. | Memudahkan penulisan laporan, presentasi, dan pemeliharaan performa. | Game tetap jalan, tetapi catatan teknis optimasi tidak terdokumentasi rapi. |
| `Docs/Optimasi.md` | Ringkasan awal eksperimen optimasi dan target FPS di MacBook Air M2. | Menyimpan catatan ringkas tahap optimasi pertama. | Tidak memengaruhi game; informasinya sudah dirangkum lebih lengkap di `Daftar-Optimasi.md`. |
| `Docs/benchmarks/*.csv` (4 file) | Data mentah angka FPS, draw calls, SetPass, segitiga, dan shadow casters sebelum & sesudah optimasi. | Menjadi bukti nyata terukur bahwa optimasi berhasil menurunkan beban GPU/CPU. | Game tetap jalan, tetapi bukti data mentah benchmark hilang. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Folder Packages dan ProjectSettings

| Folder / File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Packages/manifest.json` | Daftar paket penting proyek: `URP`, `glTFast`, `Input System`, `Meshopt`, `uGUI`, dan `com.coplaydev.unity-mcp`. | Saat proyek dibuka di komputer lain, Unity otomatis mengunduh seluruh paket yang dibutuhkan. | **Proyek gagal compile total** (error URP, file `.glb` tidak terbaca, input tidak dikenali, MCP hilang). |
| `Packages/packages-lock.json` | Mengunci versi persis semua paket beserta dependensinya. | Semua anggota tim (Windows & macOS) memakai versi paket yang 100% sama. | Unity akan mencari ulang versi terbaru yang kadang memicu perbedaan perilaku antar komputer. |
| `ProjectSettings/` | Konfigurasi proyek Unity: versi Editor (`ProjectVersion.txt`), nama Layer (termasuk Layer 8 `Obstacle`), pengaturan Kualitas, Grafik, Audio, Tag, dan daftar Scene Build. | Collider halangan (Layer 8 `Obstacle`), kualitas PC URP, dan scene build langsung bekerja benar. | **Collider lingkungan gagal menahan pemain** (Layer 8 hilang), URP terputus, dan pengaturan build kosong. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Folder Tools MuseumExport

| File | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `export.mjs`, `export-page.mjs`, `three-runtime.tgz` | Skrip Node.js untuk mengekspor bangunan & koleksi dari proyek web Three.js menjadi `.glb` + `museum.json` di `Assets/MuseumGenerated/`. | Jika sumber proyek web berubah, aset Unity bisa diekspor ulang otomatis. | Proyek Unity yang sekarang tetap berjalan normal 100% karena semua hasil ekspornya sudah ada di `Assets/MuseumGenerated/`. |
| `verify-layout.mjs`, `verify-web.mjs`, `README.md` | Pembuat rute uji otomatis (`visit-route.json`) dan panduan ekspor ulang. | Memudahkan pengujian otomatis kecocokan versi web dan Unity. | Tidak memengaruhi game Unity secara langsung; hanya alat bantu ekspor/uji yang hilang. |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Folder Otomatis Unity dan IDE

Folder-folder ini dibuat otomatis oleh Unity / editor kode dan **tidak perlu diedit manual**.

| Folder | Kegunaan | Jika Ada (Efeknya) | Jika Tidak Ada (Efeknya) |
|---|---|---|---|
| `Library/` | Cache hasil impor aset, shader ter-compile, dan paket lokal Unity. | Membuka proyek Unity berlangsung cepat (hitungan detik) karena tidak perlu mengimpor ulang semuanya. | Tidak berbahaya — Unity otomatis membangunnya lagi dari awal saat proyek dibuka (hanya perlu tunggu beberapa menit). |
| `Temp/` | File sementara saat Unity Editor sedang aktif (termasuk `UnityLockfile`). | Mencegah 2 jendela Unity membuka proyek yang sama secara bersamaan agar file tidak korup. | Otomatis dibuat saat Unity dibuka dan otomatis dihapus saat Unity ditutup. |
| `Logs/` | Catatan log paket dan proses internal Unity. | Berguna saat melacak penyebab error impor paket. | Tidak berpengaruh pada game; otomatis dibuat ulang Unity. |
| `UserSettings/` | Posisi jendela Hierarchy/Inspector/Scene dan preferensi pribadi Editor. | Tata letak layar Unity Editor terbuka sesuai kebiasaanmu terakhir kali. | Unity hanya kembali ke tata letak jendela standar (*Default Layout*). |
| `.vscode/` | Pengaturan ekstensi dan debugger untuk Visual Studio Code. | Debugging C# di VS Code langsung siap pakai. | Tidak memengaruhi Unity sama sekali. |

[↑ Kembali ke Daftar Isi](#daftar-isi)
