using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Seraphim (Angel) transformation: collect any 3 Angel Room core items to sprout white wings.
/// </summary>
public class SeraphimSuit : TransformationSet
{
	public const string ID = "Seraphim";

	public override string SuitId => ID;

	protected override IEnumerable<ModelId> SuitComponents => new ModelId[]
	{
		ModelDb.GetId<SacredHeart>(),
		ModelDb.GetId<HolyGrail>(),
		ModelDb.GetId<DeadDove>(),
		ModelDb.GetId<TheWafer>(),
		ModelDb.GetId<Rosary>(),
		ModelDb.GetId<Mitre>(),
		ModelDb.GetId<SwornProtector>(),
		ModelDb.GetId<GuardianAngel>(),
		ModelDb.GetId<Seraphim>(),
		ModelDb.GetId<Godhead>(),
		ModelDb.GetId<Revelation>(),
		ModelDb.GetId<HolyMantle>()
	};
}
