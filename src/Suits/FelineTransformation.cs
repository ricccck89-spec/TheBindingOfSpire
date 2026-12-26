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

	public override string BannerText => "GUPPY!";

	public override string LocKeyPrefix => "SUIT_GUPPY";

	public override string IconPath => "res://images/relics/dead_cat.png";

	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}
