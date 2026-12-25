# Pill Audio Sources & Provenance

All pill sound effects and announcer voiceovers used by `BindingOfTheSpire` are lossless byte-for-byte copies extracted directly from the local installation of *The Binding of Isaac: Repentance* (`E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`, read-only).

## Embedded Pill Feedback & Fart SFX (`assets/embedded/`)

| Mod Filename | `sounds.xml` ID / Enum | Archive Path | Size (Bytes) | SHA-1 (12) | Usage |
| :--- | :---: | :--- | :---: | :--- | :--- |
| `pill_thumbs_up.wav` | 268 (`SOUND_THUMBSUP`) | `resources/sfx/Feedback/thumbs up.wav` | 16,720 | `ebf6fb6534be` | Normal positive/neutral pill feedback |
| `pill_thumbs_down.wav` | 267 (`SOUND_THUMBS_DOWN`) | `resources/sfx/Feedback/thumbs down.wav` | 33,872 | `5671537fc971` | Normal negative pill feedback |
| `pill_thumbs_up_amplified.wav` | 602 (`SOUND_THUMBSUP_AMPLIFIED`) | `resources/sfx/thumbs up amplified.wav` | 73,168 | `a5591be8254b` | Horse positive/neutral pill feedback |
| `pill_thumbs_down_amplified.wav` | 603 (`SOUND_THUMBSDOWN_AMPLIFIED`) | `resources/sfx/thumbs down amplified.wav` | 90,328 | `4e3863060035` | Horse negative pill feedback |
| `pill_fart_mega.wav` | 489 (`SOUND_FART_MEGA`) | `resources/sfx/fart_mega.wav` | 487,782 | `153dd1af6bc1` | Horse *Bad Gas* / *X-Lax* / *Something's Wrong* fart SFX |

## Packaged Pill Announcer Voiceovers (`BindingOfTheSpire.pck` -> `res://BindingOfTheSpire/audio/pills/`)

All 100 deep-male announcer voiceovers (50 normal + 50 Horse/Mega) are packaged into `BindingOfTheSpire.pck` as raw PCM 16-bit WAVs and lazy-loaded via `Godot.FileAccess` + `AudioStreamWav.LoadFromBuffer`.
Note: In Repentance `enums.lua`, `SOUND_MEGA_HEALTH_UP` (`766`) and `SOUND_MEGA_HEALTH_DOWN` (`767`) are ordered inversely to `PillEffect` `6` (`HEALTH_DOWN`) and `7` (`HEALTH_UP`), which is explicitly mapped here.

| Pill ID | Normal File | Normal `sounds.xml` | Normal Source | Normal Size / SHA-1 | Mega File | Mega `sounds.xml` | Mega Source | Mega Size / SHA-1 |
| :---: | :--- | :---: | :--- | :--- | :--- | :---: | :--- | :--- |
| `0` | `normal/pill_vo_00.wav` | `328` | `sfx/Voiceover/Bad Gas 2.wav` | 253,486 B (`ef640d5260eb`) | `mega/pill_mega_vo_00.wav` | `760` | `sfx/voiceover/mega/Bad Gas.wav` | 309,568 B (`d14c2f97197e`) |
| `1` | `normal/pill_vo_01.wav` | `329` | `sfx/Voiceover/Bad Trip 1.wav` | 112,594 B (`b810e1bc4dbb`) | `mega/pill_mega_vo_01.wav` | `761` | `sfx/voiceover/mega/Bad Trip.wav` | 265,352 B (`b15059e9a330`) |
| `2` | `normal/pill_vo_02.wav` | `330` | `sfx/Voiceover/Balls of Steel 4.wav` | 144,648 B (`7b3f19bbb17f`) | `mega/pill_mega_vo_02.wav` | `762` | `sfx/voiceover/mega/Balls of Steel.wav` | 453,040 B (`9f5887ee08f8`) |
| `3` | `normal/pill_vo_03.wav` | `332` | `sfx/Voiceover/Bombs Are Key 1.wav` | 171,528 B (`b9807e4d39c7`) | `mega/pill_mega_vo_03.wav` | `763` | `sfx/voiceover/mega/Bombs Are Key.wav` | 334,972 B (`10da6cc4a841`) |
| `4` | `normal/pill_vo_04.wav` | `339` | `sfx/Voiceover/Explosive Diahhrea 2.wav` | 311,798 B (`964f3bcf9243`) | `mega/pill_mega_vo_04.wav` | `764` | `sfx/voiceover/mega/Explosive Diarrhea.wav` | 639,788 B (`598ea24c78f1`) |
| `5` | `normal/pill_vo_05.wav` | `340` | `sfx/Voiceover/Full Health 1.wav` | 90,858 B (`bd8430b5213b`) | `mega/pill_mega_vo_05.wav` | `765` | `sfx/voiceover/mega/Full Health.wav` | 218,312 B (`ba06f2e246bf`) |
| `6` | `normal/pill_vo_06.wav` | `342` | `sfx/Voiceover/Health Down 2.wav` | 134,576 B (`3805f4e625bd`) | `mega/pill_mega_vo_06.wav` | `767` | `sfx/voiceover/mega/Health Down.wav` | 398,944 B (`c0934a6c716f`) |
| `7` | `normal/pill_vo_07.wav` | `343` | `sfx/Voiceover/Health Up 1.wav` | 123,472 B (`0768eb88104b`) | `mega/pill_mega_vo_07.wav` | `766` | `sfx/voiceover/mega/Health Up.wav` | 259,708 B (`3accd0bb6688`) |
| `8` | `normal/pill_vo_08.wav` | `345` | `sfx/Voiceover/I Found Pills 3.wav` | 161,198 B (`2977c914cc4e`) | `mega/pill_mega_vo_08.wav` | `768` | `sfx/voiceover/mega/I Found Pills.wav` | 412,116 B (`a63e5a17a4ad`) |
| `9` | `normal/pill_vo_09.wav` | `357` | `sfx/Voiceover/Puberty 1.wav` | 76,878 B (`cf42f07ea032`) | `mega/pill_mega_vo_09.wav` | `769` | `sfx/voiceover/mega/Puberty.wav` | 336,852 B (`b33b2d378a29`) |
| `10` | `normal/pill_vo_10.wav` | `356` | `sfx/Voiceover/Pretty Fly 5.wav` | 201,490 B (`096e3afec557`) | `mega/pill_mega_vo_10.wav` | `770` | `sfx/voiceover/mega/Pretty Fly.wav` | 342,496 B (`0688e508b8fd`) |
| `11` | `normal/pill_vo_11.wav` | `359` | `sfx/Voiceover/Range Down 2.wav` | 115,830 B (`0bf42d15926f`) | `mega/pill_mega_vo_11.wav` | `771` | `sfx/voiceover/mega/Range Down.wav` | 360,372 B (`5324f71b84ce`) |
| `12` | `normal/pill_vo_12.wav` | `360` | `sfx/Voiceover/Range Up 1.wav` | 106,544 B (`7120795cee03`) | `mega/pill_mega_vo_12.wav` | `772` | `sfx/voiceover/mega/Range Up.wav` | 259,708 B (`f9375fdfcb32`) |
| `13` | `normal/pill_vo_13.wav` | `363` | `sfx/Voiceover/Speed Down 2.wav` | 148,406 B (`486cd449db07`) | `mega/pill_mega_vo_13.wav` | `773` | `sfx/voiceover/mega/Speed Down.wav` | 436,576 B (`8e50db3a8f71`) |
| `14` | `normal/pill_vo_14.wav` | `364` | `sfx/Voiceover/Speed Up 2.wav` | 118,318 B (`097847acee3f`) | `mega/pill_mega_vo_14.wav` | `774` | `sfx/voiceover/mega/Speed Up.wav` | 210,784 B (`f5fb2d3e0e22`) |
| `15` | `normal/pill_vo_15.wav` | `367` | `sfx/Voiceover/Tears Down 5.wav` | 119,934 B (`73aaa91e1aec`) | `mega/pill_mega_vo_15.wav` | `775` | `sfx/voiceover/mega/Tears Down.wav` | 383,892 B (`96c490815fe2`) |
| `16` | `normal/pill_vo_16.wav` | `368` | `sfx/Voiceover/Tears Up 2.wav` | 88,726 B (`b1db8c54ba53`) | `mega/pill_mega_vo_16.wav` | `776` | `sfx/voiceover/mega/Tears Up.wav` | 225,836 B (`3b5a580ad4f8`) |
| `17` | `normal/pill_vo_17.wav` | `351` | `sfx/Voiceover/Luck Down 2.wav` | 133,832 B (`92dc6fdacab4`) | `mega/pill_mega_vo_17.wav` | `777` | `sfx/voiceover/mega/Luck Down.wav` | 346,260 B (`da7ea90ba6ea`) |
| `18` | `normal/pill_vo_18.wav` | `352` | `sfx/Voiceover/Luck Up 1.wav` | 124,408 B (`a640f8cf17e1`) | `mega/pill_mega_vo_18.wav` | `778` | `sfx/voiceover/mega/Luck Up.wav` | 184,444 B (`c7d75d3ca321`) |
| `19` | `normal/pill_vo_19.wav` | `369` | `sfx/Voiceover/Telepills 4.wav` | 174,824 B (`f370109dd231`) | `mega/pill_mega_vo_19.wav` | `779` | `sfx/voiceover/mega/Telepills.wav` | 286,048 B (`a7f5295e89ed`) |
| `20` | `normal/pill_vo_20.wav` | `324` | `sfx/Voiceover/48 Hr Energy 6.wav` | 254,134 B (`fe5c5a9bce4a`) | `mega/pill_mega_vo_20.wav` | `780` | `sfx/voiceover/mega/48 hr Energy!.wav` | 485,500 B (`7d4054a74f33`) |
| `21` | `normal/pill_vo_21.wav` | `344` | `sfx/Voiceover/Hematemisis 1.wav` | 114,324 B (`959a728dd6d4`) | `mega/pill_mega_vo_21.wav` | `781` | `sfx/voiceover/mega/Hemetemisis.wav` | 355,668 B (`dac137d53b8d`) |
| `22` | `normal/pill_vo_22.wav` | `353` | `sfx/Voiceover/Paralysis 3.wav` | 172,780 B (`e8d4d9a83550`) | `mega/pill_mega_vo_22.wav` | `782` | `sfx/voiceover/mega/Paralysis.wav` | 295,456 B (`406fbf9c6ca4`) |
| `23` | `normal/pill_vo_23.wav` | `362` | `sfx/Voiceover/See 4Ever 1.wav` | 231,376 B (`be1f348d4d00`) | `mega/pill_mega_vo_23.wav` | `783` | `sfx/voiceover/mega/I Can See Forever.wav` | 515,604 B (`739b57aa7a5c`) |
| `24` | `normal/pill_vo_24.wav` | `355` | `sfx/Voiceover/Pheromones 2.wav` | 138,312 B (`0dd99fe10eaf`) | `mega/pill_mega_vo_24.wav` | `784` | `sfx/voiceover/mega/Pheremones.wav` | 511,840 B (`66f5ead04755`) |
| `25` | `normal/pill_vo_25.wav` | `326` | `sfx/Voiceover/Amnesia 2.wav` | 83,136 B (`442a042bffd8`) | `mega/pill_mega_vo_25.wav` | `785` | `sfx/voiceover/mega/Amnesia.wav` | 350,024 B (`83a2530d5a29`) |
| `26` | `normal/pill_vo_26.wav` | `350` | `sfx/Voiceover/Lemon Party 1.wav` | 99,822 B (`fe84382f231e`) | `mega/pill_mega_vo_26.wav` | `786` | `sfx/voiceover/mega/Lemon Party.wav` | 519,368 B (`1d3564b6dcc9`) |
| `27` | `normal/pill_vo_27.wav` | `358` | `sfx/Voiceover/R U A WIZ 2.wav` | 159,200 B (`74fdb895488d`) | `mega/pill_mega_vo_27.wav` | `787` | `sfx/voiceover/mega/Are You A Wizard.wav` | 500,552 B (`a307deebd496`) |
| `28` | `normal/pill_vo_28.wav` | `406` | `sfx/Voiceover/Percs1.wav` | 66,686 B (`a10783363294`) | `mega/pill_mega_vo_28.wav` | `788` | `sfx/voiceover/mega/Perks.wav` | 178,796 B (`328252ab4126`) |
| `29` | `normal/pill_vo_29.wav` | `399` | `sfx/Voiceover/Addicted_01.wav` | 88,088 B (`eb3ae4e7c270`) | `mega/pill_mega_vo_29.wav` | `789` | `sfx/voiceover/mega/Addicted.wav` | 333,088 B (`249aecb2fdc6`) |
| `30` | `normal/pill_vo_30.wav` | `409` | `sfx/Voiceover/Relax 1.wav` | 156,032 B (`2d4a4ac94da8`) | `mega/pill_mega_vo_30.wav` | `790` | `sfx/voiceover/mega/Relax.wav` | 380,128 B (`c6dc4404e236`) |
| `31` | `normal/pill_vo_31.wav` | `412` | `sfx/Voiceover/___.wav` | 213,306 B (`79981f6fa432`) | `mega/pill_mega_vo_31.wav` | `791` | `sfx/voiceover/mega/Triple Question Mark_1.wav` | 183,500 B (`f89ef0068b10`) |
| `32` | `normal/pill_vo_32.wav` | `405` | `sfx/Voiceover/Larger_03.wav` | 162,124 B (`c7f02b870854`) | `mega/pill_mega_vo_32.wav` | `792` | `sfx/voiceover/mega/One Makes You Larger.wav` | 398,944 B (`1a35498018c3`) |
| `33` | `normal/pill_vo_33.wav` | `411` | `sfx/Voiceover/Small_05.wav` | 158,056 B (`8bc1c3125a08`) | `mega/pill_mega_vo_33.wav` | `793` | `sfx/voiceover/mega/One Makes You Small.wav` | 530,656 B (`fc4d0d14bfbb`) |
| `34` | `normal/pill_vo_34.wav` | `402` | `sfx/Voiceover/Infested!_02.wav` | 145,240 B (`34692ef8b22e`) | `mega/pill_mega_vo_34.wav` | `794` | `sfx/voiceover/mega/INfested.wav` | 310,392 B (`f14b235cc93b`) |
| `35` | `normal/pill_vo_35.wav` | `403` | `sfx/Voiceover/Infested_08.wav` | 111,300 B (`2cc4cbef6709`) | `mega/pill_mega_vo_35.wav` | `795` | `sfx/voiceover/mega/INfested_1.wav` | 352,844 B (`e1bfaa5c9bc5`) |
| `36` | `normal/pill_vo_36.wav` | `407` | `sfx/Voiceover/Power Pill_09.wav` | 116,822 B (`18c0267b4ad0`) | `mega/pill_mega_vo_36.wav` | `796` | `sfx/voiceover/mega/Power Pill.wav` | 342,496 B (`de5752ce626f`) |
| `37` | `normal/pill_vo_37.wav` | `410` | `sfx/Voiceover/Retro_05.wav` | 165,952 B (`63e5b139fe24`) | `mega/pill_mega_vo_37.wav` | `797` | `sfx/voiceover/mega/Retro Vision.wav` | 515,604 B (`d95d1730cbc8`) |
| `38` | `normal/pill_vo_38.wav` | `452` | `sfx/Voiceover/Friends 1.wav` | 173,588 B (`0ddefc2744f2`) | `mega/pill_mega_vo_38.wav` | `798` | `sfx/voiceover/mega/Friends til the End.wav` | 346,260 B (`ded289e63916`) |
| `39` | `normal/pill_vo_39.wav` | `443` | `sfx/Voiceover/X Lax 2.wav` | 120,852 B (`1fc1f95cba44`) | `mega/pill_mega_vo_39.wav` | `799` | `sfx/voiceover/mega/Exlax.wav` | 395,180 B (`48fbabc1baae`) |
| `40` | `normal/pill_vo_40.wav` | `444` | `sfx/Voiceover/Wrong 1.wav` | 117,012 B (`f567edc640f2`) | `mega/pill_mega_vo_40.wav` | `800` | `sfx/voiceover/mega/Something's Wrong.wav` | 440,340 B (`b5fc21595d46`) |
| `41` | `normal/pill_vo_41.wav` | `454` | `sfx/Voiceover/Drowsy 1.wav` | 131,092 B (`c8ed9940e30a`) | `mega/pill_mega_vo_41.wav` | `801` | `sfx/voiceover/mega/I'm Drowsy_1.wav` | 555,116 B (`d2d45ddaf562`) |
| `42` | `normal/pill_vo_42.wav` | `453` | `sfx/Voiceover/Excited 1.wav` | 127,508 B (`f9d1728a8390`) | `mega/pill_mega_vo_42.wav` | `802` | `sfx/voiceover/mega/I'm Excited.wav` | 302,044 B (`d99f9ae7dc0c`) |
| `43` | `normal/pill_vo_43.wav` | `451` | `sfx/Voiceover/Gulp 1.wav` | 80,148 B (`e6b3e7ef806b`) | `mega/pill_mega_vo_43.wav` | `803` | `sfx/voiceover/mega/Gulp.wav` | 142,108 B (`efc286b584aa`) |
| `44` | `normal/pill_vo_44.wav` | `448` | `sfx/Voiceover/Horf 2.wav` | 60,436 B (`1d44d75d47d1`) | `mega/pill_mega_vo_44.wav` | `804` | `sfx/voiceover/mega/Horf.wav` | 158,100 B (`2131c98c7bfe`) |
| `45` | `normal/pill_vo_45.wav` | `446` | `sfx/Voiceover/Sunshine 1.wav` | 245,268 B (`f1372f548354`) | `mega/pill_mega_vo_45.wav` | `805` | `sfx/voiceover/mega/Feels Like I'm Walkin on Sunshine.wav` | 628,500 B (`dd6ba2b96594`) |
| `46` | `normal/pill_vo_46.wav` | `445` | `sfx/Voiceover/Vurp 1.wav` | 88,596 B (`6fc7cab3adb2`) | `mega/pill_mega_vo_46.wav` | `806` | `sfx/voiceover/mega/Vurp.wav` | 173,152 B (`8f50111b7fae`) |
| `47` | `normal/pill_vo_47.wav` | `737` | `sfx/voiceover/Shot Speed down_2.wav` | 291,224 B (`556c9531f41c`) | `mega/pill_mega_vo_47.wav` | `807` | `sfx/voiceover/mega/Shot Speed Down Loud.wav` | 387,656 B (`64e345088241`) |
| `48` | `normal/pill_vo_48.wav` | `738` | `sfx/voiceover/Shot Speed Up_1.wav` | 286,048 B (`3e946c5f493b`) | `mega/pill_mega_vo_48.wav` | `808` | `sfx/voiceover/mega/Shot Speed Up Loud.wav` | 353,788 B (`8fa19a56f08e`) |
| `49` | `normal/pill_vo_49.wav` | `739` | `sfx/voiceover/Experimental Pill_1.wav` | 346,260 B (`59d2c85f54e8`) | `mega/pill_mega_vo_49.wav` | `809` | `sfx/voiceover/mega/Experimental Pill Loud.wav` | 462,920 B (`34792619285f`) |

## Reused Existing Original Isaac Assets
- `SoundKeys.FART_1..5` (`res://BindingOfTheSpire/audio/sfx/fart_1..5.wav`, `SOUND_FART` id=37): Normal *Bad Gas*.
- `SoundKeys.RELIC_EXPLOSION_1..3` (`explosion_strong1..3.wav`, id=184): *Explosive Diarrhea* & *Horf!*.
- `SoundKeys.RELIC_TELEPORT` (`Feedback/hell portal.wav`, id=214): *Telepills*.
- `SoundKeys.RELIC_HOLY` (`Feedback/holy!.wav`, id=54): *Balls of Steel* / *Power Pill!* / *Sunshine*.
- `SoundKeys.VAMP` (`vamp.wav`, id=157): *Full Health* / *Hematemesis*.
- `SoundKeys.POWER_UP_SPEWER` (`power_up_spewer.wav`, id=132): *Health Up* / *Puberty*.
- `SoundKeys.RELIC_BATTERY_CHARGE` (`Feedback/battery charge.wav`, id=170): *48 Hour Energy!*.
- `SoundKeys.RELIC_SUMMONSOUND` (`Feedback/summonsound.wav`, id=265): *Infested!* / *Infested?* / *Friends 'Till The End!*.
- `SoundKeys.VFX_ISAAC_FART` (`Effect_Fart.png`, `1000.034_Fart.anm2`): *Bad Gas*.
- `SoundKeys.VFX_ISAAC_EXPLOSION` (`Effect_029_Explosion.png`, `1000.001_Bomb Explosion.anm2`): *Explosive Diarrhea* & *Horf!*.
