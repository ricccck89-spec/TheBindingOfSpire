using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BindingOfTheSpire.Monsters;

public class SirenHelper : MonsterModel
{
	private const int BiteDamage = 6;
	private const int SelfDestructDamage = 12;

	public bool BlowNextTurn;

	public override int MinInitialHp => 30;

	public override int MaxInitialHp => 30;

	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/siren_helper_procedural";

	public override IEnumerable<string> AssetPaths => [];

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState biteState = new MoveState("SIREN_HELPER_BITE", AttackMove, new SingleAttackIntent(BiteDamage));
		MoveState boomState = new MoveState("SIREN_HELPER_BOOM", SelfDestructMove, new DeathBlowIntent(() => SelfDestructDamage));

		ConditionalBranchState branchState = new ConditionalBranchState("SIREN_HELPER_BRANCH");
		branchState.AddState(biteState, () => !BlowNextTurn);
		branchState.AddState(boomState, () => BlowNextTurn);

		biteState.FollowUpState = branchState;
		boomState.FollowUpState = branchState;

		return new MonsterMoveStateMachine([biteState, boomState, branchState], biteState);
	}

	public override async Task AfterAddedToRoom()
	{
		await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
	}

	private async Task AttackMove(IReadOnlyList<Creature> targets)
	{
		if (targets.Count == 0)
		{
			return;
		}

		await DamageCmd.Attack(BiteDamage)
			.FromMonster(this)
			.WithNoAttackerAnim()
			.Execute(null);
	}

	private static Task SelfDestructMove(IReadOnlyList<Creature> targets) => Task.CompletedTask;
}
