using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class GeminiElite : EncounterModel
{
	public override bool HasScene => false;

	public override RoomType RoomType => RoomType.Elite;

	public override IEnumerable<MonsterModel> AllPossibleMonsters =>
	[
		ModelDb.Monster<GeminiContusion>(),
		ModelDb.Monster<GeminiSuture>()
	];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
	[
		(ModelDb.Monster<GeminiContusion>().ToMutable(), null),
		(ModelDb.Monster<GeminiSuture>().ToMutable(), null)
	];
}
