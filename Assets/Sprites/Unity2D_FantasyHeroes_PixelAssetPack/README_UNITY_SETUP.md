# Unity 2D Pixel Art Asset Pack — Fantasy Heroes & Highland Tileset

Paket aset 2D pixel art lengkap siap pakai untuk **Unity 2D**, dibuat mengacu pada gaya chibi RPG, palet warna, dan keenam karakter referensi.

## Isi Paket

### 1. `01_Heroes/` — 6 Karakter Hero × 3 Variasi Kostum (Total 18 Variasi!)
Setiap karakter dan variasi sudah dilengkapi:
- `*_spritesheet_4x4.png` (`512×512` px, grid `4×4`, ukuran cell seragam `128×128` px, bottom-center aligned)
  - **Row 1**: Idle (4 frame)
  - **Row 2**: Walk / Run (4 frame)
  - **Row 3**: Attack (4 frame — senjata/sihir sesuai kelas masing-masing)
  - **Row 4**: Hurt & Death (4 frame)
- `strips/` — Sprite strip horizontal per animasi (`512×128` px): `idle_strip_4f.png`, `walk_strip_4f.png`, `attack_strip_4f.png`, `death_strip_4f.png`
- `frames/` — 16 file PNG transparan terpisah (`idle_01.png` s/d `death_04.png`)

Daftar Hero & Variasi:
1. **01_Bearded_Brawler** (Kapak): `Classic_Original`, `Frost_Woodsman`, `Crimson_Berserker`
2. **02_DarkHair_Rogue** (Pedang Cepat): `Classic_Original`, `Shadow_Assassin`, `Scarlet_Scout`
3. **03_Crimson_Duelist** (Rapier): `Crimson_Original`, `Sapphire_Noble`, `Emerald_Captain`
4. **04_Blue_Knight** (Broadsword): `Azure_Original`, `Crimson_Paladin`, `Emerald_Sentinel`
5. **05_Blonde_Ranger** (Panah): `Forest_Original`, `Frost_Hunter`, `Autumn_Archer`
6. **06_Purple_Witch** (Sihir Tongkat): `Arcane_Original`, `Crimson_Pyromancer`, `Emerald_Druid`

### 2. `02_Tilesets/` — 3 Variasi Biome Highland & Props
- **Highland_Spring_Original** (Rumput hijau, tebing batu abu-abu, jembatan kayu, kastil & air)
- **Highland_Autumn_Gold** (Variasi musim gugur keemasan)
- **Highland_Twilight_Frost** (Variasi senja/es)

Setiap variasi berisi:
- Grid `4×4` siap Unity Tilemap Palette dalam 2 resolusi: `64×64` px/tile (`256×256`) dan `128×128` px/tile (`512×512`)
- `tiles_64x64/` & `tiles_128x128/`: 16 tile terpisah (tebing rumput, tangga batu, dinding tebing, overhang, pulau melayang, batu kastil, jembatan kayu, permukaan air)
- `props/`: 5 dekorasi transparan (papan penunjuk jalan, peti harta karun, pohon pinus, lentera batu, tong & peti kayu)

### 3. `03_Backgrounds/` — 3 Variasi Background
- `bg_highland_sky_day` (Siang berawan sesuai referensi)
- `bg_highland_sky_sunset` (Senja keemasan)
- `bg_highland_sky_night` (Malam pegunungan)
Tersedia dalam resolusi HD (`1920×1080`) dan Retro Native (`640×360`).

---

## Cara Import di Unity 2D

### A. Setting Import Sprite Karakter
1. Drag folder `01_Heroes` ke folder `Assets/` di Unity.
2. Pilih file `*_spritesheet_4x4.png`, atur di **Inspector**:
   - **Texture Type**: `Sprite (2D and UI)`
   - **Sprite Mode**: `Multiple`
   - **Pixels Per Unit (PPU)**: `64` (atau `128` sesuai skala kameramu)
   - **Filter Mode**: `Point (no filter)` *(wajib agar pixel tajam!)*
   - **Compression**: `None`
3. Klik **Apply** → buka **Sprite Editor** → **Slice** → `Grid By Cell Size` (`128 × 128`), **Pivot**: `Bottom Center` → **Slice** → **Apply**.
4. Drag 4 frame per baris ke Scene untuk membuat `Animation Clip` (`Idle`, `Walk`, `Attack`, `Death`) dengan Sample Rate `8–10 FPS`.

### B. Setting Import Tileset & Tilemap
1. Pilih `*_Tileset_4x4_64px.png` → **Sprite Mode**: `Multiple`, **PPU**: `64`, **Filter Mode**: `Point (no filter)`, **Compression**: `None`.
2. Di **Sprite Editor** → **Slice** → `Grid By Cell Size` (`64 × 64`) → **Apply**.
3. Drag ke **Window → 2D → Tile Palette** untuk langsung melukis map!
