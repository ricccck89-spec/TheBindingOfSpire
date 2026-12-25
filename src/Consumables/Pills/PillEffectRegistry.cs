using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Trinkets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Pills;

/// <summary>
/// Authoritative registry of all 50 standard Repentance pill effects (IDs 0..49).
/// </summary>
public static class PillEffectRegistry
{
	private static readonly List<PillEffectDefinition> Ordered = new List<PillEffectDefinition>(50);

	private static readonly Dictionary<PillEffectId, PillEffectDefinition> ById = new Dictionary<PillEffectId, PillEffectDefinition>();

	private static readonly Dictionary<string, PillEffectDefinition> ByKey = new Dictionary<string, PillEffectDefinition>(StringComparer.Ordinal);

	private static bool _registered;

	public static IReadOnlyList<PillEffectDefinition> All
	{
		get
		{
			EnsureRegistered();
			return Ordered;
		}
	}

	public static IReadOnlyList<PillEffectDefinition> ActiveEffects
	{
		get
		{
			EnsureRegistered();
			return Ordered.Where((PillEffectDefinition d) => d.Status == PillImplementationStatus.Implemented).ToList();
		}
	}

	public static void EnsureRegistered()
	{
		if (_registered)
		{
			return;
		}
		_registered = true;
		RegisterAll();
		Log.Info($"[IsaacPlugin.Pills] PillEffectRegistry initialized ({Ordered.Count} total, {Ordered.Count((PillEffectDefinition d) => d.Status == PillImplementationStatus.Implemented)} active).");
	}

	public static PillEffectDefinition? GetById(PillEffectId id)
	{
		EnsureRegistered();
		return ById.TryGetValue(id, out PillEffectDefinition? def) ? def : null;
	}

	public static PillEffectDefinition? GetByKey(string key)
	{
		EnsureRegistered();
		return ByKey.TryGetValue(key, out PillEffectDefinition? def) ? def : null;
	}

	private static void Add(PillEffectDefinition def)
	{
		if (ById.ContainsKey(def.Id))
		{
			throw new InvalidOperationException($"Duplicate PillEffectId: {(int)def.Id} ({def.Id})");
		}
		if (ByKey.ContainsKey(def.Key))
		{
			throw new InvalidOperationException($"Duplicate pill key: {def.Key}");
		}
		Ordered.Add(def);
		ById[def.Id] = def;
		ByKey[def.Key] = def;
	}

	private static async Task ApplyAllEnemiesPowerAsync<TPower>(PlayerChoiceContext ctx, Player player, decimal amount) where TPower : PowerModel
	{
		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(player.Creature))
		{
			await ConsumableHelpers.ApplyPowerAsync<TPower>(ctx, enemy, amount, player.Creature);
		}
	}

	private static async Task DealRandomEnemyHitsAsync(PlayerChoiceContext ctx, Player player, int hits, decimal damagePerHit)
	{
		for (int i = 0; i < hits; i++)
		{
			List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(player.Creature);
			if (enemies.Count == 0)
			{
				break;
			}
			int idx = PillSystemManager.NextDeterministicInt(enemies.Count);
			await ConsumableHelpers.DamageSingleAsync(ctx, player.Creature, enemies[idx], damagePerHit, ValueProp.Unpowered);
		}
	}

	private static async Task ApplyTimedStatAsync(PlayerChoiceContext ctx, Creature target, Creature applier, int turns, int strengthDelta, int dexterityDelta)
	{
		if (!target.IsAlive)
		{
			return;
		}
		if (strengthDelta != 0)
		{
			await PowerCmd.Apply<StrengthPower>(ctx, target, strengthDelta, applier, null);
		}
		if (dexterityDelta != 0)
		{
			await PowerCmd.Apply<DexterityPower>(ctx, target, dexterityDelta, applier, null);
		}
		PillTempStatTrackerPower? tracker = await PowerCmd.Apply<PillTempStatTrackerPower>(ctx, target, turns, applier, null);
		if (tracker != null)
		{
			tracker.RegisterGrant(turns, strengthDelta, dexterityDelta);
			int maxTurns = tracker.MaxTurnsLeft;
			if (maxTurns > 0 && tracker.Amount != maxTurns)
			{
				await PowerCmd.ModifyAmount(ctx, tracker, maxTurns - tracker.Amount, target, null, silent: true);
			}
		}
	}

	private static void RegisterAll()
	{
		// 0: Bad Gas
		Add(new PillEffectDefinition(
			PillEffectId.BadGas, "bad_gas", "Bad Gas", "剧毒臭屁",
			"在以撒位置释放一个毒屁云，使附近敌人中毒。",
			"对所有敌人施加 3 层中毒",
			"对所有敌人施加 5 层中毒",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PoisonPower", "使用后立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ApplyAllEnemiesPowerAsync<PoisonPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 5m : 3m);
				return true;
			}));

		// 1: Bad Trip
		Add(new PillEffectDefinition(
			PillEffectId.BadTrip, "bad_trip", "Bad Trip", "过激幻觉",
			"造成 1 颗心伤害；若会致死则改为回满红心。",
			"失去 6 点生命；若会因此死亡，则改为恢复至满生命",
			"失去 12 点生命；若会因此死亡，则改为恢复至满生命",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"HP", "随时可用", "随 UsePotionAction 同步",
			async ctx =>
			{
				int loss = ctx.IsHorsePill ? 12 : 6;
				Creature c = ctx.Player.Creature;
				if (c.CurrentHp <= loss)
				{
					ctx.EffectiveBannerTextOverride = "Full Health";
					int missing = Math.Max(0, c.MaxHp - c.CurrentHp);
					if (missing > 0)
					{
						await ConsumableHelpers.HealAsync(c, missing);
					}
				}
				else
				{
					await ConsumableHelpers.LoseHpExactAsync(ctx.ChoiceContext, c, loss);
				}
				return true;
			}));

		// 2: Balls of Steel
		Add(new PillEffectDefinition(
			PillEffectId.BallsOfSteel, "balls_of_steel", "Balls of Steel", "钢铁双蛋",
			"获得 2 颗魂心。",
			"获得 12 点格挡",
			"获得 24 点格挡",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Block", "战斗内使用立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.GainBlockAsync(ctx.Player.Creature, ctx.IsHorsePill ? 24m : 12m);
				return true;
			}));

		// 3: Bombs are Key (DEFERRED)
		Add(new PillEffectDefinition(
			PillEffectId.BombsAreKey, "bombs_are_key", "Bombs are Key", "炸弹变钥匙",
			"交换炸弹与钥匙数量。",
			"[暂缓] 项目无炸弹与钥匙资源系统，不虚构资源转换",
			"[暂缓] 项目无炸弹与钥匙资源系统，不虚构资源转换",
			PillPolarity.Neutral, true, PillImplementationStatus.Deferred, ConsumableUsageScope.AnyTime,
			"Bombs/Keys (未实现)", "暂缓", "暂缓（不参与抽取）",
			_ => Task.FromResult(false),
			canExecuteIdentified: _ => false,
			deferredReason: "项目与 STS2 均无炸弹（Bombs）与钥匙（Keys）资源系统，按规范暂缓并禁止虚构转换。"));

		// 4: Explosive Diarrhea
		Add(new PillEffectDefinition(
			PillEffectId.ExplosiveDiarrhea, "explosive_diarrhea", "Explosive Diarrhea", "爆炸性腹泻",
			"连续在脚下生成 5 颗点燃的炸弹。",
			"对所有敌人造成 8 点伤害，连续触发 3 次",
			"对所有敌人造成 10 点伤害，连续触发 5 次",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage", "战斗内使用连续触发", "随 UsePotionAction 同步",
			async ctx =>
			{
				int hits = ctx.IsHorsePill ? 5 : 3;
				decimal dmg = ctx.IsHorsePill ? 10m : 8m;
				for (int i = 0; i < hits; i++)
				{
					await ConsumableHelpers.DamageAllEnemiesAsync(ctx.ChoiceContext, ctx.Player.Creature, dmg, ValueProp.Unpowered);
				}
				return true;
			}));

		// 5: Full Health
		Add(new PillEffectDefinition(
			PillEffectId.FullHealth, "full_health", "Full Health", "体力回满",
			"回满所有红心容器。",
			"恢复全部生命",
			"恢复全部生命，并获得 12 点格挡",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"HP / Block", "随时可用", "随 UsePotionAction 同步",
			async ctx =>
			{
				Creature c = ctx.Player.Creature;
				int missing = Math.Max(0, c.MaxHp - c.CurrentHp);
				if (missing > 0)
				{
					await ConsumableHelpers.HealAsync(c, missing);
				}
				if (ctx.IsHorsePill && ctx.IsInCombat)
				{
					await ConsumableHelpers.GainBlockAsync(c, 12m);
				}
				return true;
			}));

		// 6: Health Down
		Add(new PillEffectDefinition(
			PillEffectId.HealthDown, "health_down", "Health Down", "体力下降",
			"失去 1 个红心容器；不足时改为增加 1 个。",
			"最大生命 -5；若减少后不足以维持当前生命，则改为最大生命 +5",
			"最大生命 -10；若减少后不足以维持当前生命，则改为最大生命 +10",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"MaxHp", "随时可用", "随 UsePotionAction 同步",
			async ctx =>
			{
				int delta = ctx.IsHorsePill ? 10 : 5;
				Creature c = ctx.Player.Creature;
				if (c.MaxHp - delta < c.CurrentHp || c.MaxHp - delta < 1)
				{
					ctx.EffectiveBannerTextOverride = "Health Up";
					await CreatureCmd.GainMaxHp(c, delta);
				}
				else
				{
					await CreatureCmd.LoseMaxHp(ctx.ChoiceContext, c, delta, null);
				}
				return true;
			}));

		// 7: Health Up
		Add(new PillEffectDefinition(
			PillEffectId.HealthUp, "health_up", "Health Up", "体力上升",
			"增加 1 个红心容器并回复 1 颗心。",
			"最大生命 +5，同时恢复 5 点生命",
			"最大生命 +10，同时恢复 10 点生命",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"MaxHp", "随时可用", "随 UsePotionAction 同步",
			async ctx =>
			{
				decimal delta = ctx.IsHorsePill ? 10m : 5m;
				// CreatureCmd.GainMaxHp already heals by the gained amount.
				await CreatureCmd.GainMaxHp(ctx.Player.Creature, delta);
				return true;
			}));

		// 8: I Found Pills
		Add(new PillEffectDefinition(
			PillEffectId.IFoundPills, "i_found_pills", "I Found Pills", "我找到枚怪药",
			"纯外观变化，无战斗效果。",
			"无战斗效果，使用时播放角色表情表现",
			"无战斗效果，使用时播放大药丸表情表现",
			PillPolarity.Neutral, false, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"无", "随时可用", "纯表现随 UsePotionAction 同步",
			_ => Task.FromResult(true)));

		// 9: Puberty
		Add(new PillEffectDefinition(
			PillEffectId.Puberty, "puberty", "Puberty", "青春期",
			"外观成长，累计使用 3 次触发成人套装。",
			"最大生命 +3；每局累计使用 3 次后，额外获得最大生命 +5",
			"最大生命 +3；每局累计使用 3 次后，额外获得最大生命 +5",
			PillPolarity.Positive, false, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"MaxHp", "随时可用，跨局重置计数", "计数随 ConsumablePlayerSaveData 同步",
			async ctx =>
			{
				ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(ctx.Player.NetId);
				data.PubertyUseCount++;
				await CreatureCmd.GainMaxHp(ctx.Player.Creature, 3m);
				if (data.PubertyUseCount == 3)
				{
					await CreatureCmd.GainMaxHp(ctx.Player.Creature, 5m);
					Log.Info($"[IsaacPlugin.Pills] Player {ctx.Player.NetId} reached 3 Puberty uses -> +5 bonus Max HP.");
				}
				return true;
			}));

		// 10: Pretty Fly
		Add(new PillEffectDefinition(
			PillEffectId.PrettyFly, "pretty_fly", "Pretty Fly", "漂亮苍蝇",
			"获得 1 只环绕苍蝇。",
			"获得 10 点格挡，并在下回合开始时再获得 5 点格挡",
			"获得 20 点格挡，并在下回合开始时再获得 10 点格挡",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Block / BlockNextTurnPower", "战斗内使用立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.GainBlockAsync(ctx.Player.Creature, ctx.IsHorsePill ? 20m : 10m);
				await ConsumableHelpers.ApplyPowerAsync<BlockNextTurnPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 10m : 5m, ctx.Player.Creature);
				return true;
			}));

		// 11: Range Down
		Add(new PillEffectDefinition(
			PillEffectId.RangeDown, "range_down", "Range Down", "射程下降",
			"射程下降。",
			"本场战斗中，造成的攻击伤害降低 2",
			"本场战斗中，造成的攻击伤害降低 4",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillRangeDamagePower", "战斗内生效至战斗结束", "随 UsePotionAction 同步",
			async ctx =>
			{
				await PowerCmd.Apply<PillRangeDamagePower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? -4m : -2m, ctx.Player.Creature, null);
				return true;
			}));

		// 12: Range Up
		Add(new PillEffectDefinition(
			PillEffectId.RangeUp, "range_up", "Range Up", "射程上升",
			"射程上升。",
			"本场战斗中，造成的攻击伤害提高 2",
			"本场战斗中，造成的攻击伤害提高 4",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillRangeDamagePower", "战斗内生效至战斗结束", "随 UsePotionAction 同步",
			async ctx =>
			{
				await PowerCmd.Apply<PillRangeDamagePower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 4m : 2m, ctx.Player.Creature, null);
				return true;
			}));

		// 13: Speed Down
		Add(new PillEffectDefinition(
			PillEffectId.SpeedDown, "speed_down", "Speed Down", "移速下降",
			"移速下降。",
			"获得 1 层虚弱，持续 2 回合",
			"获得 2 层虚弱，持续 2 回合（延长至 4 回合）",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower", "战斗内持续 2 回合", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 4m : 2m, ctx.Player.Creature);
				return true;
			}));

		// 14: Speed Up
		Add(new PillEffectDefinition(
			PillEffectId.SpeedUp, "speed_up", "Speed Up", "移速上升",
			"移速上升。",
			"获得 1 层敏捷，持续 2 回合",
			"获得 2 层敏捷，持续 2 回合",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"DexterityPower / PillTempStatTrackerPower", "战斗内持续 2 回合", "随 UsePotionAction 同步",
			async ctx =>
			{
				int dex = ctx.IsHorsePill ? 2 : 1;
				await ApplyTimedStatAsync(ctx.ChoiceContext, ctx.Player.Creature, ctx.Player.Creature, turns: 2, strengthDelta: 0, dexterityDelta: dex);
				return true;
			}));

		// 15: Tears Down
		Add(new PillEffectDefinition(
			PillEffectId.TearsDown, "tears_down", "Tears Down", "射速下降",
			"射速下降。",
			"下回合少抽 1 张牌，本回合立即获得 1 点能量补偿",
			"下回合少抽 2 张牌，本回合立即获得 2 点能量补偿",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillTearsDownPower / Energy", "下回合抽牌时生效（能量立即获取）", "随 UsePotionAction 同步",
			async ctx =>
			{
				int val = ctx.IsHorsePill ? 2 : 1;
				await ConsumableHelpers.ApplyPowerAsync<PillTearsDownPower>(ctx.ChoiceContext, ctx.Player.Creature, val, ctx.Player.Creature);
				await ConsumableHelpers.GainEnergyAsync(ctx.Player, val);
				return true;
			}));

		// 16: Tears Up
		Add(new PillEffectDefinition(
			PillEffectId.TearsUp, "tears_up", "Tears Up", "射速上升",
			"射速上升。",
			"下回合多抽 1 张牌",
			"下回合多抽 2 张牌",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"DrawCardsNextTurnPower", "下回合抽牌时生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<DrawCardsNextTurnPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 2m : 1m, ctx.Player.Creature);
				return true;
			}));

		// 17: Luck Down
		Add(new PillEffectDefinition(
			PillEffectId.LuckDown, "luck_down", "Luck Down", "运气下降",
			"幸运下降。",
			"下 1 次卡牌或遗物奖励稀有度品质下降",
			"下 2 次卡牌或遗物奖励稀有度品质下降",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"PendingRewardQualityBias", "下次获得奖励时生效", "随 ConsumablePlayerSaveData 同步",
			ctx =>
			{
				ConsumablePlayerSaveData pData = ConsumableManager.GetOrCreatePlayerSaveData(ctx.Player.NetId);
				pData.PendingRewardQualityBias -= ctx.IsHorsePill ? 2 : 1;
				IsaacPlugin.BroadcastRunStateIfHost();
				return Task.FromResult(true);
			}));

		// 18: Luck Up
		Add(new PillEffectDefinition(
			PillEffectId.LuckUp, "luck_up", "Luck Up", "运气上升",
			"幸运上升。",
			"下 1 次卡牌或遗物奖励稀有度品质提升",
			"下 2 次卡牌或遗物奖励稀有度品质提升",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"PendingRewardQualityBias", "下次获得奖励时生效", "随 ConsumablePlayerSaveData 同步",
			ctx =>
			{
				ConsumablePlayerSaveData pData = ConsumableManager.GetOrCreatePlayerSaveData(ctx.Player.NetId);
				pData.PendingRewardQualityBias += ctx.IsHorsePill ? 2 : 1;
				IsaacPlugin.BroadcastRunStateIfHost();
				return Task.FromResult(true);
			}));

		// 19: Telepills
		Add(new PillEffectDefinition(
			PillEffectId.Telepills, "telepills", "Telepills", "传送胶囊",
			"将角色随机传送至本层其他房间。",
			"在当前章节地图上随机传送到另一个非 Boss 合法节点",
			"在当前章节地图上随机传送到另一个非 Boss 合法节点",
			PillPolarity.Neutral, false, PillImplementationStatus.Implemented, ConsumableUsageScope.OutOfCombatOnly,
			"ActMap / EnterMapCoordInternal", "战斗外且当前章存在其他非 Boss 节点时使用", "确定性 RNG 全图选点并同步传送",
			PillSystemManager.ExecuteTelepillsAsync,
			canExecuteIdentified: ctx => ConsumableHelpers.CanTeleportToNonBossNonAncientMapPoint(ctx.Player)));

		// 20: 48 Hour Energy!
		Add(new PillEffectDefinition(
			PillEffectId.FortyEightHourEnergy, "forty_eight_hour_energy", "48 Hour Energy!", "48小时能量！",
			"掉落 1~2 节电池。",
			"获得 2 点能量",
			"获得 3 点能量",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Energy", "战斗内使用立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.GainEnergyAsync(ctx.Player, ctx.IsHorsePill ? 3m : 2m);
				return true;
			}));

		// 21: Hematemesis
		Add(new PillEffectDefinition(
			PillEffectId.Hematemesis, "hematemesis", "Hematemesis", "呕血",
			"生命降为 1 颗红心并生成 1~4 颗红心。",
			"失去当前生命的 30%（向下取整，至少保留 1 点生命），获得 2 点能量",
			"失去当前生命的 50%（向下取整，至少保留 1 点生命），获得 3 点能量",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"HP / Energy", "战斗内使用立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				Creature c = ctx.Player.Creature;
				float ratio = ctx.IsHorsePill ? 0.50f : 0.30f;
				int rawLoss = (int)Math.Floor(c.CurrentHp * ratio);
				int safeLoss = Math.Min(rawLoss, Math.Max(0, c.CurrentHp - 1));
				if (safeLoss > 0)
				{
					await ConsumableHelpers.LoseHpNonLethalAsync(ctx.ChoiceContext, c, safeLoss);
				}
				await ConsumableHelpers.GainEnergyAsync(ctx.Player, ctx.IsHorsePill ? 3m : 2m);
				return true;
			}));

		// 22: Paralysis
		Add(new PillEffectDefinition(
			PillEffectId.Paralysis, "paralysis", "Paralysis", "麻痹",
			"短暂无法移动。",
			"所有敌人获得 2 层虚弱；你下回合少抽 1 张牌",
			"所有敌人获得 3 层虚弱；你下回合少抽 2 张牌",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower / PillTearsDownPower", "战斗内立即施加", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ApplyAllEnemiesPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 3m : 2m);
				await ConsumableHelpers.ApplyPowerAsync<PillTearsDownPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 2m : 1m, ctx.Player.Creature);
				return true;
			}));

		// 23: I can see forever! (DEFERRED)
		Add(new PillEffectDefinition(
			PillEffectId.ICanSeeForever, "i_can_see_forever", "I can see forever!", "我能永远看清！",
			"打开当前楼层所有隐藏房间的门。",
			"[暂缓] STS2 未知房间在进入时才动态掷骰，不存在预生成隐藏信息",
			"[暂缓] STS2 未知房间在进入时才动态掷骰，不存在预生成隐藏信息",
			PillPolarity.Positive, true, PillImplementationStatus.Deferred, ConsumableUsageScope.AnyTime,
			"Map Secret Room (不存在)", "暂缓", "暂缓（不参与抽取）",
			_ => Task.FromResult(false),
			canExecuteIdentified: _ => false,
			deferredReason: "经反编译确认 STS2 地图的 ? 节点仅在进入时调用 UnknownMapPointOdds.Roll 动态生成房间类型，地图不存在可提前揭示的隐藏房间信息。"));

		// 24: Pheromones
		Add(new PillEffectDefinition(
			PillEffectId.Pheromones, "pheromones", "Pheromones", "信息素",
			"魅惑当前房间所有敌人。",
			"对所有敌人施加 2 层虚弱，并使生命值最高的非 Boss 敌人跳过下一次行动（全为 Boss 时额外施加 2 层虚弱）",
			"对所有非 Boss 敌人施加 3 层虚弱并使其跳过下一次行动（Boss 施加 3 层虚弱）",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower / CreatureCmd.Stun", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				bool isBossFight = ConsumableHelpers.IsBossCombat(ctx.Player);
				List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(ctx.Player.Creature);
				decimal weakAmt = ctx.IsHorsePill ? 3m : 2m;
				foreach (Creature enemy in enemies)
				{
					await ConsumableHelpers.ApplyPowerAsync<WeakPower>(ctx.ChoiceContext, enemy, weakAmt, ctx.Player.Creature);
				}

				if (isBossFight)
				{
					if (!ctx.IsHorsePill)
					{
						foreach (Creature boss in enemies)
						{
							await ConsumableHelpers.ApplyPowerAsync<WeakPower>(ctx.ChoiceContext, boss, 2m, ctx.Player.Creature);
						}
					}
					return true;
				}

				if (ctx.IsHorsePill)
				{
					foreach (Creature enemy in enemies)
					{
						await CreatureCmd.Stun(enemy);
					}
				}
				else
				{
					Creature? target = enemies
						.OrderByDescending((Creature c) => c.CurrentHp)
						.ThenBy((Creature c) => c.Name)
						.FirstOrDefault();
					if (target != null)
					{
						await CreatureCmd.Stun(target);
					}
				}
				return true;
			}));

		// 25: Amnesia
		Add(new PillEffectDefinition(
			PillEffectId.Amnesia, "amnesia", "Amnesia", "失忆症",
			"本层地图迷雾（遗忘诅咒）。",
			"本场战斗中隐藏敌人的意图，持续 2 回合",
			"本场战斗中隐藏敌人的意图，持续 2 回合",
			PillPolarity.Negative, false, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillAmnesiaPower / NCreature Intent", "战斗内持续 2 回合", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillAmnesiaPower>(ctx.ChoiceContext, ctx.Player.Creature, 2m, ctx.Player.Creature);
				return true;
			}));

		// 26: Lemon Party
		Add(new PillEffectDefinition(
			PillEffectId.LemonParty, "lemon_party", "Lemon Party", "柠檬派对",
			"生成大范围伤害尿液水渍。",
			"对所有敌人造成 8 点伤害，并施加 3 层中毒",
			"对所有敌人造成 15 点伤害，并施加 5 层中毒",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage / PoisonPower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.DamageAllEnemiesAsync(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 15m : 8m, ValueProp.Unpowered);
				await ApplyAllEnemiesPowerAsync<PoisonPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 5m : 3m);
				return true;
			}));

		// 27: R U A Wizard?
		Add(new PillEffectDefinition(
			PillEffectId.RUAWizard, "r_u_a_wizard", "R U A Wizard?", "你是巫师吗？",
			"斜向发射泪弹一段时间。",
			"接下来 2 回合，你的攻击随机选择一名敌人作为目标",
			"接下来 3 回合，你的攻击随机选择一名敌人作为目标",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillWizardPower", "战斗内持续 2/3 回合", "使用确定性 PillSystemManager RNG 选目标",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillWizardPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 3m : 2m, ctx.Player.Creature);
				return true;
			}));

		// 28: Percs!
		Add(new PillEffectDefinition(
			PillEffectId.Percs, "percs", "Percs!", "止痛药！",
			"本房间内受到的伤害减半。",
			"本场战斗受到的前 2 次攻击伤害减半",
			"本场战斗受到的前 5 次攻击伤害减半",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillPercsPower", "战斗内按受击次数消耗", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillPercsPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 5m : 2m, ctx.Player.Creature);
				return true;
			}));

		// 29: Addicted!
		Add(new PillEffectDefinition(
			PillEffectId.Addicted, "addicted", "Addicted!", "上瘾！",
			"本房间内受到双倍伤害。",
			"本场战斗受到的攻击伤害提高 50%，同时造成的攻击伤害提高 25%",
			"本场战斗受到的攻击伤害提高 100%，同时造成的攻击伤害提高 50%",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillAddictedPower", "战斗内生效至战斗结束", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillAddictedPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 100m : 50m, ctx.Player.Creature);
				return true;
			}));

		// 30: Re-Lax
		Add(new PillEffectDefinition(
			PillEffectId.ReLax, "re_lax", "Re-Lax", "放-松",
			"持续拉出大便。",
			"对所有敌人造成 6 点伤害，并施加 1 层虚弱",
			"对所有敌人造成 12 点伤害，并施加 2 层虚弱",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage / WeakPower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.DamageAllEnemiesAsync(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 12m : 6m, ValueProp.Unpowered);
				await ApplyAllEnemiesPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 2m : 1m);
				return true;
			}));

		// 31: ???
		Add(new PillEffectDefinition(
			PillEffectId.QuestionMarks, "question_marks", "???", "???",
			"触发本层迷宫诅咒。",
			"下一场战斗开始时，随机获得 1 项负面效果，同时获得 1 项正面效果",
			"下一场战斗开始时，随机获得 2 项负面效果，同时获得 2 项正面效果",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"CombatStart Hook", "下场战斗开始时触发", "确定性 RNG + SaveData 同步",
			ctx =>
			{
				ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(ctx.Player.NetId);
				if (ctx.IsHorsePill)
				{
					data.PendingQuestionMarkHorse++;
				}
				else
				{
					data.PendingQuestionMarkNormal++;
				}
				return Task.FromResult(true);
			}));

		// 32: One makes you larger
		Add(new PillEffectDefinition(
			PillEffectId.OneMakesYouLarger, "one_makes_you_larger", "One makes you larger", "变大胶囊",
			"角色体型变大。",
			"本场战斗中，力量 +2，受到的攻击伤害 +2",
			"本场战斗中，力量 +4，受到的攻击伤害 +4",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"StrengthPower / PillLargerVulnerabilityPower", "战斗内生效至战斗结束", "随 UsePotionAction 同步",
			async ctx =>
			{
				decimal amt = ctx.IsHorsePill ? 4m : 2m;
				await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(ctx.ChoiceContext, ctx.Player.Creature, amt, ctx.Player.Creature);
				await ConsumableHelpers.ApplyPowerAsync<PillLargerVulnerabilityPower>(ctx.ChoiceContext, ctx.Player.Creature, amt, ctx.Player.Creature);
				return true;
			}));

		// 33: One makes you small
		Add(new PillEffectDefinition(
			PillEffectId.OneMakesYouSmall, "one_makes_you_small", "One makes you small", "变小胶囊",
			"角色体型变小，受击判定缩小。",
			"本场战斗中，敏捷 +2，力量 -1",
			"本场战斗中，敏捷 +4，力量 -2",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"DexterityPower / StrengthPower", "战斗内生效至战斗结束", "随 UsePotionAction 同步",
			async ctx =>
			{
				decimal dex = ctx.IsHorsePill ? 4m : 2m;
				decimal str = ctx.IsHorsePill ? -2m : -1m;
				await PowerCmd.Apply<DexterityPower>(ctx.ChoiceContext, ctx.Player.Creature, dex, ctx.Player.Creature, null);
				await PowerCmd.Apply<StrengthPower>(ctx.ChoiceContext, ctx.Player.Creature, str, ctx.Player.Creature, null);
				return true;
			}));

		// 34: Infested!
		Add(new PillEffectDefinition(
			PillEffectId.InfestedExclamation, "infested_exclamation", "Infested!", "大量滋生！",
			"生成最多 3 只蓝蜘蛛。",
			"召唤 3 只蜘蛛，每只对随机敌人造成 4 点伤害",
			"召唤 6 只蜘蛛，每只对随机敌人造成 4 点伤害",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage", "战斗内立即触发", "确定性 RNG 选目标",
			async ctx =>
			{
				await DealRandomEnemyHitsAsync(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 6 : 3, 4m);
				return true;
			}));

		// 35: Infested?
		Add(new PillEffectDefinition(
			PillEffectId.InfestedQuestion, "infested_question", "Infested?", "大量滋生？",
			"按当前房间敌人数量生成等量蓝蜘蛛。",
			"每有一名敌人，对随机敌人造成 4 点伤害（最多触发 5 次）",
			"每有一名敌人触发 2 次 4 点伤害（最多触发 10 次）",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage", "战斗内立即触发", "确定性 RNG 选目标",
			async ctx =>
			{
				int count = ConsumableHelpers.GetAliveHittableEnemies(ctx.Player.Creature).Count;
				int hits = ctx.IsHorsePill ? Math.Min(count * 2, 10) : Math.Min(count, 5);
				await DealRandomEnemyHitsAsync(ctx.ChoiceContext, ctx.Player, hits, 4m);
				return true;
			}));

		// 36: Power Pill!
		Add(new PillEffectDefinition(
			PillEffectId.PowerPill, "power_pill", "Power Pill!", "大力丸！",
			"短暂进入无敌并可碰撞杀伤敌人。",
			"获得 1 回合无实体，并对所有敌人造成 10 点伤害",
			"获得 1 回合无实体，并对所有敌人造成 20 点伤害",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"IntangiblePower / Damage", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(ctx.ChoiceContext, ctx.Player.Creature, 1m, ctx.Player.Creature);
				await ConsumableHelpers.DamageAllEnemiesAsync(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 20m : 10m, ValueProp.Unpowered);
				return true;
			}));

		// 37: Retro Vision
		Add(new PillEffectDefinition(
			PillEffectId.RetroVision, "retro_vision", "Retro Vision", "复古视野",
			"画面像素化复古滤镜。",
			"使用时触发短暂复古视觉滤镜，不产生战斗效果",
			"使用时触发短暂复古视觉滤镜，不产生战斗效果",
			PillPolarity.Negative, false, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"无", "随时可用", "纯客户端视觉效果",
			_ => Task.FromResult(true)));

		// 38: Friends Till The End!
		Add(new PillEffectDefinition(
			PillEffectId.FriendsTillTheEnd, "friends_till_the_end", "Friends Till The End!", "好朋友一辈子！",
			"生成 3 只蓝苍蝇。",
			"对随机敌人造成 4 点伤害，共触发 3 次",
			"对随机敌人造成 4 点伤害，共触发 12 次",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage", "战斗内立即触发", "确定性 RNG 选目标",
			async ctx =>
			{
				await DealRandomEnemyHitsAsync(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 12 : 3, 4m);
				return true;
			}));

		// 39: X-Lax
		Add(new PillEffectDefinition(
			PillEffectId.XLax, "x_lax", "X-Lax", "泻药",
			"在脚下留下滑溜水渍。",
			"对所有敌人施加 2 层虚弱",
			"对所有敌人施加 4 层虚弱",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ApplyAllEnemiesPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 4m : 2m);
				return true;
			}));

		// 40: Something's wrong...
		Add(new PillEffectDefinition(
			PillEffectId.SomethingsWrong, "somethings_wrong", "Something's wrong...", "哪里不对…",
			"留下减速黑液。",
			"对所有敌人施加 2 层虚弱，持续 2 回合",
			"对所有敌人施加 3 层虚弱，持续 3 回合",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ApplyAllEnemiesPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 3m : 2m);
				return true;
			}));

		// 41: I'm Drowsy...
		Add(new PillEffectDefinition(
			PillEffectId.ImDrowsy, "im_drowsy", "I'm Drowsy...", "好困…",
			"全屏减速敌人与弹幕。",
			"对所有敌人施加 2 层虚弱和 1 层易伤，持续 2 回合",
			"对所有敌人施加 3 层虚弱和 2 层易伤，持续 2 回合",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"WeakPower / VulnerablePower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ApplyAllEnemiesPowerAsync<WeakPower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 3m : 2m);
				await ApplyAllEnemiesPowerAsync<VulnerablePower>(ctx.ChoiceContext, ctx.Player, ctx.IsHorsePill ? 2m : 1m);
				return true;
			}));

		// 42: I'm Excited!!!
		Add(new PillEffectDefinition(
			PillEffectId.ImExcited, "im_excited", "I'm Excited!!!", "好兴奋！！！",
			"全房间敌人与弹幕大幅加速。",
			"获得 1 点能量，并使所有敌人获得 1 层力量，持续 2 回合",
			"获得 2 点能量，并使所有敌人获得 2 层力量，持续 2 回合",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Energy / StrengthPower / PillTempStatTrackerPower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.GainEnergyAsync(ctx.Player, ctx.IsHorsePill ? 2m : 1m);
				int enemyStr = ctx.IsHorsePill ? 2 : 1;
				foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(ctx.Player.Creature))
				{
					await ApplyTimedStatAsync(ctx.ChoiceContext, enemy, ctx.Player.Creature, turns: 2, strengthDelta: enemyStr, dexterityDelta: 0);
				}
				return true;
			}));

		// 43: Gulp!
		Add(new PillEffectDefinition(
			PillEffectId.Gulp, "gulp", "Gulp!", "咕噜！",
			"吞下当前持有的饰品使其永久生效。",
			"吞下当前装备的饰品，使其效果永久生效；没有饰品则无效果",
			"吞下当前装备的饰品，使其效果永久生效并额外获得 5 点最大生命",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"TrinketManager / MaxHp", "随时可用", "吞噬列表随 PersistentRunState.SwallowedTrinkets 同步",
			async ctx =>
			{
				if (TrinketManager.TrySwallowEquippedTrinket(ctx.Player, out _) && ctx.IsHorsePill)
				{
					await CreatureCmd.GainMaxHp(ctx.Player.Creature, 5m);
				}
				return true;
			}));

		// 44: Horf!
		Add(new PillEffectDefinition(
			PillEffectId.Horf, "horf", "Horf!", "呕！",
			"向前射出一颗吐根爆炸泪弹。",
			"对随机敌人造成 25 点伤害",
			"对随机敌人造成 40 点伤害",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"Damage", "战斗内立即生效", "确定性 RNG 选目标",
			async ctx =>
			{
				await DealRandomEnemyHitsAsync(ctx.ChoiceContext, ctx.Player, 1, ctx.IsHorsePill ? 40m : 25m);
				return true;
			}));

		// 45: Feels like I'm walking on sunshine!
		Add(new PillEffectDefinition(
			PillEffectId.FeelsLikeImWalkingOnSunshine, "feels_like_im_walking_on_sunshine", "Feels like I'm walking on sunshine!", "感觉像漫步在阳光下！",
			"短暂无敌但无法碰撞杀敌。",
			"获得 1 回合无实体",
			"获得 2 回合无实体",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"IntangiblePower", "战斗内立即生效", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 2m : 1m, ctx.Player.Creature);
				return true;
			}));

		// 46: Vurp!
		Add(new PillEffectDefinition(
			PillEffectId.Vurp, "vurp", "Vurp!", "嗝！",
			"复制上一颗使用过的药丸。",
			"复制上一颗使用过的药丸，并立即再次触发其效果；没有使用记录则无效果",
			"复制并再次触发上一颗药丸；若上一颗为大药丸则保留大药丸效果",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.AnyTime,
			"LastUsedPillEffectId", "随时可用（禁止递归自身）", "历史记录随 ConsumablePlayerSaveData 同步",
			async ctx =>
			{
				if (ctx.IsFromVurp)
				{
					return true;
				}
				ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(ctx.Player.NetId, createIfMissing: false);
				if (data == null || data.LastUsedPillEffectId < 0 || data.LastUsedPillEffectId == (int)PillEffectId.Vurp)
				{
					return true;
				}
				PillEffectDefinition? prev = GetById((PillEffectId)data.LastUsedPillEffectId);
				if (prev == null || prev.Status != PillImplementationStatus.Implemented || prev.Id == PillEffectId.Vurp)
				{
					return true;
				}
				bool replayHorse = ctx.IsHorsePill && data.LastUsedPillWasHorse;
				PillExecutionContext replayCtx = new PillExecutionContext(
					ctx.ChoiceContext,
					ctx.Player,
					ctx.Target,
					replayHorse,
					ctx.IsInCombat,
					isFromGoldPill: ctx.IsFromGoldPill,
					isFromVurp: true,
					sourcePill: ctx.SourcePill);
				if (PillSystemManager.IsEffectAllowedInCurrentState(prev, replayCtx))
				{
					await prev.ExecuteAsync(replayCtx);
					PillPresentationHelper.SchedulePillUseFeedback(
						prev,
						replayHorse,
						ctx.Player.Creature,
						delaySec: 0.65f,
						bannerTextOverride: replayCtx.EffectiveBannerTextOverride);
				}
				return true;
			}));

		// 47: Shot Speed Down
		Add(new PillEffectDefinition(
			PillEffectId.ShotSpeedDown, "shot_speed_down", "Shot Speed Down", "弹速下降",
			"弹速下降。",
			"下一次攻击造成的伤害降低 25%",
			"下一次攻击造成的伤害降低 50%",
			PillPolarity.Negative, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillShotSpeedDownPower", "战斗内下一次攻击触发", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillShotSpeedDownPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 50m : 25m, ctx.Player.Creature);
				return true;
			}));

		// 48: Shot Speed Up
		Add(new PillEffectDefinition(
			PillEffectId.ShotSpeedUp, "shot_speed_up", "Shot Speed Up", "弹速上升",
			"弹速上升。",
			"下一次攻击造成的伤害提高 25%",
			"下一次攻击造成的伤害提高 50%",
			PillPolarity.Positive, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"PillShotSpeedUpPower", "战斗内下一次攻击触发", "随 UsePotionAction 同步",
			async ctx =>
			{
				await ConsumableHelpers.ApplyPowerAsync<PillShotSpeedUpPower>(ctx.ChoiceContext, ctx.Player.Creature, ctx.IsHorsePill ? 50m : 25m, ctx.Player.Creature);
				return true;
			}));

		// 49: Experimental Pill
		Add(new PillEffectDefinition(
			PillEffectId.Experimental, "experimental", "Experimental Pill", "实验性胶囊",
			"随机提升一项属性并降低另一项不同属性。",
			"随机获得一项属性 +2，同时另一项不同属性 -2，持续本场战斗",
			"随机获得一项属性 +4，同时另一项不同属性 -4，持续本场战斗",
			PillPolarity.Neutral, true, PillImplementationStatus.Implemented, ConsumableUsageScope.CombatOnly,
			"StrengthPower / DexterityPower / PillRangeDamagePower", "战斗内生效至战斗结束", "确定性 RNG 选两项不同属性",
			async ctx =>
			{
				int delta = ctx.IsHorsePill ? 4 : 2;
				int upStat = PillSystemManager.NextDeterministicInt(3);
				int downOffset = 1 + PillSystemManager.NextDeterministicInt(2);
				int downStat = (upStat + downOffset) % 3;

				await ApplyExperimentalStatDeltaAsync(ctx.ChoiceContext, ctx.Player.Creature, upStat, delta);
				await ApplyExperimentalStatDeltaAsync(ctx.ChoiceContext, ctx.Player.Creature, downStat, -delta);
				return true;
			}));
	}

	private static async Task ApplyExperimentalStatDeltaAsync(PlayerChoiceContext ctx, Creature creature, int statIndex, int delta)
	{
		switch (statIndex)
		{
		case 0:
			await PowerCmd.Apply<StrengthPower>(ctx, creature, delta, creature, null);
			break;
		case 1:
			await PowerCmd.Apply<DexterityPower>(ctx, creature, delta, creature, null);
			break;
		default:
			await PowerCmd.Apply<PillRangeDamagePower>(ctx, creature, delta, creature, null);
			break;
		}
	}
}
