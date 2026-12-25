using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class ThePact : RelicModel
{
	private bool _firstTurnPending;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool HasUponPickupEffect => true;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHeart", 15m),
		new PowerVar<StrengthPower>(1m),
		new CardsVar(2)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>()
	};

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DEVIL_CARD, 0.58f);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHeart"].IntValue);
		if (base.Owner?.Creature?.CombatState != null)
		{
			await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
		}
	}

	public override async Task BeforeCombatStart()
	{
		_firstTurnPending = true;
		Flash();
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner || !_firstTurnPending)
		{
			return;
		}
		_firstTurnPending = false;
		Flash();
		await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_firstTurnPending = false;
		return Task.CompletedTask;
	}
}
