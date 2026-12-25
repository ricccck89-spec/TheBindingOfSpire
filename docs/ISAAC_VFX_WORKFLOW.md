# 以撒遗物特效与动画移植工作流（AI 执行手册）

> 目标：后续任意 AI 接手某个道具的特效 / 动画改造时，**只读这一份文档就能用本地《以撒的结合：忏悔》原版资源完成提取、接入、编译与部署**，无需重复摸索项目结构。

---

## 一、核心规则（必读）

1. **原游戏目录严格只读，直接使用已解包资源库**：
   - 本地《以撒的结合：忏悔》核心资源已全量无损解包（18,402 文件，0 错误），统一存放在 Git 仓库外：`D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\`（三个 mod 分支共用）。
   - 做动画/特效/音效/贴图时**直接从这里读取，优先查 `resources-dlc3/`，找不到再查 `resources/`**（与游戏本体覆盖顺序一致）。
   - 完整目录索引见 [IsaacAssets/README.md](file:///D:/Application/0_Myprojects/STS2-IsaacDLC/IsaacAssets/README.md)。游戏更新后运行 `powershell -ExecutionPolicy Bypass -File "D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\reextract.ps1"` 即可重解。
   - 绝不修改原游戏目录 `E:\Application\steam\steamapps\common\The Binding of Isaac Rebirth`，也**不要再用官方 `ResourceExtractor.exe`**（加载自带 `filelist.txt` 会触发 `0xC0000374` 堆损坏崩溃）。
2. **先复用、后提取**：先查 `assets/embedded/` 里是否已有可用贴图/音效，不要重复拷贝。
3. **自动内嵌**：[BindingOfTheSpire.csproj](../BindingOfTheSpire.csproj) 已配置 `assets\embedded\*` 为 `<EmbeddedResource>`，新文件放进去并重新 `dotnet build` 即自动打进 `BindingOfTheSpire.dll`，无需重打包 `.pck` 即可加载。
4. **RNG 与联机安全**：
   - 视觉/音效多变体随机统一使用 `EmbeddedAssetHelper.NextVisualInt`，**绝不消耗 `RunState.Rng` / `PlayerRng`**。
   - 不要在 `ModifyDamage*`、`ModifyHpLostAfterOsty`、`ShouldDieLate` 等会由 UI 预览反复求值的钩子里播音效/动画。
   - 所有 VFX/SFX 调用包在 `try/catch` 里，并在 `CanPlay()` 中跳过 `TestMode.IsOn || NonInteractiveMode.IsActive`。
5. **非卡牌流程造成致命伤害时**：伤害结算完后必须调用 `await CombatManager.Instance.CheckWinCondition()`，否则敌人死光后不会自动胜利结算。

---

## 二、标准 5 步工作流

### Step 1：先查已有资源
```powershell
python tools/isaac_vfx_tool.py list-embedded --filter bomb
```
- 音效常量统一登记在 [SoundKeys.cs](../src/Utils/SoundKeys.cs)。
- 已有特效方法先看 [IsaacAttackVfx.cs](../src/Utils/IsaacAttackVfx.cs)（如 `PlayExplosionVfx`、`PlayIsaacPlacedBombAsync`、`PlayTearSplitBurst`、`PlayCoinShower`、`PlayFlameJet`、`PlayOcularRiftVortex` 等）。
- 通用 Giantbook 书页、屁云、炸弹爆炸等先看 [RelicPresentationHelper.cs](../src/Utils/RelicPresentationHelper.cs)。

### Step 2：从本地已解包以撒资源库中查找与提取（仅当现有资源不够时）
已解包根目录：`D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\`
- 忏悔覆盖资源（优先）：`D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\resources-dlc3\`
- Rebirth + AB + AB+ 基础资源：`D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\resources\`

```powershell
$ISAAC_RES = "D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\resources"
$ISAAC_DLC3 = "D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\raw\resources-dlc3"

# 在已解包目录中搜索关键字（先搜 dlc3，再搜基础 resources）
python tools/isaac_vfx_tool.py search $ISAAC_DLC3 "tear"
python tools/isaac_vfx_tool.py search $ISAAC_RES "tear"

# 查看 .anm2 的 FPS、贴图路径、帧坐标（直接生成 C# Rect2）
python tools/isaac_vfx_tool.py inspect-anm2 $ISAAC_RES "gfx/1000.001_bomb explosion.anm2"

# 提取无损 WAV 到 assets/embedded/ 并打印 SoundKeys.cs 常量代码
python tools/isaac_vfx_tool.py extract-wav $ISAAC_RES "sfx/the_d6_roll.wav" "relic_d6_roll.wav"

# 提取 .anm2 对应的精灵表 PNG 到 assets/embedded/ 并打印帧 Rect2 列表
python tools/isaac_vfx_tool.py extract-anm2 $ISAAC_RES "gfx/1000.001_bomb explosion.anm2" "vfx_isaac_explosion.png"
```
> 若原游戏更新需要重解，运行：`powershell -ExecutionPolicy Bypass -File "D:\Application\0_Myprojects\STS2-IsaacDLC\IsaacAssets\reextract.ps1"`（底层使用零依赖 `unpack_isaac.py`）。
> 批量提取历史脚本可参考 [extract_v25_assets.py](../tools/extract_v25_assets.py)。复杂多图层的完整骨骼动画可使用 [IsaacAnm2Loader.cs](../src/Utils/IsaacAnm2Loader.cs) 直接解析 `.anm2` XML。

### Step 3：登记 `SoundKeys.cs`
将工具输出的 `const string ... = "...";` 粘贴进 [SoundKeys.cs](../src/Utils/SoundKeys.cs)（音效与内嵌 PNG 贴图都放在这里）。

### Step 4：在 `IsaacAttackVfx.cs` 新增特效方法并在遗物中调用
编写模板（像素风必须开启 `TextureFilterEnum.Nearest`，用 `MakePixelSprite` + `CreateTween` + `FreeLater`）：

```csharp
public static async Task PlayMyRelicEffectAsync(Creature? actor, Creature? target)
{
	if (!CanPlay() || target == null) return;
	try
	{
		Node? parent = GetCombatVfxParent();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(SoundKeys.VFX_MY_EFFECT);
		if (parent == null || tex == null) return;

		Vector2 pos = GetCreatureCenter(target, new Vector2(1280f, 520f));
		Sprite2D spr = MakePixelSprite(tex, pos, 134, new Rect2(0, 0, 32, 32));
		spr.Scale = new Vector2(2.6f, 2.6f);
		parent.AddChild(spr);

		RelicPresentationHelper.PlayEmbeddedSfx(SoundKeys.SFX_MY_EFFECT, 0.65f);
		Tween t = spr.CreateTween();
		t.TweenProperty(spr, "scale", new Vector2(3.4f, 3.4f), 0.22);
		t.Parallel().TweenProperty(spr, "modulate:a", 0f, 0.22);
		FreeLater(t, spr);

		await Task.Delay(220);
	}
	catch (Exception ex)
	{
		Log.Warn($"[BindingOfTheSpire] PlayMyRelicEffectAsync failed: {ex.Message}");
	}
}
```
> 参考范例：`IsaacAttackVfx.PlayIsaacPlacedBombAsync`（滑到敌人面前 → 引信滋滋声 → 3 段加速红白闪烁膨胀 → 爆炸 + 震屏）。

### Step 5：编译并部署到游戏目录
```powershell
dotnet build -c Release --no-restore
Copy-Item -Force "bin\Release\net9.0\BindingOfTheSpire.dll" "E:\Application\steam\steamapps\common\Slay the Spire 2\mods\BindingOfTheSpire\BindingOfTheSpire.dll"
```
> 如果改动了 `assets/images/relics/` 下的遗物图标或需要重新打包 `.pck`，运行根目录的 [deploy.ps1](../deploy.ps1)（会调用 `tools/build_pck.ps1`）。

---

## 三、常见坑位速查

| 现象 | 原因 | 解决方法 |
| :--- | :--- | :--- |
| 遗物图标缺失（如 `Magic8Ball`） | 类名包含数字时 `Slugify` 结果与 PNG 文件名不一致（`magic8_ball` vs `magic_8_ball`） | 在遗物类里显式重写 `PackedIconPath`、`PackedIconOutlinePath`、`BigIconPath` 指向 `res://images/relics/<真实文件名>.png` |
| 非卡牌伤害杀光敌人不胜利 | 绕过卡牌流程直接扣血 | 伤害结算后补一句 `await CombatManager.Instance.CheckWinCondition();` |
| 贴图糊成一团 | 未关闭双线性过滤 | 使用 `MakePixelSprite` 或手动设置 `TextureFilter = CanvasItem.TextureFilterEnum.Nearest` |
| 联机队友听不到音效 | 播音效被包在 `if (LocalContext.IsMe(Owner))` 里 | 将 `RelicPresentationHelper.PlayEmbeddedSfx(...)` 放到全队同步路径上 |
| 同一帧音效炸音 | 并发/重复触发 | 使用 `RelicPresentationHelper` 的 `dedupMs` 参数（默认 `60ms`） |
