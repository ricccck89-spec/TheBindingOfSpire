using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

public class BarrageBlockadePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<FranticPower>()
	];

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (command.Attacker != Owner || command.TargetSide == Owner.Side || !command.DamageProps.IsPoweredAttack())
		{
			return;
		}

		List<DamageResult> allResults = command.Results.SelectMany(hitResults => hitResults).ToList();
		if (!allResults.Any(result => result.UnblockedDamage > 0))
		{
			return;
		}

		Dictionary<Creature, List<DamageResult>> resultsByPlayer = [];
		foreach (DamageResult result in allResults.Where(result => result.Receiver.IsPlayer))
		{
			if (!resultsByPlayer.TryGetValue(result.Receiver, out List<DamageResult>? playerResults))
			{
				playerResults = [];
				resultsByPlayer.Add(result.Receiver, playerResults);
			}
			playerResults.Add(result);
		}

		bool anyFranticApplied = false;
		foreach ((Creature targetPlayer, List<DamageResult> playerResults) in resultsByPlayer)
		{
			int unblockedHits = playerResults.Count(result => result.UnblockedDamage > 0);
			if (unblockedHits > 0)
			{
				anyFranticApplied = true;
			}
			await PowerCmd.Apply<FranticPower>(
				new ThrowingPlayerChoiceContext(),
				targetPlayer,
				unblockedHits * Amount,
				Owner,
				null);
		}

		if (anyFranticApplied)
		{
			Flash();
		}
	}
}
