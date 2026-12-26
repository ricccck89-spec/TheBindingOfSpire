using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Seraphim (Angel) transformation: collect any 3 Angel / Holy core items.
/// </summary>
public class SeraphimSuit : TransformationSet
{
	public const string ID = "Seraphim";

	private static readonly ModelId[] Pieces =
	[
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
		ModelDb.GetId<HolyMantle>(),
		ModelDb.GetId<Halo>(),
		ModelDb.GetId<CrownOfLight>(),
		ModelDb.GetId<ImmaculateHeart>(),
		ModelDb.GetId<StarOfBethlehem>(),
		ModelDb.GetId<TheRelic>(),
		ModelDb.GetId<TrinityShield>(),
		ModelDb.GetId<AngelicPrism>(),
		ModelDb.GetId<Trisagion>(),
		ModelDb.GetId<SpearOfDestiny>(),
		ModelDb.GetId<HolyWater>(),
		ModelDb.GetId<CelticCross>(),
		ModelDb.GetId<TheBible>()
	];

	public override string SuitId => ID;

	public override string BannerText => "SERAPHIM!";

	public override string LocKeyPrefix => "SUIT_SERAPHIM";

	public override string IconPath => "res://images/relics/sacred_heart.png";

	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}
