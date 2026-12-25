using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;

namespace BindingOfTheSpire.Cards;

public class ReversedLovers : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_lovers.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(7m)
	];

	public ReversedLovers()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await CreatureCmd.LoseMaxHp(choiceContext, Owner.Creature, DynamicVars.MaxHp.BaseValue, this);

		Orobas orobasEvent = (Orobas)ModelDb.Event<Orobas>().ToMutable();
		AccessTools.PropertySetter(typeof(EventModel), "Owner")?.Invoke(orobasEvent, [Owner]);

		EventOption? chosenOption = orobasEvent.AllPossibleOptions
			.TakeRandom(1, Owner.RunState.Rng.CombatCardGeneration)
			.FirstOrDefault();
		RelicModel? relic = chosenOption?.Relic;
		if (relic != null)
		{
			await RelicCmd.Obtain(relic, Owner);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.MaxHp.UpgradeValueBy(-2m);
	}
}
