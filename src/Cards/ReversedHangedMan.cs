using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Cards;

public class ReversedHangedMan : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Retain,
		CardKeyword.Exhaust
	];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_hanged_man.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<FrailPower>(1m),
		new IntVar("Threshold", 16m),
		new HealVar(7m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<FrailPower>(),
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	public ReversedHangedMan()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PowerCmd.Apply<FrailPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["FrailPower"].BaseValue,
			Owner.Creature,
			this);
		await PowerCmd.Apply<ReversedHangedManPower>(
			choiceContext,
			Owner.Creature,
			DynamicVars.Heal.BaseValue,
			Owner.Creature,
			this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Heal.UpgradeValueBy(3m);
	}
}
