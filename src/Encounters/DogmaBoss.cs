using System.Collections.Generic;
using BindingOfTheSpire.Monsters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Encounters;

public class DogmaBoss : EncounterModel
{
	public override string BossNodePath => "res://BindingOfTheSpire/map/placeholder/" + base.Id.Entry.ToLowerInvariant() + "_icon";

	public override RoomType RoomType => RoomType.Boss;

	public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[1]
	{
		ModelDb.Monster<Dogma>()
	};

	protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
	{
		return new (MonsterModel, string?)[]
		{
			(ModelDb.Monster<Dogma>().ToMutable(), null)
		};
	}
}
