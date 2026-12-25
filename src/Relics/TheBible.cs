using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class TheBible : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("FlightAmount", 3m),
		new IntVar("DrawAmount", 2m),
		new IntVar("NormalExecPct", 25m),
		new IntVar("BossExecPct", 15m),
		new IntVar("BossExecMaxHp", 60m),
		new IntVar("FallbackDamage", 18m),
		new IntVar("WeakAmount", 2m),
		new IntVar("DevilThreshold", 3m),
		new IntVar("DevilSelfDamage", 5m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<FlightPower>(),
		HoverTipFactory.FromPower<WeakPower>()
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public TheBible()
	{
		_currentCharge = 4;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		if (Owner?.Creature?.CombatState == null)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_THE_BIBLE, 0.75f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_BIBLE);

		// 1. 升空与过牌：获得 3 层飞行并抽 2 张牌
		await PowerCmd.Apply<FlightPower>(
			playerChoiceContext,
			Owner.Creature,
			DynamicVars["FlightAmount"].BaseValue,
			Owner.Creature,
			null);
		await CardPileCmd.Draw(playerChoiceContext, DynamicVars["DrawAmount"].BaseValue, Owner);

		// 2. 恶魔禁忌彩蛋：持有 ≥3 件恶魔池遗物时额外自伤 5 点生命
		HashSet<ModelId> devilPoolIds = new(IsaacPlugin.BuildDevilPoolSnapshot());
		int devilRelicCount = Owner.Relics.Count(relic => devilPoolIds.Contains(relic.Id));
		if (devilRelicCount >= DynamicVars["DevilThreshold"].IntValue && Owner.Creature.IsAlive)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.72f);
			await CreatureCmd.Damage(
				playerChoiceContext,
				Owner.Creature,
				DynamicVars["DevilSelfDamage"].BaseValue,
				ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
				Owner.Creature);

			if (!Owner.Creature.IsAlive)
			{
				return;
			}
		}

		// 3. 天启斩杀：处决 ≤25% 血普通敌或 ≤15%（且 ≤60 血）精英/Boss；未处决则惩戒最高血敌人
		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		RoomType roomType = Owner.Creature.CombatState.Encounter?.RoomType ?? RoomType.Monster;
		int normalPct = DynamicVars["NormalExecPct"].IntValue;
		int bossPct = DynamicVars["BossExecPct"].IntValue;
		int bossMaxHp = DynamicVars["BossExecMaxHp"].IntValue;

		List<Creature> toExecute = [];
		foreach (Creature enemy in enemies)
		{
			if (enemy.MaxHp <= 0)
			{
				continue;
			}

			bool isEliteOrBoss = (roomType is RoomType.Elite or RoomType.Boss) && !enemy.HasPower<MinionPower>();
			if (isEliteOrBoss)
			{
				if (enemy.CurrentHp <= bossMaxHp && (long)enemy.CurrentHp * 100L <= (long)enemy.MaxHp * bossPct)
				{
					toExecute.Add(enemy);
				}
			}
			else if ((long)enemy.CurrentHp * 100L <= (long)enemy.MaxHp * normalPct)
			{
				toExecute.Add(enemy);
			}
		}

		if (toExecute.Count > 0)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.75f);
			await CreatureCmd.Kill(toExecute, force: true);
			return;
		}

		// 未处决任何目标时，对当前生命值最高的敌人造成 18 点伤害并施加 2 层虚弱
		Creature highestHpEnemy = enemies[0];
		for (int i = 1; i < enemies.Count; i++)
		{
			if (enemies[i].CurrentHp > highestHpEnemy.CurrentHp)
			{
				highestHpEnemy = enemies[i];
			}
		}

		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ANGEL_BLAST_1, 0.65f);
		await CreatureCmd.Damage(
			playerChoiceContext,
			highestHpEnemy,
			DynamicVars["FallbackDamage"].BaseValue,
			ValueProp.Unpowered,
			Owner.Creature,
			null,
			null);

		if (highestHpEnemy.IsAlive)
		{
			await PowerCmd.Apply<WeakPower>(
				playerChoiceContext,
				highestHpEnemy,
				DynamicVars["WeakAmount"].BaseValue,
				Owner.Creature,
				null);
		}
	}
}
