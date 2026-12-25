using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// Tech X special Attack card: launches a crackling laser ring gliding across ALL enemies
/// with unblockable multi-hit damage. Retaining it in hand charges up extra hits (max +2).
/// </summary>
public class TechXCard : CardModel
{
	private int _chargedBonusHits;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Retain };

	public override string PortraitPath => "res://BindingOfTheSpire/cards/tech_x_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(5m, ValueProp.Move | ValueProp.Unblockable),
		new RepeatVar(3)
	};

	public TechXCard()
		: base(2, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		int bonusHits = _chargedBonusHits;
		_chargedBonusHits = 0;

		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.TechX, null, shotCount))
		{
			return;
		}
		ICombatState? combatState = base.CombatState ?? base.Owner?.Creature?.CombatState;
		List<Creature> enemies = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}

		await IsaacAttackVfx.PlayTechXGlidingRingAsync(base.Owner.Creature, enemies, shotCount, bonusHits > 0);

		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.WithHitCount(base.DynamicVars.Repeat.IntValue + bonusHits)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combatState)
			.Execute(choiceContext);
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == base.Owner.Creature.Side
			&& base.Owner.PlayerCombatState.Hand.Cards.Contains(this)
			&& _chargedBonusHits < 2)
		{
			_chargedBonusHits++;
		}
		return Task.CompletedTask;
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
	}
}
