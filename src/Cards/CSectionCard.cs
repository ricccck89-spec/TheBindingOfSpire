using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// C Section special Attack card: immediately launches homing animated fetus(es) toward the target
/// that stay attached/orbiting for several turns, biting every turn and retargeting on death.
/// </summary>
public class CSectionCard : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[] { CardKeyword.Retain };

	public override string PortraitPath => "res://BindingOfTheSpire/cards/c_section_card.png";

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Move),
		new IntVar("Turns", 4m),
		new IntVar("TickDamage", 10m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<CSectionFetusPower>()
	};

	public CSectionCard()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int shotCount = MultiShotHelper.GetShotCount(base.Owner);
		Creature? target = cardPlay.Target;
		if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
			base.Owner, this, cardPlay, choiceContext, IsaacWeaponTag.CSection, target, shotCount))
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

		await IsaacAttackVfx.PlayCSectionFetusLaunchAsync(base.Owner.Creature, target, shotCount);

		await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
			.WithHitCount(1)
			.WithNoAttackerAnim()
			.FromCard(this, cardPlay)
			.Targeting(target)
			.Execute(choiceContext);

		// Attach or stack the persistent orbiting fetus onto the target (or transfer if initial hit killed it).
		Creature? attachHost = target.IsAlive
			? target
			: combatState?.HittableEnemies.FirstOrDefault(e => e.IsAlive);
		if (attachHost == null)
		{
			return;
		}
		if (attachHost != target)
		{
			IsaacAttackVfx.PlayCSectionFetusTransfer(target, attachHost);
		}

		int turns = base.DynamicVars["Turns"].IntValue;
		decimal tickDmg = base.DynamicVars["TickDamage"].BaseValue;
		int addedFetuses = Math.Max(1, shotCount);
		CSectionFetusPower? existing = attachHost.GetPower<CSectionFetusPower>();
		if (existing != null)
		{
			existing.FetusCount += addedFetuses;
			if (tickDmg > existing.FetusDamage)
			{
				existing.FetusDamage = tickDmg;
			}
			await PowerCmd.Apply<CSectionFetusPower>(choiceContext, attachHost, turns, base.Owner.Creature, this);
			IsaacAttackVfx.AttachOrbitingFetusVisual(attachHost, existing.FetusCount);
		}
		else
		{
			CSectionFetusPower fetusPower = (CSectionFetusPower)ModelDb.Power<CSectionFetusPower>().ToMutable();
			fetusPower.FetusCount = addedFetuses;
			fetusPower.FetusDamage = tickDmg;
			fetusPower.SourcePlayer = base.Owner;
			await PowerCmd.Apply(choiceContext, fetusPower, attachHost, turns, base.Owner.Creature, this);
		}
	}

	protected override void OnUpgrade()
	{
		EnergyCost.UpgradeBy(-1);
		base.DynamicVars.Damage.UpgradeValueBy(4m);
		base.DynamicVars["TickDamage"].UpgradeValueBy(4m);
	}
}
