using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Conjoined transformation: collect any 3 baby familiar items.
/// </summary>
public sealed class ConjoinedSuit : TransformationSet
{
	public const string ID = "Conjoined";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<BrotherBobby>(),
		ModelDb.GetId<SisterMaggy>(),
		ModelDb.GetId<LittleSteven>(),
		ModelDb.GetId<HarlequinBaby>(),
		ModelDb.GetId<RainbowBaby>(),
		ModelDb.GetId<GhostBaby>(),
		ModelDb.GetId<DemonBaby>(),
		ModelDb.GetId<RoboBaby>(),
		ModelDb.GetId<RoboBaby20>(),
		ModelDb.GetId<RottenBaby>(),
		ModelDb.GetId<HeadlessBaby>(),
		ModelDb.GetId<DryBaby>(),
		ModelDb.GetId<FartingBaby>(),
		ModelDb.GetId<MongoBaby>(),
		ModelDb.GetId<MultidimensionalBaby>(),
		ModelDb.GetId<BoiledBaby>(),
		ModelDb.GetId<FreezerBaby>(),
		ModelDb.GetId<AcidBaby>(),
		ModelDb.GetId<BuddyInABox>(),
		ModelDb.GetId<KingBaby>(),
		ModelDb.GetId<CubeBaby>(),
		ModelDb.GetId<ChargedBaby>()
	];

	public override string SuitId => ID;
	public override string BannerText => "CONJOINED!";
	public override string LocKeyPrefix => "SUIT_CONJOINED";
	public override string IconPath => "res://images/relics/brother_bobby.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Beelzebub (Lord of the Flies) transformation: collect any 3 fly items.
/// </summary>
public sealed class BeelzebubSuit : TransformationSet
{
	public const string ID = "Beelzebub";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<HaloOfFlies>(),
		ModelDb.GetId<DistantAdmiration>(),
		ModelDb.GetId<ForeverAlone>(),
		ModelDb.GetId<SmartFly>(),
		ModelDb.GetId<BestBud>(),
		ModelDb.GetId<BigFan>(),
		ModelDb.GetId<FriendZone>(),
		ModelDb.GetId<ObsessedFan>(),
		ModelDb.GetId<PapaFly>(),
		ModelDb.GetId<AngryFly>(),
		ModelDb.GetId<BotFly>(),
		ModelDb.GetId<PsyFly>(),
		ModelDb.GetId<LostFly>(),
		ModelDb.GetId<BBF>(),
		ModelDb.GetId<BlueBabysOnlyFriend>()
	];

	public override string SuitId => ID;
	public override string BannerText => "BEELZEBUB!";
	public override string LocKeyPrefix => "SUIT_BEELZEBUB";
	public override string IconPath => "res://images/relics/halo_of_flies.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Spider Baby transformation: collect any 3 spider items.
/// </summary>
public sealed class SpiderBabySuit : TransformationSet
{
	public const string ID = "SpiderBaby";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<MutantSpider>(),
		ModelDb.GetId<SpidersBite>(),
		ModelDb.GetId<DaddyLonglegs>(),
		ModelDb.GetId<SissyLonglegs>(),
		ModelDb.GetId<SpiderMod>(),
		ModelDb.GetId<JuicySack>(),
		ModelDb.GetId<Parasitoid>(),
		ModelDb.GetId<TheIntruder>()
	];

	public override string SuitId => ID;
	public override string BannerText => "SPIDER BABY!";
	public override string LocKeyPrefix => "SUIT_SPIDER_BABY";
	public override string IconPath => "res://images/relics/mutant_spider.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Fun Guy (Mushroom) transformation: collect any 3 mushroom / fungal items.
/// </summary>
public sealed class FunGuySuit : TransformationSet
{
	public const string ID = "FunGuy";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<MagicMushroom>(),
		ModelDb.GetId<OddMushroomThin>(),
		ModelDb.GetId<OddMushroomLarge>(),
		ModelDb.GetId<BlueCap>(),
		ModelDb.GetId<OneUp>(),
		ModelDb.GetId<Mucormycosis>()
	];

	public override string SuitId => ID;
	public override string BannerText => "FUN GUY!";
	public override string LocKeyPrefix => "SUIT_FUN_GUY";
	public override string IconPath => "res://images/relics/magic_mushroom.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Super Bum transformation: collect any 3 beggar / coin-hoarder items.
/// </summary>
public sealed class SuperBumSuit : TransformationSet
{
	public const string ID = "SuperBum";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<BumFriend>(),
		ModelDb.GetId<DarkBum>(),
		ModelDb.GetId<KeyBum>(),
		ModelDb.GetId<Bumbo>(),
		ModelDb.GetId<SackOfPennies>(),
		ModelDb.GetId<HeadOfTheKeeper>(),
		ModelDb.GetId<HumblingBundle>()
	];

	public override string SuitId => ID;
	public override string BannerText => "SUPER BUM!";
	public override string LocKeyPrefix => "SUIT_SUPER_BUM";
	public override string IconPath => "res://images/relics/bum_friend.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Bob (Toxic Incarnation) transformation: collect any 3 Bob / poison-bomb items.
/// </summary>
public sealed class BobSuit : TransformationSet
{
	public const string ID = "Bob";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<BobsBrain>(),
		ModelDb.GetId<BobsCurse>(),
		ModelDb.GetId<BobsRottenHead>(),
		ModelDb.GetId<Ipecac>(),
		ModelDb.GetId<ToxicShock>(),
		ModelDb.GetId<Contagion>(),
		ModelDb.GetId<Scorpio>(),
		ModelDb.GetId<CommonCold>(),
		ModelDb.GetId<No2>()
	];

	public override string SuitId => ID;
	public override string BannerText => "BOB!";
	public override string LocKeyPrefix => "SUIT_BOB";
	public override string IconPath => "res://images/relics/bobs_brain.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Spun (Syringe / Pill Mania) transformation: collect any 3 syringe / pill / chemical items.
/// </summary>
public sealed class SpunSuit : TransformationSet
{
	public const string ID = "Spun";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<GrowthHormones>(),
		ModelDb.GetId<Synthoil>(),
		ModelDb.GetId<Phd>(),
		ModelDb.GetId<FalsePhd>(),
		ModelDb.GetId<AcidBaby>(),
		ModelDb.GetId<LittleBaggy>(),
		ModelDb.GetId<ChemicalPeel>()
	];

	public override string SuitId => ID;
	public override string BannerText => "SPUN!";
	public override string LocKeyPrefix => "SUIT_SPUN";
	public override string IconPath => "res://images/relics/growth_hormones.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}

/// <summary>
/// Yes Mother? transformation: collect any 3 Mom / childhood bedroom items.
/// </summary>
public sealed class YesMotherSuit : TransformationSet
{
	public const string ID = "YesMother";

	private static readonly ModelId[] Pieces =
	[
		ModelDb.GetId<MomsKnife>(),
		ModelDb.GetId<MomsRazor>(),
		ModelDb.GetId<MamaMega>(),
		ModelDb.GetId<WireCoatHanger>(),
		ModelDb.GetId<TornPhoto>(),
		ModelDb.GetId<MrDolly>(),
		ModelDb.GetId<PJs>(),
		ModelDb.GetId<Blanket>(),
		ModelDb.GetId<Binky>()
	];

	public override string SuitId => ID;
	public override string BannerText => "YES MOTHER?";
	public override string LocKeyPrefix => "SUIT_YES_MOTHER";
	public override string IconPath => "res://images/relics/moms_knife.png";
	protected override IEnumerable<ModelId> SuitComponents => Pieces;
}
