<div align="center">

<img src="docs/images/relics/sacred_heart.webp" width="52" height="52" alt="sacred_heart" />&nbsp;
<img src="docs/images/relics/brimstone_relic.webp" width="52" height="52" alt="brimstone_relic" />&nbsp;
<img src="docs/images/relics/moms_knife.webp" width="52" height="52" alt="moms_knife" />&nbsp;
<img src="assets/images/relics/godhead.png" width="52" height="52" alt="godhead" />&nbsp;
<img src="assets/images/relics/c_section.png" width="52" height="52" alt="c_section" />&nbsp;
<img src="assets/images/relics/twisted_pair.png" width="52" height="52" alt="twisted_pair" />&nbsp;
<img src="assets/images/relics/rock_bottom.png" width="52" height="52" alt="rock_bottom" />&nbsp;
<img src="assets/images/relics/dogma_relic.png" width="52" height="52" alt="dogma_relic" />

# 以撒道具全移植进度表（全量遗物图文图鉴）

**《以撒的结合：忏悔》（*The Binding of Isaac: Repentance*）全量遗物与 Collectible ID（`5.100.<ID>`）可视化对照图鉴**

![Version](https://img.shields.io/badge/Version-v2.6.0-e63946?style=flat-square)
[![Total Relics](https://img.shields.io/badge/Total%20Relics-253-f4a261?style=flat-square)](#全量统计与命名差异提示)
[![Devil Pool](https://img.shields.io/badge/Devil%20Pool-40-d62828?style=flat-square)](#全量统计与命名差异提示)
[![Angel Pool](https://img.shields.io/badge/Angel%20Pool-31-2a9d8f?style=flat-square)](#全量统计与命名差异提示)
[![Planetarium](https://img.shields.io/badge/Planetarium-11-7209b7?style=flat-square)](#全量统计与命名差异提示)
[![Active](https://img.shields.io/badge/Active-51-457b9d?style=flat-square)](#全量统计与命名差异提示)
[![Passive](https://img.shields.io/badge/Passive-202-6d597a?style=flat-square)](#全量统计与命名差异提示)

[返回主页](README.md) • [消耗品图鉴 (125)](ISAAC_CONSUMABLES_PROGRESS.md) • [ID 1~199](#经典前期道具id-1--199) • [ID 200~399](#进阶与十二星座体系id-200--399) • [ID 400~599](#虚空星象与忏悔核心id-400--599) • [ID 600~799](#高编号忏悔后期道具id-600--799)

</div>

---

## 全量统计与命名差异提示

| 统计维度 | 数量 | 说明 |
| :--- | :---: | :--- |
| **已移植遗物总数** | **253 件** | 代码位于 [`src/Relics/`](src/Relics)，全部由 [`tools/generate_items_progress.py`](tools/generate_items_progress.py) 自动读取源码与本地化同步生成 |
| **主动 / 被动分布** | 主动 **51** / 被动 **202** | 主动遗物支持右键使用与充能系统（含 `Void` 吸收与 `Sharp Plug`/`9 Volt`/`Car Battery` 联动） |
| **特殊房间池** | 恶魔 **40** / 天使 **31** / 星象 **11** | 独立房间事件池，全面对齐《以撒的结合：忏悔》官方 `Q0–Q4` 品质分级、权重与最大生命比例定价 |
| **特殊攻击卡牌体系** | **硫磺火 / 妈刀 / 剖腹产 / 吐根 / 胎儿博士 / 科技 / 科技X / 圣灵之剑** | 拾取对应遗物向牌组加入专属特殊攻击牌，并预留 [`IsaacWeaponSynergyResolver.cs`](src/Utils/IsaacWeaponSynergyResolver.cs) 武器联动接口 |

> [!NOTE]
> **命名差异 & 同步说明**：
> - `KeepersGift.cs` 实际对应 **ID 515 — Mystery Gift（店长的礼物盒）**，而非 ID 703（Keeper's Box）。
> - `BloodDonationBag.cs` 实际对应 **ID 135 — IV Bag（献血袋）**。
> - 本表全部效果说明由 [`tools/generate_items_progress.py`](tools/generate_items_progress.py) 直接从当前源码与 `assets/localization/zhs/relics.json` 生成，调整任何遗物数值或文案后重新运行即可同步。

---

## 经典前期道具（ID 1 ~ 199）

> 本区间共收录 **93** 件遗物（按 Collectible ID 升序排列）。

| 图标 | ID | 名称（中 / 英） | 稀有度 / 池 | 类型 | 代码 | 尖塔 2 效果说明 |
| :---: | :---: | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/relics/sad_onion.png" width="48" height="48" alt="悲伤洋葱" /> | `1` | **悲伤洋葱**<br/><sub>`The Sad Onion`</sub> | `Common` | 被动 | [`SadOnion.cs`](src/Relics/SadOnion.cs) | 每场战斗第1回合额外抽1张牌。 |
| <img src="assets/images/relics/the_inner_eye.png" width="48" height="48" alt="内眼" /> | `2` | **内眼**<br/><sub>`The Inner Eye`</sub> | `Rare` | 被动 | [`TheInnerEye.cs`](src/Relics/TheInnerEye.cs) | 你的攻击牌每次攻击同时发射3枚攻击单位（命中次数变为3倍），但每次造成的伤害降低50%。 |
| <img src="assets/images/relics/spoon_bender.png" width="48" height="48" alt="弯勺魔术" /> | `3` | **弯勺魔术**<br/><sub>`Spoon Bender`</sub> | `Uncommon` | 被动 | [`SpoonBender.cs`](src/Relics/SpoonBender.cs) | 每回合第一次打出的攻击牌额外造成{DamageBonus}点伤害，并优先攻击生命值最低的敌人。 |
| <img src="assets/images/relics/crickets_head.png" width="48" height="48" alt="柯吉猫的头" /> | `4` | **柯吉猫的头**<br/><sub>`Cricket's Head`</sub> | `Rare` | 被动 | [`CricketsHead.cs`](src/Relics/CricketsHead.cs) | 你的所有攻击伤害变为1.5倍。 |
| <img src="assets/images/relics/number_one.png" width="48" height="48" alt="一号尿" /> | `6` | **一号尿**<br/><sub>`Number One`</sub> | `Common` | 被动 | [`NumberOne.cs`](src/Relics/NumberOne.cs) | 每场战斗开始时，获得1点力量和1点敏捷。 |
| <img src="assets/images/relics/blood_of_the_martyr.png" width="48" height="48" alt="殉道者之血" /> | `7` | **殉道者之血**<br/><sub>`Blood of the Martyr`</sub> | `Uncommon` | 被动 | [`BloodOfTheMartyr.cs`](src/Relics/BloodOfTheMartyr.cs) | 每场战斗开始时，获得2点力量。 |
| <img src="assets/images/relics/one_up.png" width="48" height="48" alt="1UP!" /> | `11` | **1UP!**<br/><sub>`1UP!`</sub> | `Rare` | 被动 | [`OneUp.cs`](src/Relics/OneUp.cs) | 获得一次额外的生命。死亡后，在上一个房间复活并回复全部生命。 |
| <img src="docs/images/relics/magic_mushroom.webp" width="48" height="48" alt="魔法蘑菇" /> | `12` | **魔法蘑菇**<br/><sub>`Magic Mushroom`</sub> | `Rare` | 被动 | [`MagicMushroom.cs`](src/Relics/MagicMushroom.cs) | 拾起时，获得7点最大生命并回复全部生命。 战斗开始时，获得1层力量、敏捷、集中、势不可当、荆棘、无惧疼痛、再生、残影、保留、火焰屏障、狂怒、虚空形态。 |
| <img src="assets/images/relics/raw_liver.png" width="48" height="48" alt="生肝" /> | `16` | **生肝**<br/><sub>`Raw Liver`</sub> | `Uncommon` | 被动 | [`RawLiver.cs`](src/Relics/RawLiver.cs) | 拾起时，获得14点最大生命并回复28点生命。 |
| <img src="assets/images/relics/skeleton_key.png" width="48" height="48" alt="万能钥匙" /> | `17` | **万能钥匙**<br/><sub>`Skeleton Key`</sub> | `Rare` | 被动 | [`SkeletonKey.cs`](src/Relics/SkeletonKey.cs) | 拾起时，获得160金币。 |
| <img src="assets/images/relics/a_dollar.png" width="48" height="48" alt="一美元" /> | `18` | **一美元**<br/><sub>`A Dollar`</sub> | `Rare` | 被动 | [`ADollar.cs`](src/Relics/ADollar.cs) | 拾起时，获得1300金币。 |
| <img src="assets/images/relics/the_compass.png" width="48" height="48" alt="指南针" /> | `21` | **指南针**<br/><sub>`The Compass`</sub> | `Shop` | 被动 | [`TheCompass.cs`](src/Relics/TheCompass.cs) | 拾起时，获得75金币。 |
| <img src="assets/images/relics/lunch.png" width="48" height="48" alt="午餐" /> | `22` | **午餐**<br/><sub>`Lunch`</sub> | `Common` | 被动 | [`Lunch.cs`](src/Relics/Lunch.cs) | 拾起时，获得7点最大生命并回复14点生命。 |
| <img src="assets/images/relics/dinner.png" width="48" height="48" alt="晚餐" /> | `23` | **晚餐**<br/><sub>`Dinner`</sub> | `Common` | 被动 | [`Dinner.cs`](src/Relics/Dinner.cs) | 拾起时，获得7点最大生命并回复14点生命。 |
| <img src="assets/images/relics/dessert.png" width="48" height="48" alt="甜点" /> | `24` | **甜点**<br/><sub>`Dessert`</sub> | `Common` | 被动 | [`Dessert.cs`](src/Relics/Dessert.cs) | 拾起时，获得7点最大生命并回复14点生命。 |
| <img src="assets/images/relics/breakfast.png" width="48" height="48" alt="早餐" /> | `25` | **早餐**<br/><sub>`Breakfast`</sub> | `Common` | 被动 | [`Breakfast.cs`](src/Relics/Breakfast.cs) | 拾起时，获得7点最大生命并回复14点生命。 |
| <img src="assets/images/relics/rotten_meat.png" width="48" height="48" alt="腐肉" /> | `26` | **腐肉**<br/><sub>`Rotten Meat`</sub> | `Common` | 被动 | [`RottenMeat.cs`](src/Relics/RottenMeat.cs) | 拾起时，获得7点最大生命并回复10点生命。 |
| <img src="assets/images/relics/wire_coat_hanger.png" width="48" height="48" alt="铁丝衣架" /> | `32` | **铁丝衣架**<br/><sub>`Wire Coat Hanger`</sub> | `Common` | 被动 | [`WireCoatHanger.cs`](src/Relics/WireCoatHanger.cs) | 每场战斗第1回合额外获得1点能量。 |
| <img src="docs/images/relics/the_bible.webp" width="48" height="48" alt="圣经" /> | `33` | **圣经**<br/><sub>`The Bible`</sub> | `Event`<br/>(天使房·Q1) | 主动<br/>(6充能) | [`TheBible.cs`](src/Relics/TheBible.cs) | 战斗中右键使用。 获得6层飞行。 最大充能：6。 |
| <img src="docs/images/relics/book_of_belial.webp" width="48" height="48" alt="恶魔书" /> | `34` | **恶魔书**<br/><sub>`Book of Belial`</sub> | `Rare`<br/>(恶魔房·Q2) | 主动<br/>(3充能) | [`BookOfBelial.cs`](src/Relics/BookOfBelial.cs) | 战斗中右键使用。 获得5点力量。 最大充能：3。 |
| <img src="docs/images/relics/necronomicon.webp" width="48" height="48" alt="死灵书" /> | `35` | **死灵书**<br/><sub>`Necronomicon`</sub> | `Uncommon`<br/>(恶魔房·Q1) | 主动<br/>(4充能) | [`Necronomicon.cs`](src/Relics/Necronomicon.cs) | 右键使用。 对所有敌人造成40点伤害。 最大充能：4。 |
| <img src="assets/images/relics/tammys_head.png" width="48" height="48" alt="塔米的头" /> | `38` | **塔米的头**<br/><sub>`Tammy's Head`</sub> | `Uncommon` | 主动<br/>(1充能) | [`TammysHead.cs`](src/Relics/TammysHead.cs) | 战斗中右键使用（最大充能：1）。 向四周发射10枚原版泪弹，对所有敌人造成16 + 你力量×2的伤害。 |
| <img src="assets/images/relics/kamikaze.png" width="48" height="48" alt="神风！" /> | `40` | **神风！**<br/><sub>`Kamikaze!`</sub> | `Uncommon` | 主动 | [`Kamikaze.cs`](src/Relics/Kamikaze.cs) | 每场战斗中，可在你的回合右击使用。 失去{HpLoss}点生命，对所有敌人造成20点伤害。 最大充能：0。 |
| <img src="assets/images/relics/bobs_rotten_head.png" width="48" height="48" alt="鲍勃的腐烂头" /> | `42` | **鲍勃的腐烂头**<br/><sub>`Bob's Rotten Head`</sub> | `Common` | 主动<br/>(2充能) | [`BobsRottenHead.cs`](src/Relics/BobsRottenHead.cs) | 主动遗物（最大充能：2）。战斗中右键向目标投掷腐蚀头颅，造成22点伤害并施加8层中毒，对其他存活敌人溅射10点伤害与4层中毒。 |
| <img src="assets/images/relics/teleport.png" width="48" height="48" alt="传送！" /> | `44` | **传送！**<br/><sub>`Teleport!`</sub> | `Uncommon` | 主动<br/>(2充能) | [`Teleport.cs`](src/Relics/Teleport.cs) | 右击使用。 将你传送至当前层的一个随机房间。 最大充能：2。 |
| <img src="docs/images/relics/yum_heart.webp" width="48" height="48" alt="美味的心" /> | `45` | **美味的心**<br/><sub>`Yum Heart`</sub> | `Uncommon` | 主动<br/>(4充能) | [`YumHeart.cs`](src/Relics/YumHeart.cs) | 右键使用。 回复14点生命，其他玩家和随从回复{Heal2}点生命。 最大充能：4。 |
| <img src="docs/images/relics/doctors_remote.webp" width="48" height="48" alt="博士的遥控器" /> | `47` | **博士的遥控器**<br/><sub>`Doctor's Remote`</sub> | `Rare` | 主动<br/>(2充能) | [`DoctorsRemote.cs`](src/Relics/DoctorsRemote.cs) | 战斗中右键使用。 对目标敌人造成40点伤害。 对其余敌人造成{Damage2}点伤害。 最大充能：2。 |
| <img src="assets/images/relics/steven.png" width="48" height="48" alt="史蒂文" /> | `50` | **史蒂文**<br/><sub>`Steven`</sub> | `Common` | 被动 | [`Steven.cs`](src/Relics/Steven.cs) | 每场战斗开始时，获得2点力量。 |
| <img src="assets/images/relics/pentagram.png" width="48" height="48" alt="五芒星" /> | `51` | **五芒星**<br/><sub>`Pentagram`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`Pentagram.cs`](src/Relics/Pentagram.cs) | 每场战斗开始时，获得2点力量。 Boss 战后开启恶魔房或天使房的概率永久提高20%（上限100%）。 |
| <img src="assets/images/relics/dr_fetus.png" width="48" height="48" alt="胎儿博士" /> | `52` | **胎儿博士**<br/><sub>`Dr. Fetus`</sub> | `Rare` | 被动 | [`DrFetus.cs`](src/Relics/DrFetus.cs) | 拾起时，将一张胎儿博士加入你的牌组。 |
| <img src="assets/images/relics/treasure_map.png" width="48" height="48" alt="藏宝图" /> | `54` | **藏宝图**<br/><sub>`Treasure Map`</sub> | `Shop` | 被动 | [`TreasureMap.cs`](src/Relics/TreasureMap.cs) | 拾起时，获得75金币。 |
| <img src="docs/images/relics/book_of_shadows.webp" width="48" height="48" alt="阴影之书" /> | `58` | **阴影之书**<br/><sub>`Book of Shadows`</sub> | `Rare` | 主动<br/>(3充能) | [`BookOfShadows.cs`](src/Relics/BookOfShadows.cs) | 战斗中右键使用。 敌人在2回合内不能对你造成伤害。 最大充能：3。 |
| <img src="assets/images/relics/charm_of_the_vampire.png" width="48" height="48" alt="吸血鬼之魅" /> | `62` | **吸血鬼之魅**<br/><sub>`Charm of the Vampire`</sub> | `Uncommon` | 被动 | [`CharmOfTheVampire.cs`](src/Relics/CharmOfTheVampire.cs) | 每累计击杀13名敌人，回复12点生命。 |
| <img src="docs/images/relics/the_battery.webp" width="48" height="48" alt="蓄电池" /> | `63` | **蓄电池**<br/><sub>`The Battery`</sub> | `Shop` | 被动 | [`TheBattery.cs`](src/Relics/TheBattery.cs) | 充能类遗物的最大充能数翻倍。 |
| <img src="docs/images/relics/steam_sale.webp" width="48" height="48" alt="Steam促销" /> | `64` | **Steam促销**<br/><sub>`Steam Sale`</sub> | `Shop` | 被动 | [`SteamSale.cs`](src/Relics/SteamSale.cs) | 商店售卖的所有物品价格降低50%。 |
| <img src="docs/images/relics/anarchist_cookbook.webp" width="48" height="48" alt="无政府主义者食谱" /> | `65` | **无政府主义者食谱**<br/><sub>`Anarchist Cookbook`</sub> | `Common` | 主动<br/>(3充能) | [`AnarchistCookbook.cs`](src/Relics/AnarchistCookbook.cs) | 战斗中右键使用。 随机给予敌人或玩家炸弹，重复6次。 最大充能：3。 |
| <img src="assets/images/relics/technology.png" width="48" height="48" alt="科技" /> | `68` | **科技**<br/><sub>`Technology`</sub> | `Uncommon` | 被动 | [`Technology.cs`](src/Relics/Technology.cs) | 拾起时，将一张科技加入你的牌组。 |
| <img src="docs/images/relics/chocolate_milk.webp" width="48" height="48" alt="巧克力奶" /> | `69` | **巧克力奶**<br/><sub>`Chocolate Milk`</sub> | `Uncommon` | 被动 | [`ChocolateMilk.cs`](src/Relics/ChocolateMilk.cs) | 如果你在回合中没有打出任何攻击牌，在下个回合开始时将一张带有保留和消耗的疯狂进食加入你的手牌。 |
| <img src="assets/images/relics/growth_hormones.png" width="48" height="48" alt="生长激素" /> | `70` | **生长激素**<br/><sub>`Growth Hormones`</sub> | `Common` | 被动 | [`GrowthHormones.cs`](src/Relics/GrowthHormones.cs) | 每场战斗开始时，获得1点力量和1点敏捷。 |
| <img src="assets/images/relics/rosary.png" width="48" height="48" alt="玫瑰经" /> | `72` | **玫瑰经**<br/><sub>`Rosary`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`Rosary.cs`](src/Relics/Rosary.cs) | 拾起时获得12点魂心。 每场战斗开始时获得6点格挡。 |
| <img src="assets/images/relics/a_quarter.png" width="48" height="48" alt="25美分" /> | `74` | **25美分**<br/><sub>`A Quarter`</sub> | `Common` | 被动 | [`AQuarter.cs`](src/Relics/AQuarter.cs) | 拾起时，获得150金币。 |
| <img src="assets/images/relics/phd.png" width="48" height="48" alt="博士学位" /> | `75` | **博士学位**<br/><sub>`PHD`</sub> | `Shop` | 被动 | [`Phd.cs`](src/Relics/Phd.cs) | 拾起时，回复10点生命并获得1个额外药水/消耗品槽位。 每当你使用负面药丸时，额外回复8点生命。 |
| <img src="docs/images/relics/book_of_revelations.webp" width="48" height="48" alt="启示录" /> | `78` | **启示录**<br/><sub>`Book of Revelations`</sub> | `Uncommon` | 主动<br/>(6充能) | [`BookOfRevelations.cs`](src/Relics/BookOfRevelations.cs) | 右键使用。 获得10点魂心。 如果在战斗中使用，还会获得壁垒。 最大充能：6。 |
| <img src="assets/images/relics/the_mark.png" width="48" height="48" alt="魔印" /> | `79` | **魔印**<br/><sub>`The Mark`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`TheMark.cs`](src/Relics/TheMark.cs) | 拾起时，获得6点魂心。 每场战斗开始时，获得2点力量。 |
| <img src="assets/images/relics/the_pact.png" width="48" height="48" alt="恶魔契约" /> | `80` | **恶魔契约**<br/><sub>`The Pact`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`ThePact.cs`](src/Relics/ThePact.cs) | 拾起时，获得15点魂心。 每场战斗开始时，获得1点力量，并在第1回合额外抽2张牌。 |
| <img src="docs/images/relics/dead_cat.webp" width="48" height="48" alt="九命猫" /> | `81` | **九命猫**<br/><sub>`Dead Cat`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`DeadCat.cs`](src/Relics/DeadCat.cs) | 拾起时，失去75%的最大生命。 当你即将被杀死时，免死并回复全部生命。 最多可以触发9次。 |
| <img src="assets/images/relics/lord_of_the_pit.png" width="48" height="48" alt="深渊之主" /> | `82` | **深渊之主**<br/><sub>`Lord of the Pit`</sub> | `Event`<br/>(恶魔房·Q2) | 被动 | [`LordOfThePit.cs`](src/Relics/LordOfThePit.cs) | 每场战斗开始时，获得2层飞行和2点力量。 |
| <img src="docs/images/relics/deck_of_cards.webp" width="48" height="48" alt="卡牌盒" /> | `85` | **卡牌盒**<br/><sub>`Deck of Cards`</sub> | `Common` | 主动<br/>(6充能) | [`DeckOfCards.cs`](src/Relics/DeckOfCards.cs) | 战斗中右键使用。 将一张随机塔罗牌加入你的手牌。 有10%的概率添加一张逆位塔罗牌。 最大充能：6。 |
| <img src="assets/images/relics/spiders_bite.png" width="48" height="48" alt="蜘蛛咬伤" /> | `89` | **蜘蛛咬伤**<br/><sub>`Spider Bite`</sub> | `Common` | 被动 | [`SpidersBite.cs`](src/Relics/SpidersBite.cs) | 每张攻击牌首次命中目标时，有25%几率（受幸运加成）施加1层虚弱。 |
| <img src="assets/images/relics/small_rock.png" width="48" height="48" alt="小石头" /> | `90` | **小石头**<br/><sub>`The Small Rock`</sub> | `Common` | 被动 | [`SmallRock.cs`](src/Relics/SmallRock.cs) | 你的攻击牌基础伤害提高2点。 |
| <img src="docs/images/relics/the_relic.webp" width="48" height="48" alt="圣髑" /> | `98` | **圣髑**<br/><sub>`The Relic`</sub> | `Uncommon`<br/>(天使房·Q3) | 被动 | [`TheRelic.cs`](src/Relics/TheRelic.cs) | 在战斗结束时，获得5点魂心。 |
| <img src="assets/images/relics/halo.png" width="48" height="48" alt="光环" /> | `101` | **光环**<br/><sub>`The Halo`</sub> | `Uncommon` | 被动 | [`Halo.cs`](src/Relics/Halo.cs) | 拾起时，获得4点最大生命并回复等量生命。 每场战斗开始时，获得1点力量和1点敏捷。 |
| <img src="assets/images/relics/common_cold.png" width="48" height="48" alt="普通感冒" /> | `103` | **普通感冒**<br/><sub>`The Common Cold`</sub> | `Common` | 被动 | [`CommonCold.cs`](src/Relics/CommonCold.cs) | 每张攻击牌首次命中目标时，有25%几率（受幸运加成）施加3层中毒。 |
| <img src="assets/images/relics/parasite.png" width="48" height="48" alt="寄生虫" /> | `104` | **寄生虫**<br/><sub>`The Parasite`</sub> | `Rare` | 被动 | [`Parasite.cs`](src/Relics/Parasite.cs) | 每当你打出一张攻击牌后，释放原版特效对所有存活敌人造成3点无视格挡伤害。 |
| <img src="docs/images/relics/d6.webp" width="48" height="48" alt="六面骰" /> | `105` | **六面骰**<br/><sub>`The D6`</sub> | `Uncommon` | 主动<br/>(6充能) | [`D6.cs`](src/Relics/D6.cs) | 在商店、战后奖励界面、宝箱房中右键此遗物来使用。 重骰所有掉落的遗物。 最大充能：6。 |
| <img src="docs/images/relics/the_wafer.webp" width="48" height="48" alt="圣饼" /> | `108` | **圣饼**<br/><sub>`The Wafer`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`TheWafer.cs`](src/Relics/TheWafer.cs) | 战斗开始时，获得7层难以杀灭。 |
| <img src="docs/images/relics/money_is_power.webp" width="48" height="48" alt="金钱就是力量" /> | `109` | **金钱就是力量**<br/><sub>`Money Is Power`</sub> | `Common` | 被动 | [`MoneyIsPower.cs`](src/Relics/MoneyIsPower.cs) | 每场战斗开始时，获得等同于你金币数除以150层的力量。 |
| <img src="docs/images/relics/the_bean.webp" width="48" height="48" alt="屁豆" /> | `111` | **屁豆**<br/><sub>`The Bean`</sub> | `Common` | 主动<br/>(1充能) | [`TheBean.cs`](src/Relics/TheBean.cs) | 战斗中右键使用。 给予所有敌人5层中毒。 最大充能：1。 |
| <img src="assets/images/relics/guardian_angel.png" width="48" height="48" alt="守护天使" /> | `112` | **守护天使**<br/><sub>`Guardian Angel`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`GuardianAngel.cs`](src/Relics/GuardianAngel.cs) | 每场战斗开始时，获得10点格挡和2层荆棘。 每回合开始时，获得4点格挡。 |
| <img src="docs/images/relics/moms_knife.webp" width="48" height="48" alt="妈妈的刀" /> | `114` | **妈妈的刀**<br/><sub>`Mom's Knife`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`MomsKnife.cs`](src/Relics/MomsKnife.cs) | 拾起时，将一张妈妈的刀加入你的牌组。 |
| <img src="docs/images/relics/nine_volt.webp" width="48" height="48" alt="⑨福特" /> | `116` | **⑨福特**<br/><sub>`9 Volt`</sub> | `Shop` | 主动 | [`NineVolt.cs`](src/Relics/NineVolt.cs) | 充能数在1以上的遗物在使用后会增加1充能。 一充能遗物在每回合开始时增加1充能。 |
| <img src="docs/images/relics/brimstone_relic.webp" width="48" height="48" alt="硫磺火" /> | `118` | **硫磺火**<br/><sub>`Brimstone`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`BrimstoneRelic.cs`](src/Relics/BrimstoneRelic.cs) | 如果你在拥有未花费的1 点能量情况下结束回合，则下个回合开始时将一张硫磺火加入你的手牌，每点未花费的1 点能量增加1点额外伤害。 |
| <img src="assets/images/relics/odd_mushroom_thin.png" width="48" height="48" alt="怪异蘑菇(瘦)" /> | `120` | **怪异蘑菇(瘦)**<br/><sub>`Odd Mushroom (Thin)`</sub> | `Common` | 被动 | [`OddMushroomThin.cs`](src/Relics/OddMushroomThin.cs) | 每场战斗第1回合额外获得1点能量。 |
| <img src="assets/images/relics/odd_mushroom_large.png" width="48" height="48" alt="怪异蘑菇(胖)" /> | `121` | **怪异蘑菇(胖)**<br/><sub>`Odd Mushroom (Large)`</sub> | `Common` | 被动 | [`OddMushroomLarge.cs`](src/Relics/OddMushroomLarge.cs) | 拾起时获得10点最大生命。 每场战斗开始时获得1点力量。 |
| <img src="assets/images/relics/whore_of_babylon.png" width="48" height="48" alt="巴比伦荡妇" /> | `122` | **巴比伦荡妇**<br/><sub>`Whore of Babylon`</sub> | `Event`<br/>(恶魔房·Q2) | 被动 | [`WhoreOfBabylon.cs`](src/Relics/WhoreOfBabylon.cs) | 战斗中当你的生命值不高于最大生命的50%（或仅剩1点生命）时进入狂暴，获得4点力量（生命回升后解除）。 回合开始时若处于狂暴状态，额外获得1 点能量点能量。 |
| <img src="assets/images/relics/razor_blade.png" width="48" height="48" alt="剃刀片" /> | `126` | **剃刀片**<br/><sub>`Razor Blade`</sub> | `Event`<br/>(恶魔房·Q1) | 主动 | [`RazorBlade.cs`](src/Relics/RazorBlade.cs) | 主动遗物（无充能）。战斗中且生命大于4时右键使用：失去4点生命，在本场战斗中获得4点力量。 |
| <img src="assets/images/relics/bucket_of_lard.png" width="48" height="48" alt="一桶猪油" /> | `129` | **一桶猪油**<br/><sub>`Bucket of Lard`</sub> | `Common` | 被动 | [`BucketOfLard.cs`](src/Relics/BucketOfLard.cs) | 拾起时，获得15点最大生命并回复20点生命。 |
| <img src="assets/images/relics/lump_of_coal.png" width="48" height="48" alt="煤炭" /> | `132` | **煤炭**<br/><sub>`A Lump of Coal`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`LumpOfCoal.cs`](src/Relics/LumpOfCoal.cs) | 在你的回合中，本回合每已打出1张牌，你的攻击牌伤害便提高2点（最高+16点，回合结束时重置）。 |
| <img src="docs/images/relics/guppys_paw.webp" width="48" height="48" alt="嗝屁猫的爪子" /> | `133` | **嗝屁猫的爪子**<br/><sub>`Guppy's Paw`</sub> | `Event`<br/>(恶魔房·Q3) | 主动 | [`GuppysPaw.cs`](src/Relics/GuppysPaw.cs) | 右键使用。 失去{HpLoss}点最大生命，获得9点魂心。 |
| <img src="docs/images/relics/blood_donation_bag.webp" width="48" height="48" alt="献血袋" /> | `135` | **献血袋**<br/><sub>`IV Bag`</sub> | `Common` | 主动 | [`BloodDonationBag.cs`](src/Relics/BloodDonationBag.cs) | 右键使用。 失去{HpLoss}点生命，获得随机1-10金币。 *（类名为 `BloodDonationBag`）* |
| <img src="assets/images/relics/stigmata.png" width="48" height="48" alt="圣痕" /> | `138` | **圣痕**<br/><sub>`Stigmata`</sub> | `Common` | 被动 | [`Stigmata.cs`](src/Relics/Stigmata.cs) | 拾起时获得6点最大生命。 每场战斗开始时获得1点力量。 |
| <img src="docs/images/relics/guppys_head.webp" width="48" height="48" alt="嗝屁猫的头" /> | `145` | **嗝屁猫的头**<br/><sub>`Guppy's Head`</sub> | `Event`<br/>(恶魔房·Q2) | 主动<br/>(1充能) | [`GuppysHead.cs`](src/Relics/GuppysHead.cs) | 在战斗中右键使用。 召唤1~3只蓝苍蝇。 最大充能：1。 |
| <img src="assets/images/relics/ipecac.png" width="48" height="48" alt="吐根" /> | `149` | **吐根**<br/><sub>`Ipecac`</sub> | `Rare` | 被动 | [`Ipecac.cs`](src/Relics/Ipecac.cs) | 拾起时，将一张吐根加入你的牌组。 |
| <img src="docs/images/relics/mutant_spider.webp" width="48" height="48" alt="变异蜘蛛" /> | `153` | **变异蜘蛛**<br/><sub>`Mutant Spider`</sub> | `Rare` | 被动 | [`MutantSpider.cs`](src/Relics/MutantSpider.cs) | 你的攻击牌每次攻击同时发射4枚攻击单位（命中次数变为4倍），但攻击伤害变为原来的42%。 |
| <img src="assets/images/relics/chemical_peel.png" width="48" height="48" alt="化学剥皮" /> | `154` | **化学剥皮**<br/><sub>`Chemical Peel`</sub> | `Common` | 被动 | [`ChemicalPeel.cs`](src/Relics/ChemicalPeel.cs) | 你的攻击牌基础伤害提高2点。 |
| <img src="docs/images/relics/habit.webp" width="48" height="48" alt="修女服" /> | `156` | **修女服**<br/><sub>`Habit`</sub> | `Uncommon`<br/>(天使房·Q2) | 主动<br/>(1充能) | [`Habit.cs`](src/Relics/Habit.cs) | 当你受到伤害时，为你的第一个未充满能的遗物增加1充能。 |
| <img src="assets/images/relics/spirit_of_the_night.png" width="48" height="48" alt="夜之灵" /> | `159` | **夜之灵**<br/><sub>`Spirit of the Night`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`SpiritOfTheNight.cs`](src/Relics/SpiritOfTheNight.cs) | 每场战斗开始时，获得2层飞行和1点力量。 |
| <img src="assets/images/relics/celtic_cross.png" width="48" height="48" alt="凯尔特十字" /> | `162` | **凯尔特十字**<br/><sub>`Celtic Cross`</sub> | `Uncommon` | 被动 | [`CelticCross.cs`](src/Relics/CelticCross.cs) | 每场战斗开始时获得8点格挡，每回合开始时获得3点格挡。 |
| <img src="assets/images/relics/d20.png" width="48" height="48" alt="D20" /> | `166` | **D20**<br/><sub>`D20`</sub> | `Shop` | 主动<br/>(6充能) | [`D20.cs`](src/Relics/D20.cs) | 战斗外右键使用（最大充能：6）。 获得20~60随机金币，并尝试获得1颗随机药丸或塔罗牌。 |
| <img src="assets/images/relics/polyphemus.png" width="48" height="48" alt="独眼巨人" /> | `169` | **独眼巨人**<br/><sub>`Polyphemus`</sub> | `Rare` | 被动 | [`Polyphemus.cs`](src/Relics/Polyphemus.cs) | 你的攻击牌造成1.6倍伤害。 每回合少抽1张牌。 |
| <img src="assets/images/relics/sacrificial_dagger.png" width="48" height="48" alt="祭祀匕首" /> | `172` | **祭祀匕首**<br/><sub>`Sacrificial Dagger`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`SacrificialDagger.cs`](src/Relics/SacrificialDagger.cs) | 每场战斗开始时，获得4层荆棘和1点力量。 |
| <img src="assets/images/relics/mitre.png" width="48" height="48" alt="主教冠" /> | `173` | **主教冠**<br/><sub>`Mitre`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`Mitre.cs`](src/Relics/Mitre.cs) | 每场战斗胜利后，获得6点魂心。 |
| <img src="assets/images/relics/dads_key.png" width="48" height="48" alt="爸爸的钥匙" /> | `175` | **爸爸的钥匙**<br/><sub>`Dad's Key`</sub> | `Uncommon` | 主动<br/>(2充能) | [`DadsKey.cs`](src/Relics/DadsKey.cs) | 主动遗物（最大充能：2）。战斗中右键清空所有敌人格挡并抽2张牌；战斗外右键将本层Boss战后恶魔/天使房开启概率拉满至100%。 |
| <img src="docs/images/relics/sacred_heart.webp" width="48" height="48" alt="圣心" /> | `182` | **圣心**<br/><sub>`Sacred Heart`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`SacredHeart.cs`](src/Relics/SacredHeart.cs) | 拾起时，获得7点最大生命并回复全部生命。 战斗开始时，获得1点力量。 你的攻击造成2.3倍伤害。 |
| <img src="assets/images/relics/tooth_picks.png" width="48" height="48" alt="牙签" /> | `183` | **牙签**<br/><sub>`Tooth Picks`</sub> | `Common` | 被动 | [`ToothPicks.cs`](src/Relics/ToothPicks.cs) | 每场战斗开始时，获得1点力量和1点敏捷。 |
| <img src="docs/images/relics/holy_grail.webp" width="48" height="48" alt="圣杯" /> | `184` | **圣杯**<br/><sub>`Holy Grail`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`HolyGrail.cs`](src/Relics/HolyGrail.cs) | 拾起时，获得7点最大生命。 战斗开始时，获得1层飞行。 |
| <img src="assets/images/relics/dead_dove.png" width="48" height="48" alt="死鸽" /> | `185` | **死鸽**<br/><sub>`Dead Dove`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`DeadDove.cs`](src/Relics/DeadDove.cs) | 每场战斗开始时，获得2层飞行和1点力量。 |
| <img src="docs/images/relics/guppys_hairball.webp" width="48" height="48" alt="嗝屁猫的毛球" /> | `187` | **嗝屁猫的毛球**<br/><sub>`Guppy's Hairball`</sub> | `Event`<br/>(恶魔房·Q1) | 被动 | [`GuppysHairball.cs`](src/Relics/GuppysHairball.cs) | 战斗开始时，召唤一个嗝屁猫的毛球。 当嗝屁猫的毛球斩杀敌人时，它在本局游戏对敌人造成的伤害永久增加2。 |
| <img src="assets/images/relics/pyro.png" width="48" height="48" alt="纵火专家" /> | `190` | **纵火专家**<br/><sub>`Pyro`</sub> | `Rare` | 主动<br/>(3充能) | [`Pyro.cs`](src/Relics/Pyro.cs) | 主动遗物（最大充能：3）。战斗中右键投掷重型炸弹，对所有敌人造成16点伤害并施加2层易伤。 联动：胎儿博士卡牌伤害+4。 |
| <img src="assets/images/relics/meat.png" width="48" height="48" alt="肉！" /> | `193` | **肉！**<br/><sub>`MEAT!`</sub> | `Common` | 被动 | [`Meat.cs`](src/Relics/Meat.cs) | 拾起时获得6点最大生命。 每场战斗开始时获得1点力量。 |
| <img src="assets/images/relics/magic_8_ball.png" width="48" height="48" alt="魔力8号球" /> | `194` | **魔力8号球**<br/><sub>`Magic 8 Ball`</sub> | `Common` | 被动 | [`Magic8Ball.cs`](src/Relics/Magic8Ball.cs) | 拾起时，尝试获得1张随机塔罗牌。 每场战斗第1回合额外抽1张牌。 |
| <img src="assets/images/relics/squeezy.png" width="48" height="48" alt="挤压玩具" /> | `196` | **挤压玩具**<br/><sub>`Squeezy`</sub> | `Common` | 被动 | [`Squeezy.cs`](src/Relics/Squeezy.cs) | 拾起时获得8点魂心。 每场战斗开始时获得1点敏捷。 |
| <img src="assets/images/relics/jesus_juice.png" width="48" height="48" alt="耶稣汁" /> | `197` | **耶稣汁**<br/><sub>`Jesus Juice`</sub> | `Common` | 被动 | [`JesusJuice.cs`](src/Relics/JesusJuice.cs) | 每场战斗开始时，获得1点力量。 |

---

## 进阶与十二星座体系（ID 200 ~ 399）

> 本区间共收录 **79** 件遗物（按 Collectible ID 升序排列）。

| 图标 | ID | 名称（中 / 英） | 稀有度 / 池 | 类型 | 代码 | 尖塔 2 效果说明 |
| :---: | :---: | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/relics/midas_touch.png" width="48" height="48" alt="点金术" /> | `202` | **点金术**<br/><sub>`Midas' Touch`</sub> | `Shop` | 被动 | [`MidasTouch.cs`](src/Relics/MidasTouch.cs) | 每场战斗胜利后，额外获得25金币。 |
| <img src="assets/images/relics/humbling_bundle.png" width="48" height="48" alt="谦卑礼包" /> | `203` | **谦卑礼包**<br/><sub>`Humbling Bundle`</sub> | `Shop` | 被动 | [`HumblingBundle.cs`](src/Relics/HumblingBundle.cs) | 每场战斗胜利后，额外获得25金币。 |
| <img src="assets/images/relics/fanny_pack.png" width="48" height="48" alt="腰包" /> | `204` | **腰包**<br/><sub>`Fanny Pack`</sub> | `Shop` | 被动 | [`FannyPack.cs`](src/Relics/FannyPack.cs) | 每场战斗胜利后，额外获得18金币。 |
| <img src="docs/images/relics/sharp_plug.webp" width="48" height="48" alt="锋利插头" /> | `205` | **锋利插头**<br/><sub>`Sharp Plug`</sub> | `Shop` | 主动 | [`SharpPlug.cs`](src/Relics/SharpPlug.cs) | 右键使用。 失去当前生命值50%的生命(向下取整，最低15点)，从所有充能未满的遗物中选择一个充满能。 |
| <img src="docs/images/relics/champion_belt.webp" width="48" height="48" alt="冠军腰带" /> | `208` | **冠军腰带**<br/><sub>`Champion Belt`</sub> | `Shop` | 被动 | [`ChampionBelt.cs`](src/Relics/ChampionBelt.cs) | 拾起时，将进阶数调整为10。 在每回合的开始获得1 点能量。 进入普通敌人房间时有80%的概率将其替换为精英房间。 |
| <img src="docs/images/relics/gnawed_leaf.webp" width="48" height="48" alt="被啃的叶子" /> | `210` | **被啃的叶子**<br/><sub>`Gnawed Leaf`</sub> | `Common` | 被动 | [`GnawedLeaf.cs`](src/Relics/GnawedLeaf.cs) | 连续3回合不出牌后，阻挡所有来自敌人的攻击伤害。 出牌后解除此效果。 |
| <img src="docs/images/relics/guppys_collar.webp" width="48" height="48" alt="嗝屁猫的项圈" /> | `212` | **嗝屁猫的项圈**<br/><sub>`Guppy's Collar`</sub> | `Event`<br/>(恶魔房·Q1) | 被动 | [`GuppysCollar.cs`](src/Relics/GuppysCollar.cs) | 当你即将被杀死时，有60%的概率免死并回复1点生命。 |
| <img src="assets/images/relics/goat_head.png" width="48" height="48" alt="羊头" /> | `215` | **羊头**<br/><sub>`Goat Head`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`GoatHead.cs`](src/Relics/GoatHead.cs) | Boss 战中受伤不会降低开启概率，且 Boss 战后必定开启恶魔房或天使房。 你在恶魔房购买遗物的最大生命消耗降低25%（最低5点）。 每场战斗开始时，给予所有敌人1层易伤。 |
| <img src="assets/images/relics/ceremonial_robes.png" width="48" height="48" alt="祭祀长袍" /> | `216` | **祭祀长袍**<br/><sub>`Ceremonial Robes`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`CeremonialRobes.cs`](src/Relics/CeremonialRobes.cs) | 拾起时，获得15点魂心。 每场战斗开始时，获得2点力量。 |
| <img src="assets/images/relics/placenta.png" width="48" height="48" alt="胎盘" /> | `218` | **胎盘**<br/><sub>`Placenta`</sub> | `Uncommon` | 被动 | [`Placenta.cs`](src/Relics/Placenta.cs) | 拾起时获得5点最大生命。 每场战斗胜利后回复8点生命。 |
| <img src="assets/images/relics/old_bandage.png" width="48" height="48" alt="旧绷带" /> | `219` | **旧绷带**<br/><sub>`Old Bandage`</sub> | `Common` | 被动 | [`OldBandage.cs`](src/Relics/OldBandage.cs) | 拾起时，获得6点最大生命并回复12点生命。 |
| <img src="assets/images/relics/pyromaniac.png" width="48" height="48" alt="纵火狂" /> | `223` | **纵火狂**<br/><sub>`Pyromaniac`</sub> | `Rare` | 被动 | [`Pyromaniac.cs`](src/Relics/Pyromaniac.cs) | 拾起时，获得10点最大生命并回复全部生命。 每当你受到未被格挡的伤害后，回复4点生命。 |
| <img src="assets/images/relics/crickets_body.png" width="48" height="48" alt="柯吉猫的身体" /> | `224` | **柯吉猫的身体**<br/><sub>`Cricket's Body`</sub> | `Rare` | 被动 | [`CricketsBody.cs`](src/Relics/CricketsBody.cs) | 每当你打出一张攻击牌后，释放原版特效对所有存活敌人造成3点无视格挡伤害。 |
| <img src="assets/images/relics/piggy_bank.png" width="48" height="48" alt="存钱罐" /> | `227` | **存钱罐**<br/><sub>`Piggy Bank`</sub> | `Shop` | 被动 | [`PiggyBank.cs`](src/Relics/PiggyBank.cs) | 拾起时，获得80金币。 |
| <img src="assets/images/relics/abaddon.png" width="48" height="48" alt="亚巴顿" /> | `230` | **亚巴顿**<br/><sub>`Abaddon`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`Abaddon.cs`](src/Relics/Abaddon.cs) | 拾起时，你的当前生命降至1点，并获得30点魂心。 每场战斗开始时，获得3点力量。 每名敌人每回合首次受到你未被格挡的攻击伤害时，给予其1层虚弱。 |
| <img src="assets/images/relics/ball_of_tar.png" width="48" height="48" alt="焦油球" /> | `231` | **焦油球**<br/><sub>`Ball of Tar`</sub> | `Common` | 被动 | [`BallOfTar.cs`](src/Relics/BallOfTar.cs) | 每张攻击牌首次命中目标时，有20%几率（受幸运加成）施加1层虚弱。 受到敌人未被格挡的攻击伤害时，使攻击者获得1层虚弱。 |
| <img src="assets/images/relics/stop_watch.png" width="48" height="48" alt="秒表" /> | `232` | **秒表**<br/><sub>`Stop Watch`</sub> | `Shop` | 被动 | [`StopWatch.cs`](src/Relics/StopWatch.cs) | 每场战斗开始时，给予所有敌人3层虚弱。 每回合开始时，给予所有敌人1层虚弱。 |
| <img src="assets/images/relics/deaths_touch.png" width="48" height="48" alt="死神之触" /> | `237` | **死神之触**<br/><sub>`Death's Touch`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`DeathsTouch.cs`](src/Relics/DeathsTouch.cs) | 你的攻击牌基础伤害提高3点。 每当你用单体攻击牌对敌人造成伤害时，镰刀横扫所有其他存活敌人，造成相当于总伤害35%的无视格挡穿透伤害。 |
| <img src="assets/images/relics/contract_from_below.png" width="48" height="48" alt="地狱契约" /> | `241` | **地狱契约**<br/><sub>`Contract From Below`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`ContractFromBelow.cs`](src/Relics/ContractFromBelow.cs) | 每场战斗开始时，失去2点生命。 每场战斗胜利后，额外获得35金币。 |
| <img src="assets/images/relics/infamy.png" width="48" height="48" alt="恶名面具" /> | `242` | **恶名面具**<br/><sub>`Infamy`</sub> | `Uncommon` | 被动 | [`Infamy.cs`](src/Relics/Infamy.cs) | 当你受到可格挡伤害时，有35%的概率将本次伤害减半（最低1点）。 |
| <img src="assets/images/relics/trinity_shield.png" width="48" height="48" alt="三位一体之盾" /> | `243` | **三位一体之盾**<br/><sub>`Trinity Shield`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`TrinityShield.cs`](src/Relics/TrinityShield.cs) | 每场战斗开始时，获得12点格挡。 你从卡牌获得的格挡额外增加3点。 |
| <img src="assets/images/relics/twenty_twenty.png" width="48" height="48" alt="20/20" /> | `245` | **20/20**<br/><sub>`20/20`</sub> | `Rare` | 被动 | [`TwentyTwenty.cs`](src/Relics/TwentyTwenty.cs) | 你的攻击牌每次攻击额外发射1枚攻击单位（单独持有时命中次数变为2倍，且无伤害惩罚）。 |
| <img src="assets/images/relics/blue_map.png" width="48" height="48" alt="蓝地图" /> | `246` | **蓝地图**<br/><sub>`Blue Map`</sub> | `Shop` | 被动 | [`BlueMap.cs`](src/Relics/BlueMap.cs) | 拾起时获得6点魂心和40金币。 |
| <img src="assets/images/relics/theres_options.png" width="48" height="48" alt="多种选择" /> | `249` | **多种选择**<br/><sub>`There's Options`</sub> | `Shop` | 被动 | [`TheresOptions.cs`](src/Relics/TheresOptions.cs) | 击败Boss时，额外掉落1件遗物奖励。 |
| <img src="assets/images/relics/starter_deck.png" width="48" height="48" alt="新手卡组" /> | `251` | **新手卡组**<br/><sub>`Starter Deck`</sub> | `Shop` | 被动 | [`StarterDeck.cs`](src/Relics/StarterDeck.cs) | 拾起时获得1个额外药水/消耗品槽位并尝试获得2张随机塔罗牌。此后随机生成的消耗品偏向塔罗牌与卡牌。 |
| <img src="assets/images/relics/little_baggy.png" width="48" height="48" alt="小药袋" /> | `252` | **小药袋**<br/><sub>`Little Baggy`</sub> | `Shop` | 被动 | [`LittleBaggy.cs`](src/Relics/LittleBaggy.cs) | 拾起时获得1个额外药水/消耗品槽位并尝试获得2颗随机药丸。此后随机生成的消耗品偏向药丸。 |
| <img src="assets/images/relics/blood_clot.png" width="48" height="48" alt="血凝块" /> | `254` | **血凝块**<br/><sub>`Blood Clot`</sub> | `Common` | 被动 | [`BloodClot.cs`](src/Relics/BloodClot.cs) | 你的攻击牌基础伤害提高2点。 |
| <img src="assets/images/relics/screw.png" width="48" height="48" alt="螺丝钉" /> | `255` | **螺丝钉**<br/><sub>`The Screw`</sub> | `Common` | 被动 | [`Screw.cs`](src/Relics/Screw.cs) | 每场战斗开始时，获得2点敏捷。 |
| <img src="assets/images/relics/hot_bombs.png" width="48" height="48" alt="热炸弹" /> | `256` | **热炸弹**<br/><sub>`Hot Bombs`</sub> | `Common` | 被动 | [`HotBombs.cs`](src/Relics/HotBombs.cs) | 每场战斗开始时投掷火焰炸弹，对所有敌人造成6点伤害并施加3层中毒。 联动：胎儿博士卡牌额外施加3层中毒。 |
| <img src="assets/images/relics/fire_mind.png" width="48" height="48" alt="烈焰之心" /> | `257` | **烈焰之心**<br/><sub>`Fire Mind`</sub> | `Uncommon` | 被动 | [`FireMind.cs`](src/Relics/FireMind.cs) | 每张攻击牌首次命中目标时，有20%几率（受幸运加成）引爆火焰对所有敌人造成8点无视格挡伤害，自身失去2点生命（持有纵火狂改为回复）。 |
| <img src="assets/images/relics/dark_matter.png" width="48" height="48" alt="暗物质" /> | `259` | **暗物质**<br/><sub>`Dark Matter`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`DarkMatter.cs`](src/Relics/DarkMatter.cs) | 每场战斗开始时获得1点力量。 每张攻击牌首次命中目标时，有33%几率（受幸运加成）施加1层虚弱并造成3点恐惧伤害。 |
| <img src="assets/images/relics/black_candle.png" width="48" height="48" alt="黑蜡烛" /> | `260` | **黑蜡烛**<br/><sub>`Black Candle`</sub> | `Shop` | 被动 | [`BlackCandle.cs`](src/Relics/BlackCandle.cs) | 拾起时，将一张黑蜡烛加入你的牌组，并移除牌组中除黑蜡烛以外的所有诅咒。 本局游戏中，你不会再获得任何诅咒。 |
| <img src="docs/images/relics/rotten_baby.webp" width="48" height="48" alt="腐烂宝宝" /> | `268` | **腐烂宝宝**<br/><sub>`Rotten Baby`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`RottenBaby.cs`](src/Relics/RottenBaby.cs) | 在敌人的回合开始时，召唤一只苍蝇。 |
| <img src="assets/images/relics/mystery_sack.png" width="48" height="48" alt="神秘麻袋" /> | `271` | **神秘麻袋**<br/><sub>`Mystery Sack`</sub> | `Common` | 被动 | [`MysterySack.cs`](src/Relics/MysterySack.cs) | 每场战斗胜利后，获得4点魂心。 |
| <img src="assets/images/relics/dark_bum.png" width="48" height="48" alt="黑乞丐" /> | `278` | **黑乞丐**<br/><sub>`Dark Bum`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`DarkBum.cs`](src/Relics/DarkBum.cs) | 每场战斗胜利后，获得5点魂心；若生命值不高于最大生命的50%，改为获得10点魂心。 |
| <img src="docs/images/relics/punching_bag.webp" width="48" height="48" alt="受气包" /> | `281` | **受气包**<br/><sub>`Punching Bag`</sub> | `Rare` | 被动 | [`PunchingBag.cs`](src/Relics/PunchingBag.cs) | 战斗开始时，召唤一个受气包。 受气包具有150点生命值，每回合可以替你承受一次敌人的伤害。 受气包的生命值跨战斗保留，当它死亡时，此遗物失效。 |
| <img src="assets/images/relics/d100.png" width="48" height="48" alt="D100" /> | `283` | **D100**<br/><sub>`D100`</sub> | `Rare` | 主动<br/>(6充能) | [`D100.cs`](src/Relics/D100.cs) | 战斗外右键使用（最大充能：6）。 重骰你持有的所有其他遗物（保持同等稀有度），并为重骰后的充能遗物增加1点充能。 |
| <img src="docs/images/relics/d4.webp" width="48" height="48" alt="四面骰" /> | `284` | **四面骰**<br/><sub>`D4`</sub> | `Rare` | 主动<br/>(6充能) | [`D4.cs`](src/Relics/D4.cs) | 战斗外右键使用。 重骰自身所有除四面骰以外的遗物为同稀有度的随机遗物。 最大充能：6。 |
| <img src="docs/images/relics/blank_card.webp" width="48" height="48" alt="白卡" /> | `286` | **白卡**<br/><sub>`Blank Card`</sub> | `Rare` | 主动<br/>(4充能) | [`BlankCard.cs`](src/Relics/BlankCard.cs) | 战斗中右键使用。 从手牌中选择一张牌，将它的一张带有消耗和虚无的复制加入手牌，其在本回合免费打出。 最大充能：4。 |
| <img src="assets/images/relics/satanic_bible.png" width="48" height="48" alt="撒旦圣经" /> | `292` | **撒旦圣经**<br/><sub>`Satanic Bible`</sub> | `Event`<br/>(恶魔房·Q3) | 主动<br/>(6充能) | [`SatanicBible.cs`](src/Relics/SatanicBible.cs) | 主动遗物，右键点击消耗6点充能：获得8点魂心；若在战斗中使用，同时对所有敌人造成10点伤害。 |
| <img src="docs/images/relics/magic_fingers.webp" width="48" height="48" alt="魔法手指" /> | `295` | **魔法手指**<br/><sub>`Magic Fingers`</sub> | `Shop` | 主动 | [`MagicFingers.cs`](src/Relics/MagicFingers.cs) | 每回合可以右键此遗物使用一次。 失去10金币。 对所有敌人造成10点伤害。 |
| <img src="docs/images/relics/unicorn_stump.webp" width="48" height="48" alt="断角" /> | `298` | **断角**<br/><sub>`Unicorn Stump`</sub> | `Uncommon` | 被动 | [`UnicornStump.cs`](src/Relics/UnicornStump.cs) | 如果你在回合内没有打出任何牌，则阻挡你在本回合受到的所有可格挡伤害。 每场战斗限一次。 |
| <img src="assets/images/relics/taurus.png" width="48" height="48" alt="金牛座" /> | `299` | **金牛座**<br/><sub>`Taurus`</sub> | `Uncommon` | 被动 | [`Taurus.cs`](src/Relics/Taurus.cs) | 每经过3个你的回合，获得1层无实体并对所有敌人造成24点伤害。 |
| <img src="assets/images/relics/aries.png" width="48" height="48" alt="白羊座" /> | `300` | **白羊座**<br/><sub>`Aries`</sub> | `Common` | 被动 | [`Aries.cs`](src/Relics/Aries.cs) | 每场战斗开始时，获得2点敏捷。 每当你拥有或触发格挡抵御敌人攻击时，对攻击者反击造成8点伤害。 |
| <img src="assets/images/relics/cancer.png" width="48" height="48" alt="巨蟹座" /> | `301` | **巨蟹座**<br/><sub>`Cancer`</sub> | `Rare` | 被动 | [`Cancer.cs`](src/Relics/Cancer.cs) | 拾起时，获得3点魂心。 每场战斗首次受到生命伤害后，本场战斗后续你受到的所有伤害减半（最低为1点）。 |
| <img src="assets/images/relics/leo.png" width="48" height="48" alt="狮子座" /> | `302` | **狮子座**<br/><sub>`Leo`</sub> | `Uncommon` | 被动 | [`Leo.cs`](src/Relics/Leo.cs) | 你的攻击对拥有格挡的敌人造成1.5倍伤害。 每当你击碎敌人的格挡时，额外对其造成12点无视格挡的伤害。 |
| <img src="assets/images/relics/virgo.png" width="48" height="48" alt="处女座" /> | `303` | **处女座**<br/><sub>`Virgo`</sub> | `Rare` | 被动 | [`Virgo.cs`](src/Relics/Virgo.cs) | 每场战斗最多触发2次：当你受到未格挡的敌人伤害时，有33%的概率获得1层无实体。 |
| <img src="assets/images/relics/libra.png" width="48" height="48" alt="天秤座" /> | `304` | **天秤座**<br/><sub>`Libra`</sub> | `Rare` | 被动 | [`Libra.cs`](src/Relics/Libra.cs) | 拾起时，获得60金币与3点魂心。 回合结束时，你每剩余1点未消耗的能量，下回合开始获得1点力量、1点敏捷并多抽1张牌。 |
| <img src="assets/images/relics/scorpio.png" width="48" height="48" alt="天蝎座" /> | `305` | **天蝎座**<br/><sub>`Scorpio`</sub> | `Rare` | 被动 | [`Scorpio.cs`](src/Relics/Scorpio.cs) | 每当你的攻击对敌人造成伤害时，额外对其施加2层中毒。 |
| <img src="assets/images/relics/sagittarius.png" width="48" height="48" alt="射手座" /> | `306` | **射手座**<br/><sub>`Sagittarius`</sub> | `Rare` | 被动 | [`Sagittarius.cs`](src/Relics/Sagittarius.cs) | 每当你的攻击对敌人造成伤害时，若场上存在其他敌人，额外对随机另一名敌人造成相当于总伤害50%的无视格挡穿透伤害。 |
| <img src="assets/images/relics/capricorn.png" width="48" height="48" alt="摩羯座" /> | `307` | **摩羯座**<br/><sub>`Capricorn`</sub> | `Rare` | 被动 | [`Capricorn.cs`](src/Relics/Capricorn.cs) | 拾起时，获得5点最大生命。 每场战斗开始时，获得1点力量、1点敏捷，且第1回合额外获得1 点能量点能量。 |
| <img src="assets/images/relics/aquarius.png" width="48" height="48" alt="水瓶座" /> | `308` | **水瓶座**<br/><sub>`Aquarius`</sub> | `Uncommon` | 被动 | [`Aquarius.cs`](src/Relics/Aquarius.cs) | 你的回合结束时，本回合你每打出1张牌，就对所有敌人造成2点伤害。 |
| <img src="assets/images/relics/pisces.png" width="48" height="48" alt="双鱼座" /> | `309` | **双鱼座**<br/><sub>`Pisces`</sub> | `Uncommon` | 被动 | [`Pisces.cs`](src/Relics/Pisces.cs) | 每当你在一场战斗中累计打出3张攻击牌，抽1张牌并对随机一名敌人施加1层虚弱。 |
| <img src="assets/images/relics/maggy_bow.png" width="48" height="48" alt="抹大拉的蝴蝶结" /> | `312` | **抹大拉的蝴蝶结**<br/><sub>`Maggy's Bow`</sub> | `Common` | 被动 | [`MaggyBow.cs`](src/Relics/MaggyBow.cs) | 拾起时获得4点最大生命。 每场战斗胜利后回复7点生命。 |
| <img src="assets/images/relics/holy_mantle.png" width="48" height="48" alt="圣斗篷" /> | `313` | **圣斗篷**<br/><sub>`Holy Mantle`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`HolyMantle.cs`](src/Relics/HolyMantle.cs) | 每场战斗开始时获得1层圣盾，抵消你受到的第一次可格挡生命伤害。 |
| <img src="assets/images/relics/gemini.png" width="48" height="48" alt="双子座" /> | `318` | **双子座**<br/><sub>`Gemini`</sub> | `Common` | 被动 | [`Gemini.cs`](src/Relics/Gemini.cs) | 你的回合结束时，对生命值最低的敌人造成10点伤害；若其生命值低于50%，额外再造成一次。 |
| <img src="assets/images/relics/breath_of_life.png" width="48" height="48" alt="生命之息" /> | `326` | **生命之息**<br/><sub>`Breath of Life`</sub> | `Event`<br/>(天使房·Q1) | 主动<br/>(2充能) | [`BreathOfLife.cs`](src/Relics/BreathOfLife.cs) | 主动遗物（最大充能：2）。战斗中右键激活：本回合免疫非无视格挡伤害，并对随机一名存活敌人造成18点无视格挡圣光伤害。 |
| <img src="assets/images/relics/godhead.png" width="48" height="48" alt="神性" /> | `331` | **神性**<br/><sub>`Godhead`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`Godhead.cs`](src/Relics/Godhead.cs) | 每当你打出的攻击牌对敌人造成伤害时，展开原版神性光环，对所有存活敌人造成相当于本次伤害30%（最低3点）的无视格挡穿透伤害。 |
| <img src="assets/images/relics/torn_photo.png" width="48" height="48" alt="撕碎的照片" /> | `341` | **撕碎的照片**<br/><sub>`Torn Photo`</sub> | `Common` | 被动 | [`TornPhoto.cs`](src/Relics/TornPhoto.cs) | 每场战斗第1回合额外抽1张牌。 |
| <img src="assets/images/relics/blue_cap.png" width="48" height="48" alt="蓝菇" /> | `342` | **蓝菇**<br/><sub>`Blue Cap`</sub> | `Uncommon` | 被动 | [`BlueCap.cs`](src/Relics/BlueCap.cs) | 拾起时获得7点最大生命。 每场战斗开始时获得1点敏捷。 |
| <img src="assets/images/relics/latch_key.png" width="48" height="48" alt="门钥匙" /> | `343` | **门钥匙**<br/><sub>`Latch Key`</sub> | `Common` | 被动 | [`LatchKey.cs`](src/Relics/LatchKey.cs) | 拾起时获得5点魂心和25金币。 |
| <img src="assets/images/relics/match_book.png" width="48" height="48" alt="火柴盒" /> | `344` | **火柴盒**<br/><sub>`Match Book`</sub> | `Common` | 被动 | [`MatchBook.cs`](src/Relics/MatchBook.cs) | 拾起时获得6点魂心与1个随机以撒消耗品（若栏位已满改为获得30金币）。 每场战斗第1回合额外获得1 点能量。 |
| <img src="assets/images/relics/synthoil.png" width="48" height="48" alt="合成油" /> | `345` | **合成油**<br/><sub>`Synthoil`</sub> | `Common` | 被动 | [`Synthoil.cs`](src/Relics/Synthoil.cs) | 每场战斗开始时，获得2点力量。 |
| <img src="assets/images/relics/snack.png" width="48" height="48" alt="零食" /> | `346` | **零食**<br/><sub>`A Snack`</sub> | `Common` | 被动 | [`Snack.cs`](src/Relics/Snack.cs) | 拾起时，获得7点最大生命并回复12点生命。 |
| <img src="docs/images/relics/diplopia.webp" width="48" height="48" alt="复视" /> | `347` | **复视**<br/><sub>`Diplopia`</sub> | `Shop` | 主动 | [`Diplopia.cs`](src/Relics/Diplopia.cs) | 一次性遗物，右键使用。 从你的除此之外的遗物中选择一件，获得它的复制。 |
| <img src="assets/images/relics/wooden_nickel.png" width="48" height="48" alt="木头镍币" /> | `349` | **木头镍币**<br/><sub>`Wooden Nickel`</sub> | `Shop` | 主动<br/>(1充能) | [`WoodenNickel.cs`](src/Relics/WoodenNickel.cs) | 主动遗物（最大充能：1）。右键抛掷木币：50%概率获得25金币（持有谦卑礼包时翻倍为50金币）。 |
| <img src="assets/images/relics/toxic_shock.png" width="48" height="48" alt="中毒性休克" /> | `350` | **中毒性休克**<br/><sub>`Toxic Shock`</sub> | `Uncommon` | 被动 | [`ToxicShock.cs`](src/Relics/ToxicShock.cs) | 每场战斗开始时，给予所有敌人7层中毒。 |
| <img src="assets/images/relics/car_battery.png" width="48" height="48" alt="汽车电池" /> | `356` | **汽车电池**<br/><sub>`Car Battery`</sub> | `Shop` | 被动 | [`CarBattery.cs`](src/Relics/CarBattery.cs) | 当你使用充能类主动遗物时，其效果额外免费触发一次。 |
| <img src="assets/images/relics/incubus.png" width="48" height="48" alt="梦魇宝宝" /> | `360` | **梦魇宝宝**<br/><sub>`Incubus`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`Incubus.cs`](src/Relics/Incubus.cs) | 每当你打出一张攻击牌后，追击1次，每次造成6点伤害。 |
| <img src="assets/images/relics/sworn_protector.png" width="48" height="48" alt="誓约守护者" /> | `363` | **誓约守护者**<br/><sub>`Sworn Protector`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`SwornProtector.cs`](src/Relics/SwornProtector.cs) | 每场战斗开始时获得8点格挡，每回合开始时获得5点格挡。 |
| <img src="assets/images/relics/mr_dolly.png" width="48" height="48" alt="多利先生" /> | `370` | **多利先生**<br/><sub>`Mr. Dolly`</sub> | `Common` | 被动 | [`MrDolly.cs`](src/Relics/MrDolly.cs) | 拾起时，获得5点最大生命并回复10点生命。 |
| <img src="docs/images/relics/dead_eye.webp" width="48" height="48" alt="死眼" /> | `373` | **死眼**<br/><sub>`Dead Eye`</sub> | `Rare` | 被动 | [`DeadEye.cs`](src/Relics/DeadEye.cs) | 每当你对同一个敌人打出单体攻击牌时，获得1点力量。 打出非单体攻击牌或攻击其他敌人时，失去从这件遗物中获得的所有力量。 |
| <img src="docs/images/relics/edens_blessing.webp" width="48" height="48" alt="伊甸的祝福" /> | `381` | **伊甸的祝福**<br/><sub>`Eden's Blessing`</sub> | `Common` | 被动 | [`EdensBlessing.cs`](src/Relics/EdensBlessing.cs) | 每场战斗开始时，随机获得1点力量、敏捷或集中。 下局游戏开始时，获得一个随机稀有遗物。 |
| <img src="assets/images/relics/censer.png" width="48" height="48" alt="香炉" /> | `387` | **香炉**<br/><sub>`Censer`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`Censer.cs`](src/Relics/Censer.cs) | 每场战斗开始时，给予所有敌人2层虚弱。 每回合开始时，给予随机一名敌人1层虚弱。 |
| <img src="assets/images/relics/seraphim.png" width="48" height="48" alt="炽天使" /> | `390` | **炽天使**<br/><sub>`Seraphim`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`Seraphim.cs`](src/Relics/Seraphim.cs) | 拾起时，获得8点魂心。 每场战斗开始时，获得1层飞行。 |
| <img src="assets/images/relics/zodiac.png" width="48" height="48" alt="黄道十二宫" /> | `392` | **黄道十二宫**<br/><sub>`Zodiac`</sub> | `Rare` | 被动 | [`Zodiac.cs`](src/Relics/Zodiac.cs) | 每场战斗开始时，随机激活1个十二星座遗物的战斗效果（优先选择你尚未持有的星座）。鼠标悬停可查看本场激活的星座。 |
| <img src="assets/images/relics/serpents_kiss.png" width="48" height="48" alt="蛇之吻" /> | `393` | **蛇之吻**<br/><sub>`Serpent's Kiss`</sub> | `Rare` | 被动 | [`SerpentsKiss.cs`](src/Relics/SerpentsKiss.cs) | 每张攻击牌首次命中目标时，有33%几率（受幸运加成）施加2层中毒。 携带中毒的敌人死亡时，有25%几率获得2点魂心。 |
| <img src="assets/images/relics/tech_x.png" width="48" height="48" alt="科技 X" /> | `395` | **科技 X**<br/><sub>`Tech X`</sub> | `Rare` | 被动 | [`TechX.cs`](src/Relics/TechX.cs) | 拾起时，将一张科技 X加入你的牌组。 |
| <img src="assets/images/relics/maw_of_the_void.png" width="48" height="48" alt="虚空之喉" /> | `399` | **虚空之喉**<br/><sub>`Maw of the Void`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`MawOfTheVoid.cs`](src/Relics/MawOfTheVoid.cs) | 你的回合结束时，如果本回合打出了至少3张攻击牌，爆发原版暗黑激光环，对所有敌人造成12点无视格挡伤害并回复3点生命。 |

---

## 虚空、星象与忏悔核心（ID 400 ~ 599）

> 本区间共收录 **54** 件遗物（按 Collectible ID 升序排列）。

| 图标 | ID | 名称（中 / 英） | 稀有度 / 池 | 类型 | 代码 | 尖塔 2 效果说明 |
| :---: | :---: | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/relics/spear_of_destiny.png" width="48" height="48" alt="命运之矛" /> | `400` | **命运之矛**<br/><sub>`Spear of Destiny`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`SpearOfDestiny.cs`](src/Relics/SpearOfDestiny.cs) | 你的攻击牌基础伤害提高3点。 |
| <img src="docs/images/relics/chaos.webp" width="48" height="48" alt="混沌" /> | `402` | **混沌**<br/><sub>`Chaos`</sub> | `Shop` | 被动 | [`Chaos.cs`](src/Relics/Chaos.cs) | 拾起时，打乱所有遗物池(不打乱稀有度)。 |
| <img src="assets/images/relics/more_options.png" width="48" height="48" alt="更多选项" /> | `414` | **更多选项**<br/><sub>`More Options`</sub> | `Shop` | 被动 | [`MoreOptions.cs`](src/Relics/MoreOptions.cs) | 进入宝箱房或击败精英敌人时，额外掉落1件遗物奖励。 |
| <img src="docs/images/relics/crown_of_light_activated.webp" width="48" height="48" alt="光之冠" /> | `415` | **光之冠**<br/><sub>`Crown of Light`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`CrownOfLight.cs`](src/Relics/CrownOfLight.cs) | 拾起时，获得20点魂心。 当你生命值为满且在本场战斗没有受到过未被格挡的伤害时，在每回合的开始获得双倍伤害。 |
| <img src="assets/images/relics/deep_pockets.png" width="48" height="48" alt="深口袋" /> | `416` | **深口袋**<br/><sub>`Deep Pockets`</sub> | `Shop` | 被动 | [`DeepPockets.cs`](src/Relics/DeepPockets.cs) | 拾起时，获得120金币。 |
| <img src="assets/images/relics/succubus.png" width="48" height="48" alt="魅魔宝宝" /> | `417` | **魅魔宝宝**<br/><sub>`Succubus`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`Succubus.cs`](src/Relics/Succubus.cs) | 每场战斗开始时，获得2点力量并给予所有敌人1层虚弱。 |
| <img src="assets/images/relics/circle_of_protection.png" width="48" height="48" alt="保护法阵" /> | `423` | **保护法阵**<br/><sub>`Circle of Protection`</sub> | `Event`<br/>(天使房·Q2) | 被动 | [`CircleOfProtection.cs`](src/Relics/CircleOfProtection.cs) | 每场战斗开始时，获得8点格挡和3层荆棘。 |
| <img src="assets/images/relics/sack_head.png" width="48" height="48" alt="麻袋头" /> | `424` | **麻袋头**<br/><sub>`Sack Head`</sub> | `Uncommon` | 被动 | [`SackHead.cs`](src/Relics/SackHead.cs) | 每当你进入宝箱房或击败精英敌人时，随机获得1颗药丸或塔罗牌。 |
| <img src="assets/images/relics/p_js.png" width="48" height="48" alt="睡衣" /> | `428` | **睡衣**<br/><sub>`PJs`</sub> | `Uncommon` | 被动 | [`PJs.cs`](src/Relics/PJs.cs) | 拾起时获得15点魂心。 每场战斗开始时获得6点格挡。 |
| <img src="assets/images/relics/head_of_the_keeper.png" width="48" height="48" alt="店长的头" /> | `429` | **店长的头**<br/><sub>`Head of the Keeper`</sub> | `Shop` | 被动 | [`HeadOfTheKeeper.cs`](src/Relics/HeadOfTheKeeper.cs) | 每场战斗胜利后，额外获得22金币。 |
| <img src="assets/images/relics/glitter_bombs.png" width="48" height="48" alt="闪光炸弹" /> | `432` | **闪光炸弹**<br/><sub>`Glitter Bombs`</sub> | `Uncommon` | 被动 | [`GlitterBombs.cs`](src/Relics/GlitterBombs.cs) | 每场战斗胜利后，额外获得20金币。 |
| <img src="assets/images/relics/binky.png" width="48" height="48" alt="安抚奶嘴" /> | `438` | **安抚奶嘴**<br/><sub>`Binky`</sub> | `Common` | 被动 | [`Binky.cs`](src/Relics/Binky.cs) | 拾起时获得6点魂心。 每场战斗开始时获得8点格挡。 |
| <img src="assets/images/relics/metal_plate.png" width="48" height="48" alt="金属板" /> | `449` | **金属板**<br/><sub>`Metal Plate`</sub> | `Uncommon` | 被动 | [`MetalPlate.cs`](src/Relics/MetalPlate.cs) | 每场战斗开始时，获得14点格挡。 |
| <img src="assets/images/relics/compound_fracture.png" width="48" height="48" alt="复合骨折" /> | `453` | **复合骨折**<br/><sub>`Compound Fracture`</sub> | `Uncommon` | 被动 | [`CompoundFracture.cs`](src/Relics/CompoundFracture.cs) | 每当你打出一张攻击牌后，释放原版特效对所有存活敌人造成3点无视格挡伤害。 |
| <img src="assets/images/relics/sinus_infection.png" width="48" height="48" alt="鼻窦炎" /> | `459` | **鼻窦炎**<br/><sub>`Sinus Infection`</sub> | `Uncommon` | 被动 | [`SinusInfection.cs`](src/Relics/SinusInfection.cs) | 每张攻击牌首次命中目标时，固定有20%几率（不受幸运影响）黏附鼻涕弹，持续3回合每回合末造成{Damage}点伤害。 |
| <img src="assets/images/relics/parasitoid.png" width="48" height="48" alt="拟寄生物" /> | `461` | **拟寄生物**<br/><sub>`Parasitoid`</sub> | `Rare` | 被动 | [`Parasitoid.cs`](src/Relics/Parasitoid.cs) | 每张攻击牌首次命中目标时，有20%几率（受幸运加成）孵化1只蓝苍蝇并施加1层虚弱。 |
| <img src="docs/images/relics/contagion.webp" width="48" height="48" alt="传染病" /> | `466` | **传染病**<br/><sub>`Contagion`</sub> | `Uncommon` | 被动 | [`Contagion.cs`](src/Relics/Contagion.cs) | 每场战斗第一次打出攻击牌时额外给予受到攻击伤害的敌人5层中毒。 每当带有中毒的敌人死亡时，给予所有敌人12层中毒。 |
| <img src="assets/images/relics/void_relic.png" width="48" height="48" alt="虚空" /> | `477` | **虚空**<br/><sub>`Void`</sub> | `Uncommon`<br/>(恶魔房·Q3) | 主动<br/>(4充能) | [`VoidRelic.cs`](src/Relics/VoidRelic.cs) | 右键使用（最大充能：4）。 战斗外：免费吞噬奖励界面/单人宝箱房的全部遗物；在商店（扣金币）或恶魔房（扣最大生命）可弹窗自选1件遗物吞噬。每吞噬一件被动遗物，随机获得2项永久强化（力量+1 / 敏捷+1 / 最大生命+5 / 魂心+3 / 开局格挡+4）；每吞噬一件主动遗物，永久吸收其效果。 战斗内：同步发动所有已吸收的战斗/通用主动效果（一次性主动仅触发一次）。 当前累计：力量+0 敏捷+0 最大生命+0 魂心+0 开局格挡+0｜已吸收主动：0 |
| <img src="docs/images/relics/crooked_penny.webp" width="48" height="48" alt="被掰弯的硬币" /> | `485` | **被掰弯的硬币**<br/><sub>`Crooked Penny`</sub> | `Common` | 主动<br/>(4充能) | [`CrookedPenny.cs`](src/Relics/CrookedPenny.cs) | 战斗外右键使用。 50%的概率翻倍掉落的奖励或立刻获得商店/恶魔房中所有商品的复制， 50%的概率清空所有奖励/商品并获得1金币。 最大充能：4。 |
| <img src="assets/images/relics/jacobs_ladder.png" width="48" height="48" alt="雅各布天梯" /> | `494` | **雅各布天梯**<br/><sub>`Jacob's Ladder`</sub> | `Rare` | 被动 | [`JacobsLadder.cs`](src/Relics/JacobsLadder.cs) | 每当你打出的攻击牌对敌人造成伤害后，闪电连锁所有其他存活敌人，造成3点无视格挡穿透伤害。 |
| <img src="docs/images/relics/camo_undies.webp" width="48" height="48" alt="迷彩内裤" /> | `497` | **迷彩内裤**<br/><sub>`Camo Undies`</sub> | `Rare` | 被动 | [`CamoUndies.cs`](src/Relics/CamoUndies.cs) | 每场战斗开始时，获得2层无实体。 战斗中首次在有无实体的情况下打出攻击牌时，移除无实体并获得8层活力。 |
| <img src="assets/images/relics/eucharist.png" width="48" height="48" alt="圣体" /> | `499` | **圣体**<br/><sub>`Eucharist`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`Eucharist.cs`](src/Relics/Eucharist.cs) | Boss 战后必定开启天使房（无视恶魔交易锁定）。 每场战斗开始时，获得1点力量和5点格挡。 |
| <img src="assets/images/relics/greeds_gullet.png" width="48" height="48" alt="贪婪之喉" /> | `501` | **贪婪之喉**<br/><sub>`Greed's Gullet`</sub> | `Shop` | 被动 | [`GreedsGullet.cs`](src/Relics/GreedsGullet.cs) | 拾起时获得8点最大生命和60金币。 |
| <img src="docs/images/relics/poke_go.webp" width="48" height="48" alt="精灵宝可Go" /> | `505` | **精灵宝可Go**<br/><sub>`Poke Go`</sub> | `Uncommon` | 主动 | [`PokeGo.cs`](src/Relics/PokeGo.cs) | 战斗中右键使用。 如果目标敌人的生命值为1，立即消灭目标，在后续战斗中，它将为你而战并替你承受伤害。 可收服多个敌人。 |
| <img src="docs/images/relics/keepers_gift.webp" width="48" height="48" alt="店长的礼物盒" /> | `515` | **店长的礼物盒**<br/><sub>`Mystery Gift`</sub> | `Event` | 主动 | [`KeepersGift.cs`](src/Relics/KeepersGift.cs) | 一次性遗物，右键使用。 从三件随机遗物中选择一件获得。 *（类名为 `KeepersGift`（非 ID 703））* |
| <img src="assets/images/relics/fast_bombs.png" width="48" height="48" alt="快速炸弹" /> | `517` | **快速炸弹**<br/><sub>`Fast Bombs`</sub> | `Common` | 被动 | [`FastBombs.cs`](src/Relics/FastBombs.cs) | 每场战斗第1回合额外抽1张牌。 每场战斗打出的第一张攻击牌额外引爆快炸弹，对目标造成6点伤害。 |
| <img src="assets/images/relics/technology_zero.png" width="48" height="48" alt="科技零" /> | `524` | **科技零**<br/><sub>`Technology Zero`</sub> | `Uncommon` | 被动 | [`TechnologyZero.cs`](src/Relics/TechnologyZero.cs) | 每当你打出一张攻击牌后，向随机另一名敌人释放原版激光电弧，造成5点无视格挡穿透伤害。 |
| <img src="assets/images/relics/haemolacria.png" width="48" height="48" alt="血泪症" /> | `531` | **血泪症**<br/><sub>`Haemolacria`</sub> | `Rare` | 被动 | [`Haemolacria.cs`](src/Relics/Haemolacria.cs) | 每当你打出一张攻击牌后，爆散原版泪弹飞向随机敌人，重复3次，每次造成3点伤害。 |
| <img src="assets/images/relics/lachryphagy.png" width="48" height="48" alt="食泪虫" /> | `532` | **食泪虫**<br/><sub>`Lachryphagy`</sub> | `Rare` | 被动 | [`Lachryphagy.cs`](src/Relics/Lachryphagy.cs) | 每当你打出一张攻击牌后，追击2次，每次造成3点伤害。 |
| <img src="assets/images/relics/trisagion.png" width="48" height="48" alt="三圣颂" /> | `533` | **三圣颂**<br/><sub>`Trisagion`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`Trisagion.cs`](src/Relics/Trisagion.cs) | 每当你打出一张攻击牌后，天国光束贯穿全场，对所有存活敌人造成5点无视格挡穿透伤害。 |
| <img src="assets/images/relics/blanket.png" width="48" height="48" alt="毛毯" /> | `535` | **毛毯**<br/><sub>`Blanket`</sub> | `Uncommon` | 被动 | [`Blanket.cs`](src/Relics/Blanket.cs) | 每场战斗开始时，获得16点格挡。 |
| <img src="docs/images/relics/mucormycosis.webp" width="48" height="48" alt="毛霉菌病" /> | `553` | **毛霉菌病**<br/><sub>`Mucormycosis`</sub> | `Common` | 被动 | [`Mucormycosis.cs`](src/Relics/Mucormycosis.cs) | 你每次造成攻击伤害时，有25%的概率给予目标真菌孢子。 |
| <img src="docs/images/relics/golden_razor.webp" width="48" height="48" alt="金剃刀片" /> | `555` | **金剃刀片**<br/><sub>`Golden Razor`</sub> | `Common` | 主动 | [`GoldenRazor.cs`](src/Relics/GoldenRazor.cs) | 拾起时，获得30金币。 在战斗中右键此遗物来使用。 失去15金币，获得1点力量。 |
| <img src="docs/images/relics/sulfur.webp" width="48" height="48" alt="硫磺" /> | `556` | **硫磺**<br/><sub>`Sulfur`</sub> | `Event`<br/>(恶魔房·Q2) | 主动<br/>(3充能) | [`Sulfur.cs`](src/Relics/Sulfur.cs) | 战斗中右键使用。 将一张硫磺火加入你的手牌。 最大充能：3。 |
| <img src="assets/images/relics/rock_bottom.png" width="48" height="48" alt="谷底石" /> | `562` | **谷底石**<br/><sub>`Rock Bottom`</sub> | `Rare` | 被动 | [`RockBottom.cs`](src/Relics/RockBottom.cs) | 本局游戏中，你的最大生命值以及所有正面增益（缓冲、无实体等除外）的显示值不会低于曾达到的最高值。底层仍会计算真实数值，只有真实数值超过历史最高值时才会继续上升。 |
| <img src="docs/images/relics/blood_puppy.webp" width="48" height="48" alt="血腥小狗" /> | `565` | **血腥小狗**<br/><sub>`Blood Puppy`</sub> | `Rare` | 被动 | [`BloodPuppy.cs`](src/Relics/BloodPuppy.cs) | 战斗开始时召唤一只血腥小狗为你战斗。 |
| <img src="assets/images/relics/paschal_candle.png" width="48" height="48" alt="复活节蜡烛" /> | `567` | **复活节蜡烛**<br/><sub>`Paschal Candle`</sub> | `Uncommon` | 被动 | [`PaschalCandle.cs`](src/Relics/PaschalCandle.cs) | 每场战斗开始时获得6点格挡，每回合开始时获得3点格挡。 |
| <img src="docs/images/relics/blood_oath.webp" width="48" height="48" alt="血誓" /> | `569` | **血誓**<br/><sub>`Blood Oath`</sub> | `Event`<br/>(恶魔房·Q1) | 被动 | [`BloodOath.cs`](src/Relics/BloodOath.cs) | 进入每一幕的第一个房间时，吸取你的生命值直到1。 每吸取10点生命值(向上取整)，在本幕的每场战斗开始时就获得2点力量、格挡和1点敏捷。 |
| <img src="docs/images/relics/immaculate_heart.webp" width="48" height="48" alt="无瑕圣心" /> | `573` | **无瑕圣心**<br/><sub>`Immaculate Heart`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`ImmaculateHeart.cs`](src/Relics/ImmaculateHeart.cs) | 拾起时，获得7点最大生命并回复全部生命。 你的攻击造成1.2倍伤害。 你每打出3张攻击牌，你的下一张攻击牌将额外打出一次。 |
| <img src="docs/images/relics/damocles.webp" width="48" height="48" alt="达摩克利斯之剑" /> | `577` | **达摩克利斯之剑**<br/><sub>`Damocles`</sub> | `Event`<br/>(恶魔房·Q3) | 被动 | [`Damocles.cs`](src/Relics/Damocles.cs) | 战斗结束时，额外掉落一件遗物。 每次未能完全格挡来自敌人的攻击伤害时，有10%的概率死亡。 如未触发死亡，概率增加4%。 如果下一次受到来自敌人的未被完全格挡的攻击伤害将会导致死亡，达摩克利斯之剑会开始闪烁。 触发死亡后，此遗物失效。 (当前概率：10%) |
| <img src="assets/images/relics/spirit_sword.png" width="48" height="48" alt="圣灵之剑" /> | `579` | **圣灵之剑**<br/><sub>`Spirit Sword`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`SpiritSword.cs`](src/Relics/SpiritSword.cs) | 拾起时，将一张圣灵之剑加入你的牌组。 |
| <img src="docs/images/relics/alabaster_box.webp" width="48" height="48" alt="雪花石膏盒" /> | `585` | **雪花石膏盒**<br/><sub>`Alabaster Box`</sub> | `Shop` | 主动 | [`AlabasterBox.cs`](src/Relics/AlabasterBox.cs) | 你所有的魂心将存进这件遗物中，直至存到30点。 存至30点后可右击获得2个天使房道具和15魂心(如果进行过恶魔交易则只能获得10魂心和1个天使房道具)。 |
| <img src="assets/images/relics/the_stairway.png" width="48" height="48" alt="阶梯" /> | `586` | **阶梯**<br/><sub>`The Stairway`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`TheStairway.cs`](src/Relics/TheStairway.cs) | 每当你进入新的一幕或击败精英敌人时，召唤天使之梯，从3件天使房遗物中任选1件获得（联机自动挑选；若池已空则获得15点魂心）。 |
| <img src="docs/images/relics/sol.webp" width="48" height="48" alt="太阳" /> | `588` | **太阳**<br/><sub>`Sol`</sub> | `Event`<br/>(星象房) | 被动 | [`Sol.cs`](src/Relics/Sol.cs) | 你每赢得一场Boss战斗的胜利：生命值变为满、移除牌组中的所有诅咒、每场战斗开始时，额外获得2点力量。 |
| <img src="docs/images/relics/luna.webp" width="48" height="48" alt="月亮" /> | `589` | **月亮**<br/><sub>`Luna`</sub> | `Event`<br/>(星象房) | 被动 | [`Luna.cs`](src/Relics/Luna.cs) | 从下一层开始，？房间的出现概率翻倍。 你每走过一个？房间，获得5魂心并在下场战斗开始时，获得1点敏捷。 |
| <img src="docs/images/relics/mercurius.webp" width="48" height="48" alt="水星" /> | `590` | **水星**<br/><sub>`Mercurius`</sub> | `Event`<br/>(星象房) | 被动 | [`Mercurius.cs`](src/Relics/Mercurius.cs) | 战斗中可以随时前往下一层。 |
| <img src="docs/images/relics/venus.webp" width="48" height="48" alt="金星" /> | `591` | **金星**<br/><sub>`Venus`</sub> | `Event`<br/>(星象房) | 被动 | [`Venus.cs`](src/Relics/Venus.cs) | 拾起时，获得7点最大生命。 每场战斗开始时，给予所有敌人3层虚弱。 当你受到未被格挡的攻击伤害时，使攻击者失去3点力量。 |
| <img src="docs/images/relics/terra.webp" width="48" height="48" alt="地球" /> | `592` | **地球**<br/><sub>`Terra`</sub> | `Event`<br/>(星象房) | 被动 | [`Terra.cs`](src/Relics/Terra.cs) | 每场战斗开始时，获得1点力量。 你的回合开始时，增加3张巨石+到你的手牌。 |
| <img src="assets/images/relics/mars.png" width="48" height="48" alt="火星" /> | `593` | **火星**<br/><sub>`Mars`</sub> | `Event`<br/>(星象房) | 被动 | [`Mars.cs`](src/Relics/Mars.cs) | 星象房遗物。每场战斗开始获得2点力量与2层荆棘。每回合打出的第一张攻击牌发动冲刺，追加6点无视格挡伤害并施加1层易伤。 |
| <img src="assets/images/relics/jupiter.png" width="48" height="48" alt="木星" /> | `594` | **木星**<br/><sub>`Jupiter`</sub> | `Event`<br/>(星象房) | 被动 | [`Jupiter.cs`](src/Relics/Jupiter.cs) | 星象房遗物。拾起时最大生命+8并回复8点。战斗开始释放毒环给予所有敌人6层中毒；每次受到未格挡伤害时再给予所有敌人3层中毒。 |
| <img src="assets/images/relics/saturnus.png" width="48" height="48" alt="土星" /> | `595` | **土星**<br/><sub>`Saturnus`</sub> | `Event`<br/>(星象房) | 被动 | [`Saturnus.cs`](src/Relics/Saturnus.cs) | 星象房遗物。身侧环绕土星泪环。每回合打出的第一张攻击牌释放星环弹幕，对所有存活敌人造成5点无视格挡伤害。 |
| <img src="assets/images/relics/uranus.png" width="48" height="48" alt="天王星" /> | `596` | **天王星**<br/><sub>`Uranus`</sub> | `Event`<br/>(星象房) | 被动 | [`Uranus.cs`](src/Relics/Uranus.cs) | 星象房遗物。每场战斗开始给予所有敌人2层虚弱。每回合首次攻击命中时触发冰晶碎裂，对其他存活敌人造成4点无视格挡伤害。 |
| <img src="docs/images/relics/neptunus.webp" width="48" height="48" alt="海王星" /> | `597` | **海王星**<br/><sub>`Neptunus`</sub> | `Event`<br/>(星象房) | 被动 | [`Neptunus.cs`](src/Relics/Neptunus.cs) | 如果你在回合中没有打出任何攻击牌，在下个回合开始时获得双倍伤害。 |
| <img src="assets/images/relics/pluto.png" width="48" height="48" alt="冥王星" /> | `598` | **冥王星**<br/><sub>`Pluto`</sub> | `Event`<br/>(星象房) | 被动 | [`Pluto.cs`](src/Relics/Pluto.cs) | 星象房遗物。缩小你的体型；每场战斗开始获得3点敏捷与6点格挡。 |

---

## 高编号忏悔后期道具（ID 600 ~ 799）

> 本区间共收录 **27** 件遗物（按 Collectible ID 升序排列）。

| 图标 | ID | 名称（中 / 英） | 稀有度 / 池 | 类型 | 代码 | 尖塔 2 效果说明 |
| :---: | :---: | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/relics/act_of_contrition.png" width="48" height="48" alt="忏悔书" /> | `601` | **忏悔书**<br/><sub>`Act of Contrition`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`ActOfContrition.cs`](src/Relics/ActOfContrition.cs) | 拾起时获得8点魂心；每场战斗开始获得2点力量。Boss战受击不再降低恶魔/天使房概率；已签订恶魔契约时仍保留50%天使房转化机会。 |
| <img src="assets/images/relics/member_card.png" width="48" height="48" alt="会员卡" /> | `602` | **会员卡**<br/><sub>`Member Card`</sub> | `Shop` | 被动 | [`MemberCard.cs`](src/Relics/MemberCard.cs) | 进入商店时获得60金币。每幕首次进入商店时开启地下密室，从3件精选密室遗物中任选1件获得（联机自动挑选）。 |
| <img src="assets/images/relics/ocular_rift.png" width="48" height="48" alt="眼裂" /> | `606` | **眼裂**<br/><sub>`Ocular Rift`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`OcularRift.cs`](src/Relics/OcularRift.cs) | 每当你打出一张攻击牌后，释放原版特效对所有存活敌人造成5点无视格挡伤害。 |
| <img src="assets/images/relics/bar_of_soap.png" width="48" height="48" alt="肥皂块" /> | `620` | **肥皂块**<br/><sub>`Bar of Soap`</sub> | `Common` | 被动 | [`BarOfSoap.cs`](src/Relics/BarOfSoap.cs) | 每场战斗开始时，获得2点敏捷。 |
| <img src="docs/images/relics/red_stew.webp" width="48" height="48" alt="红豆汤" /> | `621` | **红豆汤**<br/><sub>`Red Stew`</sub> | `Shop` | 被动 | [`RedStew.cs`](src/Relics/RedStew.cs) | 拾起时，获得7点最大生命并回复15点生命。 你从这件遗物中获得的力量层数始终等同于这件遗物的计数。 每进入一个房间或经过一个回合，计数减少2(不会减少到0以下)。 斩杀时，计数增加1。 计数减少到0时，此遗物失效。 |
| <img src="assets/images/relics/genesis.png" width="48" height="48" alt="创世纪" /> | `622` | **创世纪**<br/><sub>`Genesis`</sub> | `Event`<br/>(天使房·Q3) | 主动 | [`Genesis.cs`](src/Relics/Genesis.cs) | 一次性主动遗物，战斗外右键使用：重骰你持有的所有其他遗物（保持同等稀有度），并回复全部生命。 |
| <img src="assets/images/relics/death_certificate.png" width="48" height="48" alt="死亡证明" /> | `628` | **死亡证明**<br/><sub>`Death Certificate`</sub> | `Ancient` | 主动 | [`DeathCertificate.cs`](src/Relics/DeathCertificate.cs) | 古物主动遗物（战斗外右键使用，单次消耗）。传送进入全图鉴选择界面（支持搜索与分池筛选），从全部未持有的以撒遗物中任选1件获得。 |
| <img src="assets/images/relics/dogma_relic.png" width="48" height="48" alt="教条" /> | `633` | **教条**<br/><sub>`Dogma`</sub> | `Event` | 被动 | [`DogmaRelic.cs`](src/Relics/DogmaRelic.cs) | 拾起时，回复12点生命。 每场战斗开始时（以及在战斗中拾起时），获得2层飞行和1点力量。 |
| <img src="docs/images/relics/r_key.webp" width="48" height="48" alt="R键" /> | `636` | **R键**<br/><sub>`R Key`</sub> | `Ancient` | 主动 | [`RKey.cs`](src/Relics/RKey.cs) | 一次性遗物，右键使用。 回到第一层。 |
| <img src="docs/images/relics/eraser.webp" width="48" height="48" alt="橡皮擦" /> | `638` | **橡皮擦**<br/><sub>`Eraser`</sub> | `Shop` | 主动<br/>(1充能) | [`Eraser.cs`](src/Relics/Eraser.cs) | 右键对一名敌人使用。 在非Boss房间时，立即杀死目标。 在Boss房间时，造成15点伤害。 本局游戏中不再出现被此遗物杀死过的敌人。 最大充能：1。 在每一幕的开始重新充能。 |
| <img src="assets/images/relics/urn_of_souls.png" width="48" height="48" alt="灵魂之瓮" /> | `640` | **灵魂之瓮**<br/><sub>`Urn of Souls`</sub> | `Event`<br/>(天使房·Q3) | 主动 | [`UrnOfSouls.cs`](src/Relics/UrnOfSouls.cs) | 主动遗物（上限20灵魂，初始4）。每有敌人死亡吸收2点灵魂。战斗中右键消耗2点灵魂，喷射蓝焰对所有存活敌人造成12点无视格挡伤害。 |
| <img src="docs/images/relics/magic_skin.webp" width="48" height="48" alt="玄奇驴皮" /> | `642` | **玄奇驴皮**<br/><sub>`Magic Skin`</sub> | `Event`<br/>(恶魔房·Q2) | 主动<br/>(6充能) | [`MagicSkin.cs`](src/Relics/MagicSkin.cs) | 战斗外右键使用。 失去7点最大生命，获得一件随机遗物(50%的概率获得一件恶魔房遗物)。 使用过此遗物后如果此遗物的充能为满，将后续随机掉落的遗物替换为玄奇驴皮。 最大充能：6。 |
| <img src="assets/images/relics/revelation.png" width="48" height="48" alt="启示" /> | `643` | **启示**<br/><sub>`Revelation`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`Revelation.cs`](src/Relics/Revelation.cs) | 拾起时，获得10点魂心。 每场战斗开始时，获得2层飞行。 如果你在拥有未花费的能量时结束回合，下回合开始时降下天国圣光柱，对所有敌人造成18 + 每点剩余能量6点的无视格挡伤害。 |
| <img src="assets/images/relics/four_point_five_volt.png" width="48" height="48" alt="4.5伏电池" /> | `647` | **4.5伏电池**<br/><sub>`4.5 Volt`</sub> | `Shop` | 主动 | [`FourPointFiveVolt.cs`](src/Relics/FourPointFiveVolt.cs) | 战斗中每累计打出3张攻击牌，为你所有未充满能的主动遗物增加1点充能。 |
| <img src="docs/images/relics/plum_flute.webp" width="48" height="48" alt="唤梅笛" /> | `650` | **唤梅笛**<br/><sub>`Plum Flute`</sub> | `Common` | 主动<br/>(4充能) | [`PlumFlute.cs`](src/Relics/PlumFlute.cs) | 战斗中右键使用。 召唤梅子宝宝为你战斗。 最大充能：4。 |
| <img src="docs/images/relics/star_of_bethlehem.webp" width="48" height="48" alt="伯列恒之星" /> | `651` | **伯列恒之星**<br/><sub>`Star Of Bethlehem`</sub> | `Event`<br/>(天使房·Q3) | 被动 | [`StarOfBethlehem.cs`](src/Relics/StarOfBethlehem.cs) | 地图上现在会标记出一条特殊路线。 如果你在路线上的房间中，每场战斗开始时，所有玩家获得3点力量和敏捷。 |
| <img src="assets/images/relics/false_phd.png" width="48" height="48" alt="假博士学位" /> | `654` | **假博士学位**<br/><sub>`False PHD`</sub> | `Uncommon` | 被动 | [`FalsePhd.cs`](src/Relics/FalsePhd.cs) | 拾起时，获得5点魂心。 每当你使用负面药丸时，获得5点魂心；若在战斗中，额外获得2点力量。 |
| <img src="assets/images/relics/binge_eater.png" width="48" height="48" alt="暴食" /> | `664` | **暴食**<br/><sub>`Binge Eater`</sub> | `Rare` | 被动 | [`BingeEater.cs`](src/Relics/BingeEater.cs) | 拾起时获得10点最大生命并回复等量生命。此后每获得1件食物类遗物，或击败精英/Boss时，额外获得3点最大生命并回复5点生命。 |
| <img src="assets/images/relics/c_section.png" width="48" height="48" alt="剖腹产" /> | `678` | **剖腹产**<br/><sub>`C Section`</sub> | `Rare` | 被动 | [`CSection.cs`](src/Relics/CSection.cs) | 拾起时，将一张剖腹产加入你的牌组。 |
| <img src="assets/images/relics/sacred_orb.png" width="48" height="48" alt="圣餐杯" /> | `691` | **圣餐杯**<br/><sub>`Sacred Orb`</sub> | `Event`<br/>(天使房·Q4) | 被动 | [`SacredOrb.cs`](src/Relics/SacredOrb.cs) | 拾起时获得1件稀有遗物。此后通过遗物池抽取普通遗物时，自动重随升格为罕见（25%概率升级为稀有）。 |
| <img src="assets/images/relics/sanguine_bond.png" width="48" height="48" alt="血之羁绊" /> | `692` | **血之羁绊**<br/><sub>`Sanguine Bond`</sub> | `Event`<br/>(恶魔房·Q2) | 主动 | [`SanguineBond.cs`](src/Relics/SanguineBond.cs) | 主动遗物（每场战斗1次）。生命大于6时右键献祭6点生命，随机获得以下赐福之一：12魂心、80金币、最大生命+2（战中额外+3力量），或1件未持有恶魔房遗物。战斗胜利额外获得30金币。 |
| <img src="assets/images/relics/twisted_pair.png" width="48" height="48" alt="双生恶魔" /> | `698` | **双生恶魔**<br/><sub>`Twisted Pair`</sub> | `Event`<br/>(恶魔房·Q4) | 被动 | [`TwistedPair.cs`](src/Relics/TwistedPair.cs) | 每当你打出一张攻击牌后，双生恶魔连续追击2次，每次对目标（若目标已死亡或为群体攻击，则随机选择一名敌人）造成4点伤害。 |
| <img src="docs/images/relics/echo_chamber.webp" width="48" height="48" alt="回声室" /> | `700` | **回声室**<br/><sub>`Echo Chamber`</sub> | `Rare` | 被动 | [`EchoChamber.cs`](src/Relics/EchoChamber.cs) | 你的回合开始时，打出你近3个回合中每回合打出的第一张牌。 |
| <img src="assets/images/relics/vengeance.png" width="48" height="48" alt="复仇" /> | `702` | **复仇**<br/><sub>`Vengeance`</sub> | `Event`<br/>(恶魔房·Q2) | 被动 | [`Vengeance.cs`](src/Relics/Vengeance.cs) | 每场战斗开始时，获得2点力量并失去1点生命。 |
| <img src="assets/images/relics/abyss.png" width="48" height="48" alt="无底深渊" /> | `706` | **无底深渊**<br/><sub>`Abyss`</sub> | `Event`<br/>(恶魔房·Q3) | 主动<br/>(4充能) | [`Abyss.cs`](src/Relics/Abyss.cs) | 主动遗物（最大充能：4，当前1只蝗虫）。每打出一张攻击牌后，每只红蝗虫追击造成3点伤害。战斗中右键发动蝗虫齐射，每只造成8点无视格挡伤害；战斗外奖励界面右键可吸收未领遗物永久增加蝗虫数量。 |
| <img src="docs/images/relics/suplex.webp" width="48" height="48" alt="背摔！" /> | `709` | **背摔！**<br/><sub>`Suplex!`</sub> | `Uncommon` | 主动<br/>(3充能) | [`Suplex.cs`](src/Relics/Suplex.cs) | 战斗中右键使用。 造成50点伤害。 最大充能：3。 |
| <img src="docs/images/relics/hemoptysis.webp" width="48" height="48" alt="咯血症" /> | `726` | **咯血症**<br/><sub>`Hemoptysis`</sub> | `Rare` | 被动 | [`Hemoptysis.cs`](src/Relics/Hemoptysis.cs) | 每场战斗第一次打出攻击牌时额外给予受到攻击伤害的敌人3层易伤。 每当带有易伤的敌人死亡时，给予所有敌人2层易伤。 |

---

## 本地化与相关文档

- **遗物本地化文件**：[`assets/localization/zhs/relics.json`](assets/localization/zhs/relics.json) / [`assets/localization/eng/relics.json`](assets/localization/eng/relics.json)
- **特殊攻击牌本地化**：[`assets/localization/zhs/cards.json`](assets/localization/zhs/cards.json) / [`assets/localization/eng/cards.json`](assets/localization/eng/cards.json)
- **消耗品全量图文图鉴（125 件）**：[ISAAC_CONSUMABLES_PROGRESS.md](ISAAC_CONSUMABLES_PROGRESS.md)
- **原版音画资产清单**：[RelicPresentationCatalog.md](RelicPresentationCatalog.md)
- **仓库主页**：[README.md](README.md)
