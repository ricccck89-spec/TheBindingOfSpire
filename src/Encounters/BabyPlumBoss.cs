using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class BabyPlumBoss : EncounterModel
{
	public override string BossNodePath => $"res://BindingOfTheSpire/map/placeholder/{Id.Entry.ToLowerInvariant()}_icon";

	public override RoomType RoomType => RoomType.Boss;

	public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<BabyPlum>()];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
		[(ModelDb.Monster<BabyPlum>().ToMutable(), null)];
}
