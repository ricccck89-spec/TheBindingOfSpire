using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Cards;

public class ReversedSun : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_sun.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FrailPower>(99m),
		new PowerVar<StrengthPower>(2m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<SoarPower>(),
		HoverTipFactory.FromPower<FrailPower>(),
		HoverTipFactory.FromPower<StrengthPower>()
	];

	public ReversedSun()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<SoarPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
		await PowerCmd.Apply<FrailPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["FrailPower"].BaseValue,
			Owner.Creature,
			this);
		await PowerCmd.Apply<StrengthPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["StrengthPower"].BaseValue,
			Owner.Creature,
			this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Strength.UpgradeValueBy(1m);
	}
}
