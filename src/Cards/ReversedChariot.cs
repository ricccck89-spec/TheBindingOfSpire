using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Cards;

public class ReversedChariot : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_chariot.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Amount", 50m)
	];

	public ReversedChariot()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ReversedChariotPower power = (ReversedChariotPower)ModelDb.Power<ReversedChariotPower>().ToMutable();
		power.DynamicVars["OmegaAmount"].BaseValue = DynamicVars["Amount"].BaseValue;
		await PowerCmd.Apply(choiceContext, power, Owner.Creature, 3m, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Amount"].UpgradeValueBy(10m);
	}
}
