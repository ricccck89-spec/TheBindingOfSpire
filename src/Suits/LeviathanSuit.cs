using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Leviathan (Devil) transformation: collect any 3 Devil Room core items to sprout demon wings.
/// </summary>
public class LeviathanSuit : TransformationSet
{
	public const string ID = "Leviathan";

	public override string SuitId => ID;

	protected override IEnumerable<ModelId> SuitComponents => new ModelId[]
	{
		ModelDb.GetId<BrimstoneRelic>(),
		ModelDb.GetId<Abaddon>(),
		ModelDb.GetId<TheMark>(),
		ModelDb.GetId<ThePact>(),
		ModelDb.GetId<Pentagram>(),
		ModelDb.GetId<SpiritOfTheNight>(),
		ModelDb.GetId<MawOfTheVoid>(),
		ModelDb.GetId<LordOfThePit>(),
		ModelDb.GetId<CeremonialRobes>(),
		ModelDb.GetId<WhoreOfBabylon>()
	};
}
