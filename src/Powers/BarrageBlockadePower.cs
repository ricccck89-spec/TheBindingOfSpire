using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

public class BarrageBlockadePower : PowerModel
{
	public const int DefaultRetaliateDamage = 4;
	public const int DefaultVulnerableAmount = 1;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("BonusHits", 0m),
		new IntVar("VulnerableAmount", DefaultVulnerableAmount)
	];

	public int BonusHits => DynamicVars["BonusHits"].IntValue;

	public int VulnerableAmount => DynamicVars["VulnerableAmount"].IntValue;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Player && Owner?.Monster?.NextMove?.Id != "BOUNCE_MOVE")
		{
			await PowerCmd.Remove(this);
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner == null || !Owner.IsAlive || Owner.Monster?.NextMove?.Id != "BOUNCE_MOVE")
		{
			return;
		}

		if (cardPlay?.Card?.Type != CardType.Attack)
		{
			return;
		}

		Creature? attacker = cardPlay.Card.Owner?.Creature;
		if (attacker == null || attacker.Side != CombatSide.Player || !attacker.IsAlive)
		{
			return;
		}

		if (cardPlay.Target != null && cardPlay.Target != Owner)
		{
			return;
		}

		DynamicVars["BonusHits"].BaseValue += 1m;
		Flash();

		NCreature? creatureNode = NCombatRoom.Instance?.GetCreatureNode(Owner);
		if (creatureNode != null && GodotObject.IsInstanceValid(creatureNode))
		{
			await creatureNode.UpdateIntent(Owner.CombatState.Players.Select(p => p.Creature));
		}

		await CreatureCmd.Damage(choiceContext, attacker, Amount, ValueProp.Unpowered, Owner);
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy && Owner != null && Owner.IsAlive)
		{
			await PowerCmd.Remove(this);
		}
	}
}
