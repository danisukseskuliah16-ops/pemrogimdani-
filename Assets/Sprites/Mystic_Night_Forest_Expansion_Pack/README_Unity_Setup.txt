================================================================
PAKET ASET 2D UNITY - MYSTIC NIGHT FOREST EXPANSION PACK
================================================================

Struktur Folder:
1. 01_Tileset_32x32/
   - mystic_night_tileset_32x32_sheet.png (Sprite sheet 8x4, 32x32 px)
   - tiles_32x32_individual/ (32 tile PNG satuan siap drag ke Tile Palette)

2. 02_Trees_Many_Variants/
   - 10 variasi pohon & semak Mystic Night (Pine, Ancient Oak, Weeping Willow,
     Crystal Blossom, Dead Rune Tree, Giant Mushroom, Silver Birch, Hollow Stump,
     Bushes & Sapling) + trees_all_variants_sheet.png

3. 03_Buildings_Structures/
   - 8 variasi bangunan Mystic Night (Apartemen Tinggi 4 Lantai, Apartemen Panjang
     Lebar 3 Lantai, Rumah 2 Tingkat Cottage, Rumah 2 Tingkat Manor, Rumah 1 Lantai,
     Watchtower/Menara Rune, Toko/Tavern Mystic, Kuil Kuno) + buildings_all_variants_sheet.png

4. 04_Portal_Animated/
   - portal_mystic_cyan (6 frame animasi, 64x96 px/frame + sprite sheet)
   - portal_boss_violet (6 frame animasi, 64x96 px/frame + sprite sheet)

5. 05_Crystal_Drop_Items/
   - 6 tipe kristal drop kecil (16x16 px, masing-masing 4 frame animasi mengkilap):
     Cyan Mystic, Emerald Heal, Violet Mana, Crimson Rare, Gold Legendary, Shard Cluster
   - Tersedia satuan per frame, sprite sheet per warna, dan all_crystals_16x16_sheet.png

----------------------------------------------------------------
SETTING IMPORT DI UNITY (WAJIB BIAR PIXEL ART TAJAM!)
----------------------------------------------------------------
1. Pilih semua file PNG di folder Assets Unity.
2. Di Inspector:
   - Texture Type      : Sprite (2D and UI)
   - Pixels Per Unit   : 32  (untuk Tileset, Pohon, Bangunan, Portal)
                         16 atau 32 (untuk Kristal Drop sesuai skala karakter)
   - Filter Mode       : Point (no filter)
   - Compression       : None
3. Klik Apply.

Untuk Sprite Sheet (Tileset / Portal / Kristal):
- Ubah Sprite Mode menjadi "Multiple" -> buka "Sprite Editor" -> Slice:
  * Tileset  : Grid By Cell Size -> 32 x 32
  * Portal   : Grid By Cell Size -> 64 x 96
  * Kristal  : Grid By Cell Size -> 16 x 16
- Untuk animasi Portal & Kristal: seleksi semua frame di Project window, lalu
  drag langsung ke Scene Hierarchy -> Unity otomatis membuat Animation Clip!
================================================================
