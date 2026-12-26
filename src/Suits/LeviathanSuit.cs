using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Leviathan (Devil) transformation: collect any 3 Devil / Abyss core items.
/// </summary>
public class LeviathanSuit : TransformationSet
{
	public const string ID = "Leviathan";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<BrimstoneRelic>(),
		ModelDb.GetId<Abaddon>(),
		ModelDb.GetId<TheMark>(),
		ModelDb.GetId<ThePact>(),
		ModelDb.GetId<Pentagram>(),
		ModelDb.GetId<SpiritOfTheNight>(),
		ModelDb.GetId<MawOfTheVoid>(),
		ModelDb.GetId<LordOfThePit>(),
		ModelDb.GetId<CeremonialRobes>(),
		ModelDb.GetId<WhoreOfBabylon>(),
		ModelDb.GetId<GoatHead>(),
		ModelDb.GetId<DarkBum>(),
		ModelDb.GetId<DemonBaby>(),
		ModelDb.GetId<Incubus>(),
		ModelDb.GetId<Succubus>(),
		ModelDb.GetId<LilBrimstone>(),
		ModelDb.GetId<LilAbaddon>(),
		ModelDb.GetId<Sulfur>(),
		ModelDb.GetId<BloodOath>(),
		ModelDb.GetId<ContractFromBelow>(),
		ModelDb.GetId<TwistedPair>(),
		ModelDb.GetId<Abyss>(),
		ModelDb.GetId<SanguineBond>(),
		ModelDb.GetId<OcularRift>(),
		ModelDb.GetId<DeathsTouch>(),
		ModelDb.GetId<SatanicBible>()
	];

	public override string SuitId => ID;

	public override string BannerText => "LEVIATHAN!";

	public override string LocKeyPrefix => "SUIT_LEVIATHAN";

	public override string IconPath => "res://images/relics/brimstone_relic.png";

	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}
