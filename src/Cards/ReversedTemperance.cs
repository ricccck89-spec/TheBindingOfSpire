using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Cards;

public class ReversedTemperance : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_temperance.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("PotionCount", 5m)
	];

	public ReversedTemperance()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int potionCount = DynamicVars["PotionCount"].IntValue;
		for (int index = 0; index < potionCount; index++)
		{
			PotionModel potion = PotionFactory
				.CreateRandomPotionInCombat(Owner, Owner.RunState.Rng.CombatPotionGeneration)
				.ToMutable();
			potion.Owner = Owner;

			bool targetsEnemy = potion.TargetType is TargetType.AnyEnemy
				or TargetType.AllEnemies
				or TargetType.RandomEnemy;
			Creature? target = targetsEnemy
				? CombatState.HittableEnemies.TakeRandom(1, Owner.RunState.Rng.CombatTargets).FirstOrDefault()
				: Owner.Creature;

			await PotionMetaHelpers.AutoUsePotion(potion, choiceContext, target);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars["PotionCount"].UpgradeValueBy(5m);
	}
}
