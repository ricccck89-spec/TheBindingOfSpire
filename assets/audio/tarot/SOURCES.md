# Tarot Card Consumable Use Audio Source & Provenance

All 44 Tarot card consumables (22 upright + 22 reversed) in `BindingOfTheSpire` share a single original card/paper-flip sound effect extracted directly from the user's local installation of *The Binding of Isaac: Rebirth*.

## Source Details
- **Original Game Install Path**: `E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`
- **Source Archives**:
  - `resources\packed\sfx.a` (audio payload)
  - `resources\packed\config.a` (`resources/sounds.xml` sound index)
- **Extraction Method**: Official `tools\ResourceExtractor\ResourceExtractor.exe` executed against an isolated temporary scratch copy of `config.a` and `sfx.a` (original game installation directory left completely unmodified).
- **Internal Archive Path**: `resources/sfx/book page turn.wav`
- **Definition Reference**:
  - `resources/sounds.xml` (`<sound id="8"><sample weight="1" path="book page turn.wav" /></sound>`)
  - `Repentogon/resources/scripts/enums.lua` (`SoundEffect.SOUND_BOOK_PAGE_TURN_12 = 8`)

## Audio Format & Integrity
- **Format**: RIFF/WAVE, PCM 16-bit signed (`formatTag = 1`)
- **Channels**: Mono (`1` channel)
- **Sample Rate**: `44,100 Hz`
- **Duration**: `0.510 s` (`22,494` frames)
- **File Size**: `45,032` bytes
- **Loudness**: Peak `-0.7 dB` (`0.924`), RMS `-23.1 dB` (`0.070`)
- **Processing**: None — lossless byte-for-byte copy with no sample rate conversion, no re-encoding, and no gain/volume modification.
- **SHA-1**: `B3FA0145C4BFFEFE60CBB5FF70DC5142CA6D0C66`
- **SHA-256**: `78E46E4DCB99AC9CB21A7849AE040BB0D716C3FA4D4B6B4724C3C338AD63A2CC`

## Mod Integration
- **Destination File**: `assets/embedded/tarot_card_use.wav`
- **Embedded Resource Logical Name**: `BindingOfTheSpire.assets.embedded.tarot_card_use.wav`
- **Playback**: Loaded once and cached via `EmbeddedAssetHelper.LoadWav` / `PlayEmbeddedWav` on Godot's `"SFX"` audio bus.

## Announcer Voiceovers (44 Cards: 22 Upright + 22 Reversed)
- Each Tarot card consumable also plays its corresponding deep male announcer voice line (`SoundKeys.TAROT_*`, and `SoundKeys.Reversed(...)` for reversed cards) via `SoundManager.Instance.PlaySound(voicePath, 0.5f)`.
- These 44 WAV assets (`res://BindingOfTheSpire/audio/sfx/*.wav` and `res://BindingOfTheSpire/audio/sfx/reversed/*.wav`) are already packaged in `BindingOfTheSpire.pck` and reused directly without duplication.
