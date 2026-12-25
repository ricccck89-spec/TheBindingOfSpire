using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Mucormycosis : RelicModel
{
	private const float BaseChance = 0.25f;
	private const float LuckScale = 0.05f;
	private const float MaxChance = 0.60f;

	private readonly TearProcHelper.PerCardGuard _guard = new();

	public override RelicRarity Rarity => RelicRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Chance", 25m),
		new IntVar("LuckBonus", 5m),
		new IntVar("MaxChance", 60m),
		new IntVar("Countdown", MucormycosisPower.DefaultCountdown)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<MucormycosisPower>(),
		HoverTipFactory.FromPower<PoisonPower>()
	];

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
		if (dealer != Owner?.Creature
			|| cardSource?.Type != CardType.Attack
			|| result.TotalDamage <= 0)
		{
			return;
		}

		if (!TearProcHelper.TryRollOncePerCard(Owner, _guard, target, cardSource, BaseChance, LuckScale, MaxChance))
		{
			return;
		}

		Flash([target]);
		IsaacAttackVfx.PlayStatusTearHit(target, StatusTearKind.Poison);
		await PowerCmd.Apply<MucormycosisPower>(choiceContext, target, MucormycosisPower.DefaultCountdown, Owner.Creature, null);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == Owner)
		{
			_guard.Reset();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_guard.Reset();
		return Task.CompletedTask;
	}

	/// <summary>
	/// Kept as a no-op stub for backwards compatibility with legacy room/combat cleanup callbacks.
	/// </summary>
	public static void ResetAll()
	{
	}
}
