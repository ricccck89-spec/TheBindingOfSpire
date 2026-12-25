using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Relics;

public class TheWafer : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 300;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<TheWaferPower>()
	];

	public override async Task BeforeCombatStart()
	{
		Flash();
		if (!Owner.Creature.HasPower<TheWaferPower>())
		{
			await PowerCmd.Apply<TheWaferPower>(
				new ThrowingPlayerChoiceContext(),
				Owner.Creature,
				1m,
				Owner.Creature,
				null);
		}
	}

	public override async Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side == Owner.Creature.Side && !Owner.Creature.HasPower<TheWaferPower>())
		{
			await PowerCmd.Apply<TheWaferPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
		}
	}

	public override decimal ModifyHpLostBeforeOstyLate(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		// In combat, TheWaferPower handles both enemy damage reduction and self-damage halving.
		// Outside combat (e.g., events or out-of-combat relics), halve self-inflicted HP loss here.
		if (CombatManager.Instance.IsInProgress
			|| Owner?.Creature == null
			|| target != Owner.Creature
			|| amount <= 1m)
		{
			return amount;
		}

		if (TheWaferPower.IsSelfDamage(Owner.Creature, dealer, cardSource, props, null))
		{
			decimal reduced = TheWaferPower.HalveSelfDamage(amount);
			if (timing == DamagePreviewTiming.None && reduced < amount)
			{
				Flash();
			}

			return reduced;
		}

		return amount;
	}
}
