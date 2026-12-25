# BindingOfTheSpire 消耗品系统补全实现与验收报告（Phase 5）

---

## 一、原版候选清单总数及版本依据

- **版本依据**：本地《以撒的结合：忏悔》（*The Binding of Isaac: Repentance*）**v1.7.9b**（`E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`），严格以 `changelog.txt`、`Repentogon/resources/scripts/enums.lua`、`resources/pocketitems.xml` 与 `resources/sounds.xml` 为准，未混入 Repentance+ 内容。
- **原版消耗品候选总数**：
  - `Card` 枚举（`1..97`，`NUM_CARDS = 98`）共 **97** 项：正位塔罗牌 22 + 逆位塔罗牌 22 + 扑克牌 10 + 特殊卡牌 12 + 符文 11 + 灵魂石 17 + 其他特殊消耗品 3。
  - `PillEffect` 枚举（`0..49`）共 **50** 种药丸效果（对应 28 个胶囊颜色/大药丸/金药丸模型）。

---

## 二、项目原有实现数量（严格保留，零改动）

- **塔罗牌**：**44** 张（22 张正位 + 22 张逆位），全部保留原文件、原效果、原数值及中英本地化。
- **药丸模型 / 效果**：**28** 个胶囊模型 / **48** 种已实现效果（另有 2 种不适用效果显式标注 `Deferred`），全部保留原实现。
- **既有注册合计**：**72** 个消耗品模型（已通过 `git diff HEAD -- src/Consumables/Tarot src/Consumables/Pills` 与 JSON 存量键比对验证 **0 处修改**）。

---

## 三、本次新增数量（53 项，100% 补齐）

本次在 `ConsumableRegistry.RegisterAll()` 新增注册 **53** 个消耗品模型（总注册量由 **72** 增至 **125**）：

| 分类 | 新增数量 | 分类枚举 | 状态 |
|---|---:|---|---|
| 符文（Runes） | 11 | `ConsumableCategory.Rune` (`2`) | 已全部实现与注册 |
| 灵魂石（Soul Stones） | 17 | `ConsumableCategory.SoulStone` (`5`) | 已全部实现与注册 |
| 其他特殊消耗品 | 3 | `ConsumableCategory.Special` (`3`) | 已全部实现与注册 |
| 扑克牌 | 10 | `ConsumableCategory.Card` (`0`) | 已全部实现与注册 |
| 特殊卡牌 | 12 | `ConsumableCategory.Card` (`0`) | 已全部实现与注册 |
| **合计** | **53** | — | **100% 完成代码与资源集成** |

---

## 四、仍未实现的内容

- **卡牌 / 符文 / 灵魂石 / 其他特殊消耗品（97 项）**：**0 项未实现**（97 / 97 全部覆盖）。
- **药丸效果（50 项）**：仅原有 **2 项**因游戏机制不存在而维持 `不适用于当前游戏版本`（`PillImplementationStatus.Deferred`）：
  1. `3 - Bombs are Key`（STS2 无炸弹与钥匙资源系统）。
  2. `23 - I can see forever!`（STS2 地图全显且 `?` 房间进入时动态掷骰，无预生成隐藏房间）。

---

## 五、每项实现的代码位置

### 5.1 共享框架与系统扩展
- 分类枚举：[ConsumableCategory.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/ConsumableCategory.cs)（新增 `SoulStone = 5`）
- 基类扩展：[IsaacConsumable.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/IsaacConsumable.cs)（`ExcludeFromRandomMimic`、`VoiceoverPckPath`、`EmbeddedUseSfx`、`CanMimicExecuteInCurrentState`、`ExecuteMimicAsync`、`OnAfterConsumedAsync`）
- 共享效果原语：[ConsumableHelpers.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/ConsumableHelpers.cs)（临时属性、多段随机伤害、随机消耗/同稀有度转换、临时无色/普通攻击/稀有牌生成、Ehwaz 跳格、`Jera` 克隆检索、递归深度保护 `TryExecuteMimicConsumableAsync`）
- 生命周期与商店债务结算：[ConsumableManager.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/ConsumableManager.cs)（多分类音效/念白去重、`LastUsedConsumableId` 记录、`OnAfterRoomEnteredAsync` 商店清偿）
- 存档与联机字段：[ConsumableSaveData.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/ConsumableSaveData.cs)（`CreditCardDebt`、`LastUsedConsumableId` 及 JSON / `PacketWriter` / `PacketReader` 序列化）
- 补丁与掉落池均衡：[ConsumablePotionPatch.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Patches/ConsumablePotionPatch.cs)（`AfterRoomEnteredPatch`、`OnAfterConsumedAsync` 后置调用、`PotionFactoryCreateRandomPotionsPatch` 非药丸池按分类均衡抽取）
- 注册表：[ConsumableRegistry.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Consumables/ConsumableRegistry.cs)（注册全部 125 个消耗品）
- 调试控制台命令：[ConsumableConsoleCmd.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Commands/ConsumableConsoleCmd.cs)（`consumable verify | list | give`）

### 5.2 新增 Powers 与图标映射
- [SoulOfSamsonPower.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Powers/SoulOfSamsonPower.cs)
- [SoulOfLazarusPower.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Powers/SoulOfLazarusPower.cs)
- [SoulOfTheLostVulnPower.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Powers/SoulOfTheLostVulnPower.cs)
- [SoulOfBethanyPower.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Powers/SoulOfBethanyPower.cs)
- [GetOutOfJailBossDebuffPower.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Powers/GetOutOfJailBossDebuffPower.cs)
- 图标注册：[PowerIconPatch.cs](file:///d:/Application/0_Myprojects/BindingOfTheSpire/src/Patches/PowerIconPatch.cs)；本地化：[powers.json (zhs)](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/localization/zhs/powers.json)、[powers.json (eng)](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/localization/eng/powers.json)

### 5.3 符文（11 种，`src/Consumables/Runes/`）
- 基类：`IsaacRuneConsumable.cs`
- 实现：`IsaacRuneHagalaz.cs`、`IsaacRuneJera.cs`、`IsaacRuneEhwaz.cs`、`IsaacRuneDagaz.cs`、`IsaacRuneAnsuz.cs`、`IsaacRunePerthro.cs`、`IsaacRuneBerkano.cs`、`IsaacRuneAlgiz.cs`、`IsaacRuneBlank.cs`、`IsaacRuneBlack.cs`、`IsaacRuneShard.cs`

### 5.4 灵魂石（17 种，`src/Consumables/Souls/`）
- 基类：`IsaacSoulStoneConsumable.cs`
- 实现：`IsaacSoulOfIsaac.cs`、`IsaacSoulOfMagdalene.cs`、`IsaacSoulOfCain.cs`、`IsaacSoulOfJudas.cs`、`IsaacSoulOfBlueBaby.cs`、`IsaacSoulOfEve.cs`、`IsaacSoulOfSamson.cs`、`IsaacSoulOfAzazel.cs`、`IsaacSoulOfLazarus.cs`、`IsaacSoulOfEden.cs`、`IsaacSoulOfTheLost.cs`、`IsaacSoulOfLilith.cs`、`IsaacSoulOfTheKeeper.cs`、`IsaacSoulOfApollyon.cs`、`IsaacSoulOfTheForgotten.cs`、`IsaacSoulOfBethany.cs`、`IsaacSoulOfJacobAndEsau.cs`

### 5.5 其他特殊消耗品（3 种，`src/Consumables/Special/`）
- 基类：`IsaacSpecialConsumable.cs`
- 实现：`IsaacSpecialDiceShard.cs`、`IsaacSpecialEmergencyContact.cs`、`IsaacSpecialCrackedKey.cs`

### 5.6 扑克牌（10 张）与特殊卡牌（12 张）（`src/Consumables/Cards/`）
- 基类：`IsaacStandardCardConsumable.cs`（继承既有 `IsaacCardConsumable`）
- 扑克牌：`IsaacCardTwoOfClubs.cs`、`IsaacCardTwoOfDiamonds.cs`、`IsaacCardTwoOfSpades.cs`、`IsaacCardTwoOfHearts.cs`、`IsaacCardAceOfClubs.cs`、`IsaacCardAceOfDiamonds.cs`、`IsaacCardAceOfSpades.cs`、`IsaacCardAceOfHearts.cs`、`IsaacCardJoker.cs`、`IsaacCardQueenOfHearts.cs`
- 特殊卡牌：`IsaacCardChaosCard.cs`、`IsaacCardCreditCard.cs`、`IsaacCardRulesCard.cs`、`IsaacCardAgainstHumanity.cs`、`IsaacCardSuicideKing.cs`、`IsaacCardGetOutOfJail.cs`、`IsaacCardQuestionMark.cs`、`IsaacCardHolyCard.cs`、`IsaacCardHugeGrowth.cs`、`IsaacCardAncientRecall.cs`、`IsaacCardEraWalk.cs`、`IsaacCardWildCard.cs`

---

## 六、资源使用情况（100% 来自本地原版游戏文件）

- **图标（53 张 `128x128` 透明 RGBA PNG，全部嵌入 `BindingOfTheSpire.dll` 并打包进 `BindingOfTheSpire.pck`）**：
  - `assets/images/consumables/runes/`（11 张，来源 `ui_cardspills.png`，附 [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/images/consumables/runes/SOURCES.md)）
  - `assets/images/consumables/souls/`（17 张，来源 `ui_cardspills.png`，附 [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/images/consumables/souls/SOURCES.md)）
  - `assets/images/consumables/special/`（3 张，来源 `ui_cardfronts.png` 与 `pickup_017_card.png`，附 [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/images/consumables/special/SOURCES.md)）
  - `assets/images/consumables/cards/`（22 张，来源 `ui_cardfronts.png`，附 [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/images/consumables/cards/SOURCES.md)）
- **音频（52 段无损原版念白 WAV + 1 段内嵌灵魂石拾取音效 `assets/embedded/soul_stone_use.wav`）**：
  - `assets/audio/runes/`（10 段 WAV + [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/audio/runes/SOURCES.md)；`Blank Rune` 原版无独立念白，跟随触发的普通符文播放）
  - `assets/audio/souls/`（17 段 WAV + [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/audio/souls/SOURCES.md)）
  - `assets/audio/special/`（3 段 WAV + [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/audio/special/SOURCES.md)）
  - `assets/audio/cards/`（22 段 WAV + [SOURCES.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/assets/audio/cards/SOURCES.md)）
- **构建与打包产物**：
  - `dotnet build BindingOfTheSpire.csproj -c Release`：通过（0 错误），产物 `bin/Release/net9.0/BindingOfTheSpire.dll`。
  - `python tools/build_pck.ps1 --base "E:\Application\steam\steamapps\common\Slay the Spire 2\mods\BindingOfTheSpire\BindingOfTheSpire.pck" --output "bin/Release/BindingOfTheSpire.pck"`：通过（Godot 4.5.1 PCK v3，1300 条目，545 项覆盖资源并完成 MD5 与 JSON 校验）。

---

## 七、联机同步与测试结果

### 7.1 已完成的自动化验证（真实执行并通过）
1. **编译与产物验证**：`dotnet build BindingOfTheSpire.csproj -c Release` 退出码 `0`；`tools/build_pck.ps1` 打包及 MD5/JSON 校验通过。
2. **类与注册表全量反射校验**（独立 .NET 9 验证程序加载 `BindingOfTheSpire.dll` + `sts2.dll`）：
   - `IsaacConsumable` 具体子类总数 **125** 个，`ConsumableRegistry.RegisterAll()` 中 `Register<T>()` 唯一调用 **125** 个，零遗漏零重复。
3. **资源与内嵌清单校验**：
   - 53 个新消耗品 PNG 图标在磁盘与 `BindingOfTheSpire.dll` 内嵌资源（`BindingOfTheSpire.assets.consumables.*`）全部存在；`soul_stone_use.wav` 内嵌存在；52 个新 WAV 念白全部通过 RIFF/WAVE 头校验。
4. **本地化完整性与存量非回归校验**：
   - `zhs/potions.json` 与 `eng/potions.json` 各 **484** 个键（原有 372 个键 **0 处变更**）；`zhs/powers.json` 与 `eng/powers.json` 各 **115** 个键（原有 100 个键 **0 处变更**）。
   - `src/Consumables/Tarot` 与 `src/Consumables/Pills` `git diff HEAD` 为空。

### 7.2 联机同步机制核查与待实机验证项
- **已验证的架构机制**：
  - 全部消耗品执行走 STS2 原版 `UsePotionAction` + `ActionQueueSynchronizer` 锁步广播，确保多客户端同序结算。
  - 随机结果全部采用 `ConsumableHelpers.GetDeterministicRng(Owner)`（战斗内 `CombatPotionGeneration`，战斗外 `PlayerRng.Rewards`），客户端无独立 `System.Random`。
  - 地图跳格（`Ehwaz`）沿用 `Telepills` 已验证方案：确定性选点 + 仅 `Host` / `Singleplayer` 入队 `MoveToMapCoordAction`。
  - 音效/念白播放在 `ConsumableManager.OnConsumableUsedSuccessfully` 中通过 `(GameAction, IsaacConsumable)` 去重。
  - `CreditCardDebt` 与 `LastUsedConsumableId` 均已接入 `ConsumablePlayerSaveData` 的 `IPacketSerializable` 及 `BindingOfTheSpire.SyncSoulHeartToClientsIfHost()` 广播。
- **需实机游戏启动验收的项目（本环境未启动游戏客户端与多人房间）**：
  - 建议将 `bin/Release/net9.0/BindingOfTheSpire.dll` 与 `bin/Release/BindingOfTheSpire.pck` 部署至游戏 `mods/BindingOfTheSpire/` 后，使用控制台命令 `consumable verify`、`consumable give <ID>` 进行实机单人/双人联机冒烟测试（重点复测 `Ehwaz` 跳节点联机同步、`SoulOfLazarusPower` 致死复活、`CreditCard` 商店扣款、`Jera` 满槽克隆、`WildCard`/`?Card` 跨槽触发）。

---

## 八、存档测试结果

- **已验证**：`ConsumableRunSaveData`（含新增字段 `CreditCardDebt`、`LastUsedConsumableId` 及槽位列表 `Slots`）已通过 `MyJsonContext.Default.ConsumableRunSaveData` 序列化/反序列化往返测试，数据完全还原，且新字段在读取旧版存档时可安全默认为 `0` / `null`，保持向后兼容。
- **待实机验证**：游戏内保存退回主菜单再读档后，药水槽图标、`CreditCardDebt` 及 `LastUsedConsumableId` 恢复状态。

---

## 九、已知问题与边界说明

1. **`tools/build_pck.ps1` 运行环境要求**：`tools/build_pck.ps1` 已兼容 Windows PowerShell 5.1 与 PowerShell 7（`pwsh`），可直接独立从 `assets/` 生成 Godot 4.5.1 PCK v3。
2. **`IsaacCardChaosCard` / `IsaacCardGetOutOfJail` 被随机类消耗品触发时**：因为 `Wild Card` / `? Card` 自身为 `TargetType.Self`，触发单体目标类消耗品时目标参数为 `null`，已在上述两张卡的 `OnExecuteAsync` 内做了“无显式目标时使用确定性 RNG 从存活敌人中选敌”的安全兜底。
3. **`Credit Card` 局末结算说明**：按设计“如果没有进入商店，则在本局结束时结算”；在 STS2 机制中本局结束即销毁金币状态，债务字段随 Run 存档重置自然清零；若进入下一商店则优先扣减至多 75 金币。

---

## 十、后续优化建议

1. 部署 `bin/Release/net9.0/BindingOfTheSpire.dll` 与 `bin/Release/BindingOfTheSpire.pck` 到本地 STS2 Mod 目录进行一轮实机控制台验收。
2. 如希望为 `Rules Card` 扩充更多彩蛋提示语，可在 `IsaacCardRulesCard.HintKeys` 与 `potions.json` 中直接追加 `ISAAC_RULES_HINT_*` 条目。
3. 可考虑为 `Chaos Card` 或 `Soul of Azazel` 后续补充原版提取的专属特效/音效增强反馈。
