# RelicPresentationCatalog：96 件遗物原版表现资源核查与移植目录

> **最高原则**：本项目所有遗物与衍生牌的音效、动画、视觉表现，严格提取自本地《以撒的结合：忏悔》（The Binding of Isaac: Repentance+）真实游戏资源，零虚构、零 AI 生成、零外部游戏资源、零无根据强配。

## 一、本地原版资源核查与提取环境

- **本地原版游戏目录**：`E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`（**全程只读，原游戏目录未做任何修改**）
- **解包工具与方式**：使用游戏自带 `tools\ResourceExtractor\ResourceExtractor.exe` 对独立临时副本（`config.a`、`animations.a`、`sfx.a`、`graphics.a`、`afterbirth.a`、`afterbirthp.a`、`repentance.a`）进行解包；再结合 `Repentogon\resources\scripts\enums.lua` 与 `enums_ex.lua` 对照核查真实文件定义。
- **真实索引核查范围**：`resources/sounds.xml`（共 1,008 条音效定义，max id=1118）、`resources/items.xml`（覆盖全部 96 件遗物 ID）、`resources/giantbook.xml`（全部 Giantbook 书页定义）、`resources/entities2.xml`（`type=1000` 特效实体与对应 `.anm2` 帧表与精灵表）。
- **音频完整性**：本次新增的 28 个 WAV 全部已校验为原版无损字节拷贝（`RIFF/WAVE, PCM 16-bit signed, Mono, 44,100 Hz`），无重采样、无增益篡改、无格式转码；9 张原版 PNG 均按对应 `.anm2` 帧坐标与 30 FPS 时序在 Godot 中像素级渲染（`TextureFilterEnum.Nearest`）。

## 二、96 件遗物核查统计总览

- **核查遗物总数**：**96** 件（与 [`ISAAC_ITEMS_PROGRESS.md`](ISAAC_ITEMS_PROGRESS.md) 100% 一致）
- **优先级 1 — 原版专属音效 / 动画移植**：**15** 件（本次新增）
- **优先级 2 — 原版通用触发/激活表现移植**：**19** 件（严格核查原版真实存在且语义完全匹配）
- **既有表现核查通过 / 修复增强**：**14** 件（其中既有保留 8 件，修复误用或联机静音并补全原版视觉 6 件）
- **明确标记为「无可移植表现」**：**48** 件（纯数值/静态词条/仅拾取音/仅循环 BGM 等，按规范不强加表现）

## 三、96 件遗物逐一资源映射表

| 对应遗物 | 原版 Collectible ID | 原版表现 | 原版资源文件 | 资源类型 | 原版触发时机 | Mod 适配方式 | 验证状态 |
| :--- | :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| 内眼 / The Inner Eye ([`TheInnerEye.cs`](src/Relics/TheInnerEye.cs)) | 2 | 无可移植表现（纯被动泪弹数量叠加，无独立激活音效/动画） | — | 无 | 拾取后常驻三重射击 | 保持纯数值机制，不强加表现 | 不存在 |
| 弯勺魔术 / Spoon Bender ([`SpoonBender.cs`](src/Relics/SpoonBender.cs)) | 3 | 无可移植表现（纯被动跟踪弹道，无独立激活音效/动画） | — | 无 | 拾取后常驻跟踪 | 保持纯机制，不强加表现 | 不存在 |
| 柯吉猫的头 / Cricket's Head ([`CricketsHead.cs`](src/Relics/CricketsHead.cs)) | 4 | 无可移植表现（纯被动伤害/倍率加成，仅拾取时播通用拾取音） | — | 无 | 拾取后常驻加伤 | 保持纯数值机制，不强加表现 | 不存在 |
| 1UP! / 1up! ([`OneUp.cs`](src/Relics/OneUp.cs)) | 11 | 原版 1UP 复活音效（已有实现，保留） | `sfx.a` -> `resources/sfx/Feedback/1 up theremin.wav` (`sounds.xml` id=1 `SOUND_1UP`) | 音效 | 角色死亡复活时播放 | `OneUp.AfterPreventingDeath` 播放 `SoundKeys.ONE_UP_THEREMIN` | 已确认 |
| 魔法蘑菇 / Magic Mushroom ([`MagicMushroom.cs`](src/Relics/MagicMushroom.cs)) | 12 | 原版通用增益拾取音效（由误用的 `1_up_theremin.wav` 修正为 `power up spewer.wav`） | `sfx.a` -> `resources/sfx/Feedback/power up spewer.wav` (`sounds.xml` id=132 `SOUND_POWERUP_SPEWER`) | 音效 | 拾取强力属性增益道具时 | `MagicMushroom.AfterObtained` 保留角色放大 `ScaleTo(1.5f)` 并改播 `SoundKeys.POWER_UP_SPEWER` | 已确认 |
| 一美元 / A Dollar ([`ADollar.cs`](src/Relics/ADollar.cs)) | 18 | 无可移植表现（一次性给予金币，无独立专属音效） | — | 无 | 拾取时直接补满 99 硬币 | 保持获取即发钱机制，不强加表现 | 不存在 |
| 圣经 / The Bible ([`TheBible.cs`](src/Relics/TheBible.cs)) | 33 | 原版《圣经》Giantbook 书页动画 + 专属圣经音效 | `sfx.a` -> `resources/sfx/thebible.wav` (id=1038); `afterbirthp.a` -> `gfx/ui/giantbook/GiantBook_010_Bible.png` (`giantbook.xml` id=10) | 音效 + 动画 | 使用主动道具《圣经》获得飞行时 | `TheBible.OnRightClick` 播放 `RELIC_THE_BIBLE` + `PlayGiantBookOverlay(VFX_GIANTBOOK_BIBLE)` | 已确认 |
| 恶魔书 / Book of Belial ([`BookOfBelial.cs`](src/Relics/BookOfBelial.cs)) | 34 | 原版通用恶魔/黑暗卡激活音效（复用原版通用音效，非专属） | `sfx.a` -> `resources/sfx/devil_card.wav` (id=34 `SOUND_DEVIL_CARD`) | 音效 | 触发恶魔卡片/黑暗仪式增益时 | `BookOfBelial.OnRightClick` 获得力量时播放 `RELIC_DEVIL_CARD` | 已确认 |
| 死灵书 / The Necronomicon ([`Necronomicon.cs`](src/Relics/Necronomicon.cs)) | 35 | 原版死灵书死亡卡片混响音效（已有）+ Giantbook 抖动书页动画（补充） | `sfx.a` -> `resources/sfx/Feedback/death card mix.wav` (id=33 `SOUND_DEATH_CARD`); `afterbirthp.a` -> `gfx/ui/giantbook/GiantBook_001_Necronomicon.png` (`giantbook.xml` id=1, `Shake`) | 音效 + 动画 | 使用主动道具《死灵书》对全屏造成伤害时 | `Necronomicon.OnRightClick` 播放 `DEATH_CARD_MIX` + `PlayGiantBookOverlay(VFX_GIANTBOOK_NECRONOMICON, shake: true)` | 已确认 |
| 神风！ / Kamikaze! ([`Kamikaze.cs`](src/Relics/Kamikaze.cs)) | 40 | 原版强力爆炸音效 + 原版爆炸动画（复用原版通用爆炸表现） | `sfx.a` -> `resources/sfx/explosion_strong1..3.wav` (id=184 `SOUND_EXPLOSION_STRONG`); `graphics.a` -> `gfx/Effects/Effect_029_Explosion.png` (`1000.001_Bomb Explosion.anm2`) | 音效 + 动画 | 自爆对自身与周围造成伤害时 | `Kamikaze.OnRightClick` 保留震屏，补充 `ExplosionWavs` 与 `PlayExplosionVfx(Owner.Creature)` | 已确认 |
| 传送！ / Teleport! ([`Teleport.cs`](src/Relics/Teleport.cs)) | 44 | 原版地狱传送门音效（复用原版真实传送音效） | `sfx.a` -> `resources/sfx/Feedback/hell portal.wav` (id=214 `SOUND_HELL_PORTAL1`) | 音效 | 进入传送阵/触发传送时 | `Teleport.OnRightClick` 在消费充能并执行跨房传送时播放 `RELIC_TELEPORT` | 已确认 |
| 美味的心 / Yum Heart ([`YumHeart.cs`](src/Relics/YumHeart.cs)) | 45 | 原版吸血/回血音效（已有实现，保留） | `sfx.a` -> `resources/sfx/vamp.wav` (id=157 `SOUND_VAMP_GULP`) | 音效 | 使用美味的心回复红心时 | `YumHeart.OnRightClick` 播放 `SoundKeys.VAMP` | 已确认 |
| 博士的遥控器 / Doctor's Remote ([`DoctorsRemote.cs`](src/Relics/DoctorsRemote.cs)) | 47 | 原版博士遥控器预警音效 + 准星锁定 + 导弹坠落 + 强力爆炸动画与音效 | `sfx.a` -> `drsremote_warning.wav` (id=855), `explosion_strong1..3.wav` (id=184); `afterbirthp.a` -> `Effect_000_Target.png` (`1000.030`); `graphics.a` -> `Effect_035_Missile.png` (`1000.031`), `Effect_029_Explosion.png` (`1000.001`) | 音效 + 动画 | 使用遥控器标记目标后导弹从天而降并爆炸 | `DoctorsRemote.OnRightClick` 在伤害前执行 `PlayDoctorsRemoteStrikeAsync(target)` | 已确认 |
| 阴影之书 / Book of Shadows ([`BookOfShadows.cs`](src/Relics/BookOfShadows.cs)) | 58 | 原版《阴影之书》开启与结束专属音效 | `sfx.a` -> `resources/sfx/bookofshadows.wav` (id=1026), `resources/sfx/bookofshadows_end.wav` (id=1027) | 音效 | 开启无敌护盾及护盾结束时 | `BookOfShadows.OnRightClick` 播开启音效；`BeforeSideTurnStart` 结束失活瞬间播结束音效 | 已确认 |
| 吸血鬼之魅 / Charm of the Vampire ([`CharmOfTheVampire.cs`](src/Relics/CharmOfTheVampire.cs)) | 62 | 原版吸血回复通用音效（复用 `vamp.wav`） | `sfx.a` -> `resources/sfx/vamp.wav` (id=157 `SOUND_VAMP_GULP`) | 音效 | 累计击杀 13 名敌人触发回复红心时 | `CharmOfTheVampire.AfterDeath` 仅在实际回血触发时播放 `SoundKeys.VAMP` | 已确认 |
| 蓄电池 / The Battery ([`TheBattery.cs`](src/Relics/TheBattery.cs)) | 63 | 无可移植表现（静态最大充能上限扩展，无触发事件） | — | 无 | 常驻允许主动过充 | 保持静态充能上限扩展，不强加表现 | 不存在 |
| Steam促销 / Steam Sale ([`SteamSale.cs`](src/Relics/SteamSale.cs)) | 64 | 无可移植表现（商店常驻半价，无独立激活音效） | — | 无 | 商店价格减半 | 保持静态改价，不强加表现 | 不存在 |
| 无政府主义者食谱 / Anarchist Cookbook ([`AnarchistCookbook.cs`](src/Relics/AnarchistCookbook.cs)) | 65 | 原版炸弹引信滋滋声 + 《无政府主义者食谱》Giantbook 书页动画 | `sfx.a` -> `resources/sfx/bomb_fuse_fizzle.wav` (id=900 `SOUND_BOMB_FUSE_FIZZLE`); `afterbirthp.a` -> `gfx/ui/giantbook/GiantBook_009_Anarchy.png` (`giantbook.xml` id=9) | 音效 + 动画 | 使用主动书生成炸弹时 | `AnarchistCookbook.OnRightClick` 播放 `RELIC_BOMB_FUSE` + `PlayGiantBookOverlay(VFX_GIANTBOOK_ANARCHY)` | 已确认 |
| 巧克力奶 / Chocolate Milk ([`ChocolateMilk.cs`](src/Relics/ChocolateMilk.cs)) | 69 | 无可移植表现（Mod 内映射为每回合自动蓄力增伤，无原版持续按住蓄力状态机） | — | 无 | 原版按住蓄力发射 | 保持当前回合蓄力增伤机制，不强加表现 | 不存在 |
| 启示录 / Book of Revelations ([`BookOfRevelations.cs`](src/Relics/BookOfRevelations.cs)) | 78 | 原版神圣呼啸音效 + 《启示录》Giantbook 书页动画 | `sfx.a` -> `resources/sfx/Feedback/superholy.wav` (id=266 `SOUND_SUPERHOLY`); `afterbirthp.a` -> `gfx/ui/giantbook/GiantBook_011_BookOfRevelations.png` (`giantbook.xml` id=11) | 音效 + 动画 | 使用《启示录》获得魂心时 | `BookOfRevelations.OnRightClick` 播放 `RELIC_SUPERHOLY` + `PlayGiantBookOverlay(VFX_GIANTBOOK_REVELATIONS)` | 已确认 |
| 九命猫 / Dead Cat ([`DeadCat.cs`](src/Relics/DeadCat.cs)) | 81 | 原版复活通用音效（复用 `1 up theremin.wav`） | `sfx.a` -> `resources/sfx/Feedback/1 up theremin.wav` (id=1 `SOUND_1UP`) | 音效 | 九命猫消耗命数防止死亡复活时 | `DeadCat.AfterPreventingDeath` 播放 `SoundKeys.ONE_UP_THEREMIN` | 已确认 |
| 卡牌盒 / Deck of Cards ([`DeckOfCards.cs`](src/Relics/DeckOfCards.cs)) | 85 | 原版纸张翻页音效（复用已提取的 `tarot_card_use.wav`） | `sfx.a` -> `resources/sfx/Feedback/book page turn.wav` (id=8 `SOUND_BOOK_PAGE_TURN_12`) | 音效 | 使用卡牌盒抽取塔罗牌时 | `DeckOfCards.OnRightClick` 播放 `SoundKeys.TAROT_CARD_USE` | 已确认 |
| 圣髑 / The Relic ([`TheRelic.cs`](src/Relics/TheRelic.cs)) | 98 | 原版圣光魂心生成音效（复用 `holy!.wav`） | `sfx.a` -> `resources/sfx/Feedback/holy!.wav` (id=54 `SOUND_HOLY`) | 音效 | 圣髑清理房间产出魂心时 | `TheRelic.AfterCombatVictory` 发放魂心时播放 `RELIC_HOLY` | 已确认 |
| 六面骰 / The D6 ([`D6.cs`](src/Relics/D6.cs)) | 105 | 原版《D6》专属骰子滚动音效 | `sfx.a` -> `resources/sfx/the_d6_roll.wav` (id=910 `SOUND_THE_D6_ROLL`) | 音效 | 使用 D6 重随道具底座时 | `D6.ExecuteSyncedRerollAsync` 四个有效重随分支均全队同步播放 `RELIC_D6_ROLL` | 已确认 |
| 圣饼 / The Wafer ([`TheWafer.cs`](src/Relics/TheWafer.cs)) | 108 | 无可移植表现（常驻受伤减免至 1 点/上限封顶，无专属受击音效） | — | 无 | 受到 1 颗心以上伤害时减半 | 保持纯减伤机制，不强加表现 | 不存在 |
| 金钱就是力量 / Money = Power ([`MoneyIsPower.cs`](src/Relics/MoneyIsPower.cs)) | 109 | 无可移植表现（随金币动态加伤，无触发事件音效） | — | 无 | 拾取后按金币数常驻增伤 | 保持静态增益，不强加表现 | 不存在 |
| 屁豆 / The Bean ([`TheBean.cs`](src/Relics/TheBean.cs)) | 111 | 原版放屁音效（已有）+ 原版屁云帧动画（补充 `Effect_Fart.png`） | `sfx.a` -> `fart.wav`..`fart 5.wav` (id=37 `SOUND_FART`); `graphics.a` -> `gfx/effects/Effect_Fart.png` (`1000.034_Fart.anm2`) | 音效 + 动画 | 使用屁豆在角色位置释放绿色毒屁云时 | `TheBean.OnRightClick` 播放 `BeanFartKeys` + `PlayFartCloudVfx(Owner.Creature)` | 已确认 |
| 妈妈的刀 / Mom's Knife ([`MomsKnife.cs`](src/Relics/MomsKnife.cs)) | 114 | 原版《妈妈的刀》拔刀攻击专属音效 | `sfx.a` -> `resources/sfx/knife_pull.wav` (id=540 `SOUND_KNIFE_PULL`) | 音效 | 蓄力投掷妈妈的刀攻击时 | `MomsKnifeCard.OnPlay` 攻击前播放 `RELIC_MOMS_KNIFE`（`MomsKnife.cs` 为衍生牌发放器，声效挂在刀牌打出时） | 已确认 |
| ⑨福特 / 9 Volt ([`NineVolt.cs`](src/Relics/NineVolt.cs)) | 116 | 原版电池充能通用音效 | `sfx.a` -> `resources/sfx/Feedback/battery charge.wav` (id=170 `SOUND_BATTERYCHARGE`) | 音效 | 被动为主动道具补充充能时 | `NineVolt.AfterPlayerTurnStart` 仅当实际使充能增加时播放一次 `RELIC_BATTERY_CHARGE` | 已确认 |
| 硫磺火 / Brimstone ([`BrimstoneRelic.cs`](src/Relics/BrimstoneRelic.cs)) | 118 | 原版《硫磺火》三段蓄力血涡 + 4 帧沸腾血柱 + 激光撞击 + 原版发射声（已有实现，保留） | `sfx.a` -> `V2/Blood Laser Medium 1..3.wav` (id=5); `graphics.a`/`afterbirthp.a` -> `vfx_brimstone_*.png` | 音效 + 动画 + 粒子 | 蓄力后发射硫磺火激光 | `BrimstoneCard.OnPlay` 已完整实现原版资源表现 | 已确认 |
| 嗝屁猫的爪子 / Guppy's Paw ([`GuppysPaw.cs`](src/Relics/GuppysPaw.cs)) | 133 | 原版魂心转化圣光音效（复用 `holy!.wav`） | `sfx.a` -> `resources/sfx/Feedback/holy!.wav` (id=54 `SOUND_HOLY`) | 音效 | 主动将 1 个红心容器转化为 3 颗魂心 | `GuppysPaw.OnRightClick` 播放 `RELIC_HOLY` | 已确认 |
| 献血袋 / IV Bag ([`BloodDonationBag.cs`](src/Relics/BloodDonationBag.cs)) | 135 | 原版《献血袋》专属踩血袋音效 | `sfx.a` -> `resources/sfx/ivbag.wav` (id=1056) | 音效 | 主动扣血换金币时 | `BloodDonationBag.OnRightClick` 保留原有 `vfx_bloody_impact`，补充 `RELIC_IV_BAG` | 已确认 |
| 嗝屁猫的头 / Guppy's Head ([`GuppysHead.cs`](src/Relics/GuppysHead.cs)) | 145 | 原版召唤蓝苍蝇通用音效（复用 `summonsound.wav`） | `sfx.a` -> `resources/sfx/Feedback/summonsound.wav` (id=265 `SOUND_SUMMONSOUND`) | 音效 | 使用猫头召唤蓝苍蝇时 | `GuppysHead.OnRightClick` 播放 `RELIC_SUMMONSOUND` | 已确认 |
| 变异蜘蛛 / Mutant Spider ([`MutantSpider.cs`](src/Relics/MutantSpider.cs)) | 153 | 无可移植表现（常驻卡牌费用/四重弹道修改，无独立触发音效） | — | 无 | 常驻四发子弹 | 保持机制，不强加表现 | 不存在 |
| 修女服 / Habit ([`Habit.cs`](src/Relics/Habit.cs)) | 156 | 原版电池充能通用音效（复用 `battery charge.wav`） | `sfx.a` -> `resources/sfx/Feedback/battery charge.wav` (id=170 `SOUND_BATTERYCHARGE`) | 音效 | 受伤时为主动道具充能 | `Habit.ModifyHpLostAfterOstyLate` 仅在实际使充能增加时播放 `RELIC_BATTERY_CHARGE` | 已确认 |
| 圣心 / Sacred Heart ([`SacredHeart.cs`](src/Relics/SacredHeart.cs)) | 182 | 无可移植表现（常驻跟踪/高伤/血量上限提升，无独立触发音效） | — | 无 | 拾取后常驻加成 | 保持机制，不强加表现 | 不存在 |
| 圣杯 / Holy Grail ([`HolyGrail.cs`](src/Relics/HolyGrail.cs)) | 184 | 无可移植表现（常驻飞行/血量上限提升，无独立触发音效） | — | 无 | 拾取后常驻加成 | 保持机制，不强加表现 | 不存在 |
| 嗝屁猫的毛球 / Guppy's Hairball ([`GuppysHairball.cs`](src/Relics/GuppysHairball.cs)) | 187 | 无可移植表现（跟班碰撞体积/成长型宠物，Mod 中为回合免疫机制，无原版碰撞触发单次音效） | — | 无 | 跟班撞击敌人并逐渐变大 | 保持机制，不强加表现 | 不存在 |
| 锋利插头 / Sharp Plug ([`SharpPlug.cs`](src/Relics/SharpPlug.cs)) | 205 | 原版《锋利插头》专属电击充能音效 | `sfx.a` -> `resources/sfx/sharp_plug.wav` (id=906 `SOUND_SHARP_PLUG`) | 音效 | 消耗生命为未满充能主动充能时 | `SharpPlug.OnRightClick` 在自伤成功且存在待充能遗物时播放 `RELIC_SHARP_PLUG` | 已确认 |
| 冠军腰带 / Champion Belt ([`ChampionBelt.cs`](src/Relics/ChampionBelt.cs)) | 208 | 无可移植表现（常驻加能量/加伤，无独立触发音效） | — | 无 | 拾取后常驻加成 | 保持机制，不强加表现 | 不存在 |
| 被啃的叶子 / Gnawed Leaf ([`GnawedLeaf.cs`](src/Relics/GnawedLeaf.cs)) | 210 | 原版《被啃的叶子》专属石化变身音效 | `sfx.a` -> `resources/sfx/gnawedleaf_stone.wav` (id=858 `SOUND_GNAWEDLEAF_STONE`) | 音效 | 原地不动进入石化无敌瞬间 | `GnawedLeaf.BeforeSideTurnStart` 首次进入 `RelicStatus.Active` 瞬间播放 `RELIC_GNAWEDLEAF_STONE` | 已确认 |
| 嗝屁猫的项圈 / Guppy's Collar ([`GuppysCollar.cs`](src/Relics/GuppysCollar.cs)) | 212 | 原版复活通用音效（复用 `1 up theremin.wav`） | `sfx.a` -> `resources/sfx/Feedback/1 up theremin.wav` (id=1 `SOUND_1UP`) | 音效 | 死亡时概率复活 | `GuppysCollar.AfterPreventingDeath` 播放 `SoundKeys.ONE_UP_THEREMIN` | 已确认 |
| 腐烂宝宝 / Rotten Baby ([`RottenBaby.cs`](src/Relics/RottenBaby.cs)) | 268 | 无可移植表现（常驻周期产蓝苍蝇跟班，原版无独立触发音效） | — | 无 | 按发射周期产出蓝苍蝇 | 保持宠物生成机制，不强加表现 | 不存在 |
| 受气包 / Punching Bag ([`PunchingBag.cs`](src/Relics/PunchingBag.cs)) | 281 | 无可移植表现（嘲讽型跟班，原版无独立触发音效） | — | 无 | 吸引怪物仇恨 | 保持嘲讽跟班机制，不强加表现 | 不存在 |
| 四面骰 / D4 ([`D4.cs`](src/Relics/D4.cs)) | 284 | 原版骰子重随音效 + 《D4》Giantbook 书页动画 | `sfx.a` -> `resources/sfx/the_d6_roll.wav` (id=910 `SOUND_THE_D6_ROLL`); `graphics.a` -> `gfx/ui/giantbook/GiantBook_Rebirth_003_D4.png` (`giantbook.xml` id=17) | 音效 + 动画 | 使用 D4 重随身上全部被动道具时 | `D4.OnRightClick` 播放 `RELIC_D6_ROLL` + `PlayGiantBookOverlay(VFX_GIANTBOOK_D4)` | 已确认 |
| 白卡 / Blank Card ([`BlankCard.cs`](src/Relics/BlankCard.cs)) | 286 | 原版纸张翻页音效（复用 `tarot_card_use.wav`） | `sfx.a` -> `resources/sfx/Feedback/book page turn.wav` (id=8 `SOUND_BOOK_PAGE_TURN_12`) | 音效 | 使用白卡复制手牌中卡片效果时 | `BlankCard.OnRightClick` 选中卡牌复制时播放 `SoundKeys.TAROT_CARD_USE` | 已确认 |
| 魔法手指 / Magic Fingers ([`MagicFingers.cs`](src/Relics/MagicFingers.cs)) | 295 | 原版碎石音效 + 屏幕震动（已有实现，保留） | `sfx.a` -> `rock crumble 0/2/3.wav` (id=137 `SOUND_ROCK_CRUMBLE`) | 音效 | 消耗金币对全屏造成震击伤害 | `MagicFingers.OnRightClick` 已实现震屏 + `rock_crumble` | 已确认 |
| 断角 / Unicorn Stump ([`UnicornStump.cs`](src/Relics/UnicornStump.cs)) | 298 | 无可移植表现（原版仅触发独角兽循环 BGM 而非短效 SFX，无单次独立触发音效） | — | 无 | 无敌期间播放循环音乐 | 避免在战斗中强切 BGM 干扰 STS2 原曲，不强加表现 | 不存在 |
| 金牛座 / Taurus ([`Taurus.cs`](src/Relics/Taurus.cs)) | 299 | 无可移植表现（星座加速至满速冲刺，Mod 映射为回合加力量，原版无独立音效） | — | 无 | 房间内逐渐加速 | 保持机制，不强加表现 | 不存在 |
| 白羊座 / Aries ([`Aries.cs`](src/Relics/Aries.cs)) | 300 | 无可移植表现（撞击伤害，原版无独立专属音效） | — | 无 | 高速撞击敌人 | 保持机制，不强加表现 | 不存在 |
| 巨蟹座 / Cancer ([`Cancer.cs`](src/Relics/Cancer.cs)) | 301 | 无可移植表现（每层一次性护盾，Mod 映射为减伤，原版无独立专属音效） | — | 无 | 受击提供半血减伤 | 保持机制，不强加表现 | 不存在 |
| 狮子座 / Leo ([`Leo.cs`](src/Relics/Leo.cs)) | 302 | 原版碎石崩裂通用音效（复用 `rock crumble 0/2/3.wav`） | `sfx.a` -> `rock crumble 0/2/3.wav` (id=137 `SOUND_ROCK_CRUMBLE`) | 音效 | 踩碎石头/障碍物时 | `Leo.AfterBlockBroken` 击碎敌人格挡并追伤时播放 `RockCrumbleKeys` | 已确认 |
| 处女座 / Virgo ([`Virgo.cs`](src/Relics/Virgo.cs)) | 303 | 无可移植表现（受击概率触发护盾/反伤，Mod 映射为反伤，无专属音效） | — | 无 | 受击触发护盾 | 保持机制，不强加表现 | 不存在 |
| 天秤座 / Libra ([`Libra.cs`](src/Relics/Libra.cs)) | 304 | 无可移植表现（属性均衡，Mod 映射为能量平衡，无专属音效） | — | 无 | 全属性重新均分 | 保持机制，不强加表现 | 不存在 |
| 天蝎座 / Scorpio ([`Scorpio.cs`](src/Relics/Scorpio.cs)) | 305 | 无可移植表现（常驻剧毒眼泪，无独立触发音效） | — | 无 | 攻击附带中毒 | 保持机制，不强加表现 | 不存在 |
| 射手座 / Sagittarius ([`Sagittarius.cs`](src/Relics/Sagittarius.cs)) | 306 | 无可移植表现（常驻穿透眼泪，Mod 映射为忽略格挡，无独立音效） | — | 无 | 眼泪穿透敌人 | 保持机制，不强加表现 | 不存在 |
| 摩羯座 / Capricorn ([`Capricorn.cs`](src/Relics/Capricorn.cs)) | 307 | 无可移植表现（全属性+1，无独立触发音效） | — | 无 | 拾取后全属性提升 | 保持机制，不强加表现 | 不存在 |
| 水瓶座 / Aquarius ([`Aquarius.cs`](src/Relics/Aquarius.cs)) | 308 | 无可移植表现（身后留下水渍，原版无独立触发音效） | — | 无 | 移动留下水渍 | 保持机制，不强加表现 | 不存在 |
| 双鱼座 / Pisces ([`Pisces.cs`](src/Relics/Pisces.cs)) | 309 | 无可移植表现（击退与射速提升，无独立触发音效） | — | 无 | 常驻击退 | 保持机制，不强加表现 | 不存在 |
| 双子座 / Gemini ([`Gemini.cs`](src/Relics/Gemini.cs)) | 318 | 无可移植表现（连体跟班，原版无独立触发音效） | — | 无 | 跟班近战啃咬 | 保持机制，不强加表现 | 不存在 |
| 复视 / Diplopia ([`Diplopia.cs`](src/Relics/Diplopia.cs)) | 347 | 原版《复视》专属复制音效 | `sfx.a` -> `resources/sfx/diplopia.wav` (id=1061) | 音效 | 使用复视复制选定道具时 | `Diplopia.OnRightClick` 选定目标遗物复制时播放 `RELIC_DIPLOPIA` | 已确认 |
| 死眼 / Dead Eye ([`DeadEye.cs`](src/Relics/DeadEye.cs)) | 373 | 无可移植表现（连中加伤，原版未定义独立递增音效） | — | 无 | 连续命中叠加伤害倍数 | 保持机制，不强加表现 | 不存在 |
| 伊甸的祝福 / Eden's Blessing ([`EdensBlessing.cs`](src/Relics/EdensBlessing.cs)) | 381 | 无可移植表现（下局额外道具，无独立触发音效） | — | 无 | 下局开局送随机道具 | 保持机制，不强加表现 | 不存在 |
| 黄道十二宫 / Zodiac ([`Zodiac.cs`](src/Relics/Zodiac.cs)) | 392 | 无可移植表现（每层切换星座效果，无独立音效） | — | 无 | 进入新层随机赋予一个星座效果 | 保持机制，不强加表现 | 不存在 |
| 混沌 / Chaos ([`Chaos.cs`](src/Relics/Chaos.cs)) | 402 | 无可移植表现（打乱道具池，无独立触发音效） | — | 无 | 拾取后混洗道具池 | 保持机制，不强加表现 | 不存在 |
| 光之冠 / Crown of Light ([`CrownOfLight.cs`](src/Relics/CrownOfLight.cs)) | 415 | 无可移植表现（满红心时双倍伤害，头冠发光在 STS2 已以 RelicStatus 高亮呈现，原版无音效） | — | 无 | 满红心时双倍伤害 | 保持机制，不强加表现 | 不存在 |
| 传染病 / Contagion ([`Contagion.cs`](src/Relics/Contagion.cs)) | 466 | 原版毒气嗝屁音效（已有）+ 原版屁云毒绿色染色动画（补充） | `sfx.a` -> `fart gurg.wav`, `fart gurg 2.wav` (id=301 `SOUND_FART_GURG`); `graphics.a` -> `gfx/effects/Effect_Fart.png` (`1000.034_Fart.anm2`) | 音效 + 动画 | 中毒敌人死亡爆炸产生传染毒气云时 | `Contagion.AfterDeath` 保留延时音效并补充绿色 `PlayFartCloudVfx(target)` | 已确认 |
| 虚空 / Void ([`VoidRelic.cs`](src/Relics/VoidRelic.cs)) | 477 | 原版《虚空》专属吞噬/发动/失败音效（修复联机队友听不到的问题） | `sfx.a` -> `void_consumed.wav` (id=913 `SOUND_VOID_CONSUMED`), `void_success.wav` (id=1071), `void_fail.wav` (id=1072) | 音效 | 使用虚空吞噬底座或触发吸收主动时 | `VoidRelic.ExecuteSyncedOutOfCombatConsumeAsync` 去掉 `LocalContext.IsMe` 限制，使全队均听到 `void_consumed.wav` / `void_success.wav` | 已确认 |
| 被掰弯的硬币 / Crooked Penny ([`CrookedPenny.cs`](src/Relics/CrookedPenny.cs)) | 485 | 原版《被掰弯的硬币》专属抛硬币音效 | `sfx.a` -> `resources/sfx/crookedpenny.wav` (id=851 `SOUND_CROOKEDPENNY`) | 音效 | 抛硬币触发翻倍或变成 1 美分时 | `CrookedPenny.ExecuteSyncedAsync` 全队同步分支播放 `RELIC_CROOKED_PENNY` | 已确认 |
| 迷彩内裤 / Camo Undies ([`CamoUndies.cs`](src/Relics/CamoUndies.cs)) | 497 | 无可移植表现（进房伪装/出其不意，原版无独立触发音效） | — | 无 | 进入未清理房间时隐身 | 保持机制，不强加表现 | 不存在 |
| 精灵宝可Go / Poke Go ([`PokeGo.cs`](src/Relics/PokeGo.cs)) | 505 | 原版召唤烟雾消散音效（复用 `EnemyAppearSmoke01..02.wav`） | `sfx.a` -> `resources/sfx/V2/EnemyAppearSmoke01..02.wav` (id=286 `SOUND_SUMMON_POOF`) | 音效 | 捕捉残血怪物转化为己方友军时 | `PokeGo.OnRightClick` 捕捉 1 HP 敌人时播放 `SummonPoofWavs` | 已确认 |
| 店长的礼物盒 / Mystery Gift ([`KeepersGift.cs`](src/Relics/KeepersGift.cs)) | 515 | 原版开箱音效（复用 `chest open 1.wav`，非专属） | `sfx.a` -> `resources/sfx/Feedback/chest open 1.wav` (id=22 `SOUND_CHEST_OPEN`) | 音效 | 打开礼物盒生成道具供挑选时 | `KeepersGift.OnRightClick` 在 `LocalContext.IsMe` 之前全队同步播放 `RELIC_CHEST_OPEN` | 已确认 |
| 毛霉菌病 / Mucormycosis ([`Mucormycosis.cs`](src/Relics/Mucormycosis.cs)) | 553 | 无可移植表现（孢子分裂，原版未在 `sounds.xml` 定义专属孢子音效） | — | 无 | 概率发射附着孢子弹 | 保持机制，不强加表现 | 不存在 |
| 金剃刀片 / Golden Razor ([`GoldenRazor.cs`](src/Relics/GoldenRazor.cs)) | 555 | 原版收银机扣钱加攻音效（复用 `cash_register.wav`） | `sfx.a` -> `resources/sfx/cash_register.wav` (id=274 `SOUND_CASH_REGISTER`) | 音效 | 消耗金币换取本房间临时攻击力 | `GoldenRazor.OnRightClick` 扣钱加力量时播放 `RELIC_CASH_REGISTER` | 已确认 |
| 硫磺 / Sulfur ([`Sulfur.cs`](src/Relics/Sulfur.cs)) | 556 | 原版通用恶魔/黑暗卡激活音效（复用 `devil_card.wav`，非专属） | `sfx.a` -> `resources/sfx/devil_card.wav` (id=34 `SOUND_DEVIL_CARD`) | 音效 | 使用硫磺在本房间获得硫磺火激光 | `Sulfur.OnRightClick` 发放硫磺火牌时播放 `RELIC_DEVIL_CARD` | 已确认 |
| 谷底石 / Rock Bottom ([`RockBottom.cs`](src/Relics/RockBottom.cs)) | 562 | 无可移植表现（锁定最高属性不跌落，原版无音效） | — | 无 | 属性无法被降低 | 保持机制，不强加表现 | 不存在 |
| 血腥小狗 / Blood Puppy ([`BloodPuppy.cs`](src/Relics/BloodPuppy.cs)) | 565 | 原版血腥小狗冲锋咆哮音效 + 3 阶段专属 Anm2 骨骼动画（已有实现，保留） | `sfx.a` -> `relic_blood_puppy_rush_2/3.wav`; `anm2` -> `BloodPuppyPet` | 音效 + 动画 | 小狗随杀敌进化并冲锋攻击 | `BloodPuppyPet` 已完整移植原版资源 | 已确认 |
| 血誓 / Blood Oath ([`BloodOath.cs`](src/Relics/BloodOath.cs)) | 569 | 无可移植表现（下层吸干红心换取攻击力，原版无专属音效） | — | 无 | 切换楼层时将红心扣至半血并加伤 | 保持机制，不强加表现 | 不存在 |
| 无瑕圣心 / Immaculate Heart ([`ImmaculateHeart.cs`](src/Relics/ImmaculateHeart.cs)) | 573 | 无可移植表现（环绕眼泪 + 全属性提升，原版无独立触发音效） | — | 无 | 发射额外环绕泪弹 | 保持机制，不强加表现 | 不存在 |
| 达摩克利斯之剑 / Damocles ([`Damocles.cs`](src/Relics/Damocles.cs)) | 577 | 无可移植表现（悬剑双倍底座并随机掉落斩杀，原版无独立触发音效） | — | 无 | 悬于头顶并随机坠落秒杀 | 保持机制，不强加表现 | 不存在 |
| 雪花石膏盒 / Alabaster Box ([`AlabasterBox.cs`](src/Relics/AlabasterBox.cs)) | 585 | 原版神圣呼啸音效（复用 `superholy.wav`，非专属） | `sfx.a` -> `resources/sfx/Feedback/superholy.wav` (id=266 `SOUND_SUPERHOLY`) | 音效 | 吸收魂心充能满后主动释放天使道具与魂心 | `AlabasterBox.OnRightClick` 播放 `RELIC_SUPERHOLY` | 已确认 |
| 太阳 / Sol ([`Sol.cs`](src/Relics/Sol.cs)) | 588 | 无可移植表现（击败 Boss 回满血并触发太阳效应，无独立专属音效） | — | 无 | Boss 战后回满血并揭示地图 | 保持机制，不强加表现 | 不存在 |
| 月亮 / Luna ([`Luna.cs`](src/Relics/Luna.cs)) | 589 | 无可移植表现（额外月光房，无独立专属音效） | — | 无 | 每层生成额外隐藏房 | 保持机制，不强加表现 | 不存在 |
| 水星 / Mercurius ([`Mercurius.cs`](src/Relics/Mercurius.cs)) | 590 | 无可移植表现（开双门逃跑，Mod 内为被动跳过概念，无独立专属音效） | — | 无 | 非战斗房间门保持开启 | 保持机制，不强加表现 | 不存在 |
| 金星 / Venus ([`Venus.cs`](src/Relics/Venus.cs)) | 591 | 无可移植表现（光环魅惑，原版无独立触发音效） | — | 无 | 接近敌人使其魅惑 | 保持机制，不强加表现 | 不存在 |
| 地球 / Terra ([`Terra.cs`](src/Relics/Terra.cs)) | 592 | 无可移植表现（随机发射岩石泪弹，无独立专属音效） | — | 无 | 概率发射碎石泪弹 | 保持机制，不强加表现 | 不存在 |
| 海王星 / Neptunus ([`Neptunus.cs`](src/Relics/Neptunus.cs)) | 597 | 无可移植表现（不攻击时自动蓄满射速，Mod 内为不出攻击牌叠攻击次数，无独立音效） | — | 无 | 停止射击时充能并连发 | 保持机制，不强加表现 | 不存在 |
| 红豆汤 / Red Stew ([`RedStew.cs`](src/Relics/RedStew.cs)) | 621 | 无可移植表现（喝汤加满血与衰减高伤，无独立专属音效） | — | 无 | 拾取时回满血并获得衰减加伤 | 保持机制，不强加表现 | 不存在 |
| R键 / R Key ([`RKey.cs`](src/Relics/RKey.cs)) | 636 | 原版《R键》专属重启音效 | `sfx.a` -> `resources/sfx/rkey.wav` (id=904 `SOUND_RKEY`) | 音效 | 使用 R 键回到第一层重新开始时 | `RKey.OnRightClick` 在 `EnterAct(0)` 前播放 `RELIC_R_KEY` | 已确认 |
| 橡皮擦 / Eraser ([`Eraser.cs`](src/Relics/Eraser.cs)) | 638 | 原版《橡皮擦》命中抹除专属音效（保留既有命中特效） | `sfx.a` -> `resources/sfx/eraser_hitenemy.wav` (id=857 `SOUND_ERASER_HITENEMY`) | 音效 | 橡皮擦击中并抹除敌人类型瞬间 | `Eraser.OnRightClick` 在投掷 0.5s 命中瞬间播放 `RELIC_ERASER_HIT` | 已确认 |
| 玄奇驴皮 / Magic Skin ([`MagicSkin.cs`](src/Relics/MagicSkin.cs)) | 642 | 原版《玄奇驴皮》专属撕裂音效（替换原通用恶魔音效） | `sfx.a` -> `resources/sfx/magicskin.wav` (id=1041) | 音效 | 使用驴皮扣最大生命上限换取道具时 | `MagicSkin.OnRightClick` 改播 `RELIC_MAGIC_SKIN` | 已确认 |
| 唤梅笛 / Plum Flute ([`PlumFlute.cs`](src/Relics/PlumFlute.cs)) | 650 | 原版《唤梅笛》专属笛声 + 梅子宝宝 Anm2 骨骼动画与完整攻击音效（已有实现，保留） | `sfx.a` -> `flute1/2.wav` (id=479) 等; `anm2` -> `BabyPlumAnm2Actor` | 音效 + 动画 | 吹响笛子召唤梅子宝宝支援 | `PlumFlute` 与 `BabyPlumAnm2Actor` 已完整实现 | 已确认 |
| 伯列恒之星 / Star of Bethlehem ([`StarOfBethlehem.cs`](src/Relics/StarOfBethlehem.cs)) | 651 | 无可移植表现（缓慢向 Boss 房移动并产生光环，无独立单次音效） | — | 无 | 指引并强化角色属性 | 保持机制，不强加表现 | 不存在 |
| 回声室 / Echo Chamber ([`EchoChamber.cs`](src/Relics/EchoChamber.cs)) | 700 | 无可移植表现（记录并重复前三次使用的消耗品，无独立单次音效） | — | 无 | 重复触发消耗品序列 | 保持机制，不强加表现 | 不存在 |
| 背摔！ / Suplex! ([`Suplex.cs`](src/Relics/Suplex.cs)) | 709 | 原版《背摔！》冲刺/举起/砸地三段音效 + 残影与震屏动作（已有实现，保留） | `sfx.a` -> `suplex_activate/grab/jump/land.wav` (id=1030..1033) | 音效 + 动画 | 冲刺抓取敌人后高空抱摔砸地 | `Suplex.OnRightClick` 已完整实现三段音效与动作 | 已确认 |
| 咯血症 / Hemoptysis ([`Hemoptysis.cs`](src/Relics/Hemoptysis.cs)) | 726 | 原版喷嚏喷血音效 + 死亡爆炸音效（已有实现，保留） | `sfx.a` -> `baby_brim_1..4.wav` (id=539), `death_burst_large_0/1.wav` (id=28) | 音效 | 喷血标记敌人，死亡时爆炸波及队友 | `Hemoptysis` 已实现原版音效 | 已确认 |

## 四、本次新增内嵌原版资源清单与 SHA-256 溯源表

所有新增文件位于 `assets/embedded/`，通过 [`BindingOfTheSpire.csproj`](BindingOfTheSpire.csproj) 自动以 `BindingOfTheSpire.assets.embedded.<文件名>` 内嵌编译进 `BindingOfTheSpire.dll`。

| Mod 内目标文件 | 原版包来源 | 原版内部路径 | 字节数 | SHA-256 |
| :--- | :--- | :--- | :---: | :--- |
| `assets/embedded/relic_the_bible.wav` | `afterbirthp/repentance+` | `sfx/thebible.wav` | 170348 | `346a7fec98535dca9070614c01734c12f60222680015d762c05482b51ac1b745` |
| `assets/embedded/relic_devil_card.wav` | `afterbirthp/repentance+` | `sfx/devil_card.wav` | 297260 | `18851c98564b69e1e20d8769e080e7c70592f049f6b7cb946ee7a75678de0675` |
| `assets/embedded/relic_explosion_1.wav` | `afterbirthp/repentance+` | `sfx/explosion_strong1.wav` | 212560 | `18e32e2b2fd8e8de4afe9645d5a63047a35d87487c7c5e0c054d5d461ad97e75` |
| `assets/embedded/relic_explosion_2.wav` | `afterbirthp/repentance+` | `sfx/explosion_strong2.wav` | 233616 | `2b6f144feeec9ace5cf38ffd50dfa646de177f7358649f35cb94ee44a055f3ac` |
| `assets/embedded/relic_explosion_3.wav` | `afterbirthp/repentance+` | `sfx/explosion_strong3.wav` | 221386 | `77efbcd23b0b914fe55e7024009706ade020b35925ec186b1de68399a6159efb` |
| `assets/embedded/relic_teleport.wav` | `afterbirthp/repentance+` | `sfx/Feedback/hell portal.wav` | 90178 | `f4d8c78e63498784a71316e98d2f33ae53d8dd6f3e4c4406c6847db73fd6a02f` |
| `assets/embedded/relic_drsremote_warning.wav` | `afterbirthp/repentance+` | `sfx/drsremote_warning.wav` | 90326 | `068c5529fdf9a629612ba18f5157808384c78bfcff61b5fbdfc18b925846cc7d` |
| `assets/embedded/relic_book_of_shadows.wav` | `afterbirthp/repentance+` | `sfx/bookofshadows.wav` | 136588 | `2078899333be5d679f48a42965775cf7544cc2dcc730921bdf5a825d001b3169` |
| `assets/embedded/relic_book_of_shadows_end.wav` | `afterbirthp/repentance+` | `sfx/bookofshadows_end.wav` | 70744 | `adf26cb8f103417b7a1ce33f5dc1487dc30b84ea82fe4f9283801e1bd8d08196` |
| `assets/embedded/relic_bomb_fuse.wav` | `afterbirthp/repentance+` | `sfx/bomb_fuse_fizzle.wav` | 76632 | `6e33687ec501949ff51c52008a91737a0bd554fbcb6476488e62234b0d73fde1` |
| `assets/embedded/relic_superholy.wav` | `afterbirthp/repentance+` | `sfx/Feedback/superholy.wav` | 376102 | `476b2398dedd24f847bf11cd9b4e3081688a4717672822df4927e0c4c0ca3e99` |
| `assets/embedded/relic_holy.wav` | `afterbirthp/repentance+` | `sfx/Feedback/holy!.wav` | 125104 | `515ac0279a1f237aa3d8a38aab8434e04419cf4c1f63488e771854d789fa9544` |
| `assets/embedded/relic_d6_roll.wav` | `afterbirthp/repentance+` | `sfx/the_d6_roll.wav` | 87256 | `6de956eb6d87ee833f208764f383df2a4435af8b45f5d2970d312bad4f24679f` |
| `assets/embedded/relic_moms_knife.wav` | `afterbirthp/repentance+` | `sfx/knife_pull.wav` | 70994 | `b3c4437c506d4685ced4db0304e98839d7319e5ec989cc52904b45fe94ee2f19` |
| `assets/embedded/relic_battery_charge.wav` | `afterbirthp/repentance+` | `sfx/Feedback/battery charge.wav` | 60580 | `2e65e7b67e8ffb250195d9aa72642f5ae7e30584042c923d3befbbb20f3ce76a` |
| `assets/embedded/relic_iv_bag.wav` | `afterbirthp/repentance+` | `sfx/ivbag.wav` | 56154 | `51eb48e853ef2ea9709d2227de122229062a873c5b54ad80e1114aa5027c4ee1` |
| `assets/embedded/relic_summonsound.wav` | `afterbirthp/repentance+` | `sfx/Feedback/summonsound.wav` | 120342 | `957a88c8262f7bd3953980add91a6d49c70a55838dda59d8269f132a6d714bf5` |
| `assets/embedded/relic_sharp_plug.wav` | `afterbirthp/repentance+` | `sfx/sharp_plug.wav` | 65900 | `4b472cf5bcfe83648517b98b7b0bf20f839f7ce26ebf289f91a74fc6ac5767a8` |
| `assets/embedded/relic_gnawedleaf_stone.wav` | `afterbirthp/repentance+` | `sfx/gnawedleaf_stone.wav` | 152692 | `7b16abc213f4d930ca38fd97faff0dfcd2386da13803c051b52e7121749a844e` |
| `assets/embedded/relic_diplopia.wav` | `afterbirthp/repentance+` | `sfx/diplopia.wav` | 110336 | `9b0ee0dd17fd071c8ffb831df0c3a60567cd2251460efc18c0dde75cc17f2511` |
| `assets/embedded/relic_crooked_penny.wav` | `afterbirthp/repentance+` | `sfx/crookedpenny.wav` | 59940 | `f79b0e451d2c824666c738fd0300f13eed025b4e71cb57f89ad4f575571fc793` |
| `assets/embedded/relic_summon_poof_1.wav` | `afterbirthp/repentance+` | `sfx/V2/EnemyAppearSmoke01.wav` | 38624 | `1411b88b18436fe76ff5594078a2d580c8c3cf3f4270eb2da7a5f02083d5f19c` |
| `assets/embedded/relic_summon_poof_2.wav` | `afterbirthp/repentance+` | `sfx/V2/EnemyAppearSmoke02.wav` | 40628 | `4bc2cc4dc94ed43f6ef4ea1488a29e8ba68fbb141936356cd6463b570f8863a0` |
| `assets/embedded/relic_chest_open.wav` | `afterbirthp/repentance+` | `sfx/Feedback/chest open 1.wav` | 43454 | `153982d0299a7570c3e6b44bfb0ec1f290b52397081908149df630020b28dd24` |
| `assets/embedded/relic_cash_register.wav` | `afterbirthp/repentance+` | `sfx/cash_register.wav` | 95562 | `97d156b2ee9988be2cc49b63f2d3733eebe0033a79e665df9baacdba60b7a254` |
| `assets/embedded/relic_r_key.wav` | `afterbirthp/repentance+` | `sfx/rkey.wav` | 120902 | `65e3bcc1d999517cad6fc78228e841e42bbd6470c215d0ab64919ecf238bbcf9` |
| `assets/embedded/relic_eraser_hit.wav` | `afterbirthp/repentance+` | `sfx/eraser_hitenemy.wav` | 78856 | `f0b4d2a4d2b3dd91dad80f7fcff90adeb1b4b47b163a0ead7ca1c8eac9616c16` |
| `assets/embedded/relic_magic_skin.wav` | `afterbirthp/repentance+` | `sfx/magicskin.wav` | 98454 | `c11fae5e79a05183437cbecaf240c41509d4e94e0166a36a8e475bceba928dd1` |
| `assets/embedded/vfx_giantbook_necronomicon.png` | `afterbirthp/repentance+` | `gfx/ui/giantbook/GiantBook_001_Necronomicon.png` | 11820 | `383140380158b0531d0605c23adcd434c80b351fbc914e3499aeca12cddb1617` |
| `assets/embedded/vfx_giantbook_anarchy.png` | `afterbirthp/repentance+` | `gfx/ui/giantbook/GiantBook_009_Anarchy.png` | 7727 | `27895a533e10c08a9c74956c7a9a93c6280bb62e36e3f81966d96ab326c8c40d` |
| `assets/embedded/vfx_giantbook_bible.png` | `afterbirthp/repentance+` | `gfx/ui/giantbook/GiantBook_010_Bible.png` | 6605 | `e37e26e9fab1a7d4313b396216cf03e5bd74569a23841895559a37450872bf87` |
| `assets/embedded/vfx_giantbook_revelations.png` | `afterbirthp/repentance+` | `gfx/ui/giantbook/GiantBook_011_BookOfRevelations.png` | 6603 | `72487df528def02f3a87fad8ff1f94f8b4cc82aec64392c9a1cc881dad76d152` |
| `assets/embedded/vfx_giantbook_d4.png` | `graphics.a` | `gfx/ui/giantbook/GiantBook_Rebirth_003_D4.png` | 2428 | `843b996f08fc72db934539720747431e5ba9d7ca11fa509df5ec676f47fdc2aa` |
| `assets/embedded/vfx_isaac_explosion.png` | `graphics.a` | `gfx/Effects/Effect_029_Explosion.png` | 27764 | `1356b365207f61086f5f4850aa14111ec183638e36520f9760e3768766577733` |
| `assets/embedded/vfx_isaac_target.png` | `afterbirthp/repentance+` | `gfx/Effects/Effect_000_Target.png` | 3030 | `7fac1b9ec4b9915a5d929175212c9ab4b5e2a4863663221c325f4468f94c5c34` |
| `assets/embedded/vfx_isaac_missile.png` | `graphics.a` | `gfx/Effects/Effect_035_Missile.png` | 916 | `f2224268116cda1729f87876585252beb479b7f0b8a50f825bb2b6162afd09db` |
| `assets/embedded/vfx_isaac_fart.png` | `graphics.a` | `gfx/effects/Effect_Fart.png` | 17768 | `7b936a75e3e2990251e61028cffd0f50792395ed9347dd5cee6ba5f471e4a3a8` |

> 注：已存在于 `BindingOfTheSpire.pck` 或既有内嵌资源中的原版素材（如 `tarot_card_use.wav`、`vamp.wav`、`1_up_theremin.wav`、`power_up_spewer.wav`、`death_card_mix.wav`、`fart_1..5.wav`、`rock_crumble_0/2/3.wav`、`void_*.wav`、`contagion_1..2.wav`）均直接复用，未做重复拷贝。

## 五、联机同步、RNG 隔离与防重复验证记录

1. **全队同步播放**：
   - 点击类主动遗物通过 [`ClickRelicAction`](src/Actions/ClickRelicAction.cs) / [`NetClickRelicAction`](src/Actions/NetClickRelicAction.cs) 广播，所有客户端同步执行 `OnRightClick`，使用者与队友均能听到原版音效并看到同步特效。
   - 专用网络动作类遗物（[`D6`](src/Relics/D6.cs) via `D6RerollAction`、[`CrookedPenny`](src/Relics/CrookedPenny.cs) via `CrookedPennyAction`、[`VoidRelic`](src/Relics/VoidRelic.cs) via `VoidConsumeAction`）以及 [`KeepersGift`](src/Relics/KeepersGift.cs) 的表现调用均置于全队同步执行路径上，未错误包入 `LocalContext.IsMe(base.Owner)`，从而确保队友端可正常听声（本次同步修复了 `VoidRelic` 战斗外吞噬与发动在联机下对队友静音的问题）。
2. **防重复播放与异常隔离**：
   - [`RelicPresentationHelper`](src/Utils/RelicPresentationHelper.cs) 对同资源设置 `60ms`（Giantbook 为 `120ms`）短窗口去重，避免同帧或并发调用引发叠加爆音。
   - 不在 `ModifyDamage*`、`ModifyHpLostAfterOsty`、`ShouldDieLate` 等会由 UI/伤害预览反复求值的钩子中播放任何音效或动画。
   - 全部音效与视觉播放均包裹于 `try/catch` 并跳过 `TestMode.IsOn || NonInteractiveMode.IsActive`，播放或节点释放异常绝不影响遗物机制与战斗结算。
3. **确定性 RNG 保护**：
   - 多变体音效（如 `ExplosionWavs`、`SummonPoofWavs`、`BeanFartKeys`、`RockCrumbleKeys`）统一使用本地视觉专用随机数 `EmbeddedAssetHelper.NextVisualInt`，绝不消耗 `RunState.Rng` 或 `PlayerRng`，确保联机不发生 RNG 偏移。
4. **音量设置尊重**：
   - [`EmbeddedAssetHelper`](src/Utils/EmbeddedAssetHelper.cs) 在音频总线回落至 `Master` 时乘以 `SaveManager.Instance?.SettingsSave?.VolumeSfx`，与 [`SoundManager`](src/Utils/SoundManager.cs) 保持一致。

## 六、v2.5.1 新增 156 件遗物原版动画/音效/特殊访问方式全量补全

> 本次补全继续严格遵循零虚构、零 AI 生成原则，全部资源通过隔离临时沙盒运行本地游戏自带 `ResourceExtractor.exe` 无损提取（原游戏目录全程只读，零修改）。

### 1. 核心架构与特殊访问方式补全

- **新增原版攻击/状态/防卫 VFX 播放器**：[`IsaacAttackVfx.cs`](src/Utils/IsaacAttackVfx.cs) 新增 20+ 个基于真实 `.anm2` 帧坐标（30 FPS、`Nearest` 像素过滤）的特效方法，并修复 `PlayTechXRing`、`PlayHolyMantleBreak`（原版 `1000.016_poof02_holymantle` + `holyshield_shatter_02.wav`）与 `PlayCSectionFetusShot`（6 帧循环 + `blood fire.wav`）。
- **新增角色外观 / 跟班队列 / 翅膀 / 套装**：[`CharacterCostumeOverlay.cs`](src/UI/CharacterCostumeOverlay.cs) 接入天使/恶魔白黑翼（含新增 [`SeraphimSuit.cs`](src/Suits/SeraphimSuit.cs) 与 [`LeviathanSuit.cs`](src/Suits/LeviathanSuit.cs)）、`HolyMantle` 常驻护盾、`WhoreOfBabylon` 狂暴外观、`Censer`/`CircleOfProtection`/`TrinityShield`/`Saturnus` 环绕光环、`Pluto` 非叠乘体型缩小，以及有序不重叠的跟班队列（双生恶魔、梦魇、魅魔、炽天使、守护天使、誓约守护者、黑乞丐、献祭匕首、灵魂之瓮）。
- **星象房池完整补齐**：[`IsaacPlanetarium.cs`](src/Events/IsaacPlanetarium.cs) 补全全部 11 件星象房遗物（新增 `Uranus`, `Pluto`, `Mars`, `Jupiter`, `Saturnus` 均改为 `RelicRarity.Event` 并过滤已持有遗物，全部补齐原版特效与音效）。
- **古代事件与全图鉴检索**：[`DarvPatch.cs`](src/Patches/DarvPatch.cs) 接入 `DeathCertificate`；[`RelicChooseOverlay.cs`](src/UI/RelicChooseOverlay.cs) 升级搜索框 + 6 池筛选；`DeathCertificate` 与 `Genesis` 接入传送门特效与音效。
- **8 件主动遗物交互升级**：`BobsRottenHead`、`RazorBlade`、`WoodenNickel`、`DadsKey`、`BreathOfLife`、`UrnOfSouls`、`Abyss`、`SanguineBond` 均升级为可右键触发主动遗物（带充能/`[SavedProperty]` 与确定性 RNG 保护）。
- **特殊机制联动**：`ActOfContrition` 接入恶魔/天使房概率保护与 50% 天使转化；`SacredOrb` 接入 `RelicFactoryPatch` 普通遗物升格；`TheresOptions`/`MoreOptions` 接入 `RewardsSetPatch` 额外遗物掉落；`TheStairway`/`MemberCard` 接入单人 3 选 1 界面与原版天梯/活板门音效；`StarterDeck`/`LittleBaggy` 接入 `ConsumableHelpers` 掉落偏重；`BingeEater` 通过 `SuitManager.OnPlayerRelicObtained` 联动全部食物遗物。
- **错配纠偏与全量覆盖**：纠偏 `MawOfTheVoid`、`OcularRift`、`JacobsLadder`、`TechnologyZero`、`Trisagion`、`Haemolacria`、`CompoundFracture`、`CricketsBody`、`Parasite`、`Lachryphagy`、`D100`、`SatanicBible`、`HolyMantle` 等核心错配；补齐 `SpiritSword`、`DeathsTouch`、`TwistedPair`、`DrFetus`、`Ipecac`、`FireMind`、`SpearOfDestiny`、`Abaddon` 及 98 件新增遗物的原版特效与音效，并修复 `POWER_UP_SPEWER` 等 PCK 音效键误走 `PlayEmbeddedSfx` 的问题。

### 2. 本次新增内嵌原版资源 SHA-256 溯源表

| Mod 内目标文件 | 原版内部路径 | 字节数 | SHA-256 |
| :--- | :--- | :---: | :--- |
| `assets/embedded/sfx_satanic_bible.wav` | `sfx/satanicbible.wav` | 208328 | `a9a4a90ad394664dc8d51d7c9344b1ae45e1ee2f233fc8b3059781ce8a0d30ad` |
| `assets/embedded/sfx_maw_of_the_void.wav` | `sfx/maw of the void.wav` | 179844 | `ac779182b6521a82508b2bb636c13eae5895d948114c5d40ed52cd14cae46893` |
| `assets/embedded/sfx_ocular_rift_portal.wav` | `sfx/ocularrift_portal.wav` | 309784 | `858f55d170f672e3ef883cf726586baffe7dce10389d6a3e0213b7116ffaffe9` |
| `assets/embedded/sfx_ocular_rift_shoot.wav` | `sfx/ocularrift_shoot.wav` | 81556 | `54dc071e669f91c0b543a6fa75d3cf510dd8ec1c41c9ec2df87f2d0d7d7fca4c` |
| `assets/embedded/sfx_jacobs_ladder_laser.wav` | `sfx/dogma/jacobs ladder laser.wav` | 286048 | `b6158d7043aa0e6e98603d576b5f966811958193c4afb052e4d4c754e0314f3c` |
| `assets/embedded/sfx_jacobs_ladder_tears.wav` | `sfx/dogma/jacobs ladder tears.wav` | 158100 | `32fc015152a4abd1ae45f6387a6b63607b24d9a4415ee06c11ea93e8ec369bc0` |
| `assets/embedded/sfx_tech_zero_zap_1.wav` | `sfx/v2/redlightning_strong1.wav` | 108362 | `cc2b7ab99553171d4e28e745980efeb08c36fee7a174ef5d3bfa25c6d7228f15` |
| `assets/embedded/sfx_tech_zero_zap_2.wav` | `sfx/v2/redlightning_medium1.wav` | 50732 | `8928057f7eea750df2206b4df5f321d2b617dd599e7d73e6c9d92de7abe7f1a0` |
| `assets/embedded/sfx_tech_x_ring_1.wav` | `sfx/laserring_strong1.wav` | 171328 | `d640990e8aa0190c1b7b37c855defb6fa5f83c1235fcac6a1f030c53b21218c7` |
| `assets/embedded/sfx_tech_x_ring_2.wav` | `sfx/laserring_medium1.wav` | 107912 | `2ac1c9b786aa7dfc3a3c04813c1479903c3b8a31f846aa3f6fff4068f397f3e9` |
| `assets/embedded/sfx_spirit_sword_spin_1.wav` | `sfx/sword_spin1.wav` | 65248 | `981906def1a9730caae6becb8fbec825f7dba3f274cabfee7a37436b07328182` |
| `assets/embedded/sfx_spirit_sword_spin_2.wav` | `sfx/sword_spin2.wav` | 65248 | `dcbc3f5a08e7a10f0832422013effbb3e30e8d4dcb3ca36ba3527d18583aa5be` |
| `assets/embedded/sfx_scythe_swipe_1.wav` | `sfx/death/death scythe swipe 1.wav` | 151596 | `24d82e2b137e9242b85b8b50ca75e02cfab674ab2d21152c2611721fb95ec55b` |
| `assets/embedded/sfx_scythe_swipe_2.wav` | `sfx/death/death scythe swipe 2.wav` | 159788 | `82e9f367e512320c5954d06215d02da5dc58e90065d5c618b8650981a7d5ede5` |
| `assets/embedded/sfx_holy_mantle_break.wav` | `sfx/v2/holyshield_shatter_02.wav` | 174776 | `530ebf0c75a4f1716823052bfe353459ee9413e9bb6befe2c3da6e58e763b4cb` |
| `assets/embedded/sfx_angel_blast_1.wav` | `sfx/v2/angel_blast1.wav` | 186300 | `ce15c42e43af64e4b9643337787eef9f1513585fc74cd2f65d753b5717534b2d` |
| `assets/embedded/sfx_angel_blast_2.wav` | `sfx/v2/angel_blast2.wav` | 184012 | `a1f04f32407d57d5551592a77f678ba33d2f975bc5eb9bcaf5cd731c28614a11` |
| `assets/embedded/sfx_heavens_light_door.wav` | `sfx/heavenslightdoor.wav` | 209940 | `0f47900f22aae27585c4971b89f9d819dc26c6e8b2436dcfc4ea613d376f6ff5` |
| `assets/embedded/sfx_ladder.wav` | `sfx/ladder.wav` | 16310 | `4b2debea231329fdac92431af862fc36aff643f1bc108fbfcbca98005244814c` |
| `assets/embedded/sfx_trapdoor_jump.wav` | `sfx/trapdoor_jump.wav` | 262120 | `f37ee68c9addb4385cdce626f1eadaf183a891f42630110220edbe477bad8cce` |
| `assets/embedded/sfx_abyss_use.wav` | `sfx/item_abyss.wav` | 90924 | `ecf46cee433cda017346c0b9cae3da1b18a9a76554ad2cb60e5235b08081700a` |
| `assets/embedded/sfx_abyss_success.wav` | `sfx/abyss_success.wav` | 101936 | `b20e0e70ce83d971e280da45ce24a94c293b4d941196970567c4343c61dfc811` |
| `assets/embedded/sfx_urn_open.wav` | `sfx/urnopen.wav` | 64518 | `5790c2198c48a16511ef20d79b81b3ee272fb277aff5725c382416a62c9e6639` |
| `assets/embedded/sfx_urn_close.wav` | `sfx/urnclose.wav` | 49996 | `18bddc3caa83747a8e80aed5c13a3c58c8c0a2a32929420b2156c7da5e85d99a` |
| `assets/embedded/sfx_flame_burst.wav` | `sfx/flame_burst.wav` | 257436 | `237377a978ef2d268c13b7f1557c609ec0b091cfe1c1eb5c446c56fce97b8fa0` |
| `assets/embedded/sfx_fire_rush.wav` | `sfx/fire rush.wav` | 53976 | `4b17a923e4d5925bcf304bbe83e0afc5fdad0be3d4291110fdfd87ccfda8052b` |
| `assets/embedded/sfx_freeze.wav` | `sfx/freeze1.wav` | 123618 | `ecbc3d661beb003cc681ff5b29f9a28d7b963ee1997fe2a0cb598777ee2fdfb0` |
| `assets/embedded/sfx_freeze_shatter.wav` | `sfx/freeze_shatter1.wav` | 109270 | `534a01ea1eeda7ccb685fb3df9bc992c6e40b7df48a385d40e1611a1a2bd6e3d` |
| `assets/embedded/sfx_razor_blade.wav` | `sfx/razorblade.wav` | 76940 | `605853e693d78ad6eca0b028059563c79d6cb1a61c1065ccb1398ca6de7251fc` |
| `assets/embedded/sfx_wooden_nickel.wav` | `sfx/woodennickel.wav` | 72140 | `ccb84ed3f73a5aa3fa76453afd5248e106c828bc9521e0bcb221793a35f519f9` |
| `assets/embedded/sfx_wooden_nickel_spawn.wav` | `sfx/woodennickel_spawn.wav` | 77506 | `7435fdd1fc8062d746ee5b4bcbc2a56815cd18220bdecd7541608cfe4df88fb5` |
| `assets/embedded/sfx_dark_bum_payout_1.wav` | `sfx/darkbum_payout_01.wav` | 48110 | `9b7e18d19ee3917b3dafee0467383006f7acd88dc0534cbc19841a4d4de337fb` |
| `assets/embedded/sfx_dark_bum_payout_2.wav` | `sfx/darkbum_payout_02.wav` | 51162 | `9589ad7647aea0737b538fa7ba928fb97b3f5833cf4ee4a32f64106aebc855ed` |
| `assets/embedded/sfx_bone_break_1.wav` | `sfx/bone_break_01.wav` | 37946 | `9e6b1f8f00d8611374fbfc0cb67f756b3a5171a654b1311993e5561ac3e13ae4` |
| `assets/embedded/sfx_bone_break_2.wav` | `sfx/bone_break_02.wav` | 28278 | `64633ec80496257d9446ec9a9a86cac2704061a7d7dee98bfe37fb11688e3c83` |
| `assets/embedded/sfx_splatter_1.wav` | `sfx/v2/splatter 0.wav` | 12486 | `1754c8ce8ebdd2a73dad3316672e865915c3992ea296d3f2b9dec92e14eb172b` |
| `assets/embedded/sfx_splatter_2.wav` | `sfx/v2/splatter 1.wav` | 12934 | `73768cb3702b590825e7c059a9c4962867237ee88b01b9f953c16c8a061b7bc8` |
| `assets/embedded/sfx_tear_detonator.wav` | `sfx/teardetonator.wav` | 85514 | `0315fc18ed82e501906c1a695530962f2536cdec1168e2e4fad5eccc4dd6618a` |
| `assets/embedded/sfx_tear_block.wav` | `sfx/tear block.wav` | 14436 | `117754560d029aff56deb213a41c50639bb9503588764c8b07af9a7ffc0b3565` |
| `assets/embedded/sfx_black_heart_burst.wav` | `sfx/v2/black_heart_burst.wav` | 117034 | `1db7c0646e4a9c1697b5662b894516fc1139f0bf96a7cfeb9d5b5829a23d203c` |
| `assets/embedded/sfx_unholy.wav` | `sfx/unholy!.wav` | 125104 | `d19526818f6c02114f67af79fda9e22ec3cbd72e3d46bc3f87b6f573cf862fbb` |
| `assets/embedded/sfx_unlock.wav` | `sfx/feedback/unlock.wav` | 35560 | `0531ee864bfec839cab65c3880e63a7d1fda692e74c0dc3e753a81a70fb185a1` |
| `assets/embedded/sfx_door_heavy_open.wav` | `sfx/feedback/door heavy open.wav` | 98866 | `cd0367df2757c60389b632c239b358929d004a5985f03ed9b91d9e038f032d60` |
| `assets/embedded/sfx_gold_turn.wav` | `sfx/greed sfx/greed death/greed turns to gold.wav` | 1058502 | `c4bc0ee802e7d068979199bea6efa949c3568315cc1d0dee05ea6331dd61ec66` |
| `assets/embedded/sfx_coins_falling.wav` | `sfx/greed sfx/coins falling/coins falling 1.wav` | 693042 | `f42c8c2b633b0cf25735107e77bcafe7d4570288dacf98b9bb6041619156294f` |
| `assets/embedded/sfx_penny_pickup.wav` | `sfx/v2/pickup_penny_02.wav` | 59666 | `0f96e5f7285ad496ed47b1ee31e117f6131fe656fd98e15abc04d4b5416f300c` |
| `assets/embedded/sfx_dime_pickup.wav` | `sfx/v2/pickup_dime_01.wav` | 212342 | `8f714e913c97fc8b0dc79a42b717ecee90b8d6535f2c28ed926e8a1dcbf4f92f` |
| `assets/embedded/sfx_key_pickup.wav` | `sfx/feedback/key pickup guantlet 4.wav` | 38890 | `6ed9d18320f05d86ff925434980048eea8be31cf81ce7bba42526898efdf1359` |
| `assets/embedded/sfx_hourglass.wav` | `sfx/hourglass.wav` | 174170 | `14068a76374d43799faff486bbb537e0fd82a1bb33212a9abab5c25e5f874fe0` |
| `assets/embedded/sfx_poison_hurt.wav` | `sfx/poisonhurt1.wav` | 86968 | `6dfe6341eb2a0da75a0b2ebc8fc8631895c4eff416dd5422038e6a1b958810b5` |
| `assets/embedded/sfx_tar_spit.wav` | `sfx/gish/gish_spit_tar.wav` | 61586 | `44d3dde96f690ae33c2e3725995885de48b1deb43b0daf1a8c6a07993fc47258` |
| `assets/embedded/sfx_spider_cough.wav` | `sfx/spider coughs.wav` | 101212 | `487ab97fd46daac29c89d7a50bb721e6a21fe979f8241671af74794a00ce40c4` |
| `assets/embedded/sfx_vomit.wav` | `sfx/megafatty/megafatty_vomit.wav` | 161308 | `cd00921434b44b8bb2a4031aa99ffd59b618dfc60fe82cb4a5a5ced7c72c74d0` |
| `assets/embedded/sfx_gulp.wav` | `sfx/megafatty/megafatty_gulp.wav` | 79794 | `6459843c59bf499c51da49a207f80b009c3bb67ffd98d68e19131c70ce3bdb60` |
| `assets/embedded/sfx_war_dash.wav` | `sfx/war/war dashing start 1.wav` | 251948 | `67320b72051e9cefbe126e15827e055a6f82a95c563af67506c2e5ab3446930f` |
| `assets/embedded/sfx_blood_fire.wav` | `sfx/blood fire.wav` | 16780 | `d8239c6e5cf120573ba8155fc01eadabc64eb0a757823f2f7914ab63e77cff71` |
| `assets/embedded/sfx_portal_start.wav` | `sfx/v2/portal_start_01.wav` | 228472 | `a34d6f2bc1b4381b512dd2af76edb00be87afae7e573950cf94a20865f03eda9` |
| `assets/embedded/sfx_gold_chest_open.wav` | `sfx/goldbosschest_open.wav` | 208750 | `6021e68d2398a0c279f401d8c8a4f0cf99912c287f287451e3c60b74445dfd82` |
| `assets/embedded/sfx_berserk_start.wav` | `sfx/berserkstart.wav` | 485414 | `37953cad3c46c3cb86dec73de97dfa7521d6112f85d57c4ae1a86fdcff7b7dd1` |
| `assets/embedded/sfx_band_aid_pickup.wav` | `sfx/feedback/band aid pick up.wav` | 29074 | `4855128d288b230b5bc2a551dd525b9be7aff8dce65d192c2e9f255a0d8e2062` |
| `assets/embedded/vfx_giantbook_satanicbible.png` | `gfx/ui/giantbook/giantbook_rebirth_001_satanicbible.png` | 5789 | `ff9898a435f885ed5216df67a28dae451b8481f7301f26cc45024f04eb6cc003` |
| `assets/embedded/vfx_giantbook_d100.png` | `gfx/ui/giantbook/giantbook_rebirth_006_d100.png` | 12624 | `37237bd558c596b978b38257af246a0b24002b25fe9df920955b5fc7ca34c483` |
| `assets/embedded/vfx_giantbook_whoreofbabylon.png` | `gfx/ui/giantbook/giantbook_003_whatanight.png` | 5827 | `48e4182a734e02be8501968b27980389e08f845421a7c2a995890348a02ce588` |
| `assets/embedded/vfx_giantbook_hourglass.png` | `gfx/ui/giantbook/giantbook_014_hourglass.png` | 6476 | `58bb63b3a85d43dd2b9689262814a5b3c36a5928363cedc60abaf7a4e0e5845a` |
| `assets/embedded/vfx_giantbook_blackheart.png` | `gfx/ui/giantbook/giantbook_rebirth_002_blackheart.png` | 2880 | `ddbb4269c366e27b94436b196f37b7883a0189e21baa2cd1ebfa02897426987b` |
| `assets/embedded/vfx_familiar_censer.png` | `gfx/familiar/familiar_censer.png` (`gfx/003.089_censer.anm2`) | 3178 | `7ef179bb45caa70bbc7cf336c29ead6768368ed93845f2d84b1b9b3d6e0ea2c2` |
| `assets/embedded/vfx_familiar_dark_bum.png` | `gfx/familiar/familiar_spawners_278_darkbum.png` (`gfx/003.278_darkbum.anm2`) | 3928 | `19b067ef22d9fc681bf3027dd0709bbfb3503fccc99f42736e25816bc0a9b67e` |
| `assets/embedded/vfx_familiar_guardian_angel.png` | `gfx/familiar/familiar_orbitals_03_guardianangel.png` (`gfx/003.032_guardian angel.anm2`) | 719 | `7379eeac7cdd63c12a4ed80a928f9c1f34fb55f347da0b732f90fcd3a6e768ec` |
| `assets/embedded/vfx_familiar_incubus.png` | `gfx/familiar/familiar_shooters_80_incubus.png` (`gfx/003.080_incubus.anm2`) | 6630 | `142d9af4ce338047ac5e0ed00dfaeae3450b62a1fe5f1e7a05c0192bd5460661` |
| `assets/embedded/vfx_familiar_sacrificial_dagger.png` | `gfx/familiar/familiar_orbitals_06_sacrificialdagger.png` (`gfx/003.035_sacrificial dagger.anm2`) | 4280 | `202d2bf0df746e14700915f63169140ca792ab305db686833558473dd49afd13` |
| `assets/embedded/vfx_familiar_seraphim.png` | `gfx/familiar/familiars_shooters_92_seraphim.png` (`gfx/003.092_seraphim.anm2`) | 6743 | `65efb79ef134de649fc91f64d8e02ca5eefed81accaee2cfa47c574785979c57` |
| `assets/embedded/vfx_familiar_succubus.png` | `gfx/familiar/familiar_special_96_succubus.png` (`gfx/003.096_succubus.anm2`) | 3674 | `a2388d825f80bf2f5ea801aac03876fae42c0f9db30d3bedc04dae4109345666` |
| `assets/embedded/vfx_familiar_sworn_protector.png` | `gfx/familiar/familiar_orbitals_83_swornprotector.png` (`gfx/003.083_sworn protector.anm2`) | 4206 | `f39315f1c97528d3733c53933a93c87ccf06477853eade4e38bf1fba574e7d35` |
| `assets/embedded/vfx_familiar_twisted_1.png` | `gfx/familiar/familiar_twisted_pair.png` (`gfx/003.235_twisted baby 1.anm2`) | 5062 | `4b848bfb5604464db9963e4cc1861341b75e6932f8fa54a43521914c20fb5601` |
| `assets/embedded/vfx_isaac_abyss_locust.png` | `gfx/familiar/locusts/base.png` (`gfx/003.231_abyss_locust.anm2`) | 1657 | `cf716d506014c872723ad163702a686dbb0f3b918a73467d23db08d1fc867cf3` |
| `assets/embedded/vfx_isaac_blackhole.png` | `gfx/effects/effect_107_blackholeeffect.png` (`gfx/1000.107_blackhole.anm2`) | 5694 | `a4c18ac4d2e135c23d1626bfcf8e0837971c142bfade7bf46bdc4ea7a11a2b59` |
| `assets/embedded/vfx_isaac_blood_explosion.png` | `gfx/bulletatlas.png` (`gfx/1000.002_blood explosion.anm2`) | 29838 | `4262334468ca4eafdfc7273fabc85192ffc713691022b12708d3201059c0cb2c` |
| `assets/embedded/vfx_isaac_blue_flame.png` | `gfx/effects/effect_034_bluefire.png` (`gfx/1000.010_blue flame.anm2`) | 16042 | `f4d37c67a1b2bf858dcaaafc0ab8029e62eaaea6c5746b523131fb80989ece82` |
| `assets/embedded/vfx_isaac_bobs_head.png` | `gfx/items/pick ups/pickup_016_bomb.png` (`gfx/002.004_bobs head tear.anm2`) | 3088 | `61cbc4ad0007dff104c0cd17336dd3a97d90bb25da553a676af92efbd9e7a140` |
| `assets/embedded/vfx_isaac_bone_tear.png` | `gfx/tears_bone.png` (`gfx/002.029_bone tear.anm2`) | 3451 | `ff79661b756c17d54d31e9b301847ca318df9731be7daad183ab3018d6cd888e` |
| `assets/embedded/vfx_isaac_booger_tear.png` | `gfx/booger_tears.png` (`gfx/002.026_booger tear.anm2`) | 4246 | `59a7adf86cde7937bc0f2955ecf05ccf525386e7af402af436cf5ac9b8cbad5d` |
| `assets/embedded/vfx_isaac_coin_tear.png` | `gfx/coin_tears_player.png` (`gfx/002.020_coin tear.anm2`) | 5751 | `2e38b80891848f8aebce0b6e42aa2ef9c6546bd4532ed1c0f6190703da6e979c` |
| `assets/embedded/vfx_isaac_dark_matter_tear.png` | `gfx/dark_matter_tears.png` (`gfx/002.006_dark matter tear.anm2`) | 4584 | `cf4bb0099a55c04b6eb7fc53d3831a80a76ef6d52c448d7b79b8b5944b6f012f` |
| `assets/embedded/vfx_isaac_egg_tear.png` | `gfx/tears_egg.png` (`gfx/002.027_egg tear.anm2`) | 4193 | `179fc8f4c67af6bf72dc5eaff68a57f2badabfeb3ad85fc01abfb01966a90a63` |
| `assets/embedded/vfx_isaac_electric_laser.png` | `gfx/effects/effect_018_electriclaser.png` (`gfx/007.010_electric laser.anm2`) | 1171 | `19280108d798075a284e6cada72bf3b44afbf73df6d7e1f2d7fd3d39e1c5b848` |
| `assets/embedded/vfx_isaac_fart_ring.png` | `gfx/effects/effect_fartring.png` (`gfx/1000.106_fartring.anm2`) | 54657 | `575ca1aebd509aa4ddb938d0f0cfba1ee76acf4c1c55f832cc5b2c96ad58fec1` |
| `assets/embedded/vfx_isaac_fire_jet.png` | `gfx/effects/fire_jet.png` (`gfx/1000.147_fire jet.anm2`) | 35459 | `2c603ee1ad4b9f6c98ec4fa722653087355e9d98de96dc5a83c9af21080fe259` |
| `assets/embedded/vfx_isaac_gold_particle.png` | `gfx/effects/effect_greedgibs.png` (`gfx/1000.095_goldparticle.anm2`) | 3452 | `8c2906e3f00aa7f533cfb9ec3974357caffd616c865da30b351b7df8ae4039aa` |
| `assets/embedded/vfx_isaac_holy_mantle_poof.png` | `gfx/effects/mantle_break.png` (`gfx/1000.016_poof02_holymantle.anm2`) | 2779 | `58ef42ec2e81a8d41c76bce9099d89ce93e68f9cfe5a3df83d9efef61250defa` |
| `assets/embedded/vfx_isaac_hungry_tear.png` | `gfx/tears_hugry.png` (`gfx/002.036_hungry tear.anm2`) | 6292 | `d34b85b857e30721b85117a2564d36bc9ccb46030438d6e43ee4449af0dccad6` |
| `assets/embedded/vfx_isaac_ice_tear.png` | `gfx/ice_tears.png` (`gfx/002.041_ice tear.anm2`) | 2347 | `a547f439d98edfefe4e4201f0333c1ccbd76ead6a9ac02a694eaf000eb4c7d5c` |
| `assets/embedded/vfx_isaac_light_ring.png` | `gfx/effects/effect_018_lasereffects.png` (`gfx/007.008_light ring.anm2`) | 5864 | `e55828c398edb909066880c5f7cda09bb7fca01d0f6e93f29e4bde44a0655f02` |
| `assets/embedded/vfx_isaac_ocular_rift.png` | `gfx/effects/rift_eye.png` (`gfx/1000.180_rift.anm2`) | 3371 | `15cbde8f8cdae390e5bb06297103e4d39222f5ced6ebd416b6c30fe53cc1a137` |
| `assets/embedded/vfx_isaac_pentagram.png` | `gfx/effects/spawn_pentagram.png` (`gfx/1000.203_spawn pentagram.anm2`) | 4492 | `30a131add9812d59149c9b7ecee13f644834d1c1f95f150950065ce524dd9189` |
| `assets/embedded/vfx_isaac_saturnus_halo.png` | `gfx/saturnus_halo.png` (`gfx/1000.123_halo (saturnus).anm2`) | 5481 | `4d193e0b413b86336f2b8c2c54587749c4ac9f00f8b26bc8efd6c55b2c092913` |
| `assets/embedded/vfx_isaac_scythe_tear.png` | `gfx/scythe_tears.png` (`gfx/002.008_scythe tear.anm2`) | 38694 | `82f2e10bc9d16e943ba4fa977f070712b6e42544cbad7ee0a396cfe3fc8e9878` |
| `assets/embedded/vfx_isaac_spear_of_destiny.png` | `gfx/effects/effect_083_spearofdestiny.png` (`gfx/1000.083_spear of destiny.anm2`) | 3130 | `9d907c52f5cbf117b2cb352486ec46dff8eb5d3059c5b19424764daa6a11beae` |
| `assets/embedded/vfx_isaac_spirit_sword.png` | `gfx/effects/spirit_sword.png` (`gfx/008.010_spirit sword.anm2`) | 4267 | `2e65b76a4703139ae0d463b0ce019f8ec7468ca0bc08bc94a7200a45cd0501b7` |
| `assets/embedded/vfx_isaac_stairway.png` | `gfx/grid/ladder_gold.png` (`gfx/1000.156_stairway.anm2`) | 3782 | `38f131fc7685e5173bf4862948a9d09010dd5b1d7d3b336061dd6216ae1745a5` |
| `assets/embedded/vfx_isaac_tar_bubble.png` | `gfx/effects/tar_bubble.png` (`gfx/1000.124_tar bubble.anm2`) | 972 | `c09228556c0e4a9829448f42bf7fa4a9aba291061c3e4f2e1078c929cf78f11d` |
| `assets/embedded/vfx_isaac_urn_of_souls.png` | `gfx/effects/urnofsouls.png` (`gfx/1000.178_urn of souls.anm2`) | 8334 | `257e1aa3e8a046bbe69087ce5a58cf7f828f672338539956d4496b86df250725` |
| `assets/embedded/vfx_isaac_censer_halo.png` | `gfx/censer halo.png` | 11742 | `9010c45879a17a85e5d86401cd4c92998a5f0c6a23889f4c9cf4e71ad21e3987` |
| `assets/embedded/vfx_isaac_bomb.png` | `gfx/items/pick ups/pickup_016_bomb.png` | 10320 | `910299174f5a279c571d18e892388444a5466830b04eca24913c69b12d7833db` |
| `assets/embedded/vfx_costume_holy_mantle.png` | `gfx/characters/costumes/costume_313_holymantle.png` | 3480 | `3b1ab9adfe14d10f5b59cd8204c6d0d068a7a88da970194fa0db45029499736f` |
| `assets/embedded/vfx_costume_holy_mantle_glow.png` | `gfx/characters/costumes/costume_313_holymantle_glow.png` | 3608 | `d2baf84f814e9aea5104185d42b9357a2dba255e6ff65a77f8e04b3917177ec9` |
| `assets/embedded/vfx_costume_whore_of_babylon.png` | `gfx/characters/costumes/costume_073_whoreofbabylon.png` | 6763 | `555d3f70b83e00984f36f62b1b6544a3d0e40ebfbb513c550c5424d2a7d2712f` |
| `assets/embedded/vfx_costume_angel_wings.png` | `gfx/characters/costumes/costume_090x_revelation.png` | 10210 | `e1b27eec9acf80fe7fda4dac21348c2fb7ff7bb83c603f5b23d13a1d00dd2a43` |
| `assets/embedded/vfx_costume_devil_wings.png` | `gfx/characters/costumes/costume_082_lord of the pit.png` | 7232 | `677c8dd4ecf309249ee457f25f5ae054b912da46c32807dcd0acddae5f65c61c` |
| `assets/embedded/vfx_costume_trinity_shield.png` | `gfx/effects/effect_243_trinityshield.png` | 3816 | `7b943ce9ddd80ad7c390f13e53a61254e2dd40054220aec4e016167bca1c1635` |
| `assets/embedded/vfx_costume_circle_protection.png` | `gfx/effects/bishop_shield.png` | 4357 | `dfe0ecbcbdf1fb558e8a99f915a6f70b9a1197419b4b62c056f00b03bc33cf56` |
