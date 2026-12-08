# Optimasi & Evaluasi Performa

## Target

| Item | Nilai |
|---|---|
| Perangkat | MacBook Air M2, RAM 8 GB (perangkat pengembangan kelompok) |
| Resolusi | 1280×720 (Game view) — ulangi di build 1920×1080 untuk laporan akhir |
| Target frame rate | 60 FPS (batas bawah 30 FPS) |
| Kondisi | Mode Sore, posisi kamera tetap (lihat di bawah) |

## Cara mengukur (dapat diulang)

1. Buka scene `Museum`, tekan **Play**.
2. Tekan **F9** → komponen `MuseumPerfBenchmark` memindahkan kamera ke 3 titik tetap
   (**Taman depan**, **Lobi**, **Aula**), menunggu 40 frame, lalu merata-ratakan 150 frame.
3. Hasil tertulis di Console dan file CSV di `Application.persistentDataPath`
   (salinan hasil ada di `Docs/benchmarks/`).

Statistik yang dicatat: SetPass calls, draw calls, segitiga, shadow casters (ProfilerRecorder),
serta CPU/GPU frame time (FrameTimingManager).

## Tindakan optimasi

| # | Tindakan | Alasan Grafika Komputer |
|---|---|---|
| 1 | **Static batching** diaktifkan (1.395 renderer arsitektur & lingkungan bertanda *Batching Static*) | Mesh statis dengan material sama digabung → lebih sedikit perubahan state & draw call |
| 2 | **Shadow-caster pruning**: 4.109 renderer kecil/tipis/jauh tidak memancarkan bayangan (jendela gedung kota, batang pagar, marka jalan, bunga, gedung latar, trim kecil) | Setiap caster dirender ulang ke setiap cascade shadow map; objek kecil hampir tidak terlihat bayangannya |
| 3 | **Occlusion culling (Umbra)** dibake (smallest occluder 1,5 m, smallest hole 0,25 m); objek kecil hanya *occludee* | Dinding & ruangan menyembunyikan objek di belakangnya sehingga tidak dikirim ke GPU |
| 4 | **Shadow cascade tuning**: 4 cascade / 70 m → 3 cascade / 55 m (split 12% / 38%) | Satu pass shadow map lebih sedikit, resolusi tetap terkonsentrasi dekat kamera |
| + | Lampu interior: bayangan hanya untuk 2 lampu terdekat; lampu malam di-cull > 45 m | Shadow point light = 6 sisi cubemap per lampu |
| + | Tekstur prosedural: mipmap, kompresi HQ, anisotropic, maks 512 px | Bandwidth & cache tekstur |

## Hasil (Editor, M2, 1280×720, mode Sore)

| Titik | Metrik | Sebelum | Sesudah | Perubahan |
|---|---|---:|---:|---:|
| Taman depan | Draw calls | 16.747 | 3.534 | −79% |
| | SetPass calls | 424 | 276 | −35% |
| | Segitiga | 3,89 jt | 2,31 jt | −40% |
| | Shadow casters | 9.949 | 2.812 | −72% |
| Lobi | Draw calls | 16.829 | 3.379 | −80% |
| | SetPass calls | 396 | 307 | −22% |
| | Segitiga | 3,98 jt | 2,75 jt | −31% |
| | Shadow casters | 11.470 | 3.151 | −73% |
| Aula | Draw calls | 14.661 | 4.251 | −71% |
| | SetPass calls | 304 | 256 | −16% |
| | Segitiga | 4,02 jt | 2,93 jt | −27% |
| | Shadow casters | 11.551 | 3.032 | −74% |

**Catatan frame time:** CPU frame time di Editor (≈12–20 ms) belum representatif karena Editor
berjalan tanpa fokus (tick dibatasi) dan menyertakan overhead Editor. Untuk laporan akhir, jalankan
F9 di **Development Build** pada perangkat & resolusi yang sama, lalu isi kolom FPS/frame time.

## Dampak visual

- Bayangan objek besar (pohon, gedung, bangku, pilar, pergola) tetap ada.
- Hilang: bayangan batang pagar tipis, bunga, jendela gedung latar — hampir tidak terlihat dari jalur pemain.
- Shadow distance 55 m: bayangan di ujung halaman memudar lebih awal (tertutup fog).
