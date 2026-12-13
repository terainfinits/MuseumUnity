# Daftar Optimasi Proyek Museum Interaktif 3D

Dokumen ini merangkum seluruh teknik optimasi yang diterapkan pada proyek Unity **MuseumUnity** agar tetap lancar (target 60 FPS, batas aman 30 FPS) meski memiliki banyak bangunan, pepohonan, 12 NPC, 35 koleksi, dan mode Sore/Malam.

Semua penjelasan ditulis dengan **bahasa sederhana**, lengkap dengan **efek jika optimasi ada** dan **efek jika optimasi tidak ada** (dimatikan atau dihapus).

---

## Daftar Isi

- [Ringkasan Cepat Optimasi Utama](#ringkasan-cepat-optimasi-utama)
- [Pencahayaan yang Sudah Dihitung Sebelumnya atau Baked](#pencahayaan-yang-sudah-dihitung-sebelumnya-atau-baked)
- [Menyembunyikan Objek yang Tertutup atau Jauh atau Culling](#menyembunyikan-objek-yang-tertutup-atau-jauh-atau-culling)
- [Menggabungkan Penggambaran Objek atau Batching](#menggabungkan-penggambaran-objek-atau-batching)
- [Optimasi Bentuk 3D Low Poly dan LOD](#optimasi-bentuk-3d-low-poly-dan-lod)
- [Optimasi Bayangan dan Efek Cahaya](#optimasi-bayangan-dan-efek-cahaya)
- [Lazy Loading Audio Streaming dan Hemat Memori](#lazy-loading-audio-streaming-dan-hemat-memori)
- [Optimasi Tekstur Shader dan Grafik URP](#optimasi-tekstur-shader-dan-grafik-urp)
- [Optimasi Kode CPU dan Tabrakan Fisika](#optimasi-kode-cpu-dan-tabrakan-fisika)
- [Hasil Pengukuran Performa atau Benchmark Nyata](#hasil-pengukuran-performa-atau-benchmark-nyata)
- [Rekomendasi Optimasi Lanjutan yang Belum Diterapkan](#rekomendasi-optimasi-lanjutan-yang-belum-diterapkan)

---

## Ringkasan Cepat Optimasi Utama

| Kategori | Contoh yang Sudah Diterapkan di Proyek | Dampak Terbesar |
|---|---|---|
| **Baked Lighting** | Adaptive Probe Volumes (Sore & Malam), 16 Reflection Probe, Bake tekstur `box-eas.glb` | Cahaya pantulan & kaca tetap realistis tanpa menghitung ulang tiap frame |
| **Culling** | Occlusion Culling (Umbra), Distance Culling lampu (18 m, 20 m, 45 m), DoF & kunang-kunang bersyarat | GPU tidak menggambar ruangan di balik tembok atau menyalakan lampu yang jauh |
| **Batching** | Static Batching (1.395 objek), SRP Batcher, `MaterialPropertyBlock`, 1 mesh untuk 35 penanda | Draw calls turun **71%–80%** |
| **Bayangan** | 4.109 objek kecil tanpa bayangan, 3 Shadow Cascade (55 m), maksimal 2 lampu interior berbayangan | Jumlah pembuat bayangan (*shadow casters*) turun **72%–74%** |
| **Geometri** | Model low-poly, 52 `LODGroup` + Cross-Fade, `Meshopt`, pembuangan 8 mesh WIP Blender | Jumlah segitiga yang digambar turun **27%–40%** |
| **Lazy Loading & Memori** | Audio `preloadAudioData: 0`, streaming ambience dari disk (`loadType: 2`), UI dibuat saat dibuka saja | RAM lebih hemat dan waktu buka scene lebih cepat |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Pencahayaan yang Sudah Dihitung Sebelumnya atau Baked

*Baked* artinya cahaya pantulan dihitung sekali saat di Editor lalu disimpan ke file. Saat game berjalan, komputer tinggal membaca hasilnya — jauh lebih ringan daripada menghitung pantulan cahaya terus-menerus 60 kali per detik.

### 1. Adaptive Probe Volumes atau APV Dua Skenario Sore dan Malam
- **Penjelasan sederhana**: Cahaya pantulan lembut dari tembok, lantai, dan langit sudah di-bake untuk dua kondisi (**Sore** dan **Malam**) memakai band rendah yang hemat memori (`SHBands: L1`, batas memori 1024 MB / blending 256 MB). Saat tombol `L` ditekan, Unity mencampur kedua hasil bake secara halus.
- **Lokasi**: `Assets/Scenes/Museum_ProbeBakingSet.asset` (+ file `*.bytes` Sore/Malam), `Assets/Settings/PC_RPAsset.asset`, `Assets/Museum/MuseumLightingModes.cs`.
- **Jika Ada (Efeknya)**: Ruangan dalam museum tampak lembut dan realistis di mode Sore maupun Malam dengan beban GPU sangat kecil; transisi Sore↔Malam tetap mulus.
- **Jika Tidak Ada (Efeknya)**: Kamu harus memilih antara dua hal buruk — ruangan dalam tampak gelap, datar, dan kaku (tanpa cahaya pantulan), **atau** menyalakan cahaya pantulan *real-time* yang langsung membuat FPS anjlok berat di laptop.

### 2. Baked Reflection Probes Sore dan Malam
- **Penjelasan sederhana**: Pantulan ruangan pada permukaan kaca, logam, dan lantai sudah dipotret sebelumnya menjadi 16 gambar 360° (8 ruangan × versi Sore & Malam) lalu disimpan dalam *Reflection Probe Atlas* + *Box Projection*. Saat pindah Sore↔Malam, script cukup menukar gambar pantulannya.
- **Lokasi**: `Assets/MuseumGenerated/ReflectionProbes/` (16 file `.exr`), `Assets/Scenes/Museum/ReflectionProbe-0.exr`, `MuseumLightingModes.cs`.
- **Jika Ada (Efeknya)**: Kaca, logam, dan keramik memantulkan sekitar secara akurat sesuai waktu sore atau malam dengan biaya komputasi hampir nol.
- **Jika Tidak Ada (Efeknya)**: Jika diganti *Realtime Reflection Probe*, GPU harus merender ulang 6 arah kamera setiap frame per probe sehingga FPS langsung jatuh drastis; jika dimatikan total, bahan logam/kaca tampak kusam atau gelap.

### 3. Baking Material Prosedural Blender ke Tekstur Statis
- **Penjelasan sederhana**: Peti `box-eas.blend` awalnya memakai rumus shader prosedural Blender (`Noise` dan `Wave` untuk cat oranye berkarat & garis hazard). Rumus tersebut sudah di-bake menjadi gambar tekstur 1024×1024 lalu ditanam di `Assets/Models/box-eas.glb`.
- **Lokasi**: `Assets/Models/box-eas.glb`.
- **Jika Ada (Efeknya)**: Warna oranye & garis hazard langsung tampil persis seperti di Blender, ringan dibaca GPU Unity (cukup baca gambar biasa), dan bisa dibuka di Windows maupun macOS tanpa butuh Blender.
- **Jika Tidak Ada (Efeknya)**: Peti berubah jadi putih polos saat masuk Unity, atau jika dibuat shader prosedural real-time di Unity, GPU harus menghitung rumus noise/wave di tiap piksel setiap frame.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Menyembunyikan Objek yang Tertutup atau Jauh atau Culling

*Culling* artinya komputer pintar memilih **tidak menggambar** atau **mematikan sementara** objek/lampu yang memang sedang tidak kelihatan oleh mata pemain.

### 1. Occlusion Culling dengan Umbra
- **Penjelasan sederhana**: Dinding museum sudah dipetakan (*baked*) sebagai penghalang pandang (`smallest occluder: 1,5 m`, `smallest hole: 0,25 m`). Saat pemain berada di Taman Depan atau Lobi, objek koleksi dan ruangan yang tertutup tembok di belakang tidak ikut dikirim ke GPU.
- **Lokasi**: `Assets/Scenes/Museum/OcclusionCullingData.asset`.
- **Jika Ada (Efeknya)**: Jumlah segitiga dan perintah gambar (*draw calls*) turun drastis karena GPU hanya menggambar ruangan yang benar-benar tampak di layar.
- **Jika Tidak Ada (Efeknya)**: Meski pemain berdiri di luar pagar depan, GPU tetap menggambar seluruh 35 koleksi, lukisan, dan ruangan di dalam gedung — membuang tenaga kartu grafis dan menurunkan FPS.

### 2. Distance Culling Lampu Interior dan Spotlight Koleksi
- **Penjelasan sederhana**:
  - `MuseumInteriorLights.cs` otomatis mematikan lampu ruangan yang jaraknya lebih dari **20 meter** dari kamera (cahaya pantulannya tetap ada di APV sehingga tidak tampak mati mendadak).
  - `MuseumExhibitSpotlights.cs` mematikan lampu sorot (*spotlight*) dan kerucut cahaya koleksi yang lebih jauh dari **18 meter**.
- **Lokasi**: `Assets/Museum/MuseumInteriorLights.cs`, `Assets/Museum/MuseumExhibitSpotlights.cs`.
- **Jika Ada (Efeknya)**: Di tiap posisi pemain, hanya lampu di ruangan sekitar saja yang aktif dihitung GPU.
- **Jika Tidak Ada (Efeknya)**: Puluhan lampu point light dan spotlight di seluruh penjuru gedung ikut dihitung bersama-sama setiap frame, meningkatkan beban *fragment shader* GPU secara signifikan.

### 3. Distance Culling Lampu Jalan Malam
- **Penjelasan sederhana**: Lampu-lampu jalan dan taman malam hari (`nightLights`) otomatis dimatikan total saat mode **Sore**, dan saat mode **Malam** lampu yang jaraknya lebih dari **45 meter** dari kamera dinonaktifkan.
- **Lokasi**: `Assets/Museum/MuseumLightingModes.cs` (`nightLightCullDistance = 45f`).
- **Jika Ada (Efeknya)**: Mode Sore tidak terbebani lampu jalan sama sekali, dan mode Malam tetap lancar karena lampu ujung jalan yang jauh dimatikan.
- **Jika Tidak Ada (Efeknya)**: Seluruh lampu jalan dan bollard taman tetap aktif dihitung meski siang/sore atau berada di ujung peta, membuat mode Malam terasa berat/patah-patah.

### 4. VFX Kunang-kunang dan Efek Blur DoF Bersyarat
- **Penjelasan sederhana**:
  - `MuseumAmbientVFX.cs` mengatur laju partikel kunang-kunang menjadi **0** saat mode Sore (`dayFireflyFraction = 0`).
  - `MuseumCameraFocus.cs` mematikan total efek blur *Depth of Field* (`DepthOfFieldMode.Off`, `weight = 0`) saat pemain berjalan biasa, dan hanya menyalakannya saat sedang **Inspeksi Koleksi** (Bokeh) atau buka **Menu Jeda** (Gaussian).
- **Lokasi**: `Assets/Museum/MuseumAmbientVFX.cs`, `Assets/Museum/MuseumCameraFocus.cs`.
- **Jika Ada (Efeknya)**: Saat berjalan keliling (aktivitas paling lama), tidak ada biaya GPU terbuang untuk efek Bokeh yang berat maupun partikel kunang-kunang yang tak terlihat di siang hari.
- **Jika Tidak Ada (Efeknya)**: Efek Bokeh *Depth of Field* yang mahal terus berjalan setiap frame saat pemain jalan-jalan, menurunkan FPS secara cuma-cuma.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Menggabungkan Penggambaran Objek atau Batching

Setiap kali CPU menyuruh GPU menggambar satu objek terpisah, muncul biaya komunikasi yang disebut **Draw Call**. Semakin sedikit *draw call*, semakin ringan kerja CPU.

### 1. Static Batching dan Penggabungan Mesh Statis
- **Penjelasan sederhana**: Sebanyak **1.395 objek** arsitektur dan lingkungan yang tidak pernah bergerak ditandai *Batching Static* sehingga Unity menggabungkannya jadi lebih sedikit kelompok gambar. Selain itu, mesh dinding/atap juga sudah digabung rapi di folder `ZFightFix/` (47 mesh gabungan) dan `Architecture/`.
- **Lokasi**: Scene `Assets/Scenes/Museum.unity`, `Assets/MuseumGenerated/ZFightFix/`, `Assets/MuseumGenerated/Architecture/`.
- **Jika Ada (Efeknya)**: Draw calls turun drastis (terbukti di benchmark turun hingga **−79% sampai −80%**) dan menghilangkan permukaan tembok yang berkedip (*z-fighting*).
- **Jika Tidak Ada (Efeknya)**: CPU harus mengirim belasan ribu perintah gambar satu per satu setiap frame (dari ~3.500 melonjak ke **16.800+ draw calls**), membuat CPU penuh dan FPS drop.

### 2. SRP Batcher Aktif
- **Penjelasan sederhana**: Fitur resmi URP (`m_UseSRPBatcher: 1`) yang menjaga data material tetap tersimpan di memori GPU sehingga CPU tidak perlu mengirim ulang setelan material berkali-kali untuk objek yang memakai shader sama.
- **Lokasi**: `Assets/Settings/PC_RPAsset.asset`.
- **Jika Ada (Efeknya)**: Waktu kerja CPU dalam *render loop* berkurang jauh, sangat terasa pada gedung kota, taman, dan ratusan properti URP Lit.
- **Jika Tidak Ada (Efeknya)**: CPU harus mengunggah ulang data material tiap kali berpindah objek, memperlambat *CPU frame time*.

### 3. Berbagi Material dengan MaterialPropertyBlock
- **Penjelasan sederhana**: Alih-alih membuat salinan material baru di memori setiap kali satu benda berubah warna/nyala, kode memakai `MaterialPropertyBlock` sehingga banyak objek tetap berbagi **1 material yang sama**. Diterapkan pada:
  - 35 berlian penanda koleksi (`MuseumInteractionMarkers.cs` → 1 material `M_InteractionMarker.mat`),
  - Semua kerucut cahaya sorot (`MuseumExhibitSpotlights.cs` → 1 material `M_LightCone.mat`),
  - Sakelar lampu taman (`MuseumLampSwitch.cs`),
  - Efek sorot koleksi saat dibidik (`MuseumGame.cs`),
  - Aliran air kolam & pendaran prasasti (`MuseumGame.Effects.cs`),
  - Efek semak (`MuseumBushDissolve.cs`).
- **Lokasi**: Script-script di `Assets/Museum/`.
- **Jika Ada (Efeknya)**: Hemat RAM, *SetPass calls* (pergantian shader/material) rendah, dan tidak memicu kebocoran memori (*memory leak*) dari material duplikat.
- **Jika Tidak Ada (Efeknya)**: Mengubah `renderer.material` langsung akan menduplikasi material di RAM setiap kali pemain menyorot koleksi atau menekan lampu — membuat *SetPass calls* membengkak dan RAM naik terus.

### 4. Berbagi 1 Mesh Berlian dan 1 Efek Partikel Burst yang Dipakai Ulang
- **Penjelasan sederhana**:
  - 35 penanda berlian di atas koleksi semuanya memakai **1 mesh yang sama** (`MarkerDiamond`).
  - Efek percikan emas perayaan (`MuseumInspectBurst.cs`) cukup dibuat **1 objek saja** di scene, lalu dipindahkan posisinya ke koleksi yang baru selesai diperiksa.
- **Lokasi**: `Assets/Museum/MuseumInteractionMarkers.cs`, `Assets/Museum/MuseumInspectBurst.cs`.
- **Jika Ada (Efeknya)**: Tidak ada pemborosan membuat 35 mesh identik atau 35 ParticleSystem + Point Light yang menganggur di memori.
- **Jika Tidak Ada (Efeknya)**: Memori lebih boros dan Unity harus mengelola puluhan objek partikel serta lampu tambahan yang sebenarnya hanya dipakai satu per satu.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Optimasi Bentuk 3D Low Poly dan LOD

### 1. Pemakaian Aset Bergaya Low Poly
- **Penjelasan sederhana**: Banyak elemen proyek dirancang dengan jumlah poligon/segitiga yang hemat (*low poly*), seperti model peta kepulauan Indonesia, pepohonan `Nature Megakit`, properti gedung latar kota, furnitur taman, serta rig karakter cadangan (`MuseumCharacterRig.cs`).
- **Lokasi**: `Assets/MuseumGenerated/`, `Assets/MuseumEnvironment/External/models/nature_megakit/`, `Assets/Museum/MuseumCharacterRig.cs`, `Assets/Museum/Editor/MuseumEnvironmentBuilder.cs`.
- **Jika Ada (Efeknya)**: Halaman yang penuh pohon, gedung latar, dan banyak objek tetap ringan diproses oleh kartu grafis laptop biasa.
- **Jika Tidak Ada (Efeknya)**: Jika setiap pohon, gedung jauh, dan properti memakai model ratusan ribu poligon (*high poly*), total segitiga bisa melonjak puluhan juta dan membuat GPU kehabisan tenaga (*GPU bottleneck*).

### 2. Pemangkasan Mesh WIP Sebelum Masuk Unity
- **Penjelasan sederhana**: File `box-eas.blend` sebenarnya berisi 12 objek (termasuk 8 mesh percobaan lama `Praktikum9_Progres (lama)`). Saat diekspor ke `Assets/Models/box-eas.glb`, hanya **3 mesh final** (`Crate_Body`, `Crate_Frame`, `Crate_Hardware`) yang diambil sehingga ukuran file turun dari **10,1 MB** (`.blend`) menjadi hanya **0,84 MB** (`.glb`).
- **Lokasi**: `Assets/Models/box-eas.glb`.
- **Jika Ada (Efeknya)**: File proyek jauh lebih kecil, memori ringan, dan tidak ada 8 mesh tak terpakai yang ikut dimuat atau bertumpuk di scene.
- **Jika Tidak Ada (Efeknya)**: Ukuran aset membengkak > 10× lipat dan objek WIP raksasa ikut terimpor ke dalam museum.

### 3. LODGroup dan Cross-Fade Dithering
- **Penjelasan sederhana**: **LOD (*Level of Detail*)** mengganti model 3D yang detail dengan versi poligon lebih sedikit saat kamera menjauh. Di `Museum.unity` terpasang **52 komponen `LODGroup`**, dan fitur `LOD Cross-Fade` (`m_EnableLODCrossFade: 1`) diaktifkan agar transisi jauh-dekat halus tanpa tampak "melompat".
- **Lokasi**: `Assets/Scenes/Museum.unity`, `Assets/Settings/PC_RPAsset.asset`.
- **Jika Ada (Efeknya)**: Objek di kejauhan memakai segitiga jauh lebih sedikit tanpa terlihat beda di mata pemain, menjaga FPS tetap stabil saat melihat area taman yang luas.
- **Jika Tidak Ada (Efeknya)**: Objek yang jauh di ujung halaman tetap digambar dengan detail maksimal penuh poligon, membuang kinerja GPU.

### 4. Format glTF dan Dekompresi Meshopt
- **Penjelasan sederhana**: Bangunan museum, koleksi, kapal Pinisi, dan peti `box-eas` memakai format modern `.glb` (glTF biner) dengan paket `com.unity.cloud.gltfast` dan `com.unity.meshopt.decompress`.
- **Lokasi**: `Packages/manifest.json`, `Assets/Models/`, `Assets/MuseumGenerated/*.glb`.
- **Jika Ada (Efeknya)**: Ukuran file 3D ringkas, muat cepat, dan kompatibel langsung di Windows maupun macOS tanpa software pihak ketiga.
- **Jika Tidak Ada (Efeknya)**: Ukuran penyimpanan proyek membengkak dan file `.glb` tidak bisa dibaca Unity.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Optimasi Bayangan dan Efek Cahaya

Bayangan (*shadows*) adalah salah satu beban terberat di game 3D karena setiap lampu berbayangan memaksa GPU menggambar ulang objek-objek dari sudut pandang lampu tersebut.

### 1. Pemangkasan Pembuat Bayangan atau Shadow-Caster Pruning
- **Penjelasan sederhana**: Sebanyak **4.109 objek kecil, tipis, atau jauh** (batang besi pagar tipis, bunga kecil, marka jalan, jendela gedung jauh, gedung latar belakang, trim kecil) dimatikan status *Cast Shadows*-nya, sementara objek besar (gedung museum, pohon, bangku, pilar, pergola, karakter) tetap memiliki bayangan.
- **Lokasi**: Renderer di `Assets/Scenes/Museum.unity` (tercatat juga di `Docs/Optimasi.md`).
- **Jika Ada (Efeknya)**: Jumlah *shadow casters* anjlok **−72% sampai −74%** (dari ~11.500 menjadi ~2.800–3.150, lalu di Phase 8 turun lagi hingga 1.334–1.989), mempercepat rendering drastis hampir tanpa perubahan visual.
- **Jika Tidak Ada (Efeknya)**: GPU dipaksa menggambar ulang ribuan objek mungil ke peta bayangan 3 kali setiap frame padahal bayangannya nyaris tak terlihat mata.

### 2. Penyetelan Shadow Cascade dari 4 ke 3 Tingkat dan Jarak 55 Meter
- **Penjelasan sederhana**: Peta bayangan matahari (*Directional Light*) dikurangi dari **4 lapis (jarak 70 m)** menjadi **3 lapis (jarak 55 m)** dengan pembagian jarak 12% dan 38%. Area lebih jauh dari 55 m memang sudah memudar tertutup kabut (*fog*).
- **Lokasi**: `Assets/Settings/PC_RPAsset.asset` (`m_ShadowCascadeCount: 3`, `m_ShadowDistance: 55`).
- **Jika Ada (Efeknya)**: Menghemat 1 kali *render pass* penuh untuk bayangan matahari setiap frame, sekaligus membuat bayangan di dekat pemain tetap tajam.
- **Jika Tidak Ada (Efeknya)**: GPU bekerja 25%–33% lebih berat untuk menggambar bayangan matahari di kejauhan yang sebenarnya sudah tertutup kabut.

### 3. Pembatasan Bayangan Hanya untuk 2 Lampu Interior Terdekat
- **Penjelasan sederhana**: Satu lampu *Point Light* berbayangan harus menggambar 6 arah (kubus 360°), jadi sangat mahal! `MuseumInteriorLights.cs` membatasi agar hanya **2 lampu interior terdekat dari kamera** (`shadowedLights = 2`) yang memancarkan *soft shadow*; lampu lainnya tetap menerangi tetapi tanpa menghitung peta bayangan.
- **Lokasi**: `Assets/Museum/MuseumInteriorLights.cs`.
- **Jika Ada (Efeknya)**: Ruangan tetap punya bayangan hangat yang nyata di dekat pemain tanpa membunuh GPU.
- **Jika Tidak Ada (Efeknya)**: Jika belasan lampu interior semuanya menyalakan *soft shadow*, GPU harus merender puluhan peta bayangan tambahan tiap frame dan game bisa langsung *stuttering* / drop di bawah 20 FPS.

### 4. Kerucut Cahaya Buatan atau Fake Volumetric Light Cone
- **Penjelasan sederhana**: Efek berkas cahaya sorot di atas koleksi tidak memakai *Volumetric Fog/Raymarching* sungguhan yang super berat, melainkan memakai mesh kerucut ringan + Shader Graph `MuseumLightCone.shadergraph` (transparan additive dengan gradasi tepi dan debu melayang).
- **Lokasi**: `Assets/Museum/Shaders/MuseumLightCone.shadergraph`, `Assets/Museum/VFX/Mesh_LightCone.asset`.
- **Jika Ada (Efeknya)**: Tampilan sorotan koleksi sangat estetik dan dramatis seperti museum kelas atas dengan beban GPU super kecil.
- **Jika Tidak Ada (Efeknya)**: Jika diganti *true volumetric lighting* berbasis raymarching, performa GPU turun drastis terutama di laptop grafis terintegrasi; jika dihilangkan, sorotan koleksi jadi kurang terasa atmosfernya.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Lazy Loading Audio Streaming dan Hemat Memori

### 1. Lazy Loading pada 24 Lagu Latar MP3 dan Audio Ambience
- **Penjelasan sederhana**: Pada file `.meta` seluruh 24 lagu Nusantara (`Assets/MuseumGenerated/Audio/music/*.mp3`) dan audio ambience (`ambience_day.mp3`, `ambience_night.mp3`), pengaturan **`preloadAudioData: 0`** diaktifkan. Artinya, audio **tidak langsung dimuat semua ke RAM saat game baru dibuka**, melainkan baru dimuat saat lagu tersebut giliran diputar (*lazy loading*).
- **Lokasi**: File `.meta` di `Assets/MuseumGenerated/Audio/music/` dan `Assets/MuseumEnvironment/External/audio/`.
- **Jika Ada (Efeknya)**: Loading masuk ke game jauh lebih cepat dan penggunaan RAM awal tetap kecil karena tidak menumpuk 24 file musik sekaligus di memori.
- **Jika Tidak Ada (Efeknya)**: Saat scene `Museum` dibuka, Unity harus membongkar & memuat puluhan megabita audio ke RAM sekaligus, membuat waktu buka lama dan RAM membengkak.

### 2. Streaming dari Disk dan Kompresi Vorbis untuk Audio Ambience
- **Penjelasan sederhana**: File panjang `ambience_day.mp3` dan `ambience_night.mp3` memakai **`loadType: 2` (Streaming)** dan **`compressionFormat: 1` (Vorbis)**. Audio dibaca sedikit demi sedikit langsung dari disk saat diputar tanpa harus disimpan utuh di RAM.
- **Lokasi**: `Assets/MuseumEnvironment/External/audio/ambience_day.mp3.meta` & `ambience_night.mp3.meta`.
- **Jika Ada (Efeknya)**: Suara alam yang panjang dan berulang nyaris tidak memakan RAM sama sekali.
- **Jika Tidak Ada (Efeknya)**: File audio durasi panjang terdekompresi utuh di RAM (`Decompress on Load`), menyita puluhan MB memori tidak perlu.

### 3. Simulasi Akustik Dalam-Luar Matematis Tanpa Reverb Zone
- **Penjelasan sederhana**: `MuseumAmbientAudio.cs` cukup memakai **2 `AudioSource`** (`Ambient_Day` & `Ambient_Night`) dan `AudioLowPassFilter`. Perubahan suara dari luar ke dalam gedung dihitung dengan rumus jarak sederhana terhadap koordinat pintu & Taman Tengah (bukan raycast audio atau banyak *Audio Reverb Zone*).
- **Lokasi**: `Assets/Museum/MuseumAmbientAudio.cs`.
- **Jika Ada (Efeknya)**: Peredaman suara saat masuk museum sangat halus dan natural dengan beban CPU hampir nol.
- **Jika Tidak Ada (Efeknya)**: Pemakaian banyak *Audio Reverb Zone* atau *audio occlusion raycast* jauh lebih berat bagi CPU dan sering memicu perubahan suara yang patah-patah di ambang pintu.

### 4. Pembuatan UI Modal Saat Dibutuhkan Saja atau On-Demand UI
- **Penjelasan sederhana**: Panel berat seperti **Detail Koleksi**, **Peta Kuis dengan banyak label kota**, **Menu Jeda**, dan **Dokumen Rahasia** tidak dibuat semua sejak awal di dalam Canvas. Mereka baru dibuat saat pemain membukanya, lalu langsung dihancurkan (`Destroy`) lewat `ClearPanel()` saat ditutup.
- **Lokasi**: `Assets/Museum/MuseumGame.UI.cs`.
- **Jika Ada (Efeknya)**: Saat berjalan biasa, Unity UI Canvas hanya menggambar sangat sedikit elemen (crosshair, badge `Esc Menu`, dan prompt jika ada) sehingga beban *UI rebuild* dan memori sangat kecil.
- **Jika Tidak Ada (Efeknya)**: Puluhan objek UI tersembunyi (peta, pin, tombol, scrollbar, puluhan label kota) ikut membebani hierarki Canvas dan memori sepanjang permainan.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Optimasi Tekstur Shader dan Grafik URP

### 1. Optimasi Tekstur Mipmap Kompresi Channel Packing dan World UV
- **Penjelasan sederhana**:
  - Tekstur prosedural dibatasi maksimal **512 px**, memakai **Mipmap** (versi lebih kecil dipakai saat objek jauh), **Kompresi HQ**, dan *Anisotropic Filtering*.
  - Tekstur PBR memakai *channel packing* (data *Smoothness* digabung ke saluran Alpha dari *Metallic Map* sehingga cukup 1 tekstur, bukan 2).
  - Bangunan memakai *World-Space UV* (`Phase1WorldUV`) agar 1 tekstur dinding berulang rapi tanpa perlu tekstur raksasa beresolusi 8K.
- **Lokasi**: `Assets/MuseumEnvironment/Textures/`, `Assets/MuseumEnvironment/External/`, `Assets/MuseumGenerated/Phase1WorldUV/`.
- **Jika Ada (Efeknya)**: Penggunaan VRAM (memori kartu grafis) hemat, tekstur jauh tidak berbintik (*shimmering*), dan permukaan dinding tetap tajam dari dekat.
- **Jika Tidak Ada (Efeknya)**: VRAM cepat penuh, transfer data tekstur melambat, dan tekstur di kejauhan tampak berkerut/berkedip kasar.

### 2. Pipeline URP Forward Plus
- **Penjelasan sederhana**: `PC_Renderer.asset` memakai mode **Forward+** (`m_RenderingMode: 2`), yang membagi layar menjadi kotak-kotak kecil (*clustered culling*) agar lampu-lampu ruangan/jalan hanya dihitung pada area layar yang benar-benar terkena cahayanya.
- **Lokasi**: `Assets/Settings/PC_Renderer.asset`.
- **Jika Ada (Efeknya)**: Banyak lampu museum (interior, spotlight, lampu jalan malam) tetap bisa menyala tanpa batasan ketat 8 lampu seperti mode Forward lama dan tetap cepat.
- **Jika Tidak Ada (Efeknya)**: Di mode Forward biasa, lampu sering saling mematikan (*light popping*) ketika lebih dari batas per-objek, atau di mode Deferred penggunaan memori G-Buffer lebih besar dan anti-aliasing lebih terbatas.

### 3. SSAO Resolusi Setengah dan Decal ScreenSpace
- **Penjelasan sederhana**:
  - Efek bayangan sudut **SSAO** berjalan di resolusi setengah (`Downsample: 1`), jarak batas 35 m (`Falloff: 35`), dan sampel rendah (`Samples: 1`).
  - **Decal** noda dinding/paving memakai teknik `ScreenSpace` (`technique: 1`), bukan `DBuffer` yang memakan lebih banyak *render target*.
- **Lokasi**: `Assets/Settings/PC_Renderer.asset`.
- **Jika Ada (Efeknya)**: Bayangan sudut ruangan tetap bagus dengan biaya hanya ~¼ piksel dari resolusi penuh, dan decal berjalan lebih ringan serta bebas konflik di Windows.
- **Jika Tidak Ada (Efeknya)**: SSAO resolusi penuh (4× lebih banyak piksel) menguras GPU, dan `DBuffer` menambah pass ekstra sekaligus memicu artefak tepi putih di DirectX Windows.

### 4. SMAA Menggantikan MSAA 2x plus HDR 64-bit dan Bloom Clamp
- **Penjelasan sederhana**: Hardware **MSAA 2x** dimatikan (`m_MSAA: 1`) dan diganti **SMAA High** (anti-aliasing pasca-proses di kamera). Buffer HDR dinaikkan ke 64-bit (`R16G16B16A16`) dan `Bloom.clamp` dibatasi di `4.5`.
- **Lokasi**: `Assets/Settings/PC_RPAsset.asset`, `Assets/Museum/MuseumGame.cs`, `Assets/MuseumGenerated/MuseumVolume*.asset`.
- **Jika Ada (Efeknya)**: Tepi objek tetap halus, menghemat bandwidth memori MSAA di Forward+, dan **menghilangkan 100% bug titik cahaya putih melingkari objek di Windows**.
- **Jika Tidak Ada (Efeknya)**: MSAA 2x + HDR 32-bit + Bloom di Windows memicu bug piksel putih menyala di pinggiran objek (terutama saat mode Malam) serta memakan bandwidth VRAM lebih tinggi.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Optimasi Kode CPU dan Tabrakan Fisika

### 1. Caching ID Shader dan Animator
- **Penjelasan sederhana**: Semua nama parameter shader (`_EmissionColor`, `_Intensity`, `_Dissolve`) dan parameter animasi (`Speed`, `AnimSpeed`, `Grounded`, `Seated`) diubah menjadi angka ID (`Shader.PropertyToID`, `Animator.StringToHash`) **satu kali saja saat aplikasi mulai** (`static readonly int`), bukan dicari ulang dengan teks setiap frame.
- **Lokasi**: `MuseumAvatar.cs`, `MuseumVisitorNPC.cs`, `MuseumInteractionMarkers.cs`, `MuseumExhibitSpotlights.cs`, `MuseumLampSwitch.cs`, `MuseumBushDissolve.cs`.
- **Jika Ada (Efeknya)**: Kerja CPU tiap frame lebih cepat dan bebas dari alokasi sampah memori (*garbage collection*).
- **Jika Tidak Ada (Efeknya)**: Pemanggilan string berulang tiap frame untuk puluhan objek menambah beban CPU dan memicu jeda singkat (*GC spike*).

### 2. Pembatasan Frekuensi Cek atau Throttling dan Dirty-Check
- **Penjelasan sederhana**:
  - Pengecekan jarak lampu untuk culling tidak dilakukan 60 kali per detik, melainkan hanya **4–5 kali per detik** (`refreshInterval = 0.2s` di `MuseumInteriorLights` & `MuseumExhibitSpotlights`, `0.25s` di `MuseumLightingModes`).
  - `MuseumExhibitSpotlights.cs` memakai *dirty-check* (`Mathf.Abs(b - lastBlend) < 0.002f`): selama suasana tidak sedang berubah Sore↔Malam, intensitas kerucut cahaya tidak diunggah ulang ke GPU.
- **Lokasi**: `MuseumInteriorLights.cs`, `MuseumExhibitSpotlights.cs`, `MuseumLightingModes.cs`.
- **Jika Ada (Efeknya)**: CPU hemat banyak siklus perhitungan per detik dan tidak mengirim pembaruan shader yang tidak perlu.
- **Jika Tidak Ada (Efeknya)**: Script mengulang pengecekan jarak dan mengunggah parameter shader ke puluhan objek pada setiap frame meski tidak ada yang berubah.

### 3. Tabrakan Dinding 2D AABB Ringan dan Layer Khusus Obstacle
- **Penjelasan sederhana**: Tembok bangunan museum tidak memakai `MeshCollider` berat (yang mengecek ribuan segitiga fisika), melainkan daftar kotak 2D sederhana (`data.colliders` dari `museum.json`). Sementara properti luar seperti pohon, bangku, pagar, dan `BoxEAS_Crate` memakai collider sederhana pada **Layer 8 (`Obstacle`)** sehingga `Physics.CheckCapsule` hanya memeriksa layer itu saja.
- **Lokasi**: `Assets/Museum/MuseumGame.cs` (`Blocked`, `HitsObstacle`, `ObstacleMask = 1 << 8`).
- **Jika Ada (Efeknya)**: Deteksi tabrakan jalan sangat cepat, presisi, tidak pernah tembus tembok, dan beban mesin fisika Unity minimal.
- **Jika Tidak Ada (Efeknya)**: Memasang `MeshCollider` pada seluruh bangunan dan properti akan memperlambat fisika serta sering membuat pemain tersangkut pada sudut poligon.

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Hasil Pengukuran Performa atau Benchmark Nyata

Pengukuran dilakukan secara objektif dan dapat diulang lewat komponen `MuseumPerfBenchmark.cs` (tekan **`F9`** saat Play Mode: kamera pindah ke 3 titik tetap, menunggu 40 frame, lalu merata-ratakan 150 frame). File data mentahnya tersimpan di `Docs/benchmarks/`.

### Tahap 1 — Optimasi Dasar (Static Batching, Shadow Pruning, Occlusion Culling, Cascade 3/55 m)
Sumber: `benchmark_before_20261209_004012.csv` vs `benchmark_after_20261209_004340.csv` (MacBook Air M2, 1280×720, mode Sore).

| Titik Kamera | Metrik | Sebelum | Sesudah | Perubahan |
|---|---|---:|---:|---:|
| **Taman Depan** | Draw Calls | 16.747 | 3.534 | **−79%** |
| | SetPass Calls | 424 | 276 | **−35%** |
| | Segitiga | 3,89 jt | 2,31 jt | **−40%** |
| | Shadow Casters | 9.949 | 2.812 | **−72%** |
| **Lobi** | Draw Calls | 16.829 | 3.379 | **−80%** |
| | SetPass Calls | 396 | 307 | **−22%** |
| | Segitiga | 3,98 jt | 2,75 jt | **−31%** |
| | Shadow Casters | 11.470 | 3.151 | **−73%** |
| **Aula** | Draw Calls | 14.661 | 4.251 | **−71%** |
| | SetPass Calls | 304 | 256 | **−16%** |
| | Segitiga | 4,02 jt | 2,93 jt | **−27%** |
| | Shadow Casters | 11.551 | 3.032 | **−74%** |

### Tahap 2 — Optimasi Phase 8 (Culling Lampu, Penyetelan Lanjutan Setelah Penambahan Aset Detail)
Sumber: `benchmark_phase8_before.csv` vs `benchmark_phase8_after.csv`.

| Titik Kamera | Metrik | Sebelum Phase 8 | Sesudah Phase 8 | Perubahan |
|---|---|---:|---:|---:|
| **Taman Depan** | Draw Calls | 3.057 | 2.309 | **−24%** |
| | Shadow Casters | 2.120 | 1.440 | **−32%** |
| | CPU Frame Time | 16,10 ms | 11,46 ms | **−29%** |
| | Estimasi FPS | 62 FPS | **87 FPS** | **+40%** |
| **Lobi** | Draw Calls | 4.387 | 3.626 | **−17%** |
| | Shadow Casters | 2.723 | 1.989 | **−27%** |
| | CPU Frame Time | 21,92 ms | 17,87 ms | **−18%** |
| | Estimasi FPS | 46 FPS | **56 FPS** | **+22%** |
| **Aula** | Draw Calls | 3.607 | 2.804 | **−22%** |
| | Shadow Casters | 1.992 | 1.334 | **−33%** |
| | CPU Frame Time | 19,26 ms | 15,12 ms | **−21%** |
| | Estimasi FPS | 52 FPS | **66 FPS** | **+27%** |

[↑ Kembali ke Daftar Isi](#daftar-isi)

---

## Rekomendasi Optimasi Lanjutan yang Belum Diterapkan

Bagian ini mencatat optimasi tambahan yang **belum diterapkan** namun bisa dikerjakan jika kelak proyek ingin diperingan lagi (misal untuk laptop spek sangat rendah atau WebGL/Mobile):

| Teknik | Penjelasan Sederhana | Jika Ditambahkan (Efeknya) | Jika Tidak Ditambahkan (Efeknya) |
|---|---|---|---|
| **Streaming (`loadType: 2`) untuk 24 Lagu MP3 Musik** | Saat ini 24 lagu di `Audio/music/` sudah lazy loading (`preloadAudioData: 0`), tetapi `loadType`-nya masih `0` (*Decompress on Load*). Mengubah ke `Streaming` membuat lagu dibaca langsung dari disk. | Pemakaian RAM saat lagu berganti jauh lebih rendah (hemat puluhan MB RAM). | Tetap aman di PC/laptop 8 GB+ karena hanya 1 lagu yang aktif, hanya memakan sedikit lebih banyak RAM saat lagu dimuat. |
| **Addressables / AssetBundles Lazy Loading Model 3D** | Memuat aset koleksi/ruangan berat secara dinamis hanya ketika pemain mendekati ruang tersebut. | Waktu buka awal (*startup time*) dan RAM awal bisa ditekan lebih jauh jika koleksi bertambah ratusan buah. | Untuk 35 koleksi saat ini tidak wajib; seluruh museum tetap cepat dibuka tanpa kompleksitas sistem Addressables. |
| **GPU Instancing / GPU Resident Drawer** | Menggambar puluhan pohon, pagar, dan jendela gedung yang identik dalam 1 kali perintah GPU secara paralel. | Draw calls di Taman Depan bisa turun lagi di bawah 1.000. | Static Batching & SRP Batcher yang sekarang sudah mampu mencapai **56–87 FPS**, jadi sudah cukup baik untuk desktop. |
| **Pengurangan Poligon (Decimation) Karakter & Pohon** | Menurunkan jumlah segitiga pada model FBX karakter realistis & pohon agar total segitiga turun dari ~2,4–4,2 juta ke < 1,5 juta. | GPU laptop kelas bawah/terintegrasi bekerja jauh lebih dingin dan mulus di resolusi Full HD 1080p. | Di laptop menengah/M2 masih lancar, namun pada GPU terintegrasi lama FPS di resolusi 1080p bisa lebih rendah. |

[↑ Kembali ke Daftar Isi](#daftar-isi)
