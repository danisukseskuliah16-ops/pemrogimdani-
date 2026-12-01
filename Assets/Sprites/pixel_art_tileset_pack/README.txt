===================================================================
PIXEL ART TILESET & SPRITE PACK
===================================================================

Isi Paket File ZIP:
-------------------
1. 01_full_sheets_transparent/
   Berisi 4 lembar sprite sheet utuh dalam format PNG transparan (background putih dan halo pinggiran sudah dibersihkan):
   - Resolusi asli (Native): sheet_01 s/d sheet_04 (.png)
   - Resolusi Pixel Art 1x (Downscaled 25% dengan Nearest Neighbor): *_pixel1x.png

2. 02_sliced_tiles_native/
   Berisi total 381 potongan tile & objek individual (PNG transparan) pada resolusi asli, dikelompokkan ke dalam 4 folder sesuai lembar asalnya:
   - sheet_01_buildings_and_shop (94 tile)
   - sheet_02_medieval_rpg_town (140 tile)
   - sheet_03_forest_trees_and_vines (80 tile)
   - sheet_04_plants_flowers_and_trees (67 tile)

3. 03_sliced_tiles_pixel1x/
   Berisi 381 potongan tile & objek individual yang telah di-downscale 25% menggunakan algoritma Nearest Neighbor (Point Filter) agar 1 piksel gambar setara dengan 1 piksel sejati (siap digunakan untuk game engine standar 16x16 / 32x32 seperti Godot, Unity, RPG Maker, atau Tiled).

4. atlas_metadata.json
   File koordinat lengkap (x, y, width, height) untuk setiap potongan sprite/tile jika Anda ingin mengimpor sprite sheet utuh menggunakan sistem TextureAtlas / JSON Sprite Sheet.
