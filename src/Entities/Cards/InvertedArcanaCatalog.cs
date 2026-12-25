using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Cards;

namespace BindingOfTheSpire.Entities.Cards;

public static class InvertedArcanaCatalog
{
	public static List<CardModel> All =>
	[
		ModelDb.Card<ReversedJudgement>(),
		ModelDb.Card<ReversedFool>(),
		ModelDb.Card<ReversedHighPriestess>(),
		ModelDb.Card<ReversedEmperor>(),
		ModelDb.Card<ReversedEmpress>(),
		ModelDb.Card<ReversedHangedMan>(),
		ModelDb.Card<ReversedHierophant>(),
		ModelDb.Card<ReversedChariot>(),
		ModelDb.Card<ReversedJustice>(),
		ModelDb.Card<ReversedMagician>(),
		ModelDb.Card<ReversedMoon>(),
		ModelDb.Card<ReversedTower>(),
		ModelDb.Card<ReversedStrength>(),
		ModelDb.Card<ReversedDeath>(),
		ModelDb.Card<ReversedTemperance>(),
		ModelDb.Card<ReversedDevil>(),
		ModelDb.Card<ReversedHermit>(),
		ModelDb.Card<ReversedLovers>(),
		ModelDb.Card<ReversedStar>(),
		ModelDb.Card<ReversedSun>(),
		ModelDb.Card<ReversedWorld>(),
		ModelDb.Card<ReversedWheelOfFortune>()
	];

	public static List<Type> AllTypes =>
	[
		typeof(ReversedJudgement),
		typeof(ReversedFool),
		typeof(ReversedHighPriestess),
		typeof(ReversedEmperor),
		typeof(ReversedEmpress),
		typeof(ReversedHangedMan),
		typeof(ReversedHierophant),
		typeof(ReversedChariot),
		typeof(ReversedJustice),
		typeof(ReversedMagician),
		typeof(ReversedMoon),
		typeof(ReversedTower),
		typeof(ReversedStrength),
		typeof(ReversedDeath),
		typeof(ReversedTemperance),
		typeof(ReversedDevil),
		typeof(ReversedHermit),
		typeof(ReversedLovers),
		typeof(ReversedStar),
		typeof(ReversedSun),
		typeof(ReversedWorld),
		typeof(ReversedWheelOfFortune)
	];
}
