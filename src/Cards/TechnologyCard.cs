using System;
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
/// Technology special Attack card: fires an instant unblockable piercing laser beam through
/// the target and all enemies behind it, then draws 1 card.
/// </summary>
public class TechnologyCard : CardModel
{
	public override string PortraitPath => "res://BindingOfTheSpire/cards/technology_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(10m, ValueProp.Move | ValueProp.Unblockable),
		new CardsVar(1)
	};

	public TechnologyCard()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		Creature? target = cardPlay.Target;
		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.Technology, target, shotCount))
		{
			return;
		}
		ICombatState? combatState = base.CombatState ?? base.Owner?.Creature?.CombatState;
		if (target == null || !target.IsAlive)
		{
			target = combatState?.HittableEnemies.FirstOrDefault(e => e.IsAlive);
		}
		if (target == null)
		{
			return;
		}

		List<Creature> allAlive = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature> { target };
		List<Creature> piercedOthers = allAlive.Where(e => e != target).ToList();

		await IsaacAttackVfx.PlayTechnologyCardBeamAsync(base.Owner.Creature, target, piercedOthers, shotCount);

		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.WithHitCount(1)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.Targeting(target)
			.Execute(choiceContext);

		decimal pierceDmg = Math.Max(1m, Math.Floor(base.DynamicVars.Damage.BaseValue * 0.5m));
		foreach (Creature other in piercedOthers)
		{
			if (other.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, other, pierceDmg, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}

		await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.BaseValue, base.Owner);
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(4m);
	}
}
