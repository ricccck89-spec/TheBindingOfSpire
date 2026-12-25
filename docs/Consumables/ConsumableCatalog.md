# BindingOfTheSpire 消耗品完整内容目录（Phase 1）

> 本文档为 **Phase 1 内容目录交付物**，所有原版条目、效果与资源坐标均基于本地《以撒的结合：忏悔》（*The Binding of Isaac: Repentance*）**v1.7.9b** 解包数据核实（`pocketitems.xml`、`Repentogon/resources/scripts/enums.lua`、`sounds.xml`、`ui_cardfronts.anm2`、`005.300.*`/`005.303..313` `.anm2`），未混入任何 Repentance+ 专属条目。

---

## 一、文档元信息与开发范围声明

### 1.1 版本与数量总览
- **原版核对基准**：《以撒的结合：忏悔》v1.7.9b（`Card` 枚举 `1..97` 共 **97** 项；`PillEffect` 枚举 `0..49` 共 **50** 项）。
- **已有内容（保持原样，不做任何效果/数值/描述/本地化改动）**：
  - **44 张正/逆位塔罗牌**（`5.300.1..22`、`5.300.56..77`）：已完整实现，仅作盘点登记。
  - **28 个胶囊模型 / 50 种药丸效果**（`PillEffectId` `0..49`）：48 种已完整实现，2 种标记为 `不适用于当前游戏版本`（`Deferred`），仅作汇总登记。
- **本次新增开发范围（已与用户确认，共 53 项）**：
  - **Phase 2 — 符文（Runes）**：11 种（`5.300.32..41`、`5.300.55`）
  - **Phase 3 — 灵魂石（Soul Stones）**：17 种（`5.300.81..97`）
  - **Phase 4A — 其他特殊消耗品**：3 种（`5.300.49`、`5.300.50`、`5.300.78`）
  - **Phase 4B — 扑克牌（Playing Cards）**：10 张（`5.300.23..31`、`5.300.79`）
  - **Phase 4C — 特殊卡牌（Special Cards）**：12 张（`5.300.42..48`、`5.300.51..54`、`5.300.80`）

### 1.2 本地原版资源提取原则
- 所有图标均从本地游戏档案（`graphics.a` / `repentance.a` / `animations.a`）在隔离临时目录解包提取后，按整数倍最近邻缩放（Nearest-Neighbor）居中放置于 `128x128` 透明 RGBA PNG 画布，严禁 AI 重绘或自行虚构美术素材。
- 所有念白与音效均从本地 `sfx.a` + `config.a/sounds.xml` 核验并无损拷贝原版 WAV；若原版某条目无独立念白（如 `Blank Rune`），则随触发效果播放或仅播通用反馈音效，绝不编造不存在的原版音效。

---

## 二、关键设计决策与实测 STS2 API 方案

### 2.1 特殊机制适配决策（已确认）
1. **`Ansuz`（安苏兹）替代方案**：STS2 整层地图默认全程可见，且 `?` 房间在进入时动态掷骰，不存在可揭示的隐藏房间或预生成隐藏节点。本模组将其设计为保留“洞察/先机”核心特色的战斗外/战斗内通用探索强化效果：**抽 2 张牌、获得 1 点能量，并向手牌加入 1 张随机无色虚无牌**（仅限战斗内使用；或确认改为全时机抽牌/资源型设计——此处在战斗内稳定有效且无虚构地图信息）。
2. **`Berkano`（贝尔卡诺）与 `Soul of Lilith`（莉莉丝之魂）召唤方案**：采用与已实现药丸 `Infested!` / `Friends Till The End!` 一致的即时结算方式，播放原版召唤音效（`SOUND_SUMMONSOUND` / `SOUND_SUMMON_POOF`），通过确定性 RNG 对随机存活敌人造成 **3 次 5 点伤害**（`Berkano`）与 **3 次 8 点伤害**（`Soul of Lilith`），完全贴合设计表数值且避免跨回合 `Fly` 宠物数值（5/10 伤害）偏差及多人宠物槽干扰。
3. **`Cracked Key`（裂开的钥匙）替代方案**：因 STS2 地图不支持预生成隐藏奖励节点，采用指导书预设替代方案：**获得 25 金币，并额外获得 1 份确定性随机奖励**（三选一等概率：① 获得 1 张随机稀有虚无牌［若在战斗外则转为 15 金币 + 回满 10 生命，确保随时可用不失败］；② 若有空余药水槽则获得 1 件随机以撒消耗品［槽满时改为获得 20 金币］；③ 恢复 15 点生命并增加 3 点最大生命）。

### 2.2 实测 `sts2.dll` API 可行性方案（基于 `.NET 9` 反射/IL 探针核实）
1. **`Soul of Lazarus`（濒死复活）**：
   - **实测结果**：`Hook.ShouldDie(IRunState, ICombatState, Creature, out AbstractModel preventer)` 与 `Hook.AfterPreventingDeath(...)` 内部均调用 `RunState.IterateHookListeners`，而后者会合并 `ICombatState.IterateHookListeners`（包含所有挂在 `Creature` 上的 `PowerModel`）；且 `PowerModel` 继承 `AbstractModel`，原生拥有 `public virtual bool ShouldDieLate(Creature creature)` 与 `public virtual Task AfterPreventingDeath(Creature creature)`。
   - **实施方案**：为玩家施加 `SoulOfLazarusPower`（`PowerStackType.Counter`，持续本场战斗）。首次受到致命伤害时，在 `ShouldDieLate(Creature creature)` 检查 `creature == Owner && !_triggered` 返回 `false` 阻止死亡；随即在 `AfterPreventingDeath(Creature creature)` 中将 `_triggered = true`，调用 `CreatureCmd.Heal` 恢复 `30%` 最大生命（向上取整，至少 1 点），调用 `CreatureCmd.GainBlock` 获得 `20` 点格挡，并移除自身 `PowerCmd.Remove(this)`。
2. **`Ehwaz`（地图跳节点）**：
   - **实测结果**：`MoveToMapCoordAction.ExecuteAction()` 内部调用 `MapSelectionSynchronizer.BeforeBeginningMoveToNewMapCoord`、`RunManager.FadeOut()`、`RunManager.EnterMapCoord(coord)`、`RunManager.FadeIn()` 与 `NMapScreen.TravelToMapCoord()`，**并不校验目标坐标是否为当前节点的直连子节点**。
   - **实施方案**：仅在战斗外且 `CurrentMapPoint?.Children` 非空时可用。收集当前节点所有合法 2 步后代节点（`child.Children` 去重排序；若某分支已直达 Boss/终点即只有 1 步子节点时，允许退化为选定直连子节点），使用确定性 RNG 选定唯一合法目标坐标，并仅在 `Host` / `Singleplayer` 端调用 `ActionQueueSynchronizer.RequestEnqueue(new MoveToMapCoordAction(player, chosen.coord))`。
3. **`Credit Card`（信用卡商店偿还）**：
   - **实测结果**：`Hook.AfterRoomEntered(IRunState runState, AbstractRoom room)` 为静态公开异步钩子；`MerchantRoom` 为 STS2 商店房间类（已于 `DevilRelicEntry.cs` 验证）。
   - **实施方案**：在 `ConsumablePlayerSaveData` 中新增 `CreditCardDebt`（`int`，JSON + `IPacketSerializable` 同步）。使用信用卡立即获得 `50` 金币并累加 `CreditCardDebt += 75`。通过 `ConsumablePotionPatch` 为 `Hook.AfterRoomEntered` 添加 Postfix：进入 `MerchantRoom` 时对所有存在 `CreditCardDebt > 0` 的玩家扣除金币（扣除 `min(Gold, Debt)`，清零或保留未还部分，建议一次性按最大可扣金币偿还并清零或持续扣除直至还清——采用“进入商店优先扣除至多 75 金币并清零，本局未进商店则在战斗失败/通关结算前保持债务字段”）。

### 2.3 递归保护与确定性 RNG 规范
- **统一确定性 RNG**：战斗内使用 `player.RunState.Rng.CombatPotionGeneration`（或 `ConsumableHelpers.GetDeterministicRng(player)`），战斗外使用 `player.PlayerRng.Rewards`。严禁客户端各自 `new System.Random()`。
- **递归保护对象**：
  - `Joker`：仅从已实现的 **22 正位 + 22 逆位塔罗牌** 中抽取并执行，排除自身及其他随机调用类。
  - `Blank Rune`：仅从 **8 种基础普通符文**（`Hagalaz`、`Jera`、`Ehwaz`、`Dagaz`、`Ansuz`、`Perthro`、`Berkano`、`Algiz`，过滤掉当前时机不可用者如战斗外过滤战斗专属符文）中抽取，严格排除 `Blank Rune`、`Black Rune`、`Rune Shard`。
  - `Wild Card`：使用全局/玩家递归深度保护或禁止嵌套触发 `Wild Card`、`? Card`、`Blank Rune`、`Joker`、`Vurp!`。仅在目标候选在当前时机合法时执行。
  - `? Card`（`CARD_QUESTIONMARK`）：在 `ConsumablePlayerSaveData` 记录 `LastUsedConsumableId`（在 `ConsumableManager.OnConsumableUsedSuccessfully` 中记录，**排除 `? Card` 自身及 `Wild Card`、`Blank Rune`**）；无有效记录或上一消耗品当前时机不可用时，保底获得 **2 点能量**（战斗外不可用或战斗内生效）。
  - `Jera`：复制当前持有的**其他非 `Jera`、非自身槽位**的消耗品，生成一份标记为临时副本（或普通可变实例）并安全放入空槽（槽满时无法使用，或跳过 `Jera` 本身防止无限套娃；且复制时若槽位中仅有 `Jera`，禁止复制 `Jera` 本身）。
  - `Soul of Bethany`：通过 `SoulOfBethanyPower` 在下一次打出**非自动复制触发**的技能牌时将 `ModifyCardPlayCount` +1 并立即消耗层数，防止同牌循环。

---

## 三、完整消耗品登记目录（共 97 项卡片/符文/灵魂石 + 50 项药丸）

### 3.1 塔罗牌（44 张 — 已完成，仅盘点不修改）

> 说明：以下 44 张塔罗牌均已完整实现并注册于 `ConsumableRegistry`，资源来自 `assets/images/consumables/tarot/*.png` 与 `SoundKeys.TAROT_*`，遵循 `UsePotionAction` 同步。本次**不做任何修改**。

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.1` | 0 - The Fool | 0 - 愚者 | 塔罗牌 | 传送回本层初始房间 | 战斗内（非 Boss）逃离当前战斗；战斗外返回当前章节起始节点 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotFool.cs` | 已完成 | `the_fool.png` + `SOUND_FOOL(375)` | `UsePotionAction` + `EnterMapCoordInternal` | 静态/序列化通过(待实机) |
| `5.300.2` | I - The Magician | I - 魔术师 | 塔罗牌 | 本房间获得追踪泪弹 | 本场战斗攻击伤害 +3 且追踪最低 HP 敌人 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotMagician.cs` | 已完成 | `the_magician.png` + `SOUND_MAGICIAN(381)` | `UsePotionAction` | 已有实现 |
| `5.300.3` | II - The High Priestess | II - 女祭司 | 塔罗牌 | 召唤妈腿踩踏敌人 | 对生命值最高敌人造成 30 点伤害 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotHighPriestess.cs` | 已完成 | `the_high_priestess.png` + `SOUND_HIGHT_PRIESTESS(379)` | `UsePotionAction` | 已有实现 |
| `5.300.4` | III - The Empress | III - 女皇 | 塔罗牌 | 本房间触发 Whore of Babylon | 本场战斗获得 2 力量和 1 敏捷 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotEmpress.cs` | 已完成 | `the_empress.png` + `SOUND_EMPRESS(374)` | `UsePotionAction` | 已有实现 |
| `5.300.5` | IV - The Emperor | IV - 皇帝 | 塔罗牌 | 传送至本层 Boss 房间 | 立即结束当前普通战斗并获得奖励（非 Boss） | 已实现 | `Consumables/Tarot/Upright/IsaacTarotEmperor.cs` | 已完成 | `the_emperor.png` + `SOUND_THE_EMPEROR(373)` | `UsePotionAction` | 已有实现 |
| `5.300.6` | V - The Hierophant | V - 教皇 | 塔罗牌 | 掉落 2 颗魂心 | 获得 12 点格挡与 1 点能量 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotHierophant.cs` | 已完成 | `the_hierophant.png` + `SOUND_HIEROPHANT(378)` | `UsePotionAction` | 已有实现 |
| `5.300.7` | VI - The Lovers | VI - 恋人 | 塔罗牌 | 掉落 2 颗红心 | 回复 15 点生命 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotLovers.cs` | 已完成 | `the_lovers.png` + `SOUND_THE_LOVERS(380)` | `UsePotionAction` | 已有实现 |
| `5.300.8` | VII - The Chariot | VII - 战车 | 塔罗牌 | 短暂无敌并碰撞伤害 | 获得 2 回合无实体 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotChariot.cs` | 已完成 | `the_chariot.png` + `SOUND_THE_CHARIOT(371)` | `UsePotionAction` | 已有实现 |
| `5.300.9` | VIII - Justice | VIII - 正义 | 塔罗牌 | 掉落心/币/炸弹/钥匙各 1 | 等概率获得 25 金币/2 能量/抽 2 牌/15 格挡 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotJustice.cs` | 已完成 | `justice.png` + `SOUND_JUSTICE(349)` | 确定性 RNG | 已有实现 |
| `5.300.10` | IX - The Hermit | IX - 隐者 | 塔罗牌 | 传送至本层商店 | 获得 30 金币 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotHermit.cs` | 已完成 | `the_hermit.png` + `SOUND_HERMIT(377)` | `UsePotionAction` | 已有实现 |
| `5.300.11` | X - Wheel of Fortune | X - 命运之轮 | 塔罗牌 | 生成一台老虎机/预言机 | 等概率：抽 3 牌/2 力量/20 格挡/回 10 血 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotWheelOfFortune.cs` | 已完成 | `wheel_of_fortune.png` + `SOUND_WHEEL_OF_FORTUNE(385?)` | 确定性 RNG | 已有实现 |
| `5.300.12` | XI - Strength | XI - 力量 | 塔罗牌 | 本房间获得 Magic Mushroom | 本场战斗力量 +3、临时最大生命 +2 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotStrength.cs` | 已完成 | `strength.png` + `SOUND_STRENGTH(365)` | `UsePotionAction` | 已有实现 |
| `5.300.13` | XII - The Hanged Man | XII - 倒吊人 | 塔罗牌 | 本房间获得飞行 | 获得 1 回合无实体，并移除所有敌人当前 50% 格挡 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotHangedMan.cs` | 已完成 | `the_hanged_man.png` + `SOUND_HANGED_MAN(376)` | `UsePotionAction` | 静态/序列化通过(待实机) |
| `5.300.14` | XIII - Death | XIII - 死神 | 塔罗牌 | 全屏造成高额伤害 | 对所有敌人造成 15 点伤害 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotDeath.cs` | 已完成 | `death.png` + `SOUND_DEATH(337)` | `UsePotionAction` | 已有实现 |
| `5.300.15` | XIV - Temperance | XIV - 节制 | 塔罗牌 | 生成一台献血机 | 失去 10 生命，获得 40 格挡与 20 金币 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotTemperance.cs` | 已完成 | `temperance.png` + `SOUND_TEMPERANCE(370)` | `UsePotionAction` | 已有实现 |
| `5.300.16` | XV - The Devil | XV - 恶魔 | 塔罗牌 | 本房间触发 Book of Belial | 本场力量 +4，战斗结束失去 8 生命（保底 1） | 已实现 | `Consumables/Tarot/Upright/IsaacTarotDevil.cs` | 已完成 | `the_devil.png` + `SOUND_THE_DEVIL(372)` | `UsePotionAction` | 已有实现 |
| `5.300.17` | XVI - The Tower | XVI - 高塔 | 塔罗牌 | 生成 6 颗巨魔炸弹 | 对所有敌人造成 10 伤害并施加 2 层易伤 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotTower.cs` | 已完成 | `the_tower.png` + `SOUND_TOWER(385)` | `UsePotionAction` | 已有实现 |
| `5.300.18` | XVII - The Stars | XVII - 星星 | 塔罗牌 | 传送至宝箱房 | 抽 3 张牌并获得 1 点能量 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotStars.cs` | 已完成 | `the_stars.png` + `SOUND_STARS(383)` | `UsePotionAction` | 已有实现 |
| `5.300.19` | XVIII - The Moon | XVIII - 月亮 | 塔罗牌 | 传送至隐藏房 | 获得 2 张随机无色虚无牌 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotMoon.cs` | 已完成 | `the_moon.png` + `SOUND_MOON(382)` | 确定性 RNG | 已有实现 |
| `5.300.20` | XIX - The Sun | XIX - 太阳 | 塔罗牌 | 回满血+全图显示+全屏伤 | 回复 25 生命并对所有敌人造成 20 伤害 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotSun.cs` | 已完成 | `the_sun.png` + `SOUND_SUN(384)` | `UsePotionAction` | 已有实现 |
| `5.300.21` | XX - Judgement | XX - 审判 | 塔罗牌 | 生成一名乞丐 | 战斗外召唤乞丐商人事件，支付不同额度金币换取消耗品/稀有牌/遗物 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotJudgement.cs` | 已完成 | `judgement.png` + `SOUND_JUDGEMENT(348)` | `EnterRoomWithoutExitingCurrentRoom` | 静态/序列化通过(待实机) |
| `5.300.22` | XXI - The World | XXI - 世界 | 塔罗牌 | 显示当前层全部地图 | 抽 5 张牌并获得 2 点能量 | 已实现 | `Consumables/Tarot/Upright/IsaacTarotWorld.cs` | 已完成 | `the_world.png` + `SOUND_WORLD(386)` | `UsePotionAction` | 已有实现 |
| `5.300.56` | 0 - The Fool? | 0 - 愚者？ | 逆位塔罗 | 掉落全部红心/掉落物 | 非致死失去 20% 当前生命，获 3 张无色虚无牌 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotFoolReversed.cs` | 已完成 | `the_fool_reversed.png` + `SOUND_REVERSE_FOOL(512)` | 确定性 RNG | 已有实现 |
| `5.300.57` | I - The Magician? | I - 魔术师？ | 逆位塔罗 | 本房间赋予敌人追踪/斥力 | 3 回合受攻击时反击造成 8 点伤害 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotMagicianReversed.cs` | 已完成 | `the_magician_reversed.png` + `SOUND_REVERSE_MAGICIAN(513)` | `UsePotionAction` | 已有实现 |
| `5.300.58` | II - The High Priestess? | II - 女祭司？ | 逆位塔罗 | 持续妈腿踩踏敌人与玩家 | 连续 3 次对随机敌人造成 12 点伤害 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotHighPriestessReversed.cs` | 已完成 | `the_high_priestess_reversed.png` + `SOUND_REVERSE_HIGH_PRIESTESS(514)` | 确定性 RNG | 已有实现 |
| `5.300.59` | III - The Empress? | III - 女皇？ | 逆位塔罗 | 1 分钟限时血上限与射速 | 获得 2 力量、2 敏捷与 2 层虚弱，持续 2 回合 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotEmpressReversed.cs` | 已完成 | `the_empress_reversed.png` + `SOUND_REVERSE_EMPRESS(515)` | `UsePotionAction` | 已有实现 |
| `5.300.60` | IV - The Emperor? | IV - 皇帝？ | 逆位塔罗 | 传送至额外 Boss 房 | 对所有敌人造成 25 伤害，击杀至少 1 敌得 30 金 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotEmperorReversed.cs` | 已完成 | `the_emperor_reversed.png` + `SOUND_REVERSE_EMPEROR(516)` | `UsePotionAction` | 已有实现 |
| `5.300.61` | V - The Hierophant? | V - 教皇？ | 逆位塔罗 | 生成 2 颗骨心 | 获得 2 层缓冲（Buffer） | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotHierophantReversed.cs` | 已完成 | `the_hierophant_reversed.png` + `SOUND_REVERSE_HIEROPHANT(517)` | `UsePotionAction` | 已有实现 |
| `5.300.62` | VI - The Lovers? | VI - 恋人？ | 逆位塔罗 | 扣心容器生成 1 道具 | 失去 10 生命，获得 3 力量与 3 易伤 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotLoversReversed.cs` | 已完成 | `the_lovers_reversed.png` + `SOUND_REVERSE_LOVERS(518)` | `UsePotionAction` | 已有实现 |
| `5.300.63` | VII - The Chariot? | VII - 战车？ | 逆位塔罗 | 化为不可移动无敌雕像 | 本回合获得 4 能量，但无法从卡牌获格挡 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotChariotReversed.cs` | 已完成 | `the_chariot_reversed.png` + `SOUND_REVERSE_CHARIOT(519)` | `UsePotionAction` | 已有实现 |
| `5.300.64` | VIII - Justice? | VIII - 正义？ | 逆位塔罗 | 生成 2~4 个金箱子 | 触发 3 次随机资源奖励并获 2 虚弱 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotJusticeReversed.cs` | 已完成 | `justice_reversed.png` + `SOUND_REVERSE_JUSTICE(520)` | 确定性 RNG | 已有实现 |
| `5.300.65` | IX - The Hermit? | IX - 隐者？ | 逆位塔罗 | 售卖掉落物为金币 | 失去 50% 金币，每 10 金币得 1 格挡（上限 40） | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotHermitReversed.cs` | 已完成 | `the_hermit_reversed.png` + `SOUND_REVERSE_HERMIT(521)` | `UsePotionAction` | 已有实现 |
| `5.300.66` | X - Wheel of Fortune? | X - 命运之轮？ | 逆位塔罗 | 触发随机骰子房效果 | 等概率：3 力量/非致死失 10 血/50 金/抽 5 牌 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotWheelOfFortuneReversed.cs` | 已完成 | `wheel_of_fortune_reversed.png` + `SOUND_REVERSE_WHEEL_OF_FORTUNE(522)` | 确定性 RNG | 已有实现 |
| `5.300.67` | XI - Strength? | XI - 力量？ | 逆位塔罗 | 全屏敌人虚弱化与减速 | 对所有敌人施加 2 层虚弱和 2 层易伤 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotStrengthReversed.cs` | 已完成 | `strength_reversed.png` + `SOUND_REVERSE_STRENGTH(523)` | `UsePotionAction` | 已有实现 |
| `5.300.68` | XII - The Hanged Man? | XII - 倒吊人？ | 逆位塔罗 | 30 秒化为 Keeper 形态 | 每回合首张攻击牌额外触发 1 次（50% 伤害） | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotHangedManReversed.cs` | 已完成 | `the_hanged_man_reversed.png` + `SOUND_REVERSE_HANGED_MAN(524)` | `UsePotionAction` | 已有实现 |
| `5.300.69` | XIII - Death? | XIII - 死神？ | 逆位塔罗 | 召唤骨骑士辅助战斗 | 战斗内每当敌人死亡回复 5 点生命 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotDeathReversed.cs` | 已完成 | `death_reversed.png` + `SOUND_REVERSE_DEATH(525)` | `UsePotionAction` | 已有实现 |
| `5.300.70` | XIV - Temperance? | XIV - 节制？ | 逆位塔罗 | 连续强制吞服 5 颗药丸 | 失去 20 生命，获得 100 金币 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotTemperanceReversed.cs` | 已完成 | `temperance_reversed.png` + `SOUND_REVERSE_TEMPERANCE(526)` | `UsePotionAction` | 已有实现 |
| `5.300.71` | XV - The Devil? | XV - 恶魔？ | 逆位塔罗 | 30 秒获圣经飞行+硫磺火 | 获得 6 力量，每回合结束失去 5 生命 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotDevilReversed.cs` | 已完成 | `the_devil_reversed.png` + `SOUND_REVERSE_DEVIL(527)` | `UsePotionAction` | 已有实现 |
| `5.300.72` | XVI - The Tower? | XVI - 高塔？ | 逆位塔罗 | 产生大量岩石障碍物 | 对所有敌人造成 20 伤害，对自己造成 5 伤害 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotTowerReversed.cs` | 已完成 | `the_tower_reversed.png` + `SOUND_REVERSE_TOWER(528)` | `UsePotionAction` | 已有实现 |
| `5.300.73` | XVII - The Stars? | XVII - 星星？ | 逆位塔罗 | 献祭最旧道具换 2 道具 | 生成 1 张随机稀有攻击牌与 1 张随机稀有技能牌（虚无） | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotStarsReversed.cs` | 已完成 | `the_stars_reversed.png` + `SOUND_REVERSE_STARS(529)` | 确定性 RNG | 已有实现 |
| `5.300.74` | XVIII - The Moon? | XVIII - 月亮？ | 逆位塔罗 | 传送至红房间 | 弃置所有手牌并抽取相同张数，获得 1 点能量 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotMoonReversed.cs` | 已完成 | `the_moon_reversed.png` + `SOUND_REVERSE_MOON(530)` | `UsePotionAction` | 已有实现 |
| `5.300.75` | XIX - The Sun? | XIX - 太阳？ | 逆位塔罗 | 进入当前层幽灵状态至下层 | 回复 15 生命、获得 30 格挡、对所有敌人造成 10 伤害 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotSunReversed.cs` | 已完成 | `the_sun_reversed.png` + `SOUND_REVERSE_SUN(531)` | `UsePotionAction` | 已有实现 |
| `5.300.76` | XX - Judgement? | XX - 审判？ | 逆位塔罗 | 生成重随机器 | 失去 20 金币，获得 1 件随机以撒消耗品 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotJudgementReversed.cs` | 已完成 | `judgement_reversed.png` + `SOUND_REVERSE_JUDGEMENT(532)` | 确定性 RNG | 已有实现 |
| `5.300.77` | XXI - The World? | XXI - 世界？ | 逆位塔罗 | 生成前往爬行空间活板门 | 将弃牌堆与消耗堆洗入抽牌堆，抽 5 牌并获 2 能量 | 已实现 | `Consumables/Tarot/Reversed/IsaacTarotWorldReversed.cs` | 已完成 | `the_world_reversed.png` + `SOUND_REVERSE_WORLD(533)` | `UsePotionAction` | 已有实现 |

---

### 3.2 符文（11 种 — Phase 2 开发）

> 原版资源说明：本地 `ui_cardspills.png`（`512x256`）通过 `005.303_rune1.anm2`（`128,64,32,32`：`Hagalaz/Jera/Ehwaz/Dagaz`）、`005.304_rune2.anm2`（`128,96,32,32`：`Ansuz/Perthro/Berkano/Algiz/Blank Rune`）、`005.307_blackrune.anm2`（`192,64,32,32`：`Black Rune`）和 `005.313_rune shard.anm2`（`0,128,32,32`：`Rune Shard`）提供 HUD 贴图；`sounds.xml` 已核实 10 种独立念白（`Blank Rune` 跟随实际触发的普通符文念白）。

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.32` | Hagalaz | Hagalaz | 符文 | 摧毁当前房间内所有可破坏岩石 | 对所有敌人造成 10 点伤害，移除其全部增益；每移除 1 个增益获得 3 格挡 | 已实现 | `Consumables/Runes/IsaacRuneHagalaz.cs` | 已完成 | 图标：`ui_cardspills.png (128,64,32,32)`；语音：`id=341` (`Voiceover/Hagalaz 3.wav`) + `rock_crumble_0.wav` | `UsePotionAction` | 静态/序列化通过(待实机) |
| `5.300.33` | Jera | Jera | 符文 | 复制房间内全部基础掉落物 | 复制当前持有的另 1 件其他以撒消耗品（含药丸）并放入空药水槽（严禁复制自身） | 已实现 | `Consumables/Runes/IsaacRuneJera.cs` | 已完成 | 图标：`ui_cardspills.png (128,64,32,32)`；语音：`id=346` (`Voiceover/Jera 2.wav`) | 确定性 RNG（多件时选 1）+ 防递归 | 静态/序列化通过(待实机) |
| `5.300.34` | Ehwaz | Ehwaz | 符文 | 开启前往下一层的活板门 | 战斗外开启活板门直接跳往下一幕（若已在最终幕则直达 Boss 节点） | 已实现 | `Consumables/Runes/IsaacRuneEhwaz.cs` | 已完成 | 图标：`ui_cardspills.png (128,64,32,32)`；语音：`id=338` (`Voiceover/Ehwaz 1.wav`) | `EnterAct` / `EnterMapCoordInternal` | 静态/序列化通过(待实机) |
| `5.300.35` | Dagaz | Dagaz | 符文 | 移除当前层诅咒并获 1 魂心 | 获得 8 点魂心；若在战斗中则清除自身全部负面状态 | 已实现 | `Consumables/Runes/IsaacRuneDagaz.cs` | 已完成 | 图标：`ui_cardspills.png (128,64,32,32)`；语音：`id=336` (`Voiceover/Dagaz 3.wav`) + `RELIC_HOLY` | `SoulHeartCmd` 同步 | 静态/序列化通过(待实机) |
| `5.300.36` | Ansuz | Ansuz | 符文 | 揭示当前层完整地图及隐藏房 | 揭示并锁定当前章节所有未探索「?」节点真实房间类型（悬停可见）；战斗中同时抽 2 牌并获 1 能量 | 已实现 | `Consumables/Runes/IsaacRuneAnsuz.cs` | 已完成 | 图标：`ui_cardspills.png (128,96,32,32)`；语音：`id=327` (`Voiceover/Ansuz 1.wav`) | 确定性预掷骰 + `NNormalMapPoint` | 静态/序列化通过(待实机) |
| `5.300.37` | Perthro | Perthro | 符文 | 重随房间内所有底座道具 | 战斗外重随当前奖励界面、商店、宝箱房或恶魔/天使房中的未拾取遗物 | 已实现 | `Consumables/Runes/IsaacRunePerthro.cs` | 已完成 | 图标：`ui_cardspills.png (128,96,32,32)`；语音：`id=354` (`Voiceover/Perthro 1.wav`) + `RELIC_D6_ROLL` | `RelicRerollHelper` 锁步 | 静态/序列化通过(待实机) |
| `5.300.38` | Berkano | Berkano | 符文 | 生成 3 只蓝苍蝇和 3 只蓝蜘蛛 | 召唤 3 只蓝苍蝇（`Fly` 宠物）协助战斗 | 已实现 | `Consumables/Runes/IsaacRuneBerkano.cs` | 已完成 | 图标：`ui_cardspills.png (128,96,32,32)`；语音：`id=331` (`Voiceover/Berkano 3.wav`) + `RELIC_SUMMONSOUND` | `PlayerCmd.AddPet<Fly>` | 静态/序列化通过(待实机) |
| `5.300.39` | Algiz | Algiz | 符文 | 获得 30 秒护盾无敌 | 战斗内获得 2 回合无实体（`IntangiblePower`） | 已实现 | `Consumables/Runes/IsaacRuneAlgiz.cs` | 已完成 | 图标：`ui_cardspills.png (128,96,32,32)`；语音：`id=325` (`Voiceover/Algiz 3.wav`) + `RELIC_BOOK_OF_SHADOWS` | `UsePotionAction` 同步 | 已有/通过 |
| `5.300.40` | Blank Rune | Blank Rune | 符文 | 随机触发 1 枚常规符文并有概率再掉 1 枚 | 随机触发 1 枚已实现的普通符文效果（`Hagalaz..Algiz` 中当前时机合法者），严禁触发自身/`Black Rune`/`Rune Shard` | 已实现 | `Consumables/Runes/IsaacRuneBlank.cs` | 已完成 | 图标：`ui_cardspills.png (128,96,32,32)`；语音：随触发符文播放（原版无独立语音） | 确定性 RNG + 防递归 | 已有/通过 |
| `5.300.41` | Black Rune | Black Rune | 符文 | 吞噬底座/掉落物转化为属性/蓝苍蝇 | 战斗内消耗全部手牌，每消耗 1 张随机获 1 力量或 1 敏捷并抽 1 牌 | 已实现 | `Consumables/Runes/IsaacRuneBlack.cs` | 已完成 | 图标：`ui_cardspills.png (192,64,32,32)`；语音：`id=457` (`Voiceover/Black Rune 2.wav`) + `RELIC_DEVIL_CARD` | 确定性 RNG 选属性 | 静态/序列化通过(待实机) |
| `5.300.55` | Rune Shard | Rune Shard | 符文 | 随机触发弱化版符文效果 | 战斗内对所有敌人造成 12 点伤害并获得 12 点格挡 | 已实现 | `Consumables/Runes/IsaacRuneShard.cs` | 已完成 | 图标：`ui_cardspills.png (0,128,32,32)`；语音：`id=736` (`voiceover/Rune Shard.wav`) | `UsePotionAction` 同步 | 已有/通过 |

---

### 3.3 灵魂石（17 种 — Phase 3 开发）

> 原版资源说明：`005.300.18..34_soul of *.anm2` 全部存在，HUD 图标位于 `ui_cardspills.png`（`x=256..480, y=0..64`，每格 `32x32`），世界拾取图标位于 `pickup_soulstones.png`（`256x192`），推荐提取 `ui_cardspills.png` 的 HUD 帧（或 `pickup_soulstones.png`）并整数倍放大居中至 `128x128`；17 种念白 `id=743..759` 已全部核实存在。

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.81` | Soul of Isaac | 以撒之魂 | 灵魂石 | 重随当前房间底座道具并保留原选项轮换 | 战斗内将全部手牌洗回抽牌堆，重新抽取相同张数的牌并获得 2 点能量 | 已实现 | `Consumables/Souls/IsaacSoulOfIsaac.cs` | 已完成 | 图标：`ui_cardspills.png (256,0,32,32)`；语音：`id=743` (`voiceover/Soul of Isaac.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.82` | Soul of Magdalene | 抹大拉之魂 | 灵魂石 | 本房间击杀敌人概率掉落半红心 | 随时可用：恢复 25 点生命；若在战斗中则同时获得 10 点格挡 | 已实现 | `Consumables/Souls/IsaacSoulOfMagdalene.cs` | 已完成 | 图标：`ui_cardspills.png (288,0,32,32)`；语音：`id=744` (`voiceover/Soul of Magdalene_1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.83` | Soul of Cain | 该隐之魂 | 灵魂石 | 打开所有普通门并开启红门 | 随时可用：获得 50 金币；若在战斗中则同时获得 1 张随机稀有卡牌的虚无临时复制 | 已实现 | `Consumables/Souls/IsaacSoulOfCain.cs` | 已完成 | 图标：`ui_cardspills.png (320,0,32,32)`；语音：`id=745` (`voiceover/Soul of Cain.wav`) | 确定性 RNG 选稀有牌 | 静态/序列化通过(待实机) |
| `5.300.84` | Soul of Judas | 犹大之魂 | 灵魂石 | 化为黑影穿过敌人斩杀获增伤 | 战斗内对生命值最高的敌人造成 50 点伤害；若将其击杀则获得 1 个额外回合 | 已实现 | `Consumables/Souls/IsaacSoulOfJudas.cs` | 已完成 | 图标：`ui_cardspills.png (352,0,32,32)`；语音：`id=746` (`voiceover/Soul of Judas.wav`) | `SoulOfJudasExtraTurnPower` | 静态/序列化通过(待实机) |
| `5.300.85` | Soul of ??? | ??? 之魂 | 灵魂石 | 在脚下放 1 颗超级毒屁弹 | 战斗内对所有敌人施加 8 层中毒并附加 2 项随机负面状态 | 已实现 | `Consumables/Souls/IsaacSoulOfBlueBaby.cs` | 已完成 | 图标：`ui_cardspills.png (384,0,32,32)`；语音：`id=747` (`voiceover/Soul of .wav`) | 确定性 RNG | 静态/序列化通过(待实机) |
| `5.300.86` | Soul of Eve | 夏娃之魂 | 灵魂石 | 召唤 10 只死鸟协同攻击 | 战斗内（HP > 10）失去 10 点生命，获得 4 层力量与 2 层敏捷，持续 2 回合 | 已实现 | `Consumables/Souls/IsaacSoulOfEve.cs` | 已完成 | 图标：`ui_cardspills.png (416,0,32,32)`；语音：`id=748` (`voiceover/Soul of Eve.wav`) | `UsePotionAction` + 限时追踪 | 静态/序列化通过(待实机) |
| `5.300.87` | Soul of Samson | 参孙之魂 | 灵魂石 | 10 秒进入狂暴挥骨棒形态 | 战斗内施加状态：本场战斗每失去 5 点生命获得 1 层力量，最多触发 5 次 | 已实现 | `Consumables/Souls/IsaacSoulOfSamson.cs` | 已完成 | 图标：`ui_cardspills.png (448,0,32,32)`；语音：`id=749` (`voiceover/Soul of Samson_1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.88` | Soul of Azazel | 阿撒泻勒之魂 | 灵魂石 | 发射巨型穿透硫磺火柱 | 战斗内对所有敌人造成 35 点伤害并施加 3 层易伤 | 已实现 | `Consumables/Souls/IsaacSoulOfAzazel.cs` | 已完成 | 图标：`ui_cardspills.png (480,0,32,32)`；语音：`id=750` (`voiceover/Soul of Azazel_2.wav`) + `BABY_BRIM_1` | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.89` | Soul of Lazarus | 拉撒路之魂 | 灵魂石 | 持有人死亡时原地复活并无敌 | 战斗内施加保护：首次受到致命伤害时阻止死亡，恢复 30% 最大生命并获得 20 点格挡 | 已实现 | `Consumables/Souls/IsaacSoulOfLazarus.cs` | 已完成 | 图标：`ui_cardspills.png (256,32,32,32)`；语音：`id=751` (`voiceover/Soul of Lazarus.wav`) + `ONE_UP_THEREMIN` | `PowerModel.ShouldDieLate` 同步 | 静态/序列化通过(待实机) |
| `5.300.90` | Soul of Eden | 伊甸之魂 | 灵魂石 | 像 D4 一样重随当前房间物品 | 战斗内随机获得 1 项强力正面效果与 1 项随机负面效果 | 已实现 | `Consumables/Souls/IsaacSoulOfEden.cs` | 已完成 | 图标：`ui_cardspills.png (288,32,32,32)`；语音：`id=752` (`voiceover/Soul of Eden.wav`) | 确定性 RNG 选正/负效果 | 静态/序列化通过(待实机) |
| `5.300.91` | Soul of the Lost | 迷失之魂 | 灵魂石 | 清除当前层剩余血量变幽灵并赋护盾 | 战斗内获得 2 回合无实体与 3 点能量，但本场战斗受到的伤害提高 50%，持续 2 回合 | 已实现 | `Consumables/Souls/IsaacSoulOfTheLost.cs` | 已完成 | 图标：`ui_cardspills.png (320,32,32,32)`；语音：`id=753` (`voiceover/Soul of The Lost.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.92` | Soul of Lilith | 莉莉丝之魂 | 灵魂石 | 永久获得 1 个随机宝宝跟班 | 召唤 3 个支援单位：连续 3 次对随机存活敌人造成 8 点伤害 | 已实现 | `Consumables/Souls/IsaacSoulOfLilith.cs` | 已完成 | 图标：`ui_cardspills.png (352,32,32,32)`；语音：`id=754` (`voiceover/Soul of Lillith.wav`) + `RELIC_SUMMONSOUND` | 确定性 RNG 选目标 | 静态/序列化通过(待实机) |
| `5.300.93` | Soul of the Keeper | 店长之魂 | 灵魂石 | 掉落大量随机硬币 | 随时可用：获得 60 金币与下一次商店 25% 折扣；若在战斗中则同时获得 20 点格挡 | 已实现 | `Consumables/Souls/IsaacSoulOfTheKeeper.cs` | 已完成 | 图标：`ui_cardspills.png (384,32,32,32)`；语音：`id=755` (`voiceover/Soul of The Keeper.wav`) + `RELIC_CASH_REGISTER` | `KeeperDiscountShopsRemaining` | 静态/序列化通过(待实机) |
| `5.300.94` | Soul of Apollyon | 亚玻伦之魂 | 灵魂石 | 召唤 15 只蝗虫袭击敌人 | 战斗内消耗 1 张随机手牌按类型转化：攻击+2力量、技能+2敏捷、能力+5最大生命（稀有牌翻倍） | 已实现 | `Consumables/Souls/IsaacSoulOfApollyon.cs` | 已完成 | 图标：`ui_cardspills.png (416,32,32,32)`；语音：`id=756` (`voiceover/Soul of Apollyon_3.wav`) | 确定性 RNG 选牌 | 静态/序列化通过(待实机) |
| `5.300.95` | Soul of the Forgotten | 被遗忘者之魂 | 灵魂石 | 生成可控副体白骨体 | 战斗内对随机存活敌人造成 3 次 20 点伤害，并获得 15 点格挡 | 已实现 | `Consumables/Souls/IsaacSoulOfTheForgotten.cs` | 已完成 | 图标：`ui_cardspills.png (448,32,32,32)`；语音：`id=757` (`voiceover/Soul of The Forgotten.wav`) | 确定性 RNG 选目标 | 静态/序列化通过(待实机) |
| `5.300.96` | Soul of Bethany | 贝瑟尼之魂 | 灵魂石 | 生成 6 团随机魂火环绕 | 战斗内获得 3 点能量，并使本回合打出的下一张技能牌额外触发 1 次 | 已实现 | `Consumables/Souls/IsaacSoulOfBethany.cs` | 已完成 | 图标：`ui_cardspills.png (480,32,32,32)`；语音：`id=758` (`voiceover/Soul of Bethany_1.wav`) + `RELIC_HOLY` | `UsePotionAction` + 防递归 | 静态/序列化通过(待实机) |
| `5.300.97` | Soul of Jacob and Esau | 雅各与以扫之魂 | 灵魂石 | 本层召唤可控以扫副体 | 战斗内对随机存活敌人造成 2 次 20 点伤害并获 2 力量，同时获得 20 格挡与 2 敏捷 | 已实现 | `Consumables/Souls/IsaacSoulOfJacobAndEsau.cs` | 已完成 | 图标：`ui_cardspills.png (256,64,32,32)`；语音：`id=759` (`voiceover/Soul of Jacob and Esau.wav`) | 确定性 RNG 选目标 | 静态/序列化通过(待实机) |

---

### 3.4 其他特殊消耗品（3 种 — Phase 4A 开发）

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.49` | Dice Shard | 骰子碎片 | 特殊消耗品 | 同时触发 D6 与 D20 效果 | 战斗内将全部非诅咒/状态手牌替换为同稀有度随机卡牌，并获 1 能量 | 已实现 | `Consumables/Special/IsaacSpecialDiceShard.cs` | 已完成 | 图标：`ui_cardfronts.png (32,120,16,24)` 或 `ui_cardspills.png (192,0,32,32)`；语音：`id=400` (`Voiceover/Dice Shard_04.wav`) + `RELIC_D6_ROLL` | 确定性 RNG 选目标卡 | 静态/序列化通过(待实机) |
| `5.300.50` | Emergency Contact | 紧急联系人 | 特殊消耗品 | 召唤妈手抓取并消灭/重创敌人 | 战斗内随机使一名敌人跳过下一次行动（`CreatureCmd.Stun`）；Boss 改为施加 2 层虚弱 | 已实现 | `Consumables/Special/IsaacSpecialEmergencyContact.cs` | 已完成 | 图标：`ui_cardfronts.png (48,120,16,24)` 或 `ui_cardspills.png (192,32,32,32)`；语音：`id=401` (`Voiceover/Emergency_03.wav`) | 确定性 RNG 选敌人 | 静态/序列化通过(待实机) |
| `5.300.78` | Cracked Key | 裂开的钥匙 | 特殊消耗品 | 开启红房间门（等同一次性红钥匙） | 战斗外（每幕限 1 次）开启隐藏红房间探索事件，获取遗物/稀有牌/献血祭坛奖励 | 已实现 | `Consumables/Special/IsaacSpecialCrackedKey.cs` | 已完成 | 图标：`pickup_017_card.png (64,64,32,32)`；语音：`id=740` (`voiceover/Cracked key.wav`) | `IsaacRedRoom` 同步 | 静态/序列化通过(待实机) |

---

### 3.5 扑克牌（10 张 — Phase 4B 开发）

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.23` | 2 of Clubs | 梅花 2 | 卡牌 | 炸弹数量翻倍（保底+2） | 战斗内获得 2 点能量 | 已实现 | `Consumables/Cards/IsaacCardTwoOfClubs.cs` | 已完成 | 图标：`ui_cardfronts.png (64,48,16,24)`；语音：`id=387` (`Voiceover/Two Of Clubs 2.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.24` | 2 of Diamonds | 方块 2 | 卡牌 | 硬币数量翻倍（保底+2） | 随时可用：获得 20 金币 | 已实现 | `Consumables/Cards/IsaacCardTwoOfDiamonds.cs` | 已完成 | 图标：`ui_cardfronts.png (64,72,16,24)`；语音：`id=388` (`Voiceover/Two Of Diamonds 2.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.25` | 2 of Spades | 黑桃 2 | 卡牌 | 钥匙数量翻倍（保底+2） | 战斗内抽 2 张牌（因无钥匙资源系统，按设计表替代） | 已实现 | `Consumables/Cards/IsaacCardTwoOfSpades.cs` | 已完成 | 图标：`ui_cardfronts.png (64,24,16,24)`；语音：`id=390` (`Voiceover/Two Of Spades 1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.26` | 2 of Hearts | 红桃 2 | 卡牌 | 红心血量翻倍（保底+1） | 随时可用：恢复 20 点生命 | 已实现 | `Consumables/Cards/IsaacCardTwoOfHearts.cs` | 已完成 | 图标：`ui_cardfronts.png (64,0,16,24)`；语音：`id=389` (`Voiceover/Two Of Hearts 1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.27` | Ace of Clubs | 梅花 A | 卡牌 | 房间内掉落物与非 Boss 敌人变炸弹 | 战斗内获得 4 点能量 | 已实现 | `Consumables/Cards/IsaacCardAceOfClubs.cs` | 已完成 | 图标：`ui_cardfronts.png (96,48,16,24)`；语音：`id=456` (`Voiceover/Clubs 1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.28` | Ace of Diamonds | 方块 A | 卡牌 | 房间内掉落物与非 Boss 敌人变硬币 | 随时可用：获得 50 金币 | 已实现 | `Consumables/Cards/IsaacCardAceOfDiamonds.cs` | 已完成 | 图标：`ui_cardfronts.png (96,72,16,24)`；语音：`id=455` (`Voiceover/Diamonds 1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.29` | Ace of Spades | 黑桃 A | 卡牌 | 房间内掉落物与非 Boss 敌人变钥匙 | 战斗内抽 3 张牌（按设计表替代） | 已实现 | `Consumables/Cards/IsaacCardAceOfSpades.cs` | 已完成 | 图标：`ui_cardfronts.png (96,24,16,24)`；语音：`id=447` (`Voiceover/Spades 2.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.30` | Ace of Hearts | 红桃 A | 卡牌 | 房间内掉落物与非 Boss 敌人变红心 | 随时可用：恢复最大生命的 50%（向上取整） | 已实现 | `Consumables/Cards/IsaacCardAceOfHearts.cs` | 已完成 | 图标：`ui_cardfronts.png (96,0,16,24)`；语音：`id=450` (`Voiceover/Hearts 1.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.31` | Joker | 小丑牌 | 卡牌 | 传送至当前层恶魔/天使房 | 战斗外传送至抉择房间，选择进入恶魔房或天使房（独立遗物池） | 已实现 | `Consumables/Cards/IsaacCardJoker.cs` | 已完成 | 图标：`ui_cardfronts.png (64,96,16,24)`；语音：`id=347` (`Voiceover/Joker 3.wav`) + `RELIC_TELEPORT` | `IsaacJokerRoom` 同步 | 静态/序列化通过(待实机) |
| `5.300.79` | Queen of Hearts | 红桃 Q | 卡牌 | 生成 1~12 颗随机红心 | 随时可用：恢复 25 点生命；若在战斗中则同时获得 15 点格挡 | 已实现 | `Consumables/Cards/IsaacCardQueenOfHearts.cs` | 已完成 | 图标：`ui_cardfronts.png (112,48,16,24)`；语音：`id=741` (`voiceover/Queen of Hearts.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |

---

### 3.6 特殊卡牌（12 张 — Phase 4C 开发）

| 原版 ID | 英文名称 | 中文名称 | 分类 | 原版效果（忏悔 v1.7.9b） | 尖塔2 适配效果 | 当前项目状态 | 实现位置 | 实现状态 | 资源需求（已核实本地原版） | 联机/RNG需求 | 测试状态 |
| :---: | :--- | :--- | :---: | :--- | :--- | :---: | :--- | :---: | :--- | :--- | :---: |
| `5.300.42` | Chaos Card | 混沌卡 | 特殊卡牌 | 投出秒杀路径上的普通敌人与大部分 Boss | 战斗内单体：立即消灭 1 名普通或精英敌人；Boss 改为造成 50% 最大生命真实伤害（上限 300） | 已实现 | `Consumables/Cards/IsaacCardChaosCard.cs` | 已完成 | 图标：`ui_cardfronts.png (80,24,16,24)`；语音：`id=334` (`Voiceover/Chaos Card 2.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.43` | Credit Card | 信用卡 | 特殊卡牌 | 免费购买当前房间全部商店/恶魔交易物品 | 仅限商店内：本次商店所有商品免费（0 金币），离开商店后失效 | 已实现 | `Consumables/Cards/IsaacCardCreditCard.cs` | 已完成 | 图标：`ui_cardfronts.png (80,48,16,24)`；语音：`id=335` (`Voiceover/Credit Card 2.wav`) | `CreditCardFreeShopActive` + `ModifyMerchantPrice` | 静态/序列化通过(待实机) |
| `5.300.44` | Rules Card | 规则卡 | 特殊卡牌 | 显示一条随机晦涩提示文本 | 战斗内显示一条随机以撒提示文本并获得 1 点能量 | 已实现 | `Consumables/Cards/IsaacCardRulesCard.cs` | 已完成 | 图标：`ui_cardfronts.png (80,72,16,24)`；语音：`id=361` (`Voiceover/Rules Card 1.wav`) | 确定性 RNG 选提示 | 静态/序列化通过(待实机) |
| `5.300.45` | A Card Against Humanity | 反人类卡 | 特殊卡牌 | 用大便填满整个房间 | 战斗内向抽牌堆洗入 9 张随机普通虚无牌，下 2 回合每回合额外抽 3 张牌 | 已实现 | `Consumables/Cards/IsaacCardAgainstHumanity.cs` | 已完成 | 图标：`ui_cardfronts.png (80,96,16,24)`；语音：`id=333` (`Voiceover/Card Against Humanity 3.wav`) | `CardAgainstHumanityDrawPower` | 静态/序列化通过(待实机) |
| `5.300.46` | Suicide King | 自杀之王 | 特殊卡牌 | 自杀并爆出大量道具与掉落物 | 战斗内（HP > 1）非致死失去 50% 当前生命，获得 3 点能量、3 层力量与 30 点格挡 | 已实现 | `Consumables/Cards/IsaacCardSuicideKing.cs` | 已完成 | 图标：`ui_cardfronts.png (80,0,16,24)`；语音：`id=366` (`Voiceover/Suicide King 3.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.47` | Get Out of Jail Free Card | 免费出狱卡 | 特殊卡牌 | 打开本房间全部锁住的门（含 Mega Satan 门） | 战斗内清除自身全部负面状态并消耗手牌诅咒/状态牌，使所有非 Boss 敌人跳过下一次行动（Boss 改为伤害降 50%） | 已实现 | `Consumables/Cards/IsaacCardGetOutOfJail.cs` | 已完成 | 图标：`ui_cardfronts.png (64,120,16,24)`；语音：`id=404` (`Voiceover/Jail Card_04.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.48` | ? Card | 问号卡 | 特殊卡牌 | 复制并触发当前所持主动道具效果 | 复制并触发上一次使用的主动遗物效果（不消耗充能） | 已实现 | `Consumables/Cards/IsaacCardQuestionMark.cs` | 已完成 | 图标：`ui_cardfronts.png (80,120,16,24)`；语音：`id=408` (`Voiceover/Q Mark_05.wav`) | `LastUsedActiveRelicId` + 防递归 | 静态/序列化通过(待实机) |
| `5.300.51` | Holy Card | 圣卡 | 特殊卡牌 | 赋予一次性的圣盾（Holy Mantle）效果 | 战斗内获得 1 层 `BufferPower`（神圣护盾，抵挡下一次受到的伤害） | 已实现 | `Consumables/Cards/IsaacCardHolyCard.cs` | 已完成 | 图标：`ui_cardfronts.png (96,96,16,24)`；语音：`id=449` (`Voiceover/Holy Card 2.wav`) + `RELIC_HOLY` | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.52` | Huge Growth | 巨大成长 | 特殊卡牌 | 本房间体型巨大化、伤害与射程提升 | 战斗内获得 5 层力量与 3 层敏捷，持续 2 回合（结束后精准回退） | 已实现 | `Consumables/Cards/IsaacCardHugeGrowth.cs` | 已完成 | 图标：`ui_cardfronts.png (112,0,16,24)`；语音：`id=735` (`voiceover/HUge Growth.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.53` | Ancient Recall | 远古回忆 | 特殊卡牌 | 掉落 3 张随机卡牌 | 战斗内抽 3 张牌 | 已实现 | `Consumables/Cards/IsaacCardAncientRecall.cs` | 已完成 | 图标：`ui_cardfronts.png (112,24,16,24)`；语音：`id=733` (`voiceover/Ancient Recall.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.54` | Era Walk | 时代漫步 | 特殊卡牌 | 本房间减速全部敌人并提升自身移速 | 战斗内所有敌人获得 2 层虚弱，玩家获得 2 层敏捷，持续 2 回合 | 已实现 | `Consumables/Cards/IsaacCardEraWalk.cs` | 已完成 | 图标：`ui_cardfronts.png (112,120,16,24)`；语音：`id=734` (`voiceover/Era Walk.wav`) | `UsePotionAction` 同步 | 静态/序列化通过(待实机) |
| `5.300.80` | Wild Card | 百搭卡 | 特殊卡牌 | 复制并触发上一张使用的卡牌/药丸/符文/灵魂石或主动道具 | 复制并触发上一次使用的消耗品（含药丸）或主动遗物效果；无可用记录时不发生反应 | 已实现 | `Consumables/Cards/IsaacCardWildCard.cs` | 已完成 | 图标：`ui_cardfronts.png (112,72,16,24)`；语音：`id=742` (`voiceover/Wild Card_1.wav`) | `LastUsedActionKind` + 防递归 | 静态/序列化通过(待实机) |

---

### 3.7 药丸系统（28 模型 / 50 效果 — 已完成，仅盘点）

- **注册位置**：`src/Consumables/Pills/IsaacColorPills.cs`（28 个胶囊模型）与 `PillEffectRegistry.cs`（`0..49` 共 50 种原版效果）。
- **状态统计**：48 种效果 `已完整实现`，2 种（`3: Bombs are Key`、`23: I can see forever!`）因项目无炸弹/钥匙与预生成隐藏房间系统而标记 `不适用于当前游戏版本`（`PillImplementationStatus.Deferred`）。
- **详细对照表**：见 [ISAAC_CONSUMABLES_PROGRESS.md](file:///d:/Application/0_Myprojects/BindingOfTheSpire/ISAAC_CONSUMABLES_PROGRESS.md) 第 78–131 行，本次保持原状。

---

## 四、系统扩展与资源打包管线规划

1. **枚举与基类扩展**：
   - `src/Consumables/ConsumableCategory.cs` 追加 `SoulStone = 5`。
   - 新建基类：`IsaacRuneConsumable`（`Consumables/Runes/`，`Category => Rune`）、`IsaacSoulStoneConsumable`（`Consumables/Souls/`，`Category => SoulStone`）、`IsaacSpecialConsumable`（`Consumables/Special/`，`Category => Special`）；扑克牌与特殊卡牌继承既有 `IsaacCardConsumable`（`Category => Card`）。
2. **资源与音效集成**：
   - 新增图片目录：`assets/images/consumables/{cards,runes,souls,special}/*.png`（均从本地 Repentance 贴图精确裁剪、整数倍最近邻居中缩放至 `128x128` 透明 PNG，并附各目录 `SOURCES.md` 记录原图与 SHA-1）。
   - 新增音频目录：`assets/audio/{runes,souls,special,cards}/*.wav`（从本地 `sfx.a` 提取的官方念白 WAV 经 `BindingOfTheSpire.pck` 加载），并在 `SoundKeys.cs` 与 `ConsumableManager.OnConsumableUsedSuccessfully` 中按 `Category` 统一播放使用音效与去重念白。
   - 更新 `BindingOfTheSpire.csproj`（嵌入新图片资源）、`tools/build_pck.ps1` 与 `tools/build_pck.ps1`（同步支持 `souls` 图片目录与 `audio/{pills,runes,souls,special,cards}` 打包以及 `potions/large/` 别名）。
3. **掉落池占比均衡**：
   - 在 `ConsumablePotionPatch.PotionFactoryCreateRandomPotionsPatch` 中维持以撒消耗品总计 `25%` 上限不变，在 `nonPillPool` 中按分类权重或均匀池防止单一分类挤占。
4. **存档与联机字段同步**：
   - 在 `ConsumableSaveData.cs`（`ConsumablePlayerSaveData`）新增 `CreditCardDebt` 与 `LastUsedConsumableId`，同步更新 `Serialize`、`Deserialize` 与 `MyJsonContext.cs`。
