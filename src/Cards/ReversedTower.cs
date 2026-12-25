using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedTower : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_tower.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Amount", 2m)
	];

	public ReversedTower()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PlayerCmd.GainGold(Owner.RunState.TotalFloor * DynamicVars["Amount"].BaseValue, Owner);
	}

	protected override void OnUpgrade()
	{
		DynamicVars["Amount"].UpgradeValueBy(1m);
	}
}
