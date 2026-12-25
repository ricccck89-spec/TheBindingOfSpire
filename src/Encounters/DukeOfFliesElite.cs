using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class DukeOfFliesElite : EncounterModel
{
	public override bool HasScene => false;

	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<MonsterModel> AllPossibleMonsters =>
	[
		ModelDb.Monster<DukeOfFlies>(),
		ModelDb.Monster<DukeAttackFly>()
	];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
	[
		(ModelDb.Monster<DukeOfFlies>().ToMutable(), null),
		(ModelDb.Monster<DukeAttackFly>().ToMutable(), null)
	];
}
