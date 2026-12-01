# 2D Pixel Art Monster Asset Pack (Full Split Frames + Sprite Sheets)

Paket aset **8 Monster Pixel Art 2D** lengkap dengan frame animasi yang **sudah dipecah satu per satu (split individual PNG)** serta dilengkapi versi **Sprite Sheet**, **GIF Preview**, dan **JSON Metadata** siap pakai untuk **Unity, Godot, GameMaker, Construct, atau RPG Maker**.

## Daftar 8 Monster dalam Paket Ini
1. **`01_flame_slime` (Pyro Slime)** — Slime elemen api dengan inti magma & skill ledakan bola api.
2. **`02_shadow_bat` (Nightfang Bat)** — Kelelawar gua bayangan dengan kepakan sayap & skill gelombang sonik.
3. **`03_skeleton_warrior` (Boneguard Skeleton)** — Prajurit tengkorak berpedang dengan tebasan & skill duri jiwa biru.
4. **`04_venom_shroom` (Sporecap Myconid)** — Monster jamur beracun dengan spora neon & skill ledakan racun.
5. **`05_frost_golem` (Glacier Golem)** — Golem kristal es raksasa dengan hantaman tinju & skill duri es tanah.
6. **`06_void_beholder` (Abyssal Ocular)** — Mata iblis melayang bertentakel dengan skill tembakan laser void.
7. **`07_goblin_berserker` (Bloodaxe Goblin)** — Goblin kapak ganda cepat dengan tebasan & skill kapak berapi.
8. **`08_thunder_drake` (Volt Wyvern)** — Naga wyvern listrik bersayap dengan cakaran & skill semburan petir.

## 7 Animasi Lengkap di Setiap Monster (Sudah Dipecah per Frame!)
Setiap monster memiliki 7 folder animasi terpisah berisi file `.png` transparan per frame:
- `idle/` (4 frame) — Animasi diam / bernapas / melayang (loop).
- `walk_right/` (6 frame) — Animasi berjalan menghadap ke kanan (loop).
- `walk_left/` (6 frame) — Animasi berjalan menghadap ke kiri (loop).
- `attack/` (5 frame) — Animasi serangan fisik / tebasan jarak dekat.
- `skill/` (6 frame) — Animasi jurus / serangan elemen spesial (aura + proyektil/ledakan).
- `hurt/` (3 frame) — Animasi terkena serangan (knockback + flash).
- `death/` (6 frame) — Animasi tumbang dan hancur menjadi partikel.

## Struktur Folder
```text
pixel_art_monsters_2d_pack/
├── README.md
├── manifest.json
├── preview_catalog.png
└── monsters/
    ├── 01_flame_slime/
    │   ├── frames_128x128/          <-- FRAME SUDAH DIPECAH (Ukuran 128x128 tajam, siap drag & drop)
    │   │   ├── idle/ (frame_01.png .. frame_04.png)
    │   │   ├── walk_right/ (frame_01.png .. frame_06.png)
    │   │   ├── walk_left/ (frame_01.png .. frame_06.png)
    │   │   ├── attack/ (frame_01.png .. frame_05.png)
    │   │   ├── skill/ (frame_01.png .. frame_06.png)
    │   │   ├── hurt/ (frame_01.png .. frame_03.png)
    │   │   └── death/ (frame_01.png .. frame_06.png)
    │   ├── frames_32x32_native/     <-- FRAME SUDAH DIPECAH (Resolusi asli 32x32 pixel)
    │   ├── animations_gif/          <-- Preview GIF bergerak untuk tiap animasi
    │   ├── 01_flame_slime_spritesheet_128x128.png
    │   ├── 01_flame_slime_spritesheet_32x32.png
    │   └── metadata.json            <-- Data FPS, jumlah frame, dan pivot
    └── ... (02_shadow_bat s/d 08_thunder_drake)
```

## Tips Import ke Game Engine
- **Godot / Unity / Construct**: Kamu bisa langsung blok dan *drag-and-drop* file PNG di dalam folder `frames_128x128/<nama_animasi>/` ke `AnimatedSprite2D` (Godot) atau `Animation Window` (Unity).
- **Filter Tekstur**: Jika memakai folder `frames_32x32_native`, pastikan pengaturan tekstur diset ke **Nearest / Point (No Filter)** agar pixel tetap tajam dan tidak blur.
