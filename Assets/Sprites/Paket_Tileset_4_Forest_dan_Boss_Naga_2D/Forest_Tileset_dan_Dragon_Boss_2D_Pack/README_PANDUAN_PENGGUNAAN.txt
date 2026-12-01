================================================================================
PAKET TILESET 4 TEMA HUTAN (2D PIXEL ART) & SPRITE BOSS NAGA MERAH
================================================================================

Daftar Isi Folder di dalam ZIP ini:
--------------------------------------------------------------------------------
1. 01_Forest_Tilesets/
   Berisi 4 Tema Tileset Hutan yang selaras 100% dengan 4 Background Hutan:
   - 01_Emerald_Forest/       (Hutan Zamrud Rimbun & Batu Rune)
   - 02_Mystic_Night_Forest/  (Hutan Malam Mistis & Jamur Bercahaya Biru)
   - 03_Autumn_Ruins_Forest/  (Hutan Musim Gugur & Reruntuhan Kuil Kuno)
   - 04_Volcanic_Boss_Arena/  (Hutan Terbakar & Arena Lava Bos Naga Merah)

   Di setiap folder tema terdapat:
   * <Tema>_Tileset_Sheet_32x32.png : Master Tileset Sheet ukuran grid 32x32 px (256x128 px)
   * <Tema>_Tileset_Sheet_64x64.png : Master Tileset Sheet ukuran grid 64x64 px (512x256 px)
   * tiles_32x32_individual/        : 32 file PNG transparan terpisah (32x32 px)
   * tiles_64x64_individual/        : 32 file PNG transparan terpisah (64x64 px)
   * tiles_64x64_from_scene_texture/: 34 potongan tekstur tanah langsung dari scene (64x64 px)

2. 02_Forest_Backgrounds_and_Parallax/
   Berisi ke-4 gambar Background Hutan resolusi penuh (1376x768 px) beserta
   potongan 3 Layer Parallax (Layer1_Canopy_Sky, Layer2_Midground_Trees,
   Layer3_Foreground_Floor_Strip) untuk efek kamera bergerak (Parallax Scrolling).

3. 03_Dragon_Boss_Sprites_Sliced/
   Berisi seluruh 61 frame animasi Bos Naga Merah yang sudah dipotong per-frame
   dan dihapus background-nya (Format RGBA PNG Transparan):
   - 01_Idle/          (4 frame)
   - 02_Enraged/       (12 frame mode ngamuk & aura api)
   - 03_Walking/       (10 frame jalan kiri & kanan)
   - 04_Stomp_Attack/  (8 frame serangan menginjak & gelombang kejut)
   - 05_Fire_Breath/   (17 frame semburan api ke samping & ke bawah)
   - 06_Hurt/          (4 frame terkena serangan)
   - 07_Death/         (6 frame kalah & hancur jadi abu)

4. tileset_metadata.json
   File konfigurasi daftar ID tile (1 s/d 32), posisi baris/kolom, dan tipe collision.

Panduan Import Cepat ke Game Engine:
--------------------------------------------------------------------------------
- UNITY:
  Ubah Texture Type menjadi 'Sprite (2D and UI)', Sprite Mode = 'Multiple',
  Filter Mode = 'Point (no filter)', Compression = 'None'. Buka Sprite Editor ->
  Slice -> Grid by Cell Size -> Masukkan 32x32 (atau 64x64).
- GODOT ENGINE:
  Masukkan <Tema>_Tileset_Sheet_64x64.png ke TileSet resource -> Texture Filter =
  'Nearest' -> Set Tile Size ke 64x64 px (atau 32x32 px untuk versi 32x32).
================================================================================
