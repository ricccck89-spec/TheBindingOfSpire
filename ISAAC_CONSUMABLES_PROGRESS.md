# 以撒消耗品全量图鉴与移植进度表

本文档完整展示 `BindingOfTheSpire` 已移植并注册的《以撒的结合：忏悔》（*The Binding of Isaac: Repentance* v1.7.9b）消耗品，**包含全部 125 件消耗品的原版像素图标与对应效果说明**，均通过 [`ConsumableRegistry.cs`](src/Consumables/ConsumableRegistry.cs) 注册至 STS2 原版 `SharedPotionPool`。

- **当前已注册消耗品模型总数**：**125** 个
  - **塔罗牌**：**44** 张（22 正位 + 22 逆位，保持既有实现不变）
  - **符文（Runes）**：**11** 种
  - **灵魂石（Soul Stones）**：**17** 种
  - **其他特殊消耗品**：**3** 种
  - **扑克牌（Playing Cards）**：**10** 张
  - **特殊卡牌（Special Cards）**：**12** 张
  - **药丸胶囊实体**：**28** 个（13 普通色 + 13 大药丸 + 金药丸 + 大金药丸，对应 50 种药丸效果体系：48 已实现 / 2 暂缓）
- **开发文档与验收报告**：
  - [Phase 0 审计报告](docs/Consumables/ConsumableAudit.md)
  - [Phase 1 完整内容目录](docs/Consumables/ConsumableCatalog.md)
  - [Phase 5 验收报告](docs/Consumables/ConsumableImplementationReport.md)
- **本地化配置**：[`assets/localization/zhs/potions.json`](assets/localization/zhs/potions.json)、[`assets/localization/eng/potions.json`](assets/localization/eng/potions.json)、[`assets/localization/zhs/powers.json`](assets/localization/zhs/powers.json)、[`assets/localization/eng/powers.json`](assets/localization/eng/powers.json)
- **原版图标与语音来源核验**：
  - 塔罗牌：[`assets/images/consumables/tarot/SOURCES.md`](assets/images/consumables/tarot/SOURCES.md) ／ [`assets/audio/tarot/SOURCES.md`](assets/audio/tarot/SOURCES.md)
  - 药丸：[`assets/images/consumables/pills/SOURCES.md`](assets/images/consumables/pills/SOURCES.md) ／ [`assets/audio/pills/SOURCES.md`](assets/audio/pills/SOURCES.md)
  - 符文：[`assets/images/consumables/runes/SOURCES.md`](assets/images/consumables/runes/SOURCES.md) ／ [`assets/audio/runes/SOURCES.md`](assets/audio/runes/SOURCES.md)
  - 灵魂石：[`assets/images/consumables/souls/SOURCES.md`](assets/images/consumables/souls/SOURCES.md) ／ [`assets/audio/souls/SOURCES.md`](assets/audio/souls/SOURCES.md)
  - 其他特殊消耗品：[`assets/images/consumables/special/SOURCES.md`](assets/images/consumables/special/SOURCES.md) ／ [`assets/audio/special/SOURCES.md`](assets/audio/special/SOURCES.md)
  - 扑克与特殊卡牌：[`assets/images/consumables/cards/SOURCES.md`](assets/images/consumables/cards/SOURCES.md) ／ [`assets/audio/cards/SOURCES.md`](assets/audio/cards/SOURCES.md)

## 快速目录

- [符文（11 种）](#符文11-种consumablecategoryrune)
- [灵魂石（17 种）](#灵魂石17-种consumablecategorysoulstone)
- [其他特殊消耗品（3 种）](#其他特殊消耗品3-种consumablecategoryspecial)
- [扑克牌（10 张）](#扑克牌10-张consumablecategorycard)
- [特殊卡牌（12 张）](#特殊卡牌12-张consumablecategorycard)
- [正位塔罗牌（22 张）](#正位塔罗牌22-张consumablecategorytarot)
- [逆位塔罗牌（22 张）](#逆位塔罗牌22-张consumablecategorytarotisreversed--true)
- [药丸系统（28 种胶囊外观 + 50 种药丸效果）](#药丸系统srcconsumablespills)

---

## 符文（11 种，`ConsumableCategory.Rune`）

| 图标 | 以撒原版 ID | 英文名 | 显示名称 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/runes/rune_hagalaz.png" width="48" height="48" alt="Hagalaz" /> | `5.300.32` | Hagalaz | Hagalaz | `Common` | 仅限战斗内 | [`IsaacRuneHagalaz.cs`](src/Consumables/Runes/IsaacRuneHagalaz.cs) | 对所有敌人造成 10 点伤害，移除其全部增益状态；每移除 1 个增益额外获得 3 点格挡 |
| <img src="assets/images/consumables/runes/rune_jera.png" width="48" height="48" alt="Jera" /> | `5.300.33` | Jera | Jera | `Rare` | 随时可用（需持有其他可复制消耗品） | [`IsaacRuneJera.cs`](src/Consumables/Runes/IsaacRuneJera.cs) | 复制当前持有的 1 件其他以撒消耗品（含药丸）并放入空药水槽（不会复制 Jera 自身） |
| <img src="assets/images/consumables/runes/rune_ehwaz.png" width="48" height="48" alt="Ehwaz" /> | `5.300.34` | Ehwaz | Ehwaz | `Uncommon` | 仅限战斗外 | [`IsaacRuneEhwaz.cs`](src/Consumables/Runes/IsaacRuneEhwaz.cs) | 开启活板门直接跳往下一幕（若已在最终幕则直达 Boss 节点） |
| <img src="assets/images/consumables/runes/rune_dagaz.png" width="48" height="48" alt="Dagaz" /> | `5.300.35` | Dagaz | Dagaz | `Common` | 随时可用 | [`IsaacRuneDagaz.cs`](src/Consumables/Runes/IsaacRuneDagaz.cs) | 获得 8 点魂心；若在战斗中，同时清除自身全部负面状态 |
| <img src="assets/images/consumables/runes/rune_ansuz.png" width="48" height="48" alt="Ansuz" /> | `5.300.36` | Ansuz | Ansuz | `Uncommon` | 随时可用 | [`IsaacRuneAnsuz.cs`](src/Consumables/Runes/IsaacRuneAnsuz.cs) | 揭示并锁定当前章节所有未探索「?」节点的真实房间类型（悬停可见）；若在战斗中，同时抽 2 张牌并获得 1 点能量 |
| <img src="assets/images/consumables/runes/rune_perthro.png" width="48" height="48" alt="Perthro" /> | `5.300.37` | Perthro | Perthro | `Uncommon` | 仅限战斗外 | [`IsaacRunePerthro.cs`](src/Consumables/Runes/IsaacRunePerthro.cs) | 重随当前奖励界面、商店、宝箱房或恶魔／天使房中的未拾取遗物（联机确定性同步） |
| <img src="assets/images/consumables/runes/rune_berkano.png" width="48" height="48" alt="Berkano" /> | `5.300.38` | Berkano | Berkano | `Common` | 仅限战斗内 | [`IsaacRuneBerkano.cs`](src/Consumables/Runes/IsaacRuneBerkano.cs) | 召唤 3 只蓝苍蝇协助战斗 |
| <img src="assets/images/consumables/runes/rune_algiz.png" width="48" height="48" alt="Algiz" /> | `5.300.39` | Algiz | Algiz | `Rare` | 仅限战斗内 | [`IsaacRuneAlgiz.cs`](src/Consumables/Runes/IsaacRuneAlgiz.cs) | 获得 2 回合无实体（`Intangible`） |
| <img src="assets/images/consumables/runes/rune_blank.png" width="48" height="48" alt="Blank Rune" /> | `5.300.40` | Blank Rune | Blank Rune | `Uncommon` | 随时可用 | [`IsaacRuneBlank.cs`](src/Consumables/Runes/IsaacRuneBlank.cs) | 随机触发 1 枚当前合法的普通符文效果（不会触发自身、Black Rune 或 Rune Shard） |
| <img src="assets/images/consumables/runes/rune_black.png" width="48" height="48" alt="Black Rune" /> | `5.300.41` | Black Rune | Black Rune | `Rare` | 仅限战斗内（需持有手牌） | [`IsaacRuneBlack.cs`](src/Consumables/Runes/IsaacRuneBlack.cs) | 消耗全部手牌，每消耗 1 张随机获得 1 层力量或敏捷，并抽取 1 张牌 |
| <img src="assets/images/consumables/runes/rune_shard.png" width="48" height="48" alt="Rune Shard" /> | `5.300.55` | Rune Shard | Rune Shard | `Common` | 仅限战斗内 | [`IsaacRuneShard.cs`](src/Consumables/Runes/IsaacRuneShard.cs) | 对所有敌人造成 12 点伤害，并获得 12 点格挡 |

---

## 灵魂石（17 种，`ConsumableCategory.SoulStone`）

| 图标 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/souls/soul_isaac.png" width="48" height="48" alt="Soul of Isaac" /> | `5.300.81` | Soul of Isaac | 以撒之魂 | `Uncommon` | 仅限战斗内 | [`IsaacSoulOfIsaac.cs`](src/Consumables/Souls/IsaacSoulOfIsaac.cs) | 将全部手牌洗回抽牌堆并重新抽取相同数量的牌，获得 2 点能量 |
| <img src="assets/images/consumables/souls/soul_magdalene.png" width="48" height="48" alt="Soul of Magdalene" /> | `5.300.82` | Soul of Magdalene | 抹大拉之魂 | `Common` | 随时可用 | [`IsaacSoulOfMagdalene.cs`](src/Consumables/Souls/IsaacSoulOfMagdalene.cs) | 恢复 25 点生命值；若在战斗中，同时获得 10 点格挡 |
| <img src="assets/images/consumables/souls/soul_cain.png" width="48" height="48" alt="Soul of Cain" /> | `5.300.83` | Soul of Cain | 该隐之魂 | `Uncommon` | 随时可用 | [`IsaacSoulOfCain.cs`](src/Consumables/Souls/IsaacSoulOfCain.cs) | 获得 50 金币；若在战斗中，同时获得 1 张随机稀有卡牌的虚无临时复制 |
| <img src="assets/images/consumables/souls/soul_judas.png" width="48" height="48" alt="Soul of Judas" /> | `5.300.84` | Soul of Judas | 犹大之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfJudas.cs`](src/Consumables/Souls/IsaacSoulOfJudas.cs) | 对生命值最高的敌人造成 50 点伤害；若将其击杀，则获得一个额外回合 |
| <img src="assets/images/consumables/souls/soul_bluebaby.png" width="48" height="48" alt="Soul of ???" /> | `5.300.85` | Soul of ??? | ???之魂 | `Uncommon` | 仅限战斗内 | [`IsaacSoulOfBlueBaby.cs`](src/Consumables/Souls/IsaacSoulOfBlueBaby.cs) | 对所有敌人施加 8 层中毒，并额外附加 2 项随机负面状态（虚弱／易伤／-2 力量） |
| <img src="assets/images/consumables/souls/soul_eve.png" width="48" height="48" alt="Soul of Eve" /> | `5.300.86` | Soul of Eve | 夏娃之魂 | `Uncommon` | 仅限战斗内（HP > 10） | [`IsaacSoulOfEve.cs`](src/Consumables/Souls/IsaacSoulOfEve.cs) | 失去 10 点生命值，获得 4 层力量和 2 层敏捷，持续 2 回合 |
| <img src="assets/images/consumables/souls/soul_samson.png" width="48" height="48" alt="Soul of Samson" /> | `5.300.87` | Soul of Samson | 参孙之魂 | `Uncommon` | 仅限战斗内 | [`IsaacSoulOfSamson.cs`](src/Consumables/Souls/IsaacSoulOfSamson.cs) | 本场战斗每失去 5 点生命值，获得 1 层力量（最多触发 5 次） |
| <img src="assets/images/consumables/souls/soul_azazel.png" width="48" height="48" alt="Soul of Azazel" /> | `5.300.88` | Soul of Azazel | 阿撒泻勒之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfAzazel.cs`](src/Consumables/Souls/IsaacSoulOfAzazel.cs) | 对所有敌人造成 35 点伤害，并施加 3 层易伤 |
| <img src="assets/images/consumables/souls/soul_lazarus.png" width="48" height="48" alt="Soul of Lazarus" /> | `5.300.89` | Soul of Lazarus | 拉撒路之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfLazarus.cs`](src/Consumables/Souls/IsaacSoulOfLazarus.cs) | 本次战斗中首次受到致命伤害时阻止死亡，恢复 30% 最大生命并获得 20 点格挡 |
| <img src="assets/images/consumables/souls/soul_eden.png" width="48" height="48" alt="Soul of Eden" /> | `5.300.90` | Soul of Eden | 伊甸之魂 | `Uncommon` | 仅限战斗内 | [`IsaacSoulOfEden.cs`](src/Consumables/Souls/IsaacSoulOfEden.cs) | 随机获得 1 项强力正面效果和 1 项随机负面效果 |
| <img src="assets/images/consumables/souls/soul_lost.png" width="48" height="48" alt="Soul of the Lost" /> | `5.300.91` | Soul of the Lost | 迷失之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfTheLost.cs`](src/Consumables/Souls/IsaacSoulOfTheLost.cs) | 获得 2 回合无实体和 3 点能量；接下来 2 回合内受到的攻击伤害提高 50% |
| <img src="assets/images/consumables/souls/soul_lilith.png" width="48" height="48" alt="Soul of Lilith" /> | `5.300.92` | Soul of Lilith | 莉莉丝之魂 | `Uncommon` | 仅限战斗内 | [`IsaacSoulOfLilith.cs`](src/Consumables/Souls/IsaacSoulOfLilith.cs) | 召唤 3 个支援单位，每个对随机敌人造成 8 点伤害（共 3×8 伤害） |
| <img src="assets/images/consumables/souls/soul_keeper.png" width="48" height="48" alt="Soul of the Keeper" /> | `5.300.93` | Soul of the Keeper | 店长之魂 | `Uncommon` | 随时可用 | [`IsaacSoulOfTheKeeper.cs`](src/Consumables/Souls/IsaacSoulOfTheKeeper.cs) | 获得 60 金币与下一次商店 25% 折扣；若在战斗中，同时获得 20 点格挡 |
| <img src="assets/images/consumables/souls/soul_apollyon.png" width="48" height="48" alt="Soul of Apollyon" /> | `5.300.94` | Soul of Apollyon | 亚玻伦之魂 | `Uncommon` | 仅限战斗内（需持有手牌） | [`IsaacSoulOfApollyon.cs`](src/Consumables/Souls/IsaacSoulOfApollyon.cs) | 随机消耗 1 张手牌按类型转化：攻击+2力量、技能+2敏捷、能力+5最大生命（稀有牌翻倍） |
| <img src="assets/images/consumables/souls/soul_forgotten.png" width="48" height="48" alt="Soul of the Forgotten" /> | `5.300.95` | Soul of the Forgotten | 被遗忘者之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfTheForgotten.cs`](src/Consumables/Souls/IsaacSoulOfTheForgotten.cs) | 对随机敌人造成 3 次 20 点伤害，并获得 15 点格挡 |
| <img src="assets/images/consumables/souls/soul_bethany.png" width="48" height="48" alt="Soul of Bethany" /> | `5.300.96` | Soul of Bethany | 贝瑟尼之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfBethany.cs`](src/Consumables/Souls/IsaacSoulOfBethany.cs) | 获得 3 点能量，并使本回合打出的下一张技能牌额外触发一次 |
| <img src="assets/images/consumables/souls/soul_jacob.png" width="48" height="48" alt="Soul of Jacob and Esau" /> | `5.300.97` | Soul of Jacob and Esau | 雅各与以扫之魂 | `Rare` | 仅限战斗内 | [`IsaacSoulOfJacobAndEsau.cs`](src/Consumables/Souls/IsaacSoulOfJacobAndEsau.cs) | 对随机敌人造成 2 次 20 点伤害并获 2 力量，同时获得 20 格挡与 2 敏捷 |

---

## 其他特殊消耗品（3 种，`ConsumableCategory.Special`）

| 图标 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/special/dice_shard.png" width="48" height="48" alt="Dice Shard" /> | `5.300.49` | Dice Shard | 骰子碎片 | `Uncommon` | 仅限战斗内（需持有手牌） | [`IsaacSpecialDiceShard.cs`](src/Consumables/Special/IsaacSpecialDiceShard.cs) | 将全部非诅咒／状态手牌替换为同稀有度的随机卡牌，并获得 1 点能量 |
| <img src="assets/images/consumables/special/emergency_contact.png" width="48" height="48" alt="Emergency Contact" /> | `5.300.50` | Emergency Contact | 紧急联系人 | `Uncommon` | 仅限战斗内 | [`IsaacSpecialEmergencyContact.cs`](src/Consumables/Special/IsaacSpecialEmergencyContact.cs) | 随机使一名敌人跳过下一次行动；对 Boss 改为施加 2 层虚弱 |
| <img src="assets/images/consumables/special/cracked_key.png" width="48" height="48" alt="Cracked Key" /> | `5.300.78` | Cracked Key | 裂开的钥匙 | `Uncommon` | 仅限战斗外（每幕限 1 次） | [`IsaacSpecialCrackedKey.cs`](src/Consumables/Special/IsaacSpecialCrackedKey.cs) | 开启隐藏红房间探索事件，挑选红宝箱、禁忌手稿或献血祭坛奖励 |

---

## 扑克牌（10 张，`ConsumableCategory.Card`）

| 图标 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/cards/two_of_clubs.png" width="48" height="48" alt="2 of Clubs" /> | `5.300.23` | 2 of Clubs | 梅花 2 | `Common` | 仅限战斗内 | [`IsaacCardTwoOfClubs.cs`](src/Consumables/Cards/IsaacCardTwoOfClubs.cs) | 获得 2 点能量 |
| <img src="assets/images/consumables/cards/two_of_diamonds.png" width="48" height="48" alt="2 of Diamonds" /> | `5.300.24` | 2 of Diamonds | 方块 2 | `Common` | 随时可用 | [`IsaacCardTwoOfDiamonds.cs`](src/Consumables/Cards/IsaacCardTwoOfDiamonds.cs) | 获得 20 金币 |
| <img src="assets/images/consumables/cards/two_of_spades.png" width="48" height="48" alt="2 of Spades" /> | `5.300.25` | 2 of Spades | 黑桃 2 | `Common` | 仅限战斗内 | [`IsaacCardTwoOfSpades.cs`](src/Consumables/Cards/IsaacCardTwoOfSpades.cs) | 抽 2 张牌 |
| <img src="assets/images/consumables/cards/two_of_hearts.png" width="48" height="48" alt="2 of Hearts" /> | `5.300.26` | 2 of Hearts | 红桃 2 | `Common` | 随时可用 | [`IsaacCardTwoOfHearts.cs`](src/Consumables/Cards/IsaacCardTwoOfHearts.cs) | 恢复 20 点生命值 |
| <img src="assets/images/consumables/cards/ace_of_clubs.png" width="48" height="48" alt="Ace of Clubs" /> | `5.300.27` | Ace of Clubs | 梅花 A | `Uncommon` | 仅限战斗内 | [`IsaacCardAceOfClubs.cs`](src/Consumables/Cards/IsaacCardAceOfClubs.cs) | 获得 4 点能量 |
| <img src="assets/images/consumables/cards/ace_of_diamonds.png" width="48" height="48" alt="Ace of Diamonds" /> | `5.300.28` | Ace of Diamonds | 方块 A | `Uncommon` | 随时可用 | [`IsaacCardAceOfDiamonds.cs`](src/Consumables/Cards/IsaacCardAceOfDiamonds.cs) | 获得 50 金币 |
| <img src="assets/images/consumables/cards/ace_of_spades.png" width="48" height="48" alt="Ace of Spades" /> | `5.300.29` | Ace of Spades | 黑桃 A | `Uncommon` | 仅限战斗内 | [`IsaacCardAceOfSpades.cs`](src/Consumables/Cards/IsaacCardAceOfSpades.cs) | 抽 3 张牌 |
| <img src="assets/images/consumables/cards/ace_of_hearts.png" width="48" height="48" alt="Ace of Hearts" /> | `5.300.30` | Ace of Hearts | 红桃 A | `Rare` | 随时可用 | [`IsaacCardAceOfHearts.cs`](src/Consumables/Cards/IsaacCardAceOfHearts.cs) | 恢复最大生命值的 50%（向上取整） |
| <img src="assets/images/consumables/cards/joker.png" width="48" height="48" alt="Joker" /> | `5.300.31` | Joker | 小丑牌 | `Rare` | 仅限战斗外 | [`IsaacCardJoker.cs`](src/Consumables/Cards/IsaacCardJoker.cs) | 传送至特殊抉择房间，选择进入恶魔房（血量交易遗物）或天使房（献祭换取防护／恢复遗物） |
| <img src="assets/images/consumables/cards/queen_of_hearts.png" width="48" height="48" alt="Queen of Hearts" /> | `5.300.79` | Queen of Hearts | 红桃 Q | `Uncommon` | 随时可用 | [`IsaacCardQueenOfHearts.cs`](src/Consumables/Cards/IsaacCardQueenOfHearts.cs) | 恢复 25 点生命值；若在战斗中，同时获得 15 点格挡 |

---

## 特殊卡牌（12 张，`ConsumableCategory.Card`）

| 图标 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/cards/chaos_card.png" width="48" height="48" alt="Chaos Card" /> | `5.300.42` | Chaos Card | 混沌卡 | `Rare` | 仅限战斗内 | [`IsaacCardChaosCard.cs`](src/Consumables/Cards/IsaacCardChaosCard.cs) | 立即消灭 1 名普通或精英敌人；Boss 受到 50% 最大生命的真实伤害（上限 300） |
| <img src="assets/images/consumables/cards/credit_card.png" width="48" height="48" alt="Credit Card" /> | `5.300.43` | Credit Card | 信用卡 | `Uncommon` | 仅限商店内使用 | [`IsaacCardCreditCard.cs`](src/Consumables/Cards/IsaacCardCreditCard.cs) | 本次商店所有商品免费（0 金币），离开商店后失效 |
| <img src="assets/images/consumables/cards/rules_card.png" width="48" height="48" alt="Rules Card" /> | `5.300.44` | Rules Card | 规则卡 | `Common` | 仅限战斗内 | [`IsaacCardRulesCard.cs`](src/Consumables/Cards/IsaacCardRulesCard.cs) | 显示一条随机以撒提示文本，并获得 1 点能量 |
| <img src="assets/images/consumables/cards/card_against_humanity.png" width="48" height="48" alt="A Card Against Humanity" /> | `5.300.45` | A Card Against Humanity | 反人类卡 | `Uncommon` | 仅限战斗内 | [`IsaacCardAgainstHumanity.cs`](src/Consumables/Cards/IsaacCardAgainstHumanity.cs) | 向抽牌堆洗入 9 张随机普通虚无牌，接下来 2 回合每回合额外抽 3 张牌 |
| <img src="assets/images/consumables/cards/suicide_king.png" width="48" height="48" alt="Suicide King" /> | `5.300.46` | Suicide King | 自杀之王 | `Rare` | 仅限战斗内（HP > 1） | [`IsaacCardSuicideKing.cs`](src/Consumables/Cards/IsaacCardSuicideKing.cs) | 非致死失去当前生命的 50%，获得 3 点能量、3 层力量和 30 点格挡 |
| <img src="assets/images/consumables/cards/get_out_of_jail.png" width="48" height="48" alt="Get Out of Jail Free Card" /> | `5.300.47` | Get Out of Jail Free Card | 免费出狱卡 | `Uncommon` | 仅限战斗内 | [`IsaacCardGetOutOfJail.cs`](src/Consumables/Cards/IsaacCardGetOutOfJail.cs) | 清除自身全部负面状态并消耗手牌中所有诅咒与状态牌；使所有非 Boss 敌人跳过下一次行动（Boss 改为伤害降 50%） |
| <img src="assets/images/consumables/cards/question_mark_card.png" width="48" height="48" alt="? Card" /> | `5.300.48` | ? Card | 问号卡 | `Uncommon` | 随时可用 | [`IsaacCardQuestionMark.cs`](src/Consumables/Cards/IsaacCardQuestionMark.cs) | 复制并触发上一次使用的主动遗物效果（不消耗充能） |
| <img src="assets/images/consumables/cards/holy_card.png" width="48" height="48" alt="Holy Card" /> | `5.300.51` | Holy Card | 圣卡 | `Uncommon` | 仅限战斗内 | [`IsaacCardHolyCard.cs`](src/Consumables/Cards/IsaacCardHolyCard.cs) | 获得 1 层缓冲（`Buffer`，抵挡下一次受到的伤害） |
| <img src="assets/images/consumables/cards/huge_growth.png" width="48" height="48" alt="Huge Growth" /> | `5.300.52` | Huge Growth | 巨大成长 | `Rare` | 仅限战斗内 | [`IsaacCardHugeGrowth.cs`](src/Consumables/Cards/IsaacCardHugeGrowth.cs) | 获得 5 层力量和 3 层敏捷，持续 2 回合 |
| <img src="assets/images/consumables/cards/ancient_recall.png" width="48" height="48" alt="Ancient Recall" /> | `5.300.53` | Ancient Recall | 远古回忆 | `Common` | 仅限战斗内 | [`IsaacCardAncientRecall.cs`](src/Consumables/Cards/IsaacCardAncientRecall.cs) | 抽 3 张牌 |
| <img src="assets/images/consumables/cards/era_walk.png" width="48" height="48" alt="Era Walk" /> | `5.300.54` | Era Walk | 时代漫步 | `Uncommon` | 仅限战斗内 | [`IsaacCardEraWalk.cs`](src/Consumables/Cards/IsaacCardEraWalk.cs) | 所有敌人获得 2 层虚弱，自身获得 2 层敏捷，持续 2 回合 |
| <img src="assets/images/consumables/cards/wild_card.png" width="48" height="48" alt="Wild Card" /> | `5.300.80` | Wild Card | 百搭卡 | `Rare` | 随时可用 | [`IsaacCardWildCard.cs`](src/Consumables/Cards/IsaacCardWildCard.cs) | 复制并触发上一次使用的消耗品或主动遗物效果；无可用记录时不发生反应 |

---

## 正位塔罗牌（22 张，`ConsumableCategory.Tarot`）

| 图标 | 编号 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/tarot/the_fool.png" width="48" height="48" alt="0 - The Fool" /> | 0 | `5.300.1` | 0 - The Fool | 0 - 愚者 | `Common` | 随时可用 | [`IsaacTarotFool.cs`](src/Consumables/Tarot/Upright/IsaacTarotFool.cs) | 战斗内（非 Boss）无消耗逃离当前战斗；战斗外传送返回当前章节起始节点 |
| <img src="assets/images/consumables/tarot/the_magician.png" width="48" height="48" alt="I - The Magician" /> | I | `5.300.2` | I - The Magician | I - 魔术师 | `Common` | 战斗内 | [`IsaacTarotMagician.cs`](src/Consumables/Tarot/Upright/IsaacTarotMagician.cs) | 本场战斗攻击牌伤害 +3，且优先攻击生命值最低的敌人 |
| <img src="assets/images/consumables/tarot/the_high_priestess.png" width="48" height="48" alt="II - The High Priestess" /> | II | `5.300.3` | II - The High Priestess | II - 女祭司 | `Common` | 战斗内 | [`IsaacTarotHighPriestess.cs`](src/Consumables/Tarot/Upright/IsaacTarotHighPriestess.cs) | 对生命值最高的敌人造成 30 点伤害 |
| <img src="assets/images/consumables/tarot/the_empress.png" width="48" height="48" alt="III - The Empress" /> | III | `5.300.4` | III - The Empress | III - 女皇 | `Common` | 战斗内 | [`IsaacTarotEmpress.cs`](src/Consumables/Tarot/Upright/IsaacTarotEmpress.cs) | 本场战斗获得 2 点力量和 1 点敏捷 |
| <img src="assets/images/consumables/tarot/the_emperor.png" width="48" height="48" alt="IV - The Emperor" /> | IV | `5.300.5` | IV - The Emperor | IV - 皇帝 | `Rare` | 战斗内（非 Boss） | [`IsaacTarotEmperor.cs`](src/Consumables/Tarot/Upright/IsaacTarotEmperor.cs) | 立即结束当前普通战斗并获得正常奖励 |
| <img src="assets/images/consumables/tarot/the_hierophant.png" width="48" height="48" alt="V - The Hierophant" /> | V | `5.300.6` | V - The Hierophant | V - 教皇 | `Common` | 战斗内 | [`IsaacTarotHierophant.cs`](src/Consumables/Tarot/Upright/IsaacTarotHierophant.cs) | 获得 12 点格挡，恢复 1 点能量 |
| <img src="assets/images/consumables/tarot/the_lovers.png" width="48" height="48" alt="VI - The Lovers" /> | VI | `5.300.7` | VI - The Lovers | VI - 恋人 | `Common` | 随时可用 | [`IsaacTarotLovers.cs`](src/Consumables/Tarot/Upright/IsaacTarotLovers.cs) | 回复 15 点生命值（不超过最大生命值） |
| <img src="assets/images/consumables/tarot/the_chariot.png" width="48" height="48" alt="VII - The Chariot" /> | VII | `5.300.8` | VII - The Chariot | VII - 战车 | `Rare` | 战斗内 | [`IsaacTarotChariot.cs`](src/Consumables/Tarot/Upright/IsaacTarotChariot.cs) | 获得 2 回合无实体（Intangible） |
| <img src="assets/images/consumables/tarot/justice.png" width="48" height="48" alt="VIII - Justice" /> | VIII | `5.300.9` | VIII - Justice | VIII - 正义 | `Common` | 战斗内 | [`IsaacTarotJustice.cs`](src/Consumables/Tarot/Upright/IsaacTarotJustice.cs) | 等概率（各 25%）获得 25 金币 ／ 2 能量 ／ 抽 2 张牌 ／ 15 格挡 |
| <img src="assets/images/consumables/tarot/the_hermit.png" width="48" height="48" alt="IX - The Hermit" /> | IX | `5.300.10` | IX - The Hermit | IX - 隐者 | `Common` | 随时可用 | [`IsaacTarotHermit.cs`](src/Consumables/Tarot/Upright/IsaacTarotHermit.cs) | 获得 30 金币 |
| <img src="assets/images/consumables/tarot/wheel_of_fortune.png" width="48" height="48" alt="X - Wheel of Fortune" /> | X | `5.300.11` | X - Wheel of Fortune | X - 命运之轮 | `Uncommon` | 战斗内 | [`IsaacTarotWheelOfFortune.cs`](src/Consumables/Tarot/Upright/IsaacTarotWheelOfFortune.cs) | 等概率触发：抽 3 张牌 ／ 2 力量 ／ 20 格挡 ／ 回复 10 生命 |
| <img src="assets/images/consumables/tarot/strength.png" width="48" height="48" alt="XI - Strength" /> | XI | `5.300.12` | XI - Strength | XI - 力量 | `Uncommon` | 战斗内 | [`IsaacTarotStrength.cs`](src/Consumables/Tarot/Upright/IsaacTarotStrength.cs) | 本场战斗获得 3 点力量和 2 点临时最大生命值（战斗结束还原） |
| <img src="assets/images/consumables/tarot/the_hanged_man.png" width="48" height="48" alt="XII - The Hanged Man" /> | XII | `5.300.13` | XII - The Hanged Man | XII - 倒吊人 | `Uncommon` | 战斗内 | [`IsaacTarotHangedMan.cs`](src/Consumables/Tarot/Upright/IsaacTarotHangedMan.cs) | 获得 1 回合无实体，并移除所有敌人当前 50% 格挡 |
| <img src="assets/images/consumables/tarot/death.png" width="48" height="48" alt="XIII - Death" /> | XIII | `5.300.14` | XIII - Death | XIII - 死神 | `Common` | 战斗内 | [`IsaacTarotDeath.cs`](src/Consumables/Tarot/Upright/IsaacTarotDeath.cs) | 对所有敌人造成 15 点伤害 |
| <img src="assets/images/consumables/tarot/temperance.png" width="48" height="48" alt="XIV - Temperance" /> | XIV | `5.300.15` | XIV - Temperance | XIV - 节制 | `Uncommon` | 战斗内（HP > 10） | [`IsaacTarotTemperance.cs`](src/Consumables/Tarot/Upright/IsaacTarotTemperance.cs) | 失去 10 点生命，获得 40 点格挡和 20 金币 |
| <img src="assets/images/consumables/tarot/the_devil.png" width="48" height="48" alt="XV - The Devil" /> | XV | `5.300.16` | XV - The Devil | XV - 恶魔 | `Uncommon` | 战斗内 | [`IsaacTarotDevil.cs`](src/Consumables/Tarot/Upright/IsaacTarotDevil.cs) | 本场战斗获得 4 点力量，战斗结束失去 8 点生命（保底 1 HP） |
| <img src="assets/images/consumables/tarot/the_tower.png" width="48" height="48" alt="XVI - The Tower" /> | XVI | `5.300.17` | XVI - The Tower | XVI - 高塔 | `Common` | 战斗内 | [`IsaacTarotTower.cs`](src/Consumables/Tarot/Upright/IsaacTarotTower.cs) | 对所有敌人造成 10 点伤害并施加 2 层易伤 |
| <img src="assets/images/consumables/tarot/the_stars.png" width="48" height="48" alt="XVII - The Stars" /> | XVII | `5.300.18` | XVII - The Stars | XVII - 星星 | `Uncommon` | 战斗内 | [`IsaacTarotStars.cs`](src/Consumables/Tarot/Upright/IsaacTarotStars.cs) | 抽 3 张牌并获得 1 点能量 |
| <img src="assets/images/consumables/tarot/the_moon.png" width="48" height="48" alt="XVIII - The Moon" /> | XVIII | `5.300.19` | XVIII - The Moon | XVIII - 月亮 | `Uncommon` | 战斗内 | [`IsaacTarotMoon.cs`](src/Consumables/Tarot/Upright/IsaacTarotMoon.cs) | 获得 2 张随机稀有度无色牌置入手牌并赋予虚无 |
| <img src="assets/images/consumables/tarot/the_sun.png" width="48" height="48" alt="XIX - The Sun" /> | XIX | `5.300.20` | XIX - The Sun | XIX - 太阳 | `Rare` | 战斗内 | [`IsaacTarotSun.cs`](src/Consumables/Tarot/Upright/IsaacTarotSun.cs) | 回复 25 点生命并对所有敌人造成 20 点伤害 |
| <img src="assets/images/consumables/tarot/judgement.png" width="48" height="48" alt="XX - Judgement" /> | XX | `5.300.21` | XX - Judgement | XX - 审判 | `Uncommon` | 仅限战斗外 | [`IsaacTarotJudgement.cs`](src/Consumables/Tarot/Upright/IsaacTarotJudgement.cs) | 召唤特殊乞丐商人，可支付不同额度金币换取消耗品、稀有卡牌或遗物 |
| <img src="assets/images/consumables/tarot/the_world.png" width="48" height="48" alt="XXI - The World" /> | XXI | `5.300.22` | XXI - The World | XXI - 世界 | `Rare` | 战斗内 | [`IsaacTarotWorld.cs`](src/Consumables/Tarot/Upright/IsaacTarotWorld.cs) | 抽 5 张牌并获得 2 点能量 |

---

## 逆位塔罗牌（22 张，`ConsumableCategory.Tarot`，`IsReversed = true`）

| 图标 | 编号 | 以撒原版 ID | 英文名 | 中文名 | 稀有度 | 使用时机 | 代码文件 | 效果说明 |
| :---: | :---: | :---: | :--- | :--- | :---: | :---: | :--- | :--- |
| <img src="assets/images/consumables/tarot/the_fool_reversed.png" width="48" height="48" alt="0 - The Fool?" /> | 0 | `5.300.56` | 0 - The Fool? | 0 - 愚者？ | `Common` | 战斗内（HP > 1） | [`IsaacTarotFoolReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotFoolReversed.cs) | 非致死失去当前 20% 生命，获得 3 张随机无色虚无牌 |
| <img src="assets/images/consumables/tarot/the_magician_reversed.png" width="48" height="48" alt="I - The Magician?" /> | I | `5.300.57` | I - The Magician? | I - 魔术师？ | `Common` | 战斗内 | [`IsaacTarotMagicianReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotMagicianReversed.cs) | 获得 3 回合反击：受攻击时对攻击者造成 8 点伤害 |
| <img src="assets/images/consumables/tarot/the_high_priestess_reversed.png" width="48" height="48" alt="II - The High Priestess?" /> | II | `5.300.58` | II - The High Priestess? | II - 女祭司？ | `Common` | 战斗内 | [`IsaacTarotHighPriestessReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotHighPriestessReversed.cs) | 连续 3 次对随机敌人造成 12 点伤害 |
| <img src="assets/images/consumables/tarot/the_empress_reversed.png" width="48" height="48" alt="III - The Empress?" /> | III | `5.300.59` | III - The Empress? | III - 女皇？ | `Common` | 战斗内 | [`IsaacTarotEmpressReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotEmpressReversed.cs) | 获得 2 力量、2 敏捷与 2 层虚弱，持续 2 回合 |
| <img src="assets/images/consumables/tarot/the_emperor_reversed.png" width="48" height="48" alt="IV - The Emperor?" /> | IV | `5.300.60` | IV - The Emperor? | IV - 皇帝？ | `Uncommon` | 战斗内 | [`IsaacTarotEmperorReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotEmperorReversed.cs) | 对所有敌人造成 25 点伤害，击杀至少 1 名敌人则得 30 金币 |
| <img src="assets/images/consumables/tarot/the_hierophant_reversed.png" width="48" height="48" alt="V - The Hierophant?" /> | V | `5.300.61` | V - The Hierophant? | V - 教皇？ | `Uncommon` | 战斗内 | [`IsaacTarotHierophantReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotHierophantReversed.cs) | 获得 2 层缓冲（Buffer） |
| <img src="assets/images/consumables/tarot/the_lovers_reversed.png" width="48" height="48" alt="VI - The Lovers?" /> | VI | `5.300.62` | VI - The Lovers? | VI - 恋人？ | `Uncommon` | 战斗内（HP > 10） | [`IsaacTarotLoversReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotLoversReversed.cs) | 失去 10 点生命，获得 3 力量和 3 层易伤（替代临时遗物效果） |
| <img src="assets/images/consumables/tarot/the_chariot_reversed.png" width="48" height="48" alt="VII - The Chariot?" /> | VII | `5.300.63` | VII - The Chariot? | VII - 战车？ | `Common` | 战斗内 | [`IsaacTarotChariotReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotChariotReversed.cs) | 本回合获得 4 点能量，但本回合无法从卡牌获得格挡 |
| <img src="assets/images/consumables/tarot/justice_reversed.png" width="48" height="48" alt="VIII - Justice?" /> | VIII | `5.300.64` | VIII - Justice? | VIII - 正义？ | `Uncommon` | 战斗内 | [`IsaacTarotJusticeReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotJusticeReversed.cs) | 触发 3 次随机资源奖励，并对自身施加 2 层虚弱 |
| <img src="assets/images/consumables/tarot/the_hermit_reversed.png" width="48" height="48" alt="IX - The Hermit?" /> | IX | `5.300.65` | IX - The Hermit? | IX - 隐者？ | `Common` | 战斗内（金币 ≥ 20） | [`IsaacTarotHermitReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotHermitReversed.cs) | 失去当前 50% 金币，每失去 10 金币得 1 格挡（上限 40） |
| <img src="assets/images/consumables/tarot/wheel_of_fortune_reversed.png" width="48" height="48" alt="X - Wheel of Fortune?" /> | X | `5.300.66` | X - Wheel of Fortune? | X - 命运之轮？ | `Uncommon` | 战斗内 | [`IsaacTarotWheelOfFortuneReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotWheelOfFortuneReversed.cs) | 等概率触发：3 力量 ／ 失去 10 生命（非致死） ／ 50 金币 ／ 抽 5 张牌 |
| <img src="assets/images/consumables/tarot/strength_reversed.png" width="48" height="48" alt="XI - Strength?" /> | XI | `5.300.67` | XI - Strength? | XI - 力量？ | `Common` | 战斗内 | [`IsaacTarotStrengthReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotStrengthReversed.cs) | 对所有敌人施加 2 层虚弱和 2 层易伤 |
| <img src="assets/images/consumables/tarot/the_hanged_man_reversed.png" width="48" height="48" alt="XII - The Hanged Man?" /> | XII | `5.300.68` | XII - The Hanged Man? | XII - 倒吊人？ | `Rare` | 战斗内 | [`IsaacTarotHangedManReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotHangedManReversed.cs) | 本场战斗每回合首张攻击牌额外重复 1 次，伤害降低 50% |
| <img src="assets/images/consumables/tarot/death_reversed.png" width="48" height="48" alt="XIII - Death?" /> | XIII | `5.300.69` | XIII - Death? | XIII - 死神？ | `Uncommon` | 战斗内 | [`IsaacTarotDeathReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotDeathReversed.cs) | 本场战斗每当敌人死亡回复 5 点生命 |
| <img src="assets/images/consumables/tarot/temperance_reversed.png" width="48" height="48" alt="XIV - Temperance?" /> | XIV | `5.300.70` | XIV - Temperance? | XIV - 节制？ | `Uncommon` | 随时（HP > 20） | [`IsaacTarotTemperanceReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotTemperanceReversed.cs) | 失去 20 点生命，获得 100 金币 |
| <img src="assets/images/consumables/tarot/the_devil_reversed.png" width="48" height="48" alt="XV - The Devil?" /> | XV | `5.300.71` | XV - The Devil? | XV - 恶魔？ | `Uncommon` | 战斗内 | [`IsaacTarotDevilReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotDevilReversed.cs) | 本场战斗获得 6 点力量，每回合结束失去 5 点生命 |
| <img src="assets/images/consumables/tarot/the_tower_reversed.png" width="48" height="48" alt="XVI - The Tower?" /> | XVI | `5.300.72` | XVI - The Tower? | XVI - 高塔？ | `Common` | 战斗内 | [`IsaacTarotTowerReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotTowerReversed.cs) | 对所有敌人造成 20 点伤害，对自己造成 5 点伤害 |
| <img src="assets/images/consumables/tarot/the_stars_reversed.png" width="48" height="48" alt="XVII - The Stars?" /> | XVII | `5.300.73` | XVII - The Stars? | XVII - 星星？ | `Uncommon` | 战斗内 | [`IsaacTarotStarsReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotStarsReversed.cs) | 生成 1 张随机稀有攻击牌与 1 张随机稀有技能牌（虚无） |
| <img src="assets/images/consumables/tarot/the_moon_reversed.png" width="48" height="48" alt="XVIII - The Moon?" /> | XVIII | `5.300.74` | XVIII - The Moon? | XVIII - 月亮？ | `Uncommon` | 战斗内 | [`IsaacTarotMoonReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotMoonReversed.cs) | 弃置所有手牌并抽取相同张数，获得 1 点能量 |
| <img src="assets/images/consumables/tarot/the_sun_reversed.png" width="48" height="48" alt="XIX - The Sun?" /> | XIX | `5.300.75` | XIX - The Sun? | XIX - 太阳？ | `Rare` | 战斗内 | [`IsaacTarotSunReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotSunReversed.cs) | 回复 15 生命，获得 30 格挡，对所有敌人造成 10 点伤害 |
| <img src="assets/images/consumables/tarot/judgement_reversed.png" width="48" height="48" alt="XX - Judgement?" /> | XX | `5.300.76` | XX - Judgement? | XX - 审判？ | `Uncommon` | 随时（金币 ≥ 20） | [`IsaacTarotJudgementReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotJudgementReversed.cs) | 失去 20 金币，获得 1 件随机以撒消耗品 |
| <img src="assets/images/consumables/tarot/the_world_reversed.png" width="48" height="48" alt="XXI - The World?" /> | XXI | `5.300.77` | XXI - The World? | XXI - 世界？ | `Rare` | 战斗内 | [`IsaacTarotWorldReversed.cs`](src/Consumables/Tarot/Reversed/IsaacTarotWorldReversed.cs) | 将弃牌堆与消耗堆洗入抽牌堆，抽 5 张牌并获得 2 能量 |

---

## 药丸系统（[`src/Consumables/Pills/`](src/Consumables/Pills)）

### 1. 胶囊颜色与局内识别机制
- **13 种标准药丸颜色**（`PillColorId` `1..13`）+ **1 种金药丸**（`PillColorId.Gold = 14`），分别对应普通与大药丸共计 **28** 个注册消耗品（[`IsaacColorPills.cs`](src/Consumables/Pills/IsaacColorPills.cs)）。
- **每局独立映射**：新开一局时由 `PillSystemManager.InitializeForNewRun` 基于 `RunState.Rng.StringSeed` 派生确定性 64 位种子，洗牌生成 `13` 种标准颜色到可用药丸效果池的一一映射，并通过 `ConsumableRunSaveData.PillColorToEffect` 与 `IdentifiedPillColors` 持久化保存与联机同步。
- **未识别与识别**：未识别药丸显示未知标题与颜色提示，首次使用后将对应颜色加入 `IdentifiedPillColors` 并刷新顶栏 `NPotion` UI，之后同局内同色普通药丸与大药丸均直接显示真实名称与效果。

### 2. 28 种胶囊外观图鉴

| 颜色配色 | 普通胶囊 | 大药丸胶囊 | 说明 |
| :--- | :---: | :---: | :--- |
| 蓝-蓝（`BlueBlue`） | <img src="assets/images/consumables/pills/pill_blue_blue.png" width="48" height="48" alt="药丸（蓝-蓝）" /> | <img src="assets/images/consumables/pills/horse_pill_blue_blue.png" width="48" height="48" alt="大药丸（蓝-蓝）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 白-蓝（`WhiteBlue`） | <img src="assets/images/consumables/pills/pill_white_blue.png" width="48" height="48" alt="药丸（白-蓝）" /> | <img src="assets/images/consumables/pills/horse_pill_white_blue.png" width="48" height="48" alt="大药丸（白-蓝）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 橙-橙（`OrangeOrange`） | <img src="assets/images/consumables/pills/pill_orange_orange.png" width="48" height="48" alt="药丸（橙-橙）" /> | <img src="assets/images/consumables/pills/horse_pill_orange_orange.png" width="48" height="48" alt="大药丸（橙-橙）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 白-白（`WhiteWhite`） | <img src="assets/images/consumables/pills/pill_white_white.png" width="48" height="48" alt="药丸（白-白）" /> | <img src="assets/images/consumables/pills/horse_pill_white_white.png" width="48" height="48" alt="大药丸（白-白）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 红斑-红（`RedDotsRed`） | <img src="assets/images/consumables/pills/pill_reddots_red.png" width="48" height="48" alt="药丸（红斑-红）" /> | <img src="assets/images/consumables/pills/horse_pill_reddots_red.png" width="48" height="48" alt="大药丸（红斑-红）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 粉-红（`PinkRed`） | <img src="assets/images/consumables/pills/pill_pink_red.png" width="48" height="48" alt="药丸（粉-红）" /> | <img src="assets/images/consumables/pills/horse_pill_pink_red.png" width="48" height="48" alt="大药丸（粉-红）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 蓝-灰蓝（`BlueCadetBlue`） | <img src="assets/images/consumables/pills/pill_blue_cadetblue.png" width="48" height="48" alt="药丸（蓝-灰蓝）" /> | <img src="assets/images/consumables/pills/horse_pill_blue_cadetblue.png" width="48" height="48" alt="大药丸（蓝-灰蓝）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 黄-橙（`YellowOrange`） | <img src="assets/images/consumables/pills/pill_yellow_orange.png" width="48" height="48" alt="药丸（黄-橙）" /> | <img src="assets/images/consumables/pills/horse_pill_yellow_orange.png" width="48" height="48" alt="大药丸（黄-橙）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 橙斑-白（`OrangeDotsWhite`） | <img src="assets/images/consumables/pills/pill_orangedots_white.png" width="48" height="48" alt="药丸（橙斑-白）" /> | <img src="assets/images/consumables/pills/horse_pill_orangedots_white.png" width="48" height="48" alt="大药丸（橙斑-白）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 白-天蓝（`WhiteAzure`） | <img src="assets/images/consumables/pills/pill_white_azure.png" width="48" height="48" alt="药丸（白-天蓝）" /> | <img src="assets/images/consumables/pills/horse_pill_white_azure.png" width="48" height="48" alt="大药丸（白-天蓝）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 黑-黄（`BlackYellow`） | <img src="assets/images/consumables/pills/pill_black_yellow.png" width="48" height="48" alt="药丸（黑-黄）" /> | <img src="assets/images/consumables/pills/horse_pill_black_yellow.png" width="48" height="48" alt="大药丸（黑-黄）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 白-黑（`WhiteBlack`） | <img src="assets/images/consumables/pills/pill_white_black.png" width="48" height="48" alt="药丸（白-黑）" /> | <img src="assets/images/consumables/pills/horse_pill_white_black.png" width="48" height="48" alt="大药丸（白-黑）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 白-黄（`WhiteYellow`） | <img src="assets/images/consumables/pills/pill_white_yellow.png" width="48" height="48" alt="药丸（白-黄）" /> | <img src="assets/images/consumables/pills/horse_pill_white_yellow.png" width="48" height="48" alt="大药丸（白-黄）" /> | 每局随机对应 1 种药丸效果；大药丸共享识别且效果翻倍／强化 |
| 金药丸（`Gold`） | <img src="assets/images/consumables/pills/pill_gold.png" width="48" height="48" alt="金药丸" /> | <img src="assets/images/consumables/pills/horse_pill_gold.png" width="48" height="48" alt="大金药丸" /> | 从全部 48 种可用药丸效果池确定性随机触发并可连续使用（默认每次 35% 概率消失，最多 8 次） |

### 3. 金药丸与大金药丸（[`GoldPillConfig.cs`](src/Consumables/Pills/GoldPillConfig.cs)）
- 从全部 **48** 种已实现药丸效果池中确定性随机抽取 1 种执行（不要求出现在当前局 13 色映射中），禁止递归触发自身。
- 每次使用后按 `GoldPillConfig.VanishChancePerUse`（默认 `0.35f`）判定是否消失，并受 `MinUsesBeforeVanish = 1` 与 `MaxConsecutiveUses = 8` 约束；未消失时自动放回原药水槽并保留 `GoldUsesCount` 存档。
- 支持大金药丸（`IsaacHorsePillGold`），触发对应效果的大药丸版本。

### 4. 50 种标准药丸完整清单（`PillEffectId` `0..49`）

| 唯一 ID | 英文名称 | 中文名称 | 原版效果说明 | 尖塔移植效果 | 极性 | 大药丸版 | 数值配置 ／ 大药丸数值 | 所需属性系统 | 触发时机 | 联机同步要求 | 实现状态 |
| :---: | :--- | :--- | :--- | :--- | :---: | :---: | :--- | :--- | :--- | :--- | :---: |
| `0` | Bad Gas | 剧毒臭屁 | 释放毒屁云使周围敌人中毒 | 对所有敌人施加 3 层中毒 | 正面 | 有 | 3 层中毒 ／ 大药丸 5 层 | `PoisonPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `1` | Bad Trip | 过激幻觉 | 扣 1 心，致死时改回满红心 | 失去 6 生命；若会死亡则回满生命 | 负面 | 有 | 6 伤害 ／ 大药丸 12 伤害 | `HP` | 随时可用 | 随 `UsePotionAction` 同步 | 已实现 |
| `2` | Balls of Steel | 钢铁双蛋 | 获得 2 颗魂心 | 获得 12 点格挡 | 正面 | 有 | 12 格挡 ／ 大药丸 24 格挡 | `Block` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `3` | Bombs are Key | 炸弹变钥匙 | 交换炸弹与钥匙数量 | 暂缓（项目无炸弹与钥匙资源系统，不虚构转换） | 中性 | 有 | — | Bombs ／ Keys（缺失） | — | 不参与抽取 | **暂缓** |
| `4` | Explosive Diarrhea | 爆炸性腹泻 | 脚下连续生成 5 颗点燃炸弹 | 对所有敌人造成 8 点伤害，连续触发 3 次 | 中性 | 有 | 8x3 ／ 大药丸 10x5 | `Damage` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `5` | Full Health | 体力回满 | 回满所有红心容器 | 恢复全部生命 | 正面 | 有 | 满血 ／ 大药丸满血 +12 格挡 | `HP` ／ `Block` | 随时可用 | 随 `UsePotionAction` 同步 | 已实现 |
| `6` | Health Down | 体力下降 | 减少 1 红心容器，不足转 Health Up | 最大生命 -5；无法安全维持当前生命时改为 +5 | 负面 | 有 | -5 ／ 大药丸 -10（反转 +5／+10） | `MaxHp` | 随时可用 | 随 `UsePotionAction` 同步 | 已实现 |
| `7` | Health Up | 体力上升 | 增加 1 红心容器并回 1 血 | 最大生命 +5，同时恢复 5 点生命 | 正面 | 有 | +5／+5 ／ 大药丸 +10／+10 | `MaxHp` | 随时可用 | 随 `UsePotionAction` 同步 | 已实现 |
| `8` | I Found Pills | 我找到枚怪药 | 纯外观变化，无战斗效果 | 无战斗效果，播放经典表情与原版语音 | 中性 | 无 | 纯外观（大药丸播对应大脸） | 无 | 随时可用 | 随 `UsePotionAction` 同步 | 已实现 |
| `9` | Puberty | 青春期 | 外观成长，3 次触发成人套装 | 最大生命 +3；每局累计 3 次额外 +5 最大生命 | 正面 | 无 | +3（第 3 次额外 +5） | `MaxHp` ／ `PubertyUseCount` | 随时可用 | 计数随 `ConsumablePlayerSaveData` 同步 | 已实现 |
| `10` | Pretty Fly | 漂亮苍蝇 | 获得 1 只环绕苍蝇 | 获得 10 格挡，下回合开始再得 5 格挡 | 正面 | 有 | 10+5 ／ 大药丸 20+10 | `BlockNextTurnPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `11` | Range Down | 射程下降 | 射程下降 | 本场战斗攻击伤害 -2 | 负面 | 有 | -2 ／ 大药丸 -4 | `PillRangeDamagePower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `12` | Range Up | 射程上升 | 射程上升 | 本场战斗攻击伤害 +2 | 正面 | 有 | +2 ／ 大药丸 +4 | `PillRangeDamagePower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `13` | Speed Down | 移速下降 | 移速下降 | 获得 1 层虚弱，持续 2 回合 | 负面 | 有 | 2 层（2 回合） ／ 大药丸 4 层 | `WeakPower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `14` | Speed Up | 移速上升 | 移速上升 | 获得 1 层敏捷，持续 2 回合 | 正面 | 有 | 1 敏捷 2 回合 ／ 大药丸 2 敏捷 | `DexterityPower` ／ `PillTempStatTrackerPower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `15` | Tears Down | 射速下降 | 射速下降 | 下回合少抽 1 张牌，并立即获 1 能量补偿 | 负面 | 有 | -1 抽牌+1 能量 ／ 大药丸 -2+2 | `PillTearsDownPower` ／ `Energy` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `16` | Tears Up | 射速上升 | 射速上升 | 下回合多抽 1 张牌 | 正面 | 有 | +1 抽牌 ／ 大药丸 +2 抽牌 | `DrawCardsNextTurnPower` | 下回合抽牌 | 随 `UsePotionAction` 同步 | 已实现 |
| `17` | Luck Down | 运气下降 | 幸运下降 | 下 1 次卡牌／遗物奖励品质下降 | 负面 | 有 | -1 次 ／ 大药丸 -2 次 | `PendingRewardQualityBias` | 随时可用 | 随 `ConsumablePlayerSaveData` 同步 | 已实现 |
| `18` | Luck Up | 运气上升 | 幸运上升 | 下 1 次卡牌／遗物奖励品质提升 | 正面 | 有 | +1 次 ／ 大药丸 +2 次 | `PendingRewardQualityBias` | 随时可用 | 随 `ConsumablePlayerSaveData` 同步 | 已实现 |
| `19` | Telepills | 传送胶囊 | 随机传送至本层其他房间 | 在当前章节地图随机传送到另一非 Boss 节点 | 中性 | 无 | 本章全图非 Boss 随机选点 | `ActMap` ／ `EnterMapCoordInternal` | 战斗外可用 | 确定性 RNG 选点同步传送 | 已实现 |
| `20` | 48 Hour Energy! | 48小时能量！ | 掉落 1~2 节电池 | 获得 2 点能量 | 正面 | 有 | +2 能量 ／ 大药丸 +3 能量 | `Energy` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `21` | Hematemesis | 呕血 | 生命降为 1 心并掉 1~4 红心 | 失去当前生命 30%（至少留 1 HP），获得 2 能量 | 中性 | 有 | 30%->2 能量 ／ 大药丸 50%->3 能量 | `HP` ／ `Energy` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `22` | Paralysis | 麻痹 | 短暂无法移动 | 所有敌人获得 2 层虚弱；下回合少抽 1 张牌 | 负面 | 有 | 2 虚弱+-1 抽 ／ 大药丸 3 虚弱+-2 抽 | `WeakPower` ／ `PillTearsDownPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `23` | I can see forever! | 我能永远看清！ | 打开本层隐藏房间门 | 暂缓（STS2 未知节点进入时动态掷骰，无预生成隐藏信息） | 正面 | 有 | — | Map Hidden Room（缺失） | — | 不参与抽取 | **暂缓** |
| `24` | Pheromones | 信息素 | 魅惑房间内所有敌人 | 所有敌人 2 层虚弱，最高 HP 非 Boss 跳过下回合（全 Boss 则额外 2 虚弱） | 正面 | 有 | 2 虚弱+晕 1 ／ 大药丸 3 虚弱+全非 Boss 晕 | `WeakPower` ／ `CreatureCmd.Stun` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `25` | Amnesia | 失忆症 | 遗忘诅咒隐藏地图 | 本场战斗隐藏敌人意图，持续 2 回合 | 负面 | 无 | 隐藏 2 回合 | `PillAmnesiaPower` ／ `NCreature` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `26` | Lemon Party | 柠檬派对 | 生成大范围尿液水渍 | 对所有敌人造成 8 点伤害，施加 3 层中毒 | 正面 | 有 | 8 伤+3 毒 ／ 大药丸 15 伤+5 毒 | `Damage` ／ `PoisonPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `27` | R U A Wizard? | 你是巫师吗？ | 斜向发射泪弹 | 接下来 2 回合攻击随机选择敌人目标 | 负面 | 有 | 2 回合 ／ 大药丸 3 回合 | `PillWizardPower` | 攻击前重定向 | 确定性 `PillSystemManager` RNG | 已实现 |
| `28` | Percs! | 止痛药！ | 本房间受伤减半 | 本场战斗前 2 次受到的攻击伤害减半 | 正面 | 有 | 2 次减半 ／ 大药丸 5 次减半 | `PillPercsPower` | 战斗内受击 | 随 `UsePotionAction` 同步 | 已实现 |
| `29` | Addicted! | 上瘾！ | 本房间受到双倍伤害 | 受到攻击伤害 +50%，造成攻击伤害 +25% | 负面 | 有 | +50%受／+25%攻 ／ 大药丸 +100%受／+50%攻 | `PillAddictedPower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `30` | Re-Lax | 放-松 | 持续拉出大便 | 对所有敌人造成 6 点伤害并施加 1 层虚弱 | 中性 | 有 | 6+1 虚弱 ／ 大药丸 12+2 虚弱 | `Damage` ／ `WeakPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `31` | ??? | ??? | 触发迷宫诅咒 | 下场战斗开始随机获 1 项负面与 1 项正面效果 | 负面 | 有 | 1 对 ／ 大药丸 2 对 | `OnBeforeCombatStartAsync` | 下场战斗开始 | 确定性 RNG + SaveData | 已实现 |
| `32` | One makes you larger | 变大胶囊 | 体型变大 | 本场战斗力量 +2，受到攻击伤害 +2 | 中性 | 有 | +2／+2 ／ 大药丸 +4／+4 | `StrengthPower` ／ `PillLargerVulnerabilityPower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `33` | One makes you small | 变小胶囊 | 体型缩小 | 本场战斗敏捷 +2，力量 -1 | 中性 | 有 | +2／-1 ／ 大药丸 +4／-2 | `DexterityPower` ／ `StrengthPower` | 战斗内生效 | 随 `UsePotionAction` 同步 | 已实现 |
| `34` | Infested! | 大量滋生！ | 生成最多 3 只蓝蜘蛛 | 召唤 3 只蜘蛛，每只对随机敌人造成 4 伤害 | 正面 | 有 | 3x4 ／ 大药丸 6x4 | `Damage` | 战斗内使用 | 确定性 RNG 选目标 | 已实现 |
| `35` | Infested? | 大量滋生？ | 按敌人数生成蓝蜘蛛 | 每名敌人对随机敌人造成 4 伤害（最多 5 次） | 正面 | 有 | min(n,5)x4 ／ 大药丸 min(2n,10)x4 | `Damage` | 战斗内使用 | 确定性 RNG 选目标 | 已实现 |
| `36` | Power Pill! | 大力丸！ | 短暂无敌并碰撞杀敌 | 获得 1 回合无实体，对所有敌人造成 10 点伤害 | 正面 | 有 | 1 无实体+10 伤 ／ 大药丸 +20 伤 | `IntangiblePower` ／ `Damage` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `37` | Retro Vision | 复古视野 | 画面复古像素滤镜 | 触发短暂复古像素滤镜，无战斗效果 | 负面 | 无 | 2.5s 视觉滤镜 | 无 | 随时可用 | 纯客户端表现 | 已实现 |
| `38` | Friends Till The End! | 好朋友一辈子！ | 生成 3 只蓝苍蝇 | 对随机敌人造成 4 点伤害，触发 3 次 | 正面 | 有 | 3x4 ／ 大药丸 12x4 | `Damage` | 战斗内使用 | 确定性 RNG 选目标 | 已实现 |
| `39` | X-Lax | 泻药 | 留下滑溜水渍 | 对所有敌人施加 2 层虚弱 | 负面 | 有 | 2 层虚弱 ／ 大药丸 4 层 | `WeakPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `40` | Something's wrong... | 哪里不对… | 留下减速黑液 | 对所有敌人施加 2 层虚弱，持续 2 回合 | 中性 | 有 | 2 层虚弱 ／ 大药丸 3 层 | `WeakPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `41` | I'm Drowsy... | 好困… | 全屏减速敌人 | 对所有敌人施加 2 层虚弱和 1 层易伤，持续 2 回合 | 中性 | 有 | 2 虚弱+1 易伤 ／ 大药丸 3+2 | `WeakPower` ／ `VulnerablePower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `42` | I'm Excited!!! | 好兴奋！！！ | 全屏敌人加速 | 获得 1 能量，所有敌人获得 1 力量持续 2 回合 | 中性 | 有 | 1 能量+1 敌攻 ／ 大药丸 2 能量+2 敌攻 | `Energy` ／ `PillTempStatTrackerPower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `43` | Gulp! | 咕噜！ | 吞下饰品变永久被动 | 吞下当前装备饰品使其永久生效；无饰品则无效果 | 正面 | 有 | 吞噬饰品 ／ 大药丸额外 +5 最大生命 | `TrinketManager` ／ `MaxHp` | 随时可用 | `SwallowedTrinkets` 随网络同步 | 已实现 |
| `44` | Horf! | 呕！ | 向前射出吐根爆炸泪弹 | 对随机敌人造成 25 点伤害 | 中性 | 有 | 25 伤害 ／ 大药丸 40 伤害 | `Damage` | 战斗内使用 | 确定性 RNG 选目标 | 已实现 |
| `45` | Feels like I'm walking on sunshine! | 感觉像漫步在阳光下！ | 短暂无敌 | 获得 1 回合无实体 | 正面 | 有 | 1 回合 ／ 大药丸 2 回合 | `IntangiblePower` | 战斗内使用 | 随 `UsePotionAction` 同步 | 已实现 |
| `46` | Vurp! | 嗝！ | 复制上一颗药丸 | 重复上一颗使用过的药丸，禁止递归 | 正面 | 有 | 普通强度 ／ 大药丸保留大药丸强度 | `LastUsedPillEffectId` | 随时可用 | 历史随 `ConsumablePlayerSaveData` 同步 | 已实现 |
| `47` | Shot Speed Down | 弹速下降 | 弹速下降 | 下一次攻击伤害降低 25% | 负面 | 有 | -25% ／ 大药丸 -50% | `PillShotSpeedDownPower` | 下一次攻击 | 随 `UsePotionAction` 同步 | 已实现 |
| `48` | Shot Speed Up | 弹速上升 | 弹速上升 | 下一次攻击伤害提高 25% | 正面 | 有 | +25% ／ 大药丸 +50% | `PillShotSpeedUpPower` | 下一次攻击 | 随 `UsePotionAction` 同步 | 已实现 |
| `49` | Experimental Pill | 实验性胶囊 | 随机一升一降 | 随机一项属性 +2，另一项不同属性 -2（持续本场战斗） | 中性 | 有 | +2／-2 ／ 大药丸 +4／-4 | `StrengthPower` ／ `DexterityPower` ／ `PillRangeDamagePower` | 战斗内使用 | 确定性 RNG 选两项不同属性 | 已实现 |
