using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class SerpentsKiss : RelicModel
{
	private readonly TearProcHelper.PerCardGuard _guard = new();

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Chance", 33m),
		new PowerVar<PoisonPower>(2m),
		new IntVar("SoulChance", 25m),
		new IntVar("SoulGain", 2m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<PoisonPower>()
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
		float chance = base.DynamicVars["Chance"].IntValue / 100f;
		if (!TearProcHelper.TryRollOncePerCard(base.Owner, _guard, target, cardSource, chance, luckScale: 0.045f))
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayStatusTearHit(target, StatusTearKind.Poison);
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, base.DynamicVars.Poison.BaseValue, base.Owner.Creature, null);
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented || target == null || !target.IsEnemy || base.Owner == null || !target.HasPower<PoisonPower>())
		{
			return;
		}
		float soulChance = base.DynamicVars["SoulChance"].IntValue / 100f;
		if (!TearProcHelper.RollChance(base.Owner, soulChance, luckScale: 0.02f))
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLACK_HEART_BURST, 0.58f);
		RelicPresentationHelper.PlayFartCloudVfx(target, new Godot.Color(0.28f, 0.14f, 0.38f, 0.95f), 1.8f);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulGain"].IntValue);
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
