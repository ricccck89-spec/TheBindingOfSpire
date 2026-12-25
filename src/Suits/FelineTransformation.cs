using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Suits;

public sealed class FelineTransformation : TransformationSet
{
	public const string ID = "Guppy";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<DeadCat>(),
		ModelDb.GetId<GuppysHead>(),
		ModelDb.GetId<GuppysPaw>(),
		ModelDb.GetId<GuppysCollar>(),
		ModelDb.GetId<GuppysHairball>()
	];

	public override string SuitId => ID;

	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}
