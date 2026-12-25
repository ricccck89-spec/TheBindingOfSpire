using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BindingOfTheSpire.Pets;

public class MonsterWrapperPet : AbstractPet
{
	public RelicModel relicSource = null!;

	private MonsterModel _monster = null!;

	public override LocString Title => _monster?.Title ?? base.Title;

	public override int MinInitialHp => _monster?.MinInitialHp ?? 1;

	public override int MaxInitialHp => _monster?.MaxInitialHp ?? 1;

	public ModelId WrappedId => _monster?.Id ?? base.Id;

	protected override string VisualsPath => _monster != null
		? (string)AccessTools.PropertyGetter(typeof(MonsterModel), "VisualsPath").Invoke(_monster, [])!
		: base.VisualsPath;

	public void setMonster(MonsterModel monster) => _monster = monster;

	protected override MonsterMoveStateMachine GenerateMoveStateMachine() => _monster != null
		? (MonsterMoveStateMachine)AccessTools.Method(typeof(MonsterModel), "GenerateMoveStateMachine", Type.EmptyTypes)
			.Invoke(_monster, [])!
		: new MonsterMoveStateMachine(System.Array.Empty<MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine.MonsterState>(), null!);
}
