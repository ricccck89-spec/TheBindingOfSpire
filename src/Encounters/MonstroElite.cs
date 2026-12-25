using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class MonstroElite : EncounterModel
{
	public override bool HasScene => false;

	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Monstro>()];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
		[(ModelDb.Monster<Monstro>().ToMutable(), null)];
}
