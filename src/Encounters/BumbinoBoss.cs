using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class BumbinoBoss : EncounterModel
{
	public override string BossNodePath => $"res://BindingOfTheSpire/map/placeholder/{Id.Entry.ToLowerInvariant()}_icon";

	public override RoomType RoomType => RoomType.Boss;

	public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Bumbino>()];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
		[(ModelDb.Monster<Bumbino>().ToMutable(), null)];
}
