<div align="center">

<img src="assets/embedded/hud_devil_chance.png" width="48" alt="Devil" />&nbsp;
<img src="assets/images/map/bumbino_boss_icon.png" width="52" alt="Bumbino" />&nbsp;
<img src="assets/images/map/heretic_boss_icon.png" width="52" alt="Heretic" />&nbsp;
<img src="assets/images/relics/rock_bottom.png" width="52" alt="Rock Bottom" />&nbsp;
<img src="assets/embedded/dogma_icon.png" width="56" alt="Dogma" />&nbsp;
<img src="assets/images/relics/brimstone_relic.png" width="50" alt="Brimstone" />&nbsp;
<img src="assets/images/relics/sacred_heart.png" width="50" alt="Sacred Heart" />&nbsp;
<img src="assets/embedded/hud_angel_chance.png" width="48" alt="Angel" />

# Binding of the Spire

**The Binding of Isaac comes to Slay the Spire 2! A content-rich mod bringing Isaac's iconic items, trinkets, consumables, and mechanics into the Spire.**

🌐 **简体中文** | [English](docs/i18n/README.en.md) | [繁體中文](docs/i18n/README.zh-TW.md) | [日本語](docs/i18n/README.ja.md) | [한국어](docs/i18n/README.ko.md) | [Русский](docs/i18n/README.ru.md) | [Français](docs/i18n/README.fr.md) | [Deutsch](docs/i18n/README.de.md) | [Español](docs/i18n/README.es.md) | [Português](docs/i18n/README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-v1.0.0-e63946?style=flat-square)](#overview)
[![Game](https://img.shields.io/badge/Game-Slay%20the%20Spire%202-1d3557?style=flat-square)](#overview)
[![Relics](https://img.shields.io/badge/Relics-375-f4a261?style=flat-square)](#relics)
[![Bosses](https://img.shields.io/badge/Bosses-5%20(Act%201%E2%80%933)-6d597a?style=flat-square)](#boss-and-events)
[![Elites](https://img.shields.io/badge/Elites-3%20(Act%201)-e76f51?style=flat-square)](#boss-and-events)
[![Trinkets](https://img.shields.io/badge/Trinkets-12-2a9d8f?style=flat-square)](#trinkets)
[![Consumables](https://img.shields.io/badge/Consumables-125-457b9d?style=flat-square)](#consumables)
[![Native Assets](https://img.shields.io/badge/Native%20Assets-250%2B-9b5de5?style=flat-square)](#visual-gallery)

[内容总览](#overview) • [更新日志](#changelog) • [视觉图廊](#visual-gallery) • [遗物图鉴 (375)](#relics) • [独立饰品 (12)](#trinkets) • [消耗品系统 (125)](#consumables) • [Boss、精英与事件](#boss-and-events) • [构建与安装](#build-and-install)

</div>

---

<a id="overview"></a>
## 内容总览

**Binding of the Spire** 将《以撒的结合：忏悔》（*The Binding of Isaac: Repentance*）的经典道具、机制、角色外观、原版房间与 Boss 完整移植进《杀戮尖塔 2》（*Slay the Spire 2*）：

| 模块 | 收录规模 | 核心特色 |
| :--- | :---: | :--- |
| **以撒遗物** | **375 件** | 涵盖经典道具（含 73 件全面重做遗物）、恶魔池（40 件）、天使池（31 件）、星象房（11 件）、24 件炸弹联动遗物与 100+ 件跟班/宝宝遗物（射击、挡伤、经济、辅助全系列） |
| **全三章原版 Boss** | **5 位** | **Act 1**：梅子宝宝（新版弹幕封锁）、大乞丐宝 ｜ **Act 2**：塞壬、大异端 ｜ **Act 3**：教条（双阶段）——还原原版机制、`.anm2` 骨骼动画与 VFX/SFX |
| **Act 1 原版精英怪** | **3 组** | **萌死戳（Monstro）**、**苍蝇公爵（Duke of Flies）**、**双子（Gemini）**——完整 `.anm2` 原版动作、专属 Power（高空减伤/蝇群护盾/实时脐带连结）与原版音效 |
| **燃烧与远古卡面** | **燃烧系统 + 动态光效** | 内置 `BurnPower` 燃烧状态与血条橙金色伤害预览段；8 张招牌卡牌（硫磺火/妈刀/剖腹产/吐根/胎儿博士/科技/科技 X/魂之剑）配备 `598×842` 高清卡面与实时动态 Shader |
| **原生音画资产** | **250+ 项** | 解包自《以撒的结合：忏悔》的原版 `.wav` 音效、Giantbook 巨书图、ANM2 特效、跟班与 Boss 精灵表 |
| **外观套装与跟班** | **12 套装 + 9 槽位** | **嗝屁猫、书虫、炽天使、利维坦、连体婴、苍蝇王、蜘蛛宝宝、真菌人、超级乞丐、鲍勃、嗑药狂、是的妈妈？** 12 套经典变身（全量部件自带实时进度悬停提示卡 + 原版黑墨变身横幅 + 读档持久化）；天使/恶魔翅膀、圣斗篷常驻护盾、巴比伦狂暴叠层、香炉/保护法阵/三位一体/土星光环、`Pluto` 缩小与 9 个不重叠跟班槽位 |
| **独立饰品系统** | **12 件** | 顶栏药水栏右侧独立饰品槽、分级房间掉落、原地反复互换、金色饰品双倍数值、吞咽永久生效与联机确定性同步 |
| **全量消耗品系统** | **125 件** | 移植自《忏悔》v1.7.9b：44 张正/逆位塔罗牌 + 11 符文 + 17 灵魂石 + 3 特殊 + 22 扑克/特殊牌 + 28 胶囊外观 / 50 种药丸效果体系 |
| **原版房间与 HUD** | **恶魔/天使/星象/特殊房** | 原版恶魔房/天使房与概率 HUD、11 星球星象房、`Darv` 古代事件（`RKey` / 死亡证明）、`Neow` 可选「店长的礼物盒」、阶梯天使店、会员卡地下 VIP 商店、红房间与乞丐事件 |

> 📋 **完整遗物对照表**：[ISAAC_ITEMS_PROGRESS.md](ISAAC_ITEMS_PROGRESS.md) ｜ 🎨 **原版资产与动画清单**：[RelicPresentationCatalog.md](RelicPresentationCatalog.md) ｜ 🧪 **125 件消耗品图文图鉴**：[ISAAC_CONSUMABLES_PROGRESS.md](ISAAC_CONSUMABLES_PROGRESS.md)

---

<a id="visual-gallery"></a>
## 原版视觉与场景图廊

<table>
  <tr>
    <td align="center" width="50%">
      <img src="assets/images/ui/devil_room.png" alt="恶魔房" width="100%" /><br/>
      <b>原版恶魔房（Devil Room）</b><br/>
      <sub>闭眼撒旦雕像坐镇，石地板直接陈列 2~3 件恶魔遗物与原版红心价格</sub>
    </td>
    <td align="center" width="50%">
      <img src="assets/images/ui/angel_room.png" alt="天使房" width="100%" /><br/>
      <b>原版天使房（Angel Room）</b><br/>
      <sub>天使雕像与 1~3 件免费底座遗物，任选 1 件后其余自动清空</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="assets/images/backgrounds/dogma_home_bg.png" alt="教条一阶段客厅" width="100%" /><br/>
      <b>Act 3 Boss 教条 · 一阶段（以撒的家客厅）</b><br/>
      <sub>老电视机 + 悬链线电缆拴住 360° 盘旋胎儿，CRT 故障撕裂特效</sub>
    </td>
    <td align="center" width="50%">
      <img src="assets/images/backgrounds/dogma_phase2_bg.png" alt="教条二阶段虚空" width="100%" /><br/>
      <b>Act 3 Boss 教条 · 二阶段（破碎木板黑暗虚空）</b><br/>
      <sub>击碎电视转入天使形态，高速旋冲、圣羽弹幕与圣光蓄力轰击</sub>
    </td>
  </tr>
</table>

- **《忏悔》原版视听表现（`IsaacAttackVfx.cs`）**：25+ 条按原版 `.anm2` 帧节奏驱动的特效动画与 5 张 Giantbook 巨书（撒旦圣经、D100、巴比伦荡妇、沙漏、黑心），还原愚者 / `Teleport!` 光柱传送、太阳卡 `giantbook_005_tarot.png`、妈腿阴影预告与重踏震动、科技激光环、`HolyMantle` 碎裂、`CSection` 6 帧胎儿弹、药丸识别横幅（`effect_024_streak.png` + `upheaval.fnt`）及 60 条无损 `.wav` 音效。
- **12 套经典变身、外观叠层与跟班（`SuitEffectHandler.cs` / `CharacterCostumeOverlay.cs`）**：实装 **12 套**《以撒：忏悔》经典套装变身（嗝屁猫、书虫、炽天使、利维坦、连体婴、苍蝇王·别西卜、蜘蛛宝宝、真菌人、超级乞丐、鲍勃、嗑药狂、是的妈妈？），所有套装部件遗物均自动附带实时收集进度悬停卡片，集齐 3 件触发原版黑墨横幅与持久化套装效果；同时支持天使/恶魔翅膀、常驻圣斗篷光环、巴比伦荡妇狂暴叠层、香炉/保护法阵/三位一体之盾/土星光环、`Pluto` 非叠加 `0.72×` 缩小、达摩剑头顶悬剑以及 9 个不重叠跟班槽位。
- **单次攻击多弹道与强联动**：三眼（3 发）/ 四眼（4 发）/ 叠加（5 发）通过单次攻击事件多弹道同时发射，联动硫磺火（并行血柱激光）与妈妈的刀（扇形飞刀 + 直线穿透前方敌人），统一由 `MultiShotHelper` 协调伤害倍率并保证每发保底 `1` 伤。

---

<a id="relics"></a>
## 收录遗物（共 375 件）

> 全部 **375 件**《以撒的结合：忏悔》道具（主动 **57** 件 / 被动 **318** 件）均配备原版像素图标、`.anm2` 帧精确特效（`IsaacAttackVfx.cs`）与原版 `.wav` 音效（详见 **[RelicPresentationCatalog.md](RelicPresentationCatalog.md)**）。

### 主动遗物、星象房与特殊访问机制

| 类别 | 核心遗物 / 系统 | 效果与机制说明 |
| :--- | :--- | :--- |
| **右键主动遗物** | `BobsRottenHead`、`RazorBlade`、`WoodenNickel`、`DadsKey`、`BreathOfLife`、`UrnOfSouls`、`Abyss`、`SanguineBond` 等 | 实现为完整 `IClickableRelic` / `IChargeableRelic` 右键主动遗物，配备原生音效、动画与游戏内「充能」规则悬停提示卡；按房间类型充能（普通战 `+1` / 精英战 `+2` / Boss 战 `+3`，高充能遗物上限压缩至 `4` 充） |
| **11 星球星象房池** | `Uranus`、`Pluto`、`Mars`、`Jupiter`、`Saturnus` 及其余 6 星球（`RelicRarity.Event`） | 自动过滤已持有星球并提供 `Circlet` 兜底；完整实现天王星、冥王星（非叠加 `0.72×` 缩小）、火星、木星与土星光环专属机制 |
| **死亡证明 & 创世纪** | `DeathCertificate`、`Genesis`、`RelicChooseOverlay` | `DeathCertificate` 注册进 `Darv` 古代事件；挑选面板提供搜索框与 6 池筛选按钮，开放完整未持有图鉴选择并播放传送动画/音效 |
| **特殊房与掉落联动** | `TheStairway`、`MemberCard`、`ActOfContrition`、`SacredOrb`、`TheresOptions`、`MoreOptions`、`StarterDeck`、`LittleBaggy`、`BingeEater` | 阶梯天使店/会员卡地下 VIP 商店（单人 3 选 1 叠加层 + 联机确定性兜底）、悔罪书恶魔/天使联动、神圣宝珠品质过滤、更多选项奖励、`StarterDeck`/`LittleBaggy` 消耗品转换、`BingeEater` 食物联动 |

以下展示部分代表性经典遗物、恶魔房专属遗物与十二星座体系（共 **33 件**）。完整遗物图文对照请见 👉 **[ISAAC_ITEMS_PROGRESS.md](ISAAC_ITEMS_PROGRESS.md)**。

### 经典与特色遗物（11 件）

| 图标 | 遗物名称 | 稀有度 | 尖塔 2 效果说明 |
| :---: | :--- | :---: | :--- |
| <img src="assets/images/relics/rock_bottom.png" width="48" height="48" alt="谷底石" /> | **谷底石**<br/>`RockBottom` | `Rare` | 你的所有合法正面增益与最大生命值跨战斗永久锁定不低于历史最高值（底层仍记录真实值，超越峰值后继续上升） |
| <img src="assets/images/relics/black_candle.png" width="48" height="48" alt="黑蜡烛" /> | **黑蜡烛**<br/>`BlackCandle` | `Shop` | 拾起时向牌组加入专属诅咒牌「黑蜡烛」（永恒、保留、不可打出），移除其他所有诅咒并阻止后续获得诅咒（兼容 `Sol`） |
| <img src="assets/images/relics/crickets_head.png" width="48" height="48" alt="柯吉猫的头" /> | **柯吉猫的头**<br/>`CricketsHead` | `Rare` | 你的所有攻击伤害变为 **`1.5` 倍** |
| <img src="assets/images/relics/one_up.png" width="48" height="48" alt="1UP!" /> | **1UP!**<br/>`OneUp` | `Rare` | 获得一次额外的生命（触发原版音效）；死亡后在上一个房间复活并回复全部生命 |
| <img src="assets/images/relics/spoon_bender.png" width="48" height="48" alt="弯勺魔术" /> | **弯勺魔术**<br/>`SpoonBender` | `Uncommon` | 每回合第一次打出的攻击牌额外造成 `4` 点伤害，并优先自动追踪生命值最低的敌人 |
| <img src="assets/images/relics/kamikaze.png" width="48" height="48" alt="神风！" /> | **神风！**<br/>`Kamikaze` | `Uncommon` | **主动（0 充能）**：每场战斗可在己方回合右键使用，失去 `10` 点生命，对所有敌人造成 `20` 点伤害 |
| <img src="assets/images/relics/teleport.png" width="48" height="48" alt="传送！" /> | **传送！**<br/>`Teleport` | `Uncommon` | **主动（2 充能）**：右键使用，伴随光柱动画将玩家传送至当前层的随机房间 |
| <img src="assets/images/relics/void_relic.png" width="48" height="48" alt="虚空" /> | **虚空**<br/>`VoidRelic` | `Uncommon`<br/>（恶魔房·Q3） | **主动（4 充能）**：战外右键免费吞噬奖励界面/单人宝箱房全部遗物（商店扣金币、恶魔房扣最大生命时弹窗单选 1 件）；被动每件随机 +2 项永久属性（力+1 / 敏+1 / 最大HP+5 / 魂心+3 / 开局格挡+4），主动永久吸收效果并在战内右键同步发动 |
| <img src="assets/images/relics/the_inner_eye.png" width="48" height="48" alt="内眼" /> | **内眼**<br/>`TheInnerEye` | `Rare` | 你的攻击牌每次攻击同时发射 `3` 枚攻击单位（命中次数 ×3，联动硫磺火与妈刀），每次伤害降低 `50%` |
| <img src="assets/images/relics/charm_of_the_vampire.png" width="48" height="48" alt="吸血鬼之魅" /> | **吸血鬼之魅**<br/>`CharmOfTheVampire` | `Uncommon` | 每累计击杀 `13` 名敌人，回复 `12` 点生命 |
| <img src="assets/images/relics/dogma_relic.png" width="48" height="48" alt="教条" /> | **教条**<br/>`DogmaRelic` | `Event` | 第三章 Boss 教条专属赐予遗物：拾起回复 `12` 点生命；每场战斗开始（及战中拾起）获得 `2` 层飞行和 `1` 点力量 |

### 恶魔房专属遗物（代表性 9 件，恶魔池共 40 件）

| 图标 | 遗物名称 | 品质 / 稀有度 | 尖塔 2 效果说明 |
| :---: | :--- | :---: | :--- |
| <img src="assets/images/relics/twisted_pair.png" width="48" height="48" alt="双生恶魔" /> | **双生恶魔**<br/>`TwistedPair` | `Event`<br/>（恶魔房·Q4） | 每当你打出一张攻击牌后，双生恶魔连续追击 `2` 次，每次对目标（目标死亡或群体攻击时随机选敌）造成 `4` 点伤害 |
| <img src="assets/images/relics/abaddon.png" width="48" height="48" alt="亚巴顿" /> | **亚巴顿**<br/>`Abaddon` | `Event`<br/>（恶魔房·Q3） | 拾起时当前生命降至 `1` 点并获得 `30` 点魂心；每场战斗开始获得 `3` 点力量；每名敌人每回合首次受到你未被格挡的攻击伤害时施加 `1` 层虚弱 |
| <img src="assets/images/relics/pentagram.png" width="48" height="48" alt="五芒星" /> | **五芒星**<br/>`Pentagram` | `Event`<br/>（恶魔房·Q3） | 每场战斗开始获得 `2` 点力量；Boss 战后开启恶魔房或天使房的概率永久提高 `20%`（上限 `100%`，实时同步顶栏 HUD） |
| <img src="assets/images/relics/goat_head.png" width="48" height="48" alt="羊头" /> | **羊头**<br/>`GoatHead` | `Event`<br/>（恶魔房·Q3） | Boss 战受伤不再降低开启概率且必定开启恶魔/天使房；恶魔房购买遗物的最大生命消耗降低 `25%`（最低 `5` 点）；每场战斗开始给予所有敌人 `1` 层易伤 |
| <img src="assets/images/relics/the_pact.png" width="48" height="48" alt="恶魔契约" /> | **恶魔契约**<br/>`ThePact` | `Event`<br/>（恶魔房·Q3） | 拾起获得 `15` 点魂心；每场战斗开始获得 `1` 点力量，并在第 `1` 回合额外抽 `2` 张牌 |
| <img src="assets/images/relics/deaths_touch.png" width="48" height="48" alt="死神之触" /> | **死神之触**<br/>`DeathsTouch` | `Event`<br/>（恶魔房·Q3） | 你的攻击牌基础伤害提高 `3` 点；每当你用单体攻击牌对敌人造成伤害时，镰刀横扫所有其他存活敌人，造成总伤害 `35%` 的无视格挡穿透伤害 |
| <img src="assets/images/relics/satanic_bible.png" width="48" height="48" alt="撒旦圣经" /> | **撒旦圣经**<br/>`SatanicBible` | `Event`<br/>（恶魔房·Q3） | **主动（4 充能，计入书虫套装）**：右键使用获得 `8` 点魂心；若在战斗中使用，同时对所有敌人造成 `10` 点伤害 |
| <img src="assets/images/relics/lump_of_coal.png" width="48" height="48" alt="煤炭" /> | **煤炭**<br/>`LumpOfCoal` | `Event`<br/>（恶魔房·Q3） | 在你的回合中，本回合每已打出 `1` 张牌，你的攻击牌伤害便提高 `2` 点（最高 `+16` 点，回合结束重置） |
| <img src="assets/images/relics/whore_of_babylon.png" width="48" height="48" alt="巴比伦荡妇" /> | **巴比伦荡妇**<br/>`WhoreOfBabylon` | `Event`<br/>（恶魔房·Q2） | 战斗中生命值不高于最大生命 `50%`（或仅剩 `1` 血）时进入狂暴，获得 `4` 点力量（回血高于阈值时解除）；狂暴状态下回合开始额外获得 `1` 点能量 |

### 十二星座 & 黄道十二宫（13 件）

| 图标 | 遗物名称 | 稀有度 | 尖塔 2 效果说明 |
| :---: | :--- | :---: | :--- |
| <img src="assets/images/relics/taurus.png" width="48" height="48" alt="金牛座" /> | **金牛座** `Taurus` | `Uncommon` | 每经过 `3` 个你的回合，获得 `1` 层无实体并对所有敌人造成 `24` 点伤害 |
| <img src="assets/images/relics/aries.png" width="48" height="48" alt="白羊座" /> | **白羊座** `Aries` | `Common` | 每场战斗开始获得 `2` 点敏捷；每当你拥有或触发格挡抵御敌人攻击时，对攻击者反击造成 `8` 点伤害 |
| <img src="assets/images/relics/cancer.png" width="48" height="48" alt="巨蟹座" /> | **巨蟹座** `Cancer` | `Rare` | 拾起获得 `3` 点魂心；每场战斗首次受到生命伤害后，本场战斗后续受到的所有伤害减半（最低 `1` 点） |
| <img src="assets/images/relics/leo.png" width="48" height="48" alt="狮子座" /> | **狮子座** `Leo` | `Uncommon` | 你的攻击对拥有格挡的敌人造成 `1.5` 倍伤害；每当你击碎敌人格挡时，额外造成 `12` 点无视格挡伤害 |
| <img src="assets/images/relics/virgo.png" width="48" height="48" alt="处女座" /> | **处女座** `Virgo` | `Rare` | 每场战斗最多触发 `2` 次：受到未格挡的敌人伤害时，有 `33%` 概率获得 `1` 层无实体 |
| <img src="assets/images/relics/libra.png" width="48" height="48" alt="天秤座" /> | **天秤座** `Libra` | `Rare` | 拾起获得 `60` 金币与 `3` 点魂心；回合结束每有 `1` 点未消耗能量，下回合开始永久获得 `+1` 力量、`+1` 敏捷并多抽 `1` 张牌 |
| <img src="assets/images/relics/scorpio.png" width="48" height="48" alt="天蝎座" /> | **天蝎座** `Scorpio` | `Rare` | 每当你的攻击对敌人造成伤害时，额外对其施加 `2` 层中毒 |
| <img src="assets/images/relics/sagittarius.png" width="48" height="48" alt="射手座" /> | **射手座** `Sagittarius` | `Rare` | 每当你的攻击对敌人造成伤害时，若场上存在其他敌人，额外对随机另一名敌人造成总伤害 `50%` 的无视格挡穿透伤害 |
| <img src="assets/images/relics/capricorn.png" width="48" height="48" alt="摩羯座" /> | **摩羯座** `Capricorn` | `Rare` | 拾起获得 `+5` 最大生命；每场战斗开始获得 `+1` 力量、`+1` 敏捷，并在第 `1` 回合额外获得 `1` 点能量 |
| <img src="assets/images/relics/aquarius.png" width="48" height="48" alt="水瓶座" /> | **水瓶座** `Aquarius` | `Uncommon` | 你的回合结束时，本回合每打出 `1` 张牌对所有敌人造成 `2` 点伤害 |
| <img src="assets/images/relics/pisces.png" width="48" height="48" alt="双鱼座" /> | **双鱼座** `Pisces` | `Uncommon` | 每场战斗累计每打出 `3` 张攻击牌，抽 `1` 张牌并对随机一名敌人施加 `1` 层虚弱 |
| <img src="assets/images/relics/gemini.png" width="48" height="48" alt="双子座" /> | **双子座** `Gemini` | `Common` | 你的回合结束时对生命值最低的敌人造成 `10` 点伤害；若其当前生命低于 `50%`，额外再造成一次 |
| <img src="assets/images/relics/zodiac.png" width="48" height="48" alt="黄道十二宫" /> | **黄道十二宫** `Zodiac` | `Rare` | 每场战斗开始时随机激活 `1` 个十二星座遗物的战斗效果（优先选择未持有的星座），悬停可查看本场激活的星座 |

---

<a id="trinkets"></a>
## 独立饰品系统（12 件）

- **顶栏独立槽位**：位于顶部栏药水栏正右侧，支持悬停提示、脉冲反馈、存档持久化与联机同步。
- **房间级同步掉落率**：普通战斗 **5%** / 精英战斗 **10%** / Boss 战 **20%** / 宝箱房 **20%**（判定掉落时全队一同掉落，各人按确定性种子独立随机）。
- **原地反复互换 & 金色饰品**：在奖励界面拾取新饰品时，换下的旧饰品会放回奖励原位供反复对比切换；支持 **金色饰品**（数值翻倍）及通过 `Gulp!` 药丸永久吞噬。

| 图标 | 饰品名称 | 稀有度 | 普通效果（金色饰品翻倍 / 强化） |
| :---: | :--- | :---: | :--- |
| <img src="assets/embedded/trinket_curved_horn.png" width="40" height="40" alt="弯曲的角" /> | **弯曲的角**<br/>`curved_horn` | `Uncommon` | 你的攻击伤害提高 `2` 点（金色 `4`） |
| <img src="assets/embedded/trinket_cancer.png" width="40" height="40" alt="癌症" /> | **癌症**<br/>`cancer` | `Rare` | 每场战斗每打出 `4` 张攻击牌，获得 `1` 点能量并抽 `1` 张牌（每回合最多触发 `1` 次，金色 `2` 次） |
| <img src="assets/embedded/trinket_swallowed_penny.png" width="40" height="40" alt="吞下的硬币" /> | **吞下的硬币**<br/>`swallowed_penny` | `Common` | 每当你受到未被格挡的伤害时获得 `8` 金币（金色 `16`） |
| <img src="assets/embedded/trinket_bloody_penny.png" width="40" height="40" alt="血腥硬币" /> | **血腥硬币**<br/>`bloody_penny` | `Common` | 每当你获得金币时回复 `2` 点生命（金色 `4`） |
| <img src="assets/embedded/trinket_lucky_toe.png" width="40" height="40" alt="幸运脚趾" /> | **幸运脚趾**<br/>`lucky_toe` | `Uncommon` | 幸运 `+2`（金色 `+4`），且获得的所有金币增加 `15%`（金色 `30%`） |
| <img src="assets/embedded/trinket_pinky_eye.png" width="40" height="40" alt="粉红眼" /> | **粉红眼**<br/>`pinky_eye` | `Common` | 每当你造成未被格挡的攻击伤害时，给予目标 `2` 层中毒（金色 `4`） |
| <img src="assets/embedded/trinket_cracked_crown.png" width="40" height="40" alt="裂开的皇冠" /> | **裂开的皇冠**<br/>`cracked_crown` | `Rare` | 你的攻击伤害提高 `15%`（金色 `30%`） |
| <img src="assets/embedded/trinket_brain_worm.png" width="40" height="40" alt="脑虫" /> | **脑虫**<br/>`brain_worm` | `Uncommon` | 每场战斗第 `1` 回合开始时，给予所有敌人 `2` 层易伤（金色 `4`） |
| <img src="assets/embedded/trinket_blind_rage.png" width="40" height="40" alt="盲眼之怒" /> | **盲眼之怒**<br/>`blind_rage` | `Common` | 每场战斗首次受到未被格挡的伤害时，获得 `12` 点格挡（金色 `24`） |
| <img src="assets/embedded/trinket_aaa_battery.png" width="40" height="40" alt="AAA电池" /> | **AAA电池**<br/>`aaa_battery` | `Uncommon` | 第 `1` 回合开始获得 `1` 点能量（金色 `2`）；战斗胜利后所有未满充能的以撒主动遗物额外回复 `1` 点充能（金色 `2`） |
| <img src="assets/embedded/trinket_tick.png" width="40" height="40" alt="血虱" /> | **血虱**<br/>`tick` | `Rare` | 进入精英或 Boss 战时回复 `5` 点生命（金色 `10`），并使所有敌人失去 `10%` 当前生命（金色 `15%`） |
| <img src="assets/embedded/trinket_liberty_cap.png" width="40" height="40" alt="自由帽" /> | **自由帽**<br/>`liberty_cap` | `Common` | 每场战斗开始时随机获得 `1` 点力量、`1` 点敏捷或 `8` 点格挡（金色数值翻倍） |

---

<a id="consumables"></a>
## 全量消耗品系统（125 件）

依托 STS2 原版药水栏（`SharedPotionPool`）实现，药水池中全部 **125** 件以撒消耗品总出现占比控制为 **25%**（原版药水 **75%**），内部采用分类均衡加权，配套全套《忏悔》原版像素图标与低音男声播报。

> 完整 125 件图标与效果明细见 👉 **[ISAAC_CONSUMABLES_PROGRESS.md](ISAAC_CONSUMABLES_PROGRESS.md)**。

| 分类 | 收录数量 | 代表内容与机制说明 |
| :--- | :---: | :--- |
| **符文（Runes）** | **11 种** | `Hagalaz`、`Jera`、`Ehwaz`、`Dagaz`、`Ansuz`、`Perthro`、`Berkano`、`Algiz`、`Blank Rune`、`Black Rune`、`Rune Shard` |
| **灵魂石（Soul Stones）** | **17 种** | 以撒至雅各 17 名里角色专属灵魂石（`Soul of Isaac` ~ `Soul of Jacob & Esau`），还原各自招牌机制 |
| **正位塔罗牌** | **22 张** | `0 - The Fool` 至 `XXI - The World`，涵盖传送、属性增益、炸弹/魂心补给与地图探索 |
| **逆位塔罗牌** | **22 张** | 正位 22 张全量对应逆位版本（`Reversed Tarot`），提供高风险高回报的镜像机制 |
| **扑克与特殊卡牌** | **22 张 + 3 特殊** | 扑克牌、A 系列、`Credit Card`、`Rules Card`、`A Card Against Humanity`、`Get Out Of Jail Free`、`? Card`、`Dice Shard`、`Emergency Contact`、`Cracked Key` 等 |
| **药丸与胶囊体系** | **28 外观 / 50 效果** | 每局随机映射 13 色胶囊与 50 种正/负/中性药丸效果（含 `Horse Pill` 大胶囊翻倍强化与识别横幅） |

---

<a id="boss-and-events"></a>
## 全三章原版 Boss（5 位）、Act 1 精英怪（3 组）与事件房间

<table>
  <tr>
    <td align="center" width="20%">
      <img src="assets/images/map/baby_plum_boss_icon.png" width="60" alt="Baby Plum" /><br/>
      <b>梅子宝宝</b><br/><sub>Act 1 Boss · 234 HP</sub>
    </td>
    <td align="center" width="20%">
      <img src="assets/images/map/bumbino_boss_icon.png" width="64" alt="Bumbino" /><br/>
      <b>大乞丐宝</b><br/><sub>Act 1 Boss · 258 HP</sub>
    </td>
    <td align="center" width="20%">
      <img src="assets/images/map/siren_boss_icon.png" width="60" alt="Siren" /><br/>
      <b>塞壬</b><br/><sub>Act 2 Boss · 420 HP</sub>
    </td>
    <td align="center" width="20%">
      <img src="assets/images/map/heretic_boss_icon.png" width="64" alt="Heretic" /><br/>
      <b>大异端</b><br/><sub>Act 2 Boss · 420 HP</sub>
    </td>
    <td align="center" width="20%">
      <img src="assets/embedded/dogma_icon.png" width="60" alt="Dogma" /><br/>
      <b>教条</b><br/><sub>Act 3 双阶段 Boss</sub>
    </td>
  </tr>
</table>

### 1. Act 1 Boss：梅子宝宝（Baby Plum / `BABY_PLUM_BOSS`）

<img src="assets/images/map/baby_plum_boss_icon.png" width="52" align="left" alt="Baby Plum Icon" />

- **生命值**：`234` HP（高进阶 `250` HP），按「转圈圈（`3×5`）→ 下砸（`18` + `1` 层脆弱）→ 喷射弹跳（`3×4` 起）」循环行动。
- **重做机制 — 弹幕封锁（`BarrageBlockadePower`）**：下砸后自动开启弹幕封锁；在次回合喷射弹跳前，玩家每打出一张攻击牌就会受到 `4` 点反伤并使喷射弹跳段数 `+1`；若玩家克制不出攻击牌，则弹跳结束后梅子宝宝自吃 `1` 层易伤。
- **和平退场彩蛋 — 玩耍时间（`PlayTimePower`）**：连续 `6` 个回合不对其造成攻击伤害，梅子宝宝会挥手和平退场，并向全队额外掉落专属遗物 **唤梅笛（`PlumFlute`）**。

### 2. Act 1 Boss：大乞丐宝（Bumbino / `BUMBINO_BOSS`）

<img src="assets/images/map/bumbino_boss_icon.png" width="52" align="left" alt="Bumbino Icon" />

- **生命值**：`258` HP（高进阶 `285` HP），配备完整 `.anm2` 骨骼动画（`916.000_bumbino.xml`）、12 条原版音效与碎石/弹坑/毒屁云/金币磁吸全套 VFX。
- **专属机制 — 贪财成性（`BumbinoGreedPower`）**：偷取玩家金币强化自身力量；累计偷取满 `12` 枚金币后触发「心满意足」，全额返还被偷金币并从专属奖池随机掉落 1 件遗物后和平退场。击败它同样会全额返还全部被偷金币。

### 3. Act 2 Boss：塞壬（Siren / `SIREN_BOSS`）

<img src="assets/images/map/siren_boss_icon.png" width="52" align="left" alt="Siren Icon" />

- **生命值**：`420` HP（高进阶 `460` HP），全面还原《以撒：忏悔》原版塞壬行动模式、音符/黑烟/猩红音波环 VFX 与死亡颅骨彩蛋。
- **核心机制**：歌声魅惑至多 `3` 只玩家宠物（或以黑烟召唤 `3` 只环绕排版的 **塞壬助手 `SirenHelper`**）并触发 **环绕护主（`SirenEscortWardPower`）**（每只减伤 `15%` + 回合末 `4` 格挡；击杀助手立即归还被魅惑跟班）；随后施展 **魅惑音符曲（`6×3`/`7×3` + 虚弱）** → **群掷跟班（`10/12 × 存活助手数` 血爆 + 易伤）** → **女妖尖啸（猩红分裂弹幕环 `4×4`/`5×4` + 2 易伤 + 叠力）** → **潜入黑烟（`SirenSubmergedPower` 50% 减伤）→ 破土突进五连血泪挥爪（`5×5`/`6×5`）**；击败留下原版颅骨（持炸弹触发颅骨彩蛋奖励）。

### 4. Act 2 Boss：大异端（Heretic / `HERETIC_BOSS`）

<img src="assets/images/map/heretic_boss_icon.png" width="52" align="left" alt="Heretic Icon" />

- **生命值**：`420` HP（高进阶 `460` HP），开场伴随五芒星法阵召唤 **3 名狂信徒（`HereticCultist`，`48` / 高进阶 `55` HP）**。
- **双阶段破盾机制**：一阶段只要仍有狂信徒存活，大异端即保持半透明紫影并免疫一切伤害；消灭全部狂信徒后破盾显形进入二阶段，包含七连紫火球、俯冲裂焰、之字形紫火堆连线硫磺火与交替暗影冲锋。

### 5. Act 3 双阶段 Boss：教条（Dogma / `DOGMA_BOSS`）

<img src="assets/embedded/dogma_icon.png" width="44" align="left" alt="Dogma Icon" />

- **一阶段（电视机 / 胎儿形态，`320` / 高进阶 `360` HP）**：将「雪花噪点 (`Static`)」状态牌洗入玩家抽牌堆，每回合轮换颁布三大电视戒律（禁贪/禁怯/禁妄），并拥有神圣之头易伤弹幕与叠力静电硫磺火。
- **转阶段与赐予遗物**：击碎电视清除教条自身全部负面效果（含负力量与临时降力）、净化全队牌堆内的雪花噪点，向存活玩家赐予 **教条（`DogmaRelic`）** 遗物，并携高速残影与人工制品降临。
- **二阶段（天使形态，`480` / 高进阶 `540` HP）**：包含高速旋冲（刷新高速残影）、三连圣羽弹幕（易伤 + 虚弱）与带余波伤害的圣光蓄力 / 圣光轰击（破盾打断并晕眩 1 回合）。

### 6. Act 1 原版精英怪（3 组）

| 精英遭遇 | 登场怪物与生命值（普通 / 高进阶） | 招牌行动与专属机制 |
| :--- | :--- | :--- |
| **萌死戳**<br/>`MONSTRO_ELITE` | **萌死戳**（`115` / `125` HP） | 四拍循环：小跳扑击（`12`/`14`）→ 血泪喷吐（`3×4`/`4×4` + `1` 脆弱）→ **腾空起跳**（跃至高空获得 `10` 格挡与 `MonstroAirbornePower` 攻击减伤 `50%`）→ **高空重砸**（跃至玩家头顶砸落造成 `18`/`21` + `1` 虚弱） |
| **苍蝇公爵**<br/>`DUKE_OF_FLIES_ELITE` | **苍蝇公爵**（`76` / `84` HP）<br/>+ **攻击苍蝇**（`10` / `12` HP，上限 2 只） | 固有 **蝇群护盾（`FlySwarmShieldPower`）**：每回合结束按存活苍蝇数获得 `4 × 存活数` 点格挡；动态切换咳嗽吐蝇、召唤攻击蝇与 **吹散蝇群**（按 `存活苍蝇数 + 1` 进行多段打击并强化） |
| **双子**<br/>`GEMINI_ELITE` | **大双子·挫伤**（`82` / `90` HP）<br/>+ **小双子·缝合**（`50` / `56` HP） | 双体实时动态脐带相连（`GeminiCordPower`）：大双子循环「步步紧逼 → 疯狂冲锋 → **原地气喘（眩晕窗口）**」；小双子在脐带相连时轮换「脐带血弹 / 盘旋掩护（为大双子加格挡）」，一旦大双子阵亡则脐带断裂，小双子立获 **`+3` 力量**并转入「**断脐狂暴冲撞**（`5×3`/`6×3`）」 |

### 7. 专属卡牌与事件房间

| 图标 / 预览 | 名称 | 说明 |
| :---: | :--- | :--- |
| <img src="assets/images/cards/black_candle_card.png" width="44" alt="黑蜡烛" /> | **黑蜡烛** (`BlackCandleCard`) | 诅咒牌，永恒、保留、不可打出；由「黑蜡烛」遗物加入牌组并阻止其他诅咒 |
| <img src="assets/images/cards/dogma_static.png" width="44" alt="雪花噪点" /> | **雪花噪点** (`DogmaStaticCard`) | 状态牌，虚无、消耗；0 费打出失去 `3` 生命，留手回合末受 `6` 点电击 |
| 🩸 | **8 张招牌远古卡** (`Brimstone` / `MomsKnife` 等) | `598×842` 高清卡面与实时呼吸光晕/光环/扫光/火星 Shader；支持三眼/四眼多弹道联动 |
| 😈 / 👼 | **恶魔房 / 天使房 & 顶栏概率 HUD** | Boss 战后选择进房或跳过；恶魔池 **40** 件、天使池 **31** 件，按《以撒：忏悔》`Q0–Q4` 五级品质权重与最大生命比例定价 |
| 🪐 | **星象房** (`IsaacPlanetarium`) | 收录完整 **11** 颗星球遗物（`RelicRarity.Event`），自动过滤已持有并支持 `Circlet` 兜底 |
| 📜 / 🎁 / 🪜 / 💳 | **`Darv` / `Neow` 古代事件 & 特殊商店** | `Darv` 注册 `RKey` / `DeathCertificate`；`Neow` 可选开局项「店长的礼物盒（`KeepersGift`）」；`TheStairway` 开启阶梯天使店、`MemberCard` 开启地下 VIP 商店 |
| 🔴 / 🪙 | **红房间** (`IsaacRedRoom`) & **乞丐商人** (`IsaacBeggarEvent`) | 由 `Cracked Key` 与 `XX - Judgement` 触发，统一由 `SubEventStack` 管理进退与联机同步 |

---

<a id="changelog"></a>
## 更新日志

### v1.1.0（最新）
- **新增 12 套以撒经典套装**：
  - 实装 **嗝屁猫、书虫、炽天使、利维坦、连体婴、苍蝇王·别西卜、蜘蛛宝宝、真菌人、超级乞丐、鲍勃、嗑药狂、是的，妈妈？** 共 **12 套**经典变身（集齐任意 3 件对应部件激活）。
  - 全量套装部件遗物自动附加「套装」悬停副卡片，实时显示局内收集进度（如 `2/3` / `已激活！`）与完整效果；首次变身播放原版音效与黑墨横幅，并支持存档持久化与联机同步。
- **主动遗物充能体系优化与悬停说明**：
  - 底层充能改为按房间类型回复：**普通战 `+1`、精英战 `+2`、Boss 战 `+3`**（精英/Boss 充能时闪烁提示），并将原 `5~6` 充能遗物（`D100`、`D20`、`MamaMega`、`SatanicBible`、`D6`）统一调整为 **`4` 充能**。
  - 修复 `YumHeart` 战后未自动充能的问题，并为所有战后充能主动遗物自动附加游戏内「充能」规则悬停副卡片。
- **Act 2 Boss 塞壬（Siren）原版机制重做**：
  - 血量校准为 `420/460` HP，新增 **环绕护主（`SirenEscortWardPower`）** 与 **黑烟潜伏（`SirenSubmergedPower` 50% 减伤，取代 2 回合无实体罚站）**，不重叠环绕排版 3 只塞壬助手并全面兼容魅惑/安全归还各类玩家跟班。
  - 完整启用原版 `Attack2` **魅惑音符曲**、按存活助手数实时结算的 **群掷跟班血爆**、猩红扩散环 **女妖尖啸**、**潜地破土突进五连挥爪**与死亡颅骨炸弹彩蛋。
- **Act 3 Boss 教条（Dogma）加强与转阶段净化修复**：
  - 修复击碎电视转入二阶段时不清除 Debuff 的问题（现自动净化自身全部负面效果，含负力量与临时降力），天使降临自带 `4` 层高速残影与 `2` 层人工制品。
  - 上调一/二阶段血量（`320/360` → `480/540` HP，多人同步缩放）、加强雪花噪点（自损 `3` / 电击 `6` 并洗入抽牌堆）、全回合戒律轮换、静电硫磺火叠力，以及二阶段旋冲/三连圣羽/带余波伤害的高盾圣光蓄力（`110/130`，多人 `+55`）。
- **新增 3 组 Act 1 原版精英怪**（同步注入 `Overgrowth` 与 `Underdocks` 精英池，配套完整 `.anm2` 动画、原版 `.wav` 音效与 Power 图标）：
  - **萌死戳（Monstro）**：小跳扑击、散射血泪、高空滞空（减伤 50%）及追踪落点重砸到玩家身上。
  - **苍蝇公爵（The Duke of Flies）**：护卫攻击苍蝇召唤、苍蝇护盾与吹散蝇群动态 AI。
  - **双子（Gemini：大双子·挫伤 + 小双子·缝合）**：双轨骨骼动画、实时动态脐带连线、大双子冲锋气喘易伤窗口，以及先杀大双子触发小双子断脐红温暴走 + 受击加速的击杀顺序博弈。

### v1.0.0
- 首个正式版本发布。

---

<a id="build-and-install"></a>
## 构建与安装

- **前置 Mod 依赖**：**无**（已内置基于 Godot 4 原生 `Sprite2D` + `AnimationPlayer` 的 `IsaacAnm2Loader`）。
- **构建环境要求**：`.NET 9 SDK`、Python 3（或 PowerShell）与本地《杀戮尖塔 2》本体目录（读取 `GodotSharp.dll` / `sts2.dll` / `0Harmony.dll` / `Steamworks.NET.dll`）。
- **一键编译并部署到游戏 `mods/BindingOfTheSpire/` 目录**：
  ```powershell
  .\deploy.ps1
  ```
- **独立生成 PCK 包**（直接从 `assets/` 打包）：
  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\build_pck.ps1 -Output bin\Release\BindingOfTheSpire.pck
  ```
- **内置调试控制台命令**：
  - `fight baby_plum_boss` / `fight bumbino_boss`：进入 Act 1 Boss 梅子宝宝 / 大乞丐宝战斗
  - `fight siren_boss` / `fight heretic_boss`：进入 Act 2 Boss 塞壬 / 大异端战斗
  - `fight dogma_boss`：进入 Act 3 双阶段 Boss 教条战斗
  - `fight monstro_elite` / `fight duke_of_flies_elite` / `fight gemini_elite`：进入 Act 1 精英怪萌死戳 / 苍蝇公爵 / 双子战斗
  - `trinket list | give <id> | remove | drop`：查看、发放、移除或生成饰品掉落
  - `consumable list | give <id> | verify`：列出、发放 125 件消耗品或运行完整注册自检
  - `pill ...`：查看本局 13 色药丸映射、识别或发放指定药丸

> [!IMPORTANT]
> 联机游玩时请将部署目录 `mods/BindingOfTheSpire/` 整个文件夹发给队友保持版本一致。存档文件为 `sts2_isaac_current_run.save` 与 `sts2_isaac_metadata.save`。
