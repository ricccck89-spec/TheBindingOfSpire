using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Cards;

public class ReversedHighPriestess : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_high_priestess.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(120m, ValueProp.Move)
	];

	public ReversedHighPriestess()
		: base(0, CardType.Attack, CardRarity.Token, TargetType.RandomEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<Creature> aliveEnemies = CombatState?.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList() ?? [];
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		Creature target = Owner.RunState.Rng.CombatTargets.NextItem(aliveEnemies);
		await RelicPresentationHelper.PlayMomsFootStompAsync(
			target,
			() => DamageCmd.Attack(DynamicVars.Damage.BaseValue)
				.FromCard(this, cardPlay)
				.Targeting(target)
				.WithNoAttackerAnim()
				.Execute(choiceContext));
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(30m);
	}
}
