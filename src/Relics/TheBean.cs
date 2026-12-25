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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class TheBean : IChargeableRelic, IClickableRelic
{
	private static readonly string[] BeanFartKeys =
	[
		AudioClipIds.FART_1,
		AudioClipIds.FART_2,
		AudioClipIds.FART_3,
		AudioClipIds.FART_4,
		AudioClipIds.FART_5
	];

	public override RelicRarity Rarity => RelicRarity.Common;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AllEnemies;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(1m),
		new IntVar("PoisonAmount", 4m),
		new IntVar("WeakAmount", 1m),
		new IntVar("DetonateCap", 18m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<PoisonPower>(),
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

	public TheBean()
	{
		_currentCharge = 1;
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

		RelicPresentationHelper.PlayPckSfxVariant(BeanFartKeys, 0.7f);
		RelicPresentationHelper.PlayFartCloudVfx(Owner.Creature);
		ConsumeCharge();

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		// 在施加本次中毒之前，记录原本就已带有中毒的目标用于沼气引爆
		HashSet<Creature> prePoisoned = [];
		List<Creature> attackingEnemies = [];
		foreach (Creature enemy in enemies)
		{
			if (enemy.GetPowerAmount<PoisonPower>() > 0)
			{
				prePoisoned.Add(enemy);
			}
			if (HasAttackIntent(enemy))
			{
				attackingEnemies.Add(enemy);
			}
		}

		// 1. 全体敌人施加 4 层中毒
		await PowerCmd.Apply<PoisonPower>(
			playerChoiceContext,
			enemies,
			DynamicVars["PoisonAmount"].BaseValue,
			Owner.Creature,
			null);

		// 2. 意图含攻击的敌人额外施加 1 层虚弱
		if (attackingEnemies.Count > 0)
		{
			List<Creature> aliveAttackers = attackingEnemies.Where(enemy => enemy.IsAlive).ToList();
			if (aliveAttackers.Count > 0)
			{
				await PowerCmd.Apply<WeakPower>(
					playerChoiceContext,
					aliveAttackers,
					DynamicVars["WeakAmount"].BaseValue,
					Owner.Creature,
					null);
			}
		}

		// 3. 施放前已有中毒的目标：立刻额外结算 1 次当前毒层伤害（不消层，上限 18）
		int detonateCap = DynamicVars["DetonateCap"].IntValue;
		bool detonatedAny = false;
		foreach (Creature enemy in enemies)
		{
			if (!enemy.IsAlive || !prePoisoned.Contains(enemy))
			{
				continue;
			}

			int poisonStacks = enemy.GetPowerAmount<PoisonPower>();
			int detonateDamage = Math.Min(detonateCap, poisonStacks);
			if (detonateDamage <= 0)
			{
				continue;
			}

			detonatedAny = true;
			RelicPresentationHelper.PlayFartCloudVfx(enemy, new Color(0.55f, 1.0f, 0.35f, 0.92f), 2.1f);
			await CreatureCmd.Damage(
				playerChoiceContext,
				enemy,
				detonateDamage,
				ValueProp.Unpowered | ValueProp.Unblockable,
				Owner.Creature,
				null,
				null);
		}

		if (detonatedAny)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.72f);
		}
	}

	private static bool HasAttackIntent(Creature enemy)
	{
		IReadOnlyList<AbstractIntent>? intents = enemy.Monster?.NextMove?.Intents;
		if (intents == null)
		{
			return false;
		}
		for (int i = 0; i < intents.Count; i++)
		{
			if (intents[i] is AttackIntent)
			{
				return true;
			}
		}
		return false;
	}
}
