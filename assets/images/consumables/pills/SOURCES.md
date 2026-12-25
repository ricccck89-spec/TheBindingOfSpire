# Pill Sprite Sources & Provenance

All 28 pill icons (13 standard pills + 1 gold pill + 13 horse pills + 1 golden horse pill) in this directory are original pixel-art pickup sprites extracted directly from the local installation of *The Binding of Isaac: Repentance* (`E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`, read-only).

## Source & Processing Notes
- **Source Archives**: `resources\packed\graphics.a` / `resources\packed\repentance.a` / `resources\packed\animations.a` (extracted via official `tools\ResourceExtractor\ResourceExtractor.exe` in an isolated scratch directory).
- **Spritesheet**: `resources/gfx/items/pick ups/Pickup_007_Pill.png` (`256x256` RGBA PNG).
- **ANM2 Definitions**: `resources/gfx/005.071_pill blue-blue.anm2` .. `005.084_pill gold-gold.anm2` and `005.071_horse pill blue-blue.anm2` .. `005.084_horse pill gold-gold.anm2`.
- **Processing**: Cropped each 32x32 cell's exact non-transparent bounding box and applied integer 5x nearest-neighbor scaling centered onto a uniform `128x128` transparent RGBA PNG canvas. Zero AI generation or repainting.

## Face Costume VFX (Embedded in `assets/embedded/`)
- `vfx_pill_i_found_pills.png`: Extracted from `resources/gfx/characters/costumes/costume_i found pills.png` (`0,0,32,32` via `n002_i found pills.anm2`), 4x nearest-neighbor scaled (`19x11 -> 76x44` on `128x128`).
- `vfx_pill_i_found_horse_pills.png`: Extracted from `resources/gfx/characters/costumes/n_mega_foundpills.png` (`0,0,32,32` via `n_i_found_horse_pills.anm2`), 4x nearest-neighbor scaled (`28x26 -> 112x104` on `128x128`).

## All 28 Pill Sprites

| Pill Color | Variant | PillColor ID | Output File | ANM2 Crop | Orig -> Output | SHA-1 (12) |
| :--- | :---: | :---: | :--- | :---: | :---: | :--- |
| Blue / Blue | Normal | 1 | `pill_blue_blue.png` | `(0,0,32,32)` | `17x17 -> 85x85` | `072f4b90f9f2` |
| White / Blue | Normal | 2 | `pill_white_blue.png` | `(32,0,32,32)` | `13x19 -> 65x95` | `a4430bbe5056` |
| Orange / Orange | Normal | 3 | `pill_orange_orange.png` | `(64,0,32,32)` | `17x17 -> 85x85` | `5c4dd267ad63` |
| White / White | Normal | 4 | `pill_white_white.png` | `(0,32,32,32)` | `13x19 -> 65x95` | `17380bb83a16` |
| Red Dots / Red | Normal | 5 | `pill_reddots_red.png` | `(32,32,32,32)` | `17x17 -> 85x85` | `c13ba42cfbac` |
| Pink / Red | Normal | 6 | `pill_pink_red.png` | `(64,32,32,32)` | `17x17 -> 85x85` | `346d7867f172` |
| Blue / CadetBlue | Normal | 7 | `pill_blue_cadetblue.png` | `(0,64,32,32)` | `13x19 -> 65x95` | `1c84a7584071` |
| Yellow / Orange | Normal | 8 | `pill_yellow_orange.png` | `(32,64,32,32)` | `17x17 -> 85x85` | `eea705bf07a1` |
| Orange Dots / White | Normal | 9 | `pill_orangedots_white.png` | `(64,64,32,32)` | `17x17 -> 85x85` | `6b0903b109ba` |
| White / Azure | Normal | 10 | `pill_white_azure.png` | `(96,0,32,32)` | `19x13 -> 95x65` | `12c50f2ce8d4` |
| Black / Yellow | Normal | 11 | `pill_black_yellow.png` | `(96,32,32,32)` | `13x19 -> 65x95` | `957ae7158f76` |
| White / Black | Normal | 12 | `pill_white_black.png` | `(96,64,32,32)` | `17x17 -> 85x85` | `a0dfbd2d7fcc` |
| White / Yellow | Normal | 13 | `pill_white_yellow.png` | `(96,96,32,32)` | `19x13 -> 95x65` | `d28d58c0e340` |
| Gold | Normal | 14 | `pill_gold.png` | `(160,128,32,32)` | `17x17 -> 85x85` | `28d257474fda` |
| Blue / Blue | Horse | 1 + `0x800` | `horse_pill_blue_blue.png` | `(128,0,32,32)` | `23x23 -> 115x115` | `683237aa642c` |
| White / Blue | Horse | 2 + `0x800` | `horse_pill_white_blue.png` | `(160,0,32,32)` | `17x25 -> 85x125` | `a262d41fa246` |
| Orange / Orange | Horse | 3 + `0x800` | `horse_pill_orange_orange.png` | `(192,0,32,32)` | `23x23 -> 115x115` | `94bf7bd7fe1b` |
| White / White | Horse | 4 + `0x800` | `horse_pill_white_white.png` | `(128,32,32,32)` | `17x25 -> 85x125` | `041f6d610d5e` |
| Red Dots / Red | Horse | 5 + `0x800` | `horse_pill_reddots_red.png` | `(160,32,32,32)` | `23x23 -> 115x115` | `a29df8672e7f` |
| Pink / Red | Horse | 6 + `0x800` | `horse_pill_pink_red.png` | `(192,32,32,32)` | `23x23 -> 115x115` | `8ca7ce91e2bc` |
| Blue / CadetBlue | Horse | 7 + `0x800` | `horse_pill_blue_cadetblue.png` | `(128,64,32,32)` | `17x25 -> 85x125` | `6a3059741f8f` |
| Yellow / Orange | Horse | 8 + `0x800` | `horse_pill_yellow_orange.png` | `(160,64,32,32)` | `23x23 -> 115x115` | `b1374eea9dcc` |
| Orange Dots / White | Horse | 9 + `0x800` | `horse_pill_orangedots_white.png` | `(192,64,32,32)` | `23x23 -> 115x115` | `5b9b88518dfd` |
| White / Azure | Horse | 10 + `0x800` | `horse_pill_white_azure.png` | `(224,0,32,32)` | `25x17 -> 125x85` | `1d476108921e` |
| Black / Yellow | Horse | 11 + `0x800` | `horse_pill_black_yellow.png` | `(224,32,32,32)` | `17x25 -> 85x125` | `202f6a3fc77e` |
| White / Black | Horse | 12 + `0x800` | `horse_pill_white_black.png` | `(224,64,32,32)` | `23x23 -> 115x115` | `e403d58bb24c` |
| White / Yellow | Horse | 13 + `0x800` | `horse_pill_white_yellow.png` | `(224,96,32,32)` | `25x17 -> 125x85` | `d68ea8276af5` |
| Gold | Horse | 14 + `0x800` | `horse_pill_gold.png` | `(128,128,32,32)` | `23x23 -> 115x115` | `077926e4f259` |
