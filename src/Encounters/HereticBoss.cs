using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Encounters;

public class HereticBoss : EncounterModel
{
	public override string BossNodePath => $"res://BindingOfTheSpire/map/placeholder/{Id.Entry.ToLowerInvariant()}_icon";

	public override RoomType RoomType => RoomType.Boss;

	public override bool HasScene => false;

	protected override bool HasCustomBackground => false;

	public override IEnumerable<MonsterModel> AllPossibleMonsters =>
	[
		ModelDb.Monster<Heretic>(),
		ModelDb.Monster<HereticCultist>()
	];

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
		[(ModelDb.Monster<Heretic>().ToMutable(), null)];
}
