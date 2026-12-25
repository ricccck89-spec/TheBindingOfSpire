using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class SinusInfection : RelicModel
{
	private readonly TearProcHelper.PerCardGuard _guard = new();

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Chance", 20m),
		new IntVar("Turns", 3m),
		new DamageVar(BoogerTearPower.TickDamage, ValueProp.Unpowered)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<BoogerTearPower>()
	};

	public override Task BeforeCombatStart()
	{
		_guard.Reset();
		return Task.CompletedTask;
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (dealer != base.Owner?.Creature || cardSource?.Type != CardType.Attack || result.TotalDamage <= 0)
		{
			return;
		}
		// Wiki: Sinus Infection booger chance is a fixed 20%, unaffected by Luck.
		float chance = base.DynamicVars["Chance"].IntValue / 100f;
		if (!TearProcHelper.TryRollOncePerCard(base.Owner, _guard, target, cardSource, chance, luckScale: 0f))
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayStatusTearHit(target, StatusTearKind.Booger);
		await PowerCmd.Apply<BoogerTearPower>(choiceContext, target, base.DynamicVars["Turns"].IntValue, base.Owner.Creature, null);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == base.Owner)
		{
			_guard.Reset();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		_guard.Reset();
	}
}
