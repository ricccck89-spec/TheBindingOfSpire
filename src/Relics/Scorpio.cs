using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Relics;

public class Scorpio : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<PoisonPower>(2m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<PoisonPower>()
	};

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (!CombatManager.Instance.IsInProgress || command?.Attacker != base.Owner?.Creature || command.Results == null)
		{
			return;
		}

		HashSet<Creature> targets = new HashSet<Creature>();
		foreach (IEnumerable<DamageResult> hitResults in command.Results)
		{
			if (hitResults == null)
			{
				continue;
			}
			foreach (DamageResult result in hitResults)
			{
				if (result.Receiver != null && result.Receiver.IsEnemy && result.Receiver.IsAlive && result.TotalDamage > 0)
				{
					targets.Add(result.Receiver);
				}
			}
		}

		if (targets.Count > 0)
		{
			Flash();
			await PowerCmd.Apply<PoisonPower>(choiceContext, targets, base.DynamicVars.Poison.BaseValue, base.Owner.Creature, null);
		}
	}
}
