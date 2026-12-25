# BindingOfTheSpire 项目指令

## 动画、特效、音效与贴图资源规范

做动画、VFX、SFX、贴图移植或改造时，**直接使用本地已解包的《以撒的结合：忏悔》资源库**：

- 根目录：`D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\`（位于 Git 仓库外，三个 mod 分支共用）
- 查找优先级：**先查 `resources-dlc3/`（Repentance 覆盖资源），找不到再查 `resources/`（Rebirth + AB + AB+）**
- 中文资源：`resources.zh/`
- 常用路径：
  - 特效贴图 / 粒子 / 激光 / 爆炸：`gfx/effects/`
  - 道具图标 / 贴图：`gfx/items/`
  - UI / 图标：`gfx/ui/`
  - Boss / 跟班：`gfx/bosses/`、`gfx/familiar/`
  - 音效（`.wav`）：`sfx/`
  - 着色器（`.vs` / `.fs`）：`shaders/`
  - 配置与帧动画索引：`entities2.xml`、`sounds.xml`、`items.xml`、`fxlayers.xml`、`costumes2.xml`、`bombcostumes.xml`
- 完整索引说明见 `D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\README.md`。
- 执行细节与 5 步工作流见 `docs/ISAAC_VFX_WORKFLOW.md`（先查 `assets/embedded/` 复用，不够再从 `IsaacAssets/raw/` 用 `tools/isaac_vfx_tool.py` 提取）。
- 不要修改原游戏目录 `E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`，也不要再运行会崩溃的官方 `ResourceExtractor.exe`。游戏更新后需重解时执行：
  ```powershell
  powershell -ExecutionPolicy Bypass -File "D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\reextract.ps1"
  ```

## Boss 设计原则：优先查询以撒维基百科还原行动模式

新增或重构任何《以撒的结合》Boss 时，**严禁仅凭印象或通用模板编写状态机**：

1. **先查维基再设计**：动手前必须优先查询以撒维基百科（如中文灰机维基 `https://isaac.huijiwiki.com/` 或英文 Wiki）上该 Boss 的完整词条。
2. **完整核对关键特征**：
   - 开场/出场仪式（如召唤物、无形/无敌过渡阶段、特殊动画）。
   - 分阶段与转阶段条件（血量阈值、击杀召唤物破盾等）。
   - 每个标志性招式与独特机制（弹幕分裂、落点标记、场地交互物如火堆/炸弹、连线激光、交替冲锋、破防/硬直窗口如脱臼/晕眩等）。
   - 死亡演出与彩蛋/特殊掉落（如死亡十字焰、和平退场条件、专属遗物）。
3. **STS2 化忠实翻译**：把上述原版机制转化为《杀戮尖塔 2》中有博弈深度和视觉表现力的招式、Power、VFX 和 SFX，不遗漏招牌演出。
4. **本地资源配合验证**：动画名、事件触发器与贴图必须先核对本地 `.anm2` / `IsaacAssets/raw/` 文件，确保每个演出都能真实播放且不卡死。
5. **Boss 开发落地检查清单（必做，一次性到位）**：
   - **严禁手绘占位 VFX**：火堆、火焰、硫磺火激光、炸弹、爆炸、毒雾等优先复用 `assets/embedded/`，缺失时从 `IsaacAssets/raw/` 提取原版贴图/动画，不要用 `ColorRect` 代替。
   - **体型与锚点校准**：对照 `BabyPlum`（64px，`Scale 3.6`）/ `Siren`（96px，`Scale 2.6`）/ `Bumbino`（64px，`Scale 3.8`）/ `Heretic`（96px，`Scale 3.8`）设置缩放，并同步更新 `IsaacCreatureVisualsPatch.cs` 的 `Bounds`、`centerY`、`intentY`。
   - **Power 图标必注册**：每个新增 `PowerModel` 必须在 `src/Patches/PowerIconPatch.cs` 中注册图标路径。
   - **安全召唤与即时排版**：`HasScene => false` 的 Encounter 调用 `CreatureCmd.Add<T>` 时**必须传 `null`**（传 `"Slot0"` 等会因 `EncounterSlots == null` 抛出异常卡死回合）；每次 `Add` 后立即将该召唤物移动到相对 Boss 的不重叠偏移坐标，且召唤物 `AfterAddedToRoom` 的出场动画不可阻塞 `await`。
   - **精灵表与隐身动画核对**：横向 spritesheet（如 `sirenHelper.png` 256×32）必须设 `RegionEnabled = true` 与精确 `RegionRect`；原版隐身动画若隐藏了身体层（如 `905.000_heretic.xml` 的 `IdleInvis`），改播 `Idle` 并用代码控制 `Visuals.Modulate` 半透明。
   - **位移与打击表现力**：近战/冲刺/俯冲招式须使用 `Tween` 做出真实位移（如左右双向挥拳、冲刺到玩家身旁停留晕眩一回合后再 `Walk` 回原位、起跳俯冲等），避免原地罚站。
