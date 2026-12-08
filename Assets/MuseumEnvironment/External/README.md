# Tekstur PBR eksternal (placeholder)

Folder ini menyiapkan slot untuk tekstur PBR **eksternal** (syarat tugas: "penggunaan PBR texture
maps dari aset eksternal"). Saat ini material memakai tekstur prosedural buatan sendiri sebagai
placeholder; cukup ganti tekstur di material, UV sudah berskala dunia (1 unit UV = 1 meter).

## File yang dibutuhkan (semua CC0, resolusi 2K, format PNG/JPG)

| # | Kegunaan | Saran sumber (cari nama ini) | Map yang diunduh | Masukkan ke material |
|---|---|---|---|---|
| 1 | Dinding plester interior | Poly Haven: **"Painted Plaster Wall"** atau ambientCG: **"Plaster001"** | Diffuse/Color, Normal (GL), Roughness, AO | `M_Ext_PlasterWall` |
| 2 | Lantai kayu koridor | Poly Haven: **"Wood Floor"** / ambientCG **"WoodFloor041"** | Color, NormalGL, Roughness, AO | (material baru, menyusul) |
| 3 | Tegel lantai motif | ambientCG: **"Tiles074"** atau sejenis tegel kunci | Color, NormalGL, Roughness | (material baru, menyusul) |
| 4 | Genteng tanah liat | Poly Haven: **"Clay Roof Tiles"** / ambientCG **"RoofingTiles006"** | Color, NormalGL, Roughness, AO | (material baru, menyusul) |
| 5 | Kayu kusen/lis | Poly Haven: **"Dark Wood"** / ambientCG **"Wood049"** | Color, NormalGL, Roughness | (material baru, menyusul) |
| 6 | Langit sore (opsional) | Poly Haven HDRI: **"kloofendal_48d_partly_cloudy"** atau HDRI sunset lain, 2K `.hdr` | HDR | Skybox + ambient |
| 7 | Langit malam (opsional) | Poly Haven HDRI malam, 2K `.hdr` | HDR | Skybox mode malam |

Taruh file di `Assets/MuseumEnvironment/External/<nama-material>/`.

## Catatan teknis

- URP Lit memakai **Smoothness** (bukan Roughness) di channel alpha *Metallic Map*.
  Roughness map perlu dibalik (1 − roughness) dan digabung ke alpha; ini akan dikerjakan saat file tersedia.
- Normal map: pilih varian **OpenGL (GL)**, set Texture Type = Normal map.
- Cantumkan sumber + lisensi setiap file di README proyek (syarat tugas).
- Setelah tekstur dinding/lantai diganti, **bake ulang APV** (kedua skenario) agar warna pantulan cahaya ikut sesuai.
