# BindingOfTheSpire 消耗品系统现状审计报告（Phase 0）

> 本文档为 **Phase 0 只读审计交付物**，严格基于项目实际源码、资源文件、构建配置及本地《以撒的结合：忏悔》原版游戏数据核验编写，未对任何源码或现有消耗品配置进行修改。

---

## 一、审计结论总览

### 1.1 核对基准版本
- **本地原版参照**：`E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`
  - 版本：`changelog.txt` 顶部记录为 **v1.7.9b**（《以撒的结合：忏悔》Repentance，非 Repentance+）。
  - 枚举依据：`Repentogon\resources\scripts\enums.lua`
    - `Card` 枚举范围：`1..97`（`NUM_CARDS = 98`），共 **97** 种卡牌/符文/灵魂石/特殊消耗品，不含 Repentance+ 专属新增条目。
    - `PillEffect` 枚举范围：`0..49`，共 **50** 种标准药丸效果。

### 1.2 项目现状核验结论
1. **当前已注册消耗品模型总数：72 个**（全部在 `ConsumableRegistry.RegisterAll()` 中注册至 STS2 `SharedPotionPool`）：
   - **塔罗牌：44 张**（22 张正位 `5.300.1..22` + 22 张逆位 `5.300.56..77`）。**注意：项目实际已完整实现 44 张全套正/逆位塔罗牌，而非开发指导书背景中提及的 42 张。**
   - **药丸：28 个胶囊模型**（13 种普通颜色 + 13 种大药丸颜色 + 1 种金药丸 + 1 种大金药丸），对应 50 种原版药丸效果，其中 **48 种已完整实现**、**2 种不适用于当前游戏版本**（显式标记为 `PillImplementationStatus.Deferred`，不参与颜色映射与金药丸随机池）。
   - **扑克牌（10 张）：0 / 10**（尚未实现）。
   - **特殊卡牌（12 张）：0 / 12**（尚未实现）。
   - **符文（11 种）：0 / 11**（尚未实现）。
   - **灵魂石（17 种）：0 / 17**（尚未实现）。
   - **其他特殊消耗品（3 种）：0 / 3**（尚未实现）。
2. **关于 `src/Cards/Reversed*.cs` 的独立性澄清**：
   - 项目中 `src/Cards/Reversed*.cs`（22 个文件）及 `src/Entities/Cards/ReversedTarotCards.cs` 是注册在 `TokenCardPool` 中、仅供遗物 `DeckOfCards` 在战斗中生成手牌的**战斗手牌衍生物**（继承 `CardModel`）。
   - 它们与基于 `PotionModel` 药水槽的消耗品系统（`src/Consumables`）相互独立，不属于本次需要修改、覆盖或重复实现的消耗品对象。

### 1.3 分类汇总表

| 分类 | 原版总数（Repentance v1.7.9b） | 当前状态统计 | 代码位置 | 是否需要开发 |
|---|---:|---|---|---|
| 塔罗牌（正位 + 逆位） | 44 张（22 正 + 22 逆） | **44 / 44 已完整实现** | `src/Consumables/Tarot/`（`Upright/`、`Reversed/`） | 否 |
| 普通卡牌（扑克牌） | 10 张 | **0 / 10 尚未实现** | 仅存在基类 `src/Consumables/Cards/IsaacCardConsumable.cs` | 待用户确认（设计表已附） |
| 特殊卡牌 | 12 张 | **0 / 12 尚未实现** | 无（可使用 `IsaacCardConsumable`） | 待用户确认（设计表已附） |
| 符文（Runes） | 11 种 | **0 / 11 尚未实现** | 无（分类枚举已预留 `ConsumableCategory.Rune`） | **是（Phase 2）** |
| 灵魂石（Soul Stones） | 17 种 | **0 / 17 尚未实现** | 无（`ConsumableCategory` 尚未定义 `SoulStone`） | **是（Phase 3）** |
| 其他特殊消耗品 | 3 种 | **0 / 3 尚未实现** | 无（分类枚举已预留 `ConsumableCategory.Special`） | **是（Phase 4）** |
| 药丸（胶囊模型 / 效果） | 28 模型 / 50 效果 | **48 已完整实现，2 不适用于当前游戏版本** | `src/Consumables/Pills/` | 否 |

---

## 二、现有消耗品系统架构审计（12 项逐一核验）

| 审计项 | 核验结论与实际实现位置 |
|---|---|
| **1. 基类与接口** | 统一基类 `src/Consumables/IsaacConsumable.cs`（继承 STS2 `PotionModel`），封装 `Category`、`UsageScope`、`ConsumeOnUse`、`DefaultUses`、`IsReversed`、`DropWeight`、`CustomIconPath`、`CustomOutlinePath`、`RuntimeState`、`PassesCustomUsabilityCheck`、`CanUseAdditionalCheck()`、`CanExecute()`、`OnExecuteAsync()`、`ShouldRestoreAfterUse()` 及动态本地化 `GetCustomTitle()` / `GetCustomDescription()`。派生基类：`Cards/IsaacCardConsumable.cs`（`Category => Card`）、`Tarot/IsaacTarotConsumable.cs`（`Category => Tarot`）、`Pills/IsaacPillConsumable.cs`（`Category => Pill`）。 |
| **2. 注册表** | `src/Consumables/ConsumableRegistry.cs`：由 `IsaacPlugin.Initialize()` 调用 `ConsumableRegistry.Initialize()`，先执行 `PillEffectRegistry.EnsureRegistered()`，再在 `RegisterAll()` 中通过 `Register<T>()` 调用 `ModHelper.AddModelToPool<SharedPotionPool, T>()` 并缓存 `Definitions` / `ByType` / `ByIdEntry` 及加权抽取 `RollWeighted()`。药丸效果另由 `Pills/PillEffectRegistry.cs` 维护 `0..49` 共 50 条 `PillEffectDefinition`。 |
| **3. 管理器** | `src/Consumables/ConsumableManager.cs`（使用音效与念白去重回调 `OnConsumableUsedSuccessfully`、Run/Player/Slot 存档与读档恢复、安全发放 `TryGrantConsumableAsync`、安全替槽 `TryReplaceSlotAsync`、跨战斗永久属性 `OnBeforeCombatStartAsync`）与 `Pills/PillSystemManager.cs`（每局 13 色确定性映射、识别状态与顶栏 UI 刷新、金药丸、Vurp! 历史、Telepills 地图前进）。 |
| **4. 使用与消耗流程** | `IsaacConsumable.OnUse` 校验 `PassesCustomUsabilityCheck` 与 `CanExecute(choiceContext, target)`，未通过则保留物品；`OnExecuteAsync` 返回 `true` 后扣减 `RuntimeState.RemainingUses` 并调用 `ConsumableManager.OnConsumableUsedSuccessfully(this, choiceContext)`。`ConsumablePotionPatch.OnUseWrapperPatch` 在 `Prefix` 记录 `LastSlotIndex`、`CurrentUseAction`，在 `HandleConsumablePostUse` 中依据 `ShouldRestoreAfterUse()`（执行失败、`!ConsumeOnUse` 或 `RemainingUses > 0`）将原物品及其 `RuntimeState` 恢复回原药水槽。 |
| **5. 分类方式** | `src/Consumables/ConsumableCategory.cs` 当前包含：`Card = 0`、`Pill = 1`、`Rune = 2`、`Special = 3`、`Tarot = 4`。**现状缺口**：尚未定义 `SoulStone` 枚举值（后续可在不改动现有枚举数值的前提下追加 `SoulStone = 5`）。 |
| **6. 图标与资源加载机制** | `ConsumablePotionPatch` 拦截 `PotionModel` 的 `PackedImagePath`、`ImagePath`、`Image`、`LargeImagePath`、`LargeImage`、`PackedOutlinePath`、`OutlinePath`、`Outline`。`LoadTextureWithFallback` 优先通过 `EmbeddedAssetHelper.LoadConsumableTexture(CustomIconPath)` 从 DLL 内嵌资源加载（将 `res://BindingOfTheSpire/consumables/<subdir>/<file>.png` 映射为 `BindingOfTheSpire.assets.consumables.<subdir>.<file>`），其次回退至 `ResourceLoader.Load<Texture2D>`（PCK `.ctex`）及 `potions/large/<id_lower>.png`。**配置缺口**：`BindingOfTheSpire.csproj` 当前仅内嵌了 `assets/images/consumables/tarot/*.png` 与 `pills/*.png`；`tools/build_pck.ps1` 已支持 `cards/tarot/pills/runes/special` 图片目录和 `assets/audio/pills`，而 `tools/build_pck.ps1` 遗漏了 `assets/audio/pills` 打包分支，后续新增符文/灵魂石/卡牌图片与音频时需同步更新 `.csproj` 与两个打包脚本。 |
| **7. UI 展示与使用交互** | 直接复用 STS2 原版药水槽（`NPotion`、`NPotionContainer`）及 `PotionModel.Usage`（`CombatOnly` / `AnyTime`）、`TargetType`（如 `TargetType.Self` / `TargetType.AnyEnemy`）。`ConsumablePotionPatch.TitlePatch` 与 `DynamicDescriptionPatch` 支持按实例覆盖标题与描述（用于未识别药丸/金药丸）；`PillSystemManager.RefreshPotionBarUi()` 可在状态更新后主动刷新顶栏 `NPotion`。 |
| **8. 随机效果与 RNG** | 通用消耗品通过 `ConsumableHelpers.GetDeterministicRng(player)` 获取确定性 RNG（战斗内使用 `player.RunState.Rng.CombatPotionGeneration`，战斗外使用 `player.PlayerRng.Rewards`）；药丸系统采用 `PillSystemManager.NextDeterministicInt/Float`（基于 `RunState.Rng.StringSeed` 派生的 64 位 SplitMix64 + `ConsumableRunSaveData.PillRngCounter`）。所有随机逻辑均不使用无状态 `System.Random`。 |
| **9. 联机同步机制** | ① 消耗品使用通过 STS2 原版 `UsePotionAction` + `ActionQueueSynchronizer` 锁步广播，所有客户端均按同序执行 `OnUse`。② 模组持久化扩展状态（`SerializableModRun.Consumables`）通过 `BindingOfTheSpire.SyncSoulHeartToClientsIfHost()` 发送 `SoulHeartSyncMessage`（`NetTransferMode.Reliable` 广播），由 Host 同步至 Client。③ 地图跳转类动作（如 Telepills）采用确定性 RNG 选点后仅由 `Host` / `Singleplayer` 调用 `ActionQueueSynchronizer.RequestEnqueue(new MoveToMapCoordAction(...))`。 |
| **10. 存档与读档机制** | `src/Consumables/ConsumableSaveData.cs` 定义了 `ConsumableRunSaveData`、`ConsumablePlayerSaveData`、`ConsumableSlotSaveData`，同时实现 `IPacketSerializable` 与 `System.Text.Json` 序列化，并注册在 `src/Utils/MyJsonContext.cs`，随 `sts2_isaac_current_run.save` 保存。读档时由 `BindingOfTheSpire.onLoad` -> `ConsumableManager.OnSaveLoaded()` 及 `ConsumablePotionPatch.LoadPotionsPatch` 恢复槽位状态。**注意**：新增跨房间/跨战斗持久字段（如信用卡债务、问号卡上一张消耗品记录）必须同时更新 `ConsumableSaveData.cs`（JSON 属性 + `Serialize`/`Deserialize`）与 `MyJsonContext.cs`。 |
| **11. 生成、掉落与拾取机制** | 所有注册消耗品进入 `SharedPotionPool`，共享 STS2 原版药水掉落、商店与奖励管线。`ConsumablePotionPatch.PotionFactoryCreateRandomPotionsPatch` 对 `PotionFactory.CreateRandomPotions` 做了配额保护：以撒消耗品总出现占比上限 **25%**（防止稀释原版药水），其中以撒池内部按 **40% 药丸 / 60% 非药丸** 划分。新增符文、灵魂石、扑克牌、特殊卡牌后，需评估 `nonPillPool` 内部的品类权重分配。 |
| **12. 统一音效和动画调用接口** | `ConsumableManager.OnConsumableUsedSuccessfully` 目前仅对 `consumable.Category == ConsumableCategory.Tarot` 播放内嵌 `SoundKeys.TAROT_CARD_USE`（`tarot_card_use.wav`）与 44 段念白，并通过 `PlayedUseSoundByAction`（`ConditionalWeakTable<GameAction, HashSet<IsaacConsumable>>`）+ `UseSoundPlayedThisUse` 去重；药丸使用 `PillPresentationHelper.PlayPillUseFeedback` 播放 `assets/audio/pills/` 念白与 `EmbeddedAssetHelper` 音效；视觉特效复用 `NCombatRoom.Instance?.PlaySplashVfx(...)` 及 `RelicPresentationHelper`。后续新分类（符文/灵魂石/卡牌/特殊消耗品）应统一接入 `OnConsumableUsedSuccessfully` 或同构去重回调。 |

---

## 三、逐项内容核验清单

> 状态枚举严格采用：`已完整实现` / `已实现但存在问题` / `仅有注册或占位` / `尚未实现` / `不适用于当前游戏版本`。

### A. 塔罗牌（44 张：22 正位 + 22 逆位）

核验结果：**44 / 44** 均已在 `ConsumableRegistry.RegisterAll()` 注册，具备完整 `OnExecuteAsync` 实现（无空实现/占位/`TODO`）、PNG 图标（`assets/images/consumables/tarot/*.png`）、中英本地化条目（`assets/localization/{zhs,eng}/potions.json`）及原版念白映射。**本次不作任何修改。**

> 仅作只读记录供参考：`IsaacTarotJudgementReversed` 在扣除 20 金币后调用 `GrantRandomConsumableAsync(Owner)`；正常通过药水槽使用时原槽位已先被 `UsePotionAction` 释放，不会因槽位满而失败，但若未来有"槽位全满且不消耗原物品"的外部复用调用需注意前置空槽校验。

#### A.1 正位塔罗牌（22 张）

| 编号 | 原版 ID | 英文名 | 类别键（`ModelId`） | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :---: | :--- | :--- | :---: | :--- | :---: |
| 0 | `5.300.1` | The Fool | `ISAAC_TAROT_FOOL` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotFool.cs` | 否 |
| I | `5.300.2` | The Magician | `ISAAC_TAROT_MAGICIAN` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotMagician.cs` | 否 |
| II | `5.300.3` | The High Priestess | `ISAAC_TAROT_HIGH_PRIESTESS` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotHighPriestess.cs` | 否 |
| III | `5.300.4` | The Empress | `ISAAC_TAROT_EMPRESS` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotEmpress.cs` | 否 |
| IV | `5.300.5` | The Emperor | `ISAAC_TAROT_EMPEROR` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotEmperor.cs` | 否 |
| V | `5.300.6` | The Hierophant | `ISAAC_TAROT_HIEROPHANT` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotHierophant.cs` | 否 |
| VI | `5.300.7` | The Lovers | `ISAAC_TAROT_LOVERS` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotLovers.cs` | 否 |
| VII | `5.300.8` | The Chariot | `ISAAC_TAROT_CHARIOT` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotChariot.cs` | 否 |
| VIII | `5.300.9` | Justice | `ISAAC_TAROT_JUSTICE` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotJustice.cs` | 否 |
| IX | `5.300.10` | The Hermit | `ISAAC_TAROT_HERMIT` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotHermit.cs` | 否 |
| X | `5.300.11` | Wheel of Fortune | `ISAAC_TAROT_WHEEL_OF_FORTUNE` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotWheelOfFortune.cs` | 否 |
| XI | `5.300.12` | Strength | `ISAAC_TAROT_STRENGTH` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotStrength.cs` | 否 |
| XII | `5.300.13` | The Hanged Man | `ISAAC_TAROT_HANGED_MAN` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotHangedMan.cs` | 否 |
| XIII | `5.300.14` | Death | `ISAAC_TAROT_DEATH` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotDeath.cs` | 否 |
| XIV | `5.300.15` | Temperance | `ISAAC_TAROT_TEMPERANCE` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotTemperance.cs` | 否 |
| XV | `5.300.16` | The Devil | `ISAAC_TAROT_DEVIL` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotDevil.cs` | 否 |
| XVI | `5.300.17` | The Tower | `ISAAC_TAROT_TOWER` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotTower.cs` | 否 |
| XVII | `5.300.18` | The Stars | `ISAAC_TAROT_STARS` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotStars.cs` | 否 |
| XVIII | `5.300.19` | The Moon | `ISAAC_TAROT_MOON` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotMoon.cs` | 否 |
| XIX | `5.300.20` | The Sun | `ISAAC_TAROT_SUN` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotSun.cs` | 否 |
| XX | `5.300.21` | Judgement | `ISAAC_TAROT_JUDGEMENT` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotJudgement.cs` | 否 |
| XXI | `5.300.22` | The World | `ISAAC_TAROT_WORLD` | 已完整实现 | `src/Consumables/Tarot/Upright/IsaacTarotWorld.cs` | 否 |

#### A.2 逆位塔罗牌（22 张）

| 编号 | 原版 ID | 英文名 | 类别键（`ModelId`） | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :---: | :--- | :--- | :---: | :--- | :---: |
| 0? | `5.300.56` | The Fool? | `ISAAC_TAROT_FOOL_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotFoolReversed.cs` | 否 |
| I? | `5.300.57` | The Magician? | `ISAAC_TAROT_MAGICIAN_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotMagicianReversed.cs` | 否 |
| II? | `5.300.58` | The High Priestess? | `ISAAC_TAROT_HIGH_PRIESTESS_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotHighPriestessReversed.cs` | 否 |
| III? | `5.300.59` | The Empress? | `ISAAC_TAROT_EMPRESS_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotEmpressReversed.cs` | 否 |
| IV? | `5.300.60` | The Emperor? | `ISAAC_TAROT_EMPEROR_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotEmperorReversed.cs` | 否 |
| V? | `5.300.61` | The Hierophant? | `ISAAC_TAROT_HIEROPHANT_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotHierophantReversed.cs` | 否 |
| VI? | `5.300.62` | The Lovers? | `ISAAC_TAROT_LOVERS_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotLoversReversed.cs` | 否 |
| VII? | `5.300.63` | The Chariot? | `ISAAC_TAROT_CHARIOT_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotChariotReversed.cs` | 否 |
| VIII? | `5.300.64` | Justice? | `ISAAC_TAROT_JUSTICE_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotJusticeReversed.cs` | 否 |
| IX? | `5.300.65` | The Hermit? | `ISAAC_TAROT_HERMIT_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotHermitReversed.cs` | 否 |
| X? | `5.300.66` | Wheel of Fortune? | `ISAAC_TAROT_WHEEL_OF_FORTUNE_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotWheelOfFortuneReversed.cs` | 否 |
| XI? | `5.300.67` | Strength? | `ISAAC_TAROT_STRENGTH_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotStrengthReversed.cs` | 否 |
| XII? | `5.300.68` | The Hanged Man? | `ISAAC_TAROT_HANGED_MAN_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotHangedManReversed.cs` | 否 |
| XIII? | `5.300.69` | Death? | `ISAAC_TAROT_DEATH_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotDeathReversed.cs` | 否 |
| XIV? | `5.300.70` | Temperance? | `ISAAC_TAROT_TEMPERANCE_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotTemperanceReversed.cs` | 否 |
| XV? | `5.300.71` | The Devil? | `ISAAC_TAROT_DEVIL_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotDevilReversed.cs` | 否 |
| XVI? | `5.300.72` | The Tower? | `ISAAC_TAROT_TOWER_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotTowerReversed.cs` | 否 |
| XVII? | `5.300.73` | The Stars? | `ISAAC_TAROT_STARS_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotStarsReversed.cs` | 否 |
| XVIII? | `5.300.74` | The Moon? | `ISAAC_TAROT_MOON_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotMoonReversed.cs` | 否 |
| XIX? | `5.300.75` | The Sun? | `ISAAC_TAROT_SUN_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotSunReversed.cs` | 否 |
| XX? | `5.300.76` | Judgement? | `ISAAC_TAROT_JUDGEMENT_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotJudgementReversed.cs` | 否 |
| XXI? | `5.300.77` | The World? | `ISAAC_TAROT_WORLD_REVERSED` | 已完整实现 | `src/Consumables/Tarot/Reversed/IsaacTarotWorldReversed.cs` | 否 |

---

### B. 药丸系统（28 个胶囊模型 / 50 种效果）

核验结果（实测代码与本地化/资源统计）：
- **胶囊实体模型**：`src/Consumables/Pills/IsaacColorPills.cs` 共注册 **28** 个模型（13 普通色 + 13 大药丸色 + `IsaacPillGold` + `IsaacHorsePillGold`），全部对应 `assets/images/consumables/pills/*.png`（28 张）。
- **药丸效果表**：`src/Consumables/Pills/PillEffectRegistry.cs` 收录 `PillEffectId` `0..49` 共 **50** 种效果，其中：
  - **48 种**：`已完整实现`（且全部 50 个 `PILL_EFFECT_0..49` 均在中/英 `potions.json` 中具备 `.title` 与 `.description`，`assets/audio/pills/normal/` 与 `mega/` 各 50 个 WAV 念白齐全）。
  - **2 种**：`不适用于当前游戏版本`（`PillImplementationStatus.Deferred`，不参与随机池与颜色映射）：
    - `3 - Bombs are Key`（项目无炸弹与钥匙资源系统）
    - `23 - I can see forever!`（STS2 未知节点为动态掷骰且无预生成隐藏房间）
- **开发需求**：否（不改动现有药丸系统）。

---

### C. 扑克牌（10 张）

> 以下 10 张扑克牌在《忏悔》v1.7.9b `Card` 枚举中真实存在，目前在 `ConsumableRegistry` 中无任何注册项。指导书第四节 D 要求"先列入审计报告，等待确认后再决定是否开发"，同时指导书后半部分附带了完整的《杀戮尖塔2》效果设计表。

| 原版 ID | 英文名（`enums.lua`） | 中文名 | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :--- | :--- | :---: | :--- | :---: |
| `5.300.23` | 2 of Clubs (`CARD_CLUBS_2`) | 梅花 2 | 尚未实现 | 无 | 待用户确认 |
| `5.300.24` | 2 of Diamonds (`CARD_DIAMONDS_2`) | 方块 2 | 尚未实现 | 无 | 待用户确认 |
| `5.300.25` | 2 of Spades (`CARD_SPADES_2`) | 黑桃 2 | 尚未实现 | 无 | 待用户确认 |
| `5.300.26` | 2 of Hearts (`CARD_HEARTS_2`) | 红桃 2 | 尚未实现 | 无 | 待用户确认 |
| `5.300.27` | Ace of Clubs (`CARD_ACE_OF_CLUBS`) | 梅花 A | 尚未实现 | 无 | 待用户确认 |
| `5.300.28` | Ace of Diamonds (`CARD_ACE_OF_DIAMONDS`) | 方块 A | 尚未实现 | 无 | 待用户确认 |
| `5.300.29` | Ace of Spades (`CARD_ACE_OF_SPADES`) | 黑桃 A | 尚未实现 | 无 | 待用户确认 |
| `5.300.30` | Ace of Hearts (`CARD_ACE_OF_HEARTS`) | 红桃 A | 尚未实现 | 无 | 待用户确认 |
| `5.300.31` | Joker (`CARD_JOKER`) | 小丑牌 | 尚未实现 | 无 | 待用户确认 |
| `5.300.79` | Queen of Hearts (`CARD_QUEEN_OF_HEARTS`) | 红桃 Q | 尚未实现 | 无 | 待用户确认 |

---

### D. 特殊卡牌（12 张）

> 同扑克牌，以下 12 张特殊卡牌均在《忏悔》v1.7.9b `Card` 枚举中真实存在，目前在项目中均无注册或实现，且指导书后半部分附带了完整效果设计表。

| 原版 ID | 英文名（`enums.lua`） | 中文名 | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :--- | :--- | :---: | :--- | :---: |
| `5.300.42` | Chaos Card (`CARD_CHAOS`) | 混沌卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.43` | Credit Card (`CARD_CREDIT`) | 信用卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.44` | Rules Card (`CARD_RULES`) | 规则卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.45` | A Card Against Humanity (`CARD_HUMANITY`) | 反人类卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.46` | Suicide King (`CARD_SUICIDE_KING`) | 自杀之王 | 尚未实现 | 无 | 待用户确认 |
| `5.300.47` | Get Out of Jail Free Card (`CARD_GET_OUT_OF_JAIL`) | 免费出狱卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.48` | ? Card (`CARD_QUESTIONMARK`) | 问号卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.51` | Holy Card (`CARD_HOLY`) | 圣卡 | 尚未实现 | 无 | 待用户确认 |
| `5.300.52` | Huge Growth (`CARD_HUGE_GROWTH`) | 巨大成长 | 尚未实现 | 无 | 待用户确认 |
| `5.300.53` | Ancient Recall (`CARD_ANCIENT_RECALL`) | 远古回忆 | 尚未实现 | 无 | 待用户确认 |
| `5.300.54` | Era Walk (`CARD_ERA_WALK`) | 时代漫步 | 尚未实现 | 无 | 待用户确认 |
| `5.300.80` | Wild Card (`CARD_WILD`) | 百搭卡 | 尚未实现 | 无 | 待用户确认 |

---

### E. 符文（11 种）

| 原版 ID | 英文名（`enums.lua`） | 中文名 | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :--- | :--- | :---: | :--- | :---: |
| `5.300.32` | Hagalaz (`RUNE_HAGALAZ`) | 哈格拉兹 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.33` | Jera (`RUNE_JERA`) | 杰拉 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.34` | Ehwaz (`RUNE_EHWAZ`) | 埃瓦兹 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.35` | Dagaz (`RUNE_DAGAZ`) | 达盖兹 / 达加兹 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.36` | Ansuz (`RUNE_ANSUZ`) | 安苏兹 | 尚未实现 | 无 | 是（Phase 2，需确认替代方案） |
| `5.300.37` | Perthro (`RUNE_PERTHRO`) | 佩尔斯罗 / 佩斯罗 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.38` | Berkano (`RUNE_BERKANO`) | 贝尔卡诺 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.39` | Algiz (`RUNE_ALGIZ`) | 阿尔吉兹 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.40` | Blank Rune (`RUNE_BLANK`) | 空白符文 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.41` | Black Rune (`RUNE_BLACK`) | 黑色符文 | 尚未实现 | 无 | 是（Phase 2） |
| `5.300.55` | Rune Shard (`RUNE_SHARD`) | 符文碎片 | 尚未实现 | 无 | 是（Phase 2） |

---

### F. 灵魂石（17 种）

| 原版 ID | 英文名（`enums.lua`） | 中文名 | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :--- | :--- | :---: | :--- | :---: |
| `5.300.81` | Soul of Isaac (`CARD_SOUL_ISAAC`) | 以撒之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.82` | Soul of Magdalene (`CARD_SOUL_MAGDALENE`) | 抹大拉之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.83` | Soul of Cain (`CARD_SOUL_CAIN`) | 该隐之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.84` | Soul of Judas (`CARD_SOUL_JUDAS`) | 犹大之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.85` | Soul of ??? (`CARD_SOUL_BLUEBABY`) | ??? 之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.86` | Soul of Eve (`CARD_SOUL_EVE`) | 夏娃之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.87` | Soul of Samson (`CARD_SOUL_SAMSON`) | 参孙之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.88` | Soul of Azazel (`CARD_SOUL_AZAZEL`) | 阿撒泻勒之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.89` | Soul of Lazarus (`CARD_SOUL_LAZARUS`) | 拉撒路之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.90` | Soul of Eden (`CARD_SOUL_EDEN`) | 伊甸之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.91` | Soul of the Lost (`CARD_SOUL_LOST`) | 游魂之魂 / 迷失之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.92` | Soul of Lilith (`CARD_SOUL_LILITH`) | 莉莉丝之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.93` | Soul of the Keeper (`CARD_SOUL_KEEPER`) | 店长之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.94` | Soul of Apollyon (`CARD_SOUL_APOLLYON`) | 亚玻伦之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.95` | Soul of the Forgotten (`CARD_SOUL_FORGOTTEN`) | 被遗忘者之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.96` | Soul of Bethany (`CARD_SOUL_BETHANY`) | 伯大尼之魂 / 贝瑟尼之魂 | 尚未实现 | 无 | 是（Phase 3） |
| `5.300.97` | Soul of Jacob and Esau (`CARD_SOUL_JACOB`) | 雅各与以扫之魂 | 尚未实现 | 无 | 是（Phase 3） |

---

### G. 其他特殊消耗品（3 种）

| 原版 ID | 英文名（`enums.lua`） | 中文名 | 当前状态 | 代码位置 | 是否需要开发 |
| :---: | :--- | :--- | :---: | :--- | :---: |
| `5.300.49` | Dice Shard (`CARD_DICE_SHARD`) | 骰子碎片 | 尚未实现 | 无 | 是（Phase 4） |
| `5.300.50` | Emergency Contact (`CARD_EMERGENCY_CONTACT`) | 紧急联系人 | 尚未实现 | 无 | 是（Phase 4） |
| `5.300.78` | Cracked Key (`CARD_CRACKED_KEY`) | 裂开的钥匙 | 尚未实现 | 无 | 是（Phase 4） |

> **完整性校验**：`22（正位塔罗） + 22（逆位塔罗） + 10（扑克） + 12（特殊卡） + 11（符文） + 17（灵魂石） + 3（其他特殊） = 97`，与本地《忏悔》v1.7.9b `Card` 枚举 `1..97` **100% 一一对应**，无遗漏，亦未混入 Repentance+ 新增条目。

---

## 四、本地原版资源与 STS2 API 可行性预检

### 4.1 本地原版资源核验
- **打包档案与官方提取工具**：本地 `E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth` 下存在 `resources\packed\`（`graphics.a`、`repentance.a`、`afterbirth.a`、`afterbirthp.a`、`animations.a`、`config.a`、`sfx.a`）及官方提取器 `tools\ResourceExtractor\ResourceExtractor.exe`（前期塔罗牌与药丸资源均由此提取）。
- **语音枚举核实**（来自 `Repentogon\resources\scripts\enums.lua` `SoundEffect` 表）：
  - **符文**：10/11 存在独立语音 ID（`SOUND_ALGIZ=325`、`SOUND_ANZUS=327`［注意官方拼写为 `ANZUS`］、`SOUND_BERKANO=331`、`SOUND_DAGAZ=336`、`SOUND_EHWAZ=338`、`SOUND_HAGALAZ=341`、`SOUND_JERA=346`、`SOUND_PERTHRO=354`、`SOUND_BLACK_RUNE=457`、`SOUND_RUNE_SHARD=736`）；`Blank Rune` 无独立语音（原版触发某枚普通符文时播放对应符文语音）。
  - **灵魂石**：17/17 全部存在独立语音 ID（`743..759`，即 `SOUND_SOUL_OF_ISAAC` 至 `SOUND_SOUL_OF_JACOB_AND_ESAU`），另含 `SOUND_SOUL_PICKUP=579`。
  - **其他特殊消耗品**：3/3 全部存在（`SOUND_DICE_SHARD=400`、`SOUND_EMERGENCY=401`、`SOUND_CRACKED_KEY=740`）。
  - **扑克牌 & 特殊卡牌**：全部 22 张均有官方对应语音 ID（如 `387..390`、`447/450/455/456`、`347`、`741`、`333..335`、`361`、`366`、`404`、`408`、`449`、`733..735`、`742`）。
- **后续提取原则**：进入 Phase 2–4 时，将在隔离临时目录解包 `config.a` / `sfx.a` / `graphics.a` / `repentance.a` 核验具体 WAV 与贴图裁剪坐标后再接入，绝不编造不存在的资源。

### 4.2 STS2 / BindingOfTheSpire 现有 API 与机制可行性

#### 已验证可直接复用的能力
1. **召唤支援单位**：`PlayerCmd.AddPet<Fly>(player)`（`src/Pets.Fly`，已在 `GuppysHead`、`RottenBaby` 中使用）；或直接基于确定性 RNG 进行多段随机敌人伤害（已在 `Infested!`、`Friends Till The End!` 药丸中实现）。
2. **敌方跳过下一次行动**：`CreatureCmd.Stun(enemy)`（已在 `PillEffectRegistry` 的 `Pheromones` 中使用；可用于 `Emergency Contact`、`Get Out of Jail Free Card`）。
3. **手牌与牌堆操作**：`CardCmd.Exhaust`（`ReversedHermit`）、`CardCmd.Transform`（`ReversedWheelOfFortune`）、`CardModel.CreateClone()` + `EnergyCost.SetThisTurn(0)`（`BlankCard`）、`CardCmd.ApplyKeyword(card, CardKeyword.Ethereal)` + `CardPileCmd.AddGeneratedCardToCombat`（`ConsumableHelpers`）、`CardCmd.DiscardAndDraw`（`IsaacTarotMoonReversed`）。
4. **卡牌额外触发一次**：`PowerModel.ModifyCardPlayCount(CardModel card, Creature? target, int playCount)`（已于 `src/Powers/TarotHangedManReversedPower.cs` 验证）。
5. **基础状态与净化**：`IntangiblePower`（无实体）、`BufferPower`（格挡下一次伤害 / 神圣护盾）、`PoisonPower`（中毒）、`WeakPower`、`VulnerablePower`、`StrengthPower`、`DexterityPower`、`PowerCmd.Remove(power)`（清除负面状态）。
6. **多回合限时属性与受伤监听**：`TarotEmpressReversedPower`（按回合精准回退临时力量/敏捷）、`PillAddictedPower`（增伤）、`TarotCounterPower`（`AfterDamageReceived`）、`TarotDeathReversedPower`（`AfterDeath`）。
7. **地图前进与房间传送**：`PillSystemManager.ExecuteTelepillsAsync`（`MoveToMapCoordAction`）及 `ConsumableHelpers.TryTeleportRandomRoomAsync` / `OneUp`（`RunManager.EnterMapCoordInternal`）。

#### 需确认方案或存在机制适配限制的项目
1. **`Ansuz`（揭示地图隐藏信息）**：STS2 整层地图默认全程可见，且 `?` 未知节点在进入时动态掷骰，不存在可预先揭示的隐藏房间（与药丸 `23: I can see forever!` 暂缓原因相同）。**进入 Phase 1 前需用户确认替代效果**。
2. **`Cracked Key`（裂开的钥匙）**：同样受限于 STS2 无隐藏房间机制，指导书已给出明确替代方案：**"如果当前地图不支持隐藏节点，则获得 25 金币和一份随机奖励"**。
3. **`Ehwaz`（向前跳过一个合法节点）**：需在 Phase 1/2 核验 `MoveToMapCoordAction` 在 STS2 源码中是否校验目标必须是 `CurrentMapPoint.Children`（若校验直连子节点，直接跳过 1 层到孙节点可能需经由 `RunManager.EnterMapCoordInternal` 或在目标节点判定层放行）。
4. **`Soul of Lazarus`（首次受到致命伤害复活）**：目前项目中 `ShouldDieLate` / `AfterPreventingDeath` 仅在 `RelicModel`（`OneUp`、`DeadCat`、`GuppysCollar`）上调用；需在 Phase 1/3 核验 `PowerModel` 是否也支持该虚方法，或通过 `Hook.ShouldDieLate` / `Hook.AfterPreventingDeath` 的 Harmony 补丁统一接入战斗内复活追踪。
5. **`Credit Card`（信用卡，若纳入开发）**：需确认商店进房钩子（`Hook.AfterRoomEntered` 检测 `MerchantRoom`）及局末结算逻辑，并将待偿还债务持久化到 `ConsumablePlayerSaveData`。

---

## 五、待用户确认事项（进入 Phase 1 前）

在开始创建 `docs/Consumables/ConsumableCatalog.md`（Phase 1）及后续编码前，请确认以下 4 项决策：

1. **开发范围确认**：
   - 必做部分：**符文（11）+ 灵魂石（17）+ 其他特殊消耗品（3）= 31 项**。
   - 指导书第四节 D 要求"缺失的原版特殊卡牌先列入审计报告，等待确认后再决定是否开发"，而指导书后文同时附带了 **扑克牌（10 张）+ 特殊卡牌（12 张）= 22 项** 的《杀戮尖塔2》效果设计表。
   - **请确认**：本次是否将这 **22 张扑克牌与特殊卡牌** 一并纳入 Phase 1–5 开发（共 53 项），还是仅开发 **31 项**？
2. **`Ansuz` 替代效果确认**：
   - 由于 STS2 地图不存在预生成隐藏房间/隐藏信息，请确认 `Ansuz` 的处理方式：
     - 选项 A：保留核心"探索/洞察先机"特色，设计为实用替代效果（例如：**抽 2 张牌并获得 1 点能量，同时获得 1 张随机无色牌的虚无复制**，或由您指定效果）；
     - 选项 B：参照药丸 `I can see forever!`，标记为 `不适用于当前游戏版本` 并暂缓，不参与局内掉落。
3. **`Berkano` 与 `Soul of Lilith` 的召唤实现方式确认**：
   - 选项 A（推荐，与设计表及已实现的 `Infested!` / `Friends Till The End!` 一致）：触发支援单位音效与特效，直接执行 **3 次对随机敌人的 5 点 / 8 点伤害**（即时结算、无战斗结束残留与多人宠物槽位干扰）；
   - 选项 B：调用 `PlayerCmd.AddPet<Fly>` 真实生成 3 只友方宠物实体（注意项目现有 `Fly` 宠物自身攻击力为 5/10 点且跨回合驻留，与设计表中的"每个造成 5 点 / 8 点伤害"数值存在差异）。
4. **是否批准进入 Phase 1**（编写 `docs/Consumables/ConsumableCatalog.md`）？
