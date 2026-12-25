using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Abaddon : RelicModel
{
	private readonly HashSet<Creature> _weakenedThisTurn = new HashSet<Creature>();

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool HasUponPickupEffect => true;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHeart", 30m),
		new PowerVar<StrengthPower>(3m),
		new PowerVar<WeakPower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<WeakPower>()
	};

	public override async Task AfterObtained()
	{
		if (base.Owner?.Creature == null)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLACK_HEART_BURST, 0.72f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_BLACKHEART);
		int hpToLose = base.Owner.Creature.CurrentHp - 1;
		if (hpToLose > 0)
		{
			await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), base.Owner.Creature, hpToLose, ValueProp.Unblockable | ValueProp.Unpowered, base.Owner.Creature, null, null);
		}
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHeart"].IntValue);
		if (base.Owner.Creature.CombatState != null)
		{
			await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
		}
	}

	public override async Task BeforeCombatStart()
	{
		_weakenedThisTurn.Clear();
		Flash();
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_weakenedThisTurn.Clear();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (!CombatManager.Instance.IsInProgress || command?.Attacker != base.Owner?.Creature || command.Results == null)
		{
			return;
		}
		List<Creature> targets = new List<Creature>();
		foreach (IEnumerable<DamageResult> hitResults in command.Results)
		{
			if (hitResults == null)
			{
				continue;
			}
			foreach (DamageResult result in hitResults)
			{
				if (result.Receiver != null
					&& result.Receiver.IsEnemy
					&& result.Receiver.IsAlive
					&& result.UnblockedDamage > 0
					&& _weakenedThisTurn.Add(result.Receiver))
				{
					targets.Add(result.Receiver);
				}
			}
		}
		if (targets.Count > 0)
		{
			Flash();
			await PowerCmd.Apply<WeakPower>(choiceContext, targets, base.DynamicVars["WeakPower"].BaseValue, base.Owner.Creature, null);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_weakenedThisTurn.Clear();
		return Task.CompletedTask;
	}
}
