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
/// Spirit Sword special Attack card: executes a rapid multi-slash combo; if retained from a
/// previous turn, unleashes a 360-degree spin slash wave hitting all other enemies.
/// </summary>
public class SpiritSwordCard : CardModel
{
	private bool _spinCharged;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Retain };

	public override string PortraitPath => "res://BindingOfTheSpire/cards/spirit_sword_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(5m, ValueProp.Move),
		new RepeatVar(3),
		new IntVar("SpinDamage", 8m)
	};

	public SpiritSwordCard()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		bool spin = _spinCharged;
		_spinCharged = false;
		Creature? target = cardPlay.Target;

		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.SpiritSword, target, shotCount))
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

		await IsaacAttackVfx.PlaySpiritSwordComboAsync(base.Owner.Creature, target, shotCount, spin);

		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.WithHitCount(base.DynamicVars.Repeat.IntValue)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.Targeting(target)
			.Execute(choiceContext);

		if (spin && combatState != null)
		{
			decimal spinDmg = base.DynamicVars["SpinDamage"].BaseValue;
			List<Creature> others = combatState.HittableEnemies.Where(e => e.IsAlive && e != target).ToList();
			foreach (Creature other in others)
			{
				await CreatureCmd.Damage(choiceContext, other, spinDmg, ValueProp.Unpowered, null);
			}
		}
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == base.Owner.Creature.Side && base.Owner.PlayerCombatState.Hand.Cards.Contains(this))
		{
			_spinCharged = true;
		}
		return Task.CompletedTask;
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(2m);
		base.DynamicVars["SpinDamage"].UpgradeValueBy(4m);
	}
}
