using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// Ipecac special Attack card: high-arc green toxic bomb dealing heavy damage, Poison,
/// splash damage to other enemies, and small self-damage (inverted to heal with Pyromaniac).
/// </summary>
public class IpecacCard : CardModel
{
	public override string PortraitPath => "res://BindingOfTheSpire/cards/ipecac_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(20m, ValueProp.Move),
		new PowerVar<PoisonPower>(4m),
		new IntVar("SplashDamage", 8m),
		new IntVar("SelfDamage", 3m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<PoisonPower>()
	};

	public IpecacCard()
		: base(2, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		Creature? target = cardPlay.Target;
		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.Ipecac, target, shotCount))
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

		await IsaacAttackVfx.PlayIpecacCardVolleyAsync(base.Owner.Creature, target, shotCount);

		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.WithHitCount(1)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.Targeting(target)
			.Execute(choiceContext);

		if (target.IsAlive)
		{
			await PowerCmd.Apply<PoisonPower>(choiceContext, target, base.DynamicVars.Poison.BaseValue, base.Owner.Creature, this);
		}

		decimal splash = base.DynamicVars["SplashDamage"].BaseValue;
		if (combatState != null && splash > 0m)
		{
			List<Creature> others = combatState.HittableEnemies.Where(e => e.IsAlive && e != target).ToList();
			foreach (Creature other in others)
			{
				await CreatureCmd.Damage(choiceContext, other, splash, ValueProp.Unpowered, null);
			}
		}

		int selfDmg = base.DynamicVars["SelfDamage"].IntValue;
		if (base.Owner?.Creature != null && base.Owner.Creature.IsAlive && selfDmg > 0)
		{
			if (base.Owner.Relics.Any(r => r is Pyromaniac))
			{
				await CreatureCmd.Heal(base.Owner.Creature, selfDmg);
			}
			else
			{
				await CreatureCmd.Damage(choiceContext, base.Owner.Creature, selfDmg, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
	}

	protected override void OnUpgrade()
	{
		base.DynamicVars.Damage.UpgradeValueBy(6m);
		base.DynamicVars.Poison.UpgradeValueBy(2m);
	}
}
