using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Necronomicon : IChargeableRelic, IClickableRelic
{
	public const int MaxChargeRefundPerUse = 2;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public TargetType TargetType => TargetType.AllEnemies;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new DamageVar(24m, ValueProp.Unblockable | ValueProp.Unpowered),
		new IntVar("DebuffBonus", 4m),
		new PowerVar<WeakPower>(2m),
		new IntVar("KillSoulHeart", 5m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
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

	public Necronomicon()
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

		List<Creature> enemies = Owner.Creature.CombatState?.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList() ?? [];
		if (enemies.Count == 0)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.DEATH_CARD_MIX, 0.6f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_NECRONOMICON, shake: true);

		decimal baseDamage = DynamicVars.Damage.BaseValue;
		decimal debuffBonus = DynamicVars["DebuffBonus"].BaseValue;
		decimal weakAmount = DynamicVars["WeakPower"].BaseValue;

		int killCount = 0;
		foreach (Creature enemy in enemies)
		{
			if (!enemy.IsAlive)
			{
				continue;
			}

			int debuffTypes = enemy.Powers.Count(p => p.Type == PowerType.Debuff);
			decimal totalDamage = baseDamage + debuffTypes * debuffBonus;
			await CreatureCmd.Damage(
				playerChoiceContext,
				enemy,
				totalDamage,
				ValueProp.Unblockable | ValueProp.Unpowered,
				Owner.Creature);

			if (enemy.IsDead)
			{
				killCount++;
			}
			else
			{
				await PowerCmd.Apply<WeakPower>(playerChoiceContext, enemy, weakAmount, Owner.Creature, null);
			}
		}

		if (killCount > 0 && Owner.Creature.IsAlive)
		{
			await SoulShieldCommand.GainSoulHeart(Owner, killCount * DynamicVars["KillSoulHeart"].IntValue);
			int chargeRefund = Math.Min(killCount, MaxChargeRefundPerUse);
			IncreaseCharge(chargeRefund);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.62f);
		}
	}
}
