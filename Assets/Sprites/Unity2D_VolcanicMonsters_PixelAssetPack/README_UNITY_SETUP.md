# Unity 2D Pixel Art Asset Pack — Volcanic Monsters & Lava Tileset

Paket aset 2D pixel art lengkap siap pakai untuk **Unity 2D**, dibuat mengacu pada gaya visual, palet warna, dan karakter referensi.

## Isi Paket

### 1. `01_Enemies/` — 4 Karakter Monster × 3 Variasi Warna (Total 12 Variasi!)
Setiap karakter dan variasi sudah dilengkapi:
- `*_spritesheet_4x4.png` (`512×512` px, grid `4×4`, ukuran cell seragam `128×128` px, bottom-center aligned)
  - **Row 1**: Idle (4 frame)
  - **Row 2**: Walk / Run (4 frame)
  - **Row 3**: Attack (4 frame)
  - **Row 4**: Hurt & Death (4 frame)
- `strips/` — Sprite strip horizontal per animasi (`512×128` px): `idle_strip_4f.png`, `walk_strip_4f.png`, `attack_strip_4f.png`, `death_strip_4f.png`
- `frames/` — 16 file PNG transparan terpisah (`idle_01.png` s/d `death_04.png`)

Daftar Monster & Variasi:
1. **01_RedSkullBull**: `Crimson_Original`, `Obsidian_Shadow`, `Molten_Gold`
2. **02_WhiteSkeleton**: `Bone_Original`, `Cursed_Jade`, `Volcanic_Ash`
3. **03_GreenMaskBrute**: `Moss_Original`, `Magma_Crimson`, `Abyss_Indigo`
4. **04_PinkSkullDemon**: `Magenta_Original`, `Inferno_Flame`, `Venom_Teal`

### 2. `02_Tilesets/` — 3 Variasi Biome Tileset & Props
- **Volcanic_Lava_Original** (Batu abu-abu & lava merah-oranye sesuai referensi)
- **Cursed_Poison_Green** (Variasi gua beracun hijau)
- **Void_Obsidian_Purple** (Variasi dungeon ungu-obsidian)

Setiap variasi berisi:
- Grid `4×4` siap Unity Tilemap Palette dalam 2 resolusi: `64×64` px/tile (`256×256`) dan `128×128` px/tile (`512×512`)
- `tiles_64x64/` & `tiles_128x128/`: 16 tile terpisah (ground top left/mid/right/corner, wall left/center/right, ceiling lava drip, floating platform left/mid/right/single, 4 variasi lava)
- `props/`: 5 dekorasi lingkungan transparan (stone pillar, lava spikes, skull pile, obsidian crystal, lava rubble)

### 3. `03_Backgrounds/` — 3 Variasi Background
- `bg_volcanic_canyon_sunset` (Original)
- `bg_volcanic_canyon_eclipse` (Variasi malam/boss)
- `bg_volcanic_canyon_toxic` (Variasi toxic wasteland)
Tersedia dalam resolusi HD (`1920×1080`) dan Retro Native (`640×360`).

---

## Cara Import di Unity 2D (Wajib Biar Pixel Tajam!)

### A. Setting Import Sprite Karakter
1. Drag folder `01_Enemies` ke dalam folder `Assets/` di Unity.
2. Pilih file `*_spritesheet_4x4.png`, lalu atur di **Inspector**:
   - **Texture Type**: `Sprite (2D and UI)`
   - **Sprite Mode**: `Multiple`
   - **Pixels Per Unit (PPU)**: `64` (atau `128` jika ingin 1 karakter = 1 unit grid)
   - **Filter Mode**: `Point (no filter)` *(penting agar pixel tidak blur!)*
   - **Compression**: `None`
3. Klik **Apply**, lalu buka **Sprite Editor**:
   - Klik **Slice** → **Type**: `Grid By Cell Size` → **Pixel Size**: `X: 128`, `Y: 128` → **Pivot**: `Bottom Center` → klik **Slice** → **Apply**.
4. Drag 4 frame per baris langsung ke Hierarchy/Scene untuk otomatis membuat `Animation Clip` (`Idle`, `Walk`, `Attack`, `Death`). Atur **Sample Rate** di Animation Window ke `6–8 FPS` (atau `10 FPS` untuk Attack).

### B. Setting Import Tileset & Tilemap
1. Pilih `*_Tileset_4x4_64px.png`:
   - **Sprite Mode**: `Multiple`
   - **Pixels Per Unit**: `64`
   - **Filter Mode**: `Point (no filter)`
   - **Compression**: `None`
2. Di **Sprite Editor** → **Slice** → `Grid By Cell Size` (`64 × 64`) → **Apply**.
3. Buka **Window → 2D → Tile Palette**, buat Palette baru, lalu drag file tileset yang sudah di-slice ke dalam Tile Palette untuk langsung melukis level!
