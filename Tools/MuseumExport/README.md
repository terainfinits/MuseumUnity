# Museum Interaktif 3D di Unity

Buka **Assets → Scenes → Museum** pada panel **Project**, lalu klik **Play**. Klik tab **Game** agar keyboard dan mouse mengontrol permainan. Semua aset yang diperlukan sudah berada di proyek Unity.

- **WASD / panah** berjalan, **Shift** berlari, dan **Spasi** melompat.
- **Tahan klik kiri + geser** menoleh. **E** berbicara dengan petugas atau berinteraksi dengan objek yang disorot. Klik pendek juga memeriksa koleksi.
- **Esc** menutup panel aktif atau membuka menu jeda. Di mode inspeksi, seret untuk orbit dan gulir untuk zoom.
- **MuseumImportTest** memperlihatkan Pinisi 3,2 m, panggung, contoh lobi, dan penanda yang berputar pada pivot.

## Ekspor ulang

Jalankan dari folder proyek Unity dengan Node.js dan Microsoft Edge terpasang.

```powershell
node Tools/MuseumExport/export.mjs 'D:/t3s5/grafkom/project-eas'
node Tools/MuseumExport/verify-layout.mjs
```

Skrip memakai salinan sementara proyek web dan Three.js r170 dari arsip npm di folder ini. Aset masuk ke `Assets/MuseumGenerated` dan screenshot ke `Library/MuseumComparisons`. Di Unity, pilih **Museum → Build imported scenes**. Perintah ini membangun kembali konten museum yang dihasilkan alat ekspor. Pilih **Museum → Capture comparison screenshots** saat di luar Play untuk merekam lima pose Unity yang sama.

Three.js didistribusikan dengan lisensi MIT di dalam arsip. Model Pinisi berasal dari pakeotak dan peta Indonesia dari Bijahika, keduanya CC BY 4.0. Sumber setiap koleksi tersedia dari panel inspeksi. IBM Plex Mono dilengkapi berkas lisensi OFL di folder aset.

## Verifikasi

1. Mainkan **MuseumImportTest**, periksa bentuk dan arah kapal, motif kawung, bukaan dinding, dan penanda pivot.
2. Mainkan **Museum** dan bandingkan fasad, lobi, taman, aula, dan galeri dengan tangkapan layar acuan.
3. Temui Mas Bima. Tolak tiket dan pastikan pintu menghalangi, lalu beli tiket. Pastikan pintu mengayun ke dalam dan musik mulai.
4. Jelajahi delapan ruang dan periksa 17 koleksi. Uji inspeksi singkat tanpa kredit, pembatalan kuis, kredit setelah tiga detik, dan skor.
5. Lanjutkan dari layar selesai. Lengkapi tiga kuis dan 18 lukisan, lalu kunjungi prasasti bercahaya dan buka gambar.
6. Ubah volume atau mute di menu jeda, mulai ulang, dan periksa bahwa kunjungan kembali ke awal dengan preferensi audio tersimpan.

Untuk uji otomatis, buat rute dengan `verify-layout.mjs`. Jalankan `node Tools/MuseumExport/export.mjs --verify` untuk versi web. Di Unity, masuk Play dari spawn dan pilih **Museum → Verify full visit in Play Mode**. Kedua uji memakai collider dan alur progres normal dengan input yang dikendalikan oleh pengujian. Keluar dari Play setelah selesai untuk mengembalikan scene ke spawn.

