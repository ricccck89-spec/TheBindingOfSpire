using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Consumables.Cards;
using BindingOfTheSpire.Consumables.Pills;
using BindingOfTheSpire.Consumables.Runes;
using BindingOfTheSpire.Consumables.Souls;
using BindingOfTheSpire.Consumables.Special;
using BindingOfTheSpire.Consumables.Tarot.Reversed;
using BindingOfTheSpire.Consumables.Tarot.Upright;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Central registry for Isaac consumables. Registers models into STS2's <see cref="SharedPotionPool"/>
/// and keeps queryable metadata for weighted rolls and inspection.
/// </summary>
public static class ConsumableRegistry
{
	private static readonly List<ConsumableDefinition> Definitions = new List<ConsumableDefinition>();

	private static readonly Dictionary<Type, ConsumableDefinition> ByType = new Dictionary<Type, ConsumableDefinition>();

	private static readonly Dictionary<string, ConsumableDefinition> ByIdEntry = new Dictionary<string, ConsumableDefinition>(StringComparer.Ordinal);

	private static bool _initialized;

	public static IReadOnlyList<ConsumableDefinition> All => Definitions;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}
		_initialized = true;
		PillEffectRegistry.EnsureRegistered();
		RegisterAll();
		Log.Info($"[IsaacPlugin] ConsumableRegistry initialized ({Definitions.Count} consumables registered).");
	}

	private static void RegisterAll()
	{
		// 22 Upright Tarot Cards (0 - XXI)
		Register<IsaacTarotFool>();
		Register<IsaacTarotMagician>();
		Register<IsaacTarotHighPriestess>();
		Register<IsaacTarotEmpress>();
		Register<IsaacTarotEmperor>();
		Register<IsaacTarotHierophant>();
		Register<IsaacTarotLovers>();
		Register<IsaacTarotChariot>();
		Register<IsaacTarotJustice>();
		Register<IsaacTarotHermit>();
		Register<IsaacTarotWheelOfFortune>();
		Register<IsaacTarotStrength>();
		Register<IsaacTarotHangedMan>();
		Register<IsaacTarotDeath>();
		Register<IsaacTarotTemperance>();
		Register<IsaacTarotDevil>();
		Register<IsaacTarotTower>();
		Register<IsaacTarotStars>();
		Register<IsaacTarotMoon>();
		Register<IsaacTarotSun>();
		Register<IsaacTarotJudgement>();
		Register<IsaacTarotWorld>();

		// 22 Reversed Tarot Cards (0? - XXI?)
		Register<IsaacTarotFoolReversed>();
		Register<IsaacTarotMagicianReversed>();
		Register<IsaacTarotHighPriestessReversed>();
		Register<IsaacTarotEmpressReversed>();
		Register<IsaacTarotEmperorReversed>();
		Register<IsaacTarotHierophantReversed>();
		Register<IsaacTarotLoversReversed>();
		Register<IsaacTarotChariotReversed>();
		Register<IsaacTarotJusticeReversed>();
		Register<IsaacTarotHermitReversed>();
		Register<IsaacTarotWheelOfFortuneReversed>();
		Register<IsaacTarotStrengthReversed>();
		Register<IsaacTarotHangedManReversed>();
		Register<IsaacTarotDeathReversed>();
		Register<IsaacTarotTemperanceReversed>();
		Register<IsaacTarotDevilReversed>();
		Register<IsaacTarotTowerReversed>();
		Register<IsaacTarotStarsReversed>();
		Register<IsaacTarotMoonReversed>();
		Register<IsaacTarotSunReversed>();
		Register<IsaacTarotJudgementReversed>();
		Register<IsaacTarotWorldReversed>();

		// 13 Standard Color Pills
		Register<IsaacPillBlueBlue>();
		Register<IsaacPillWhiteBlue>();
		Register<IsaacPillOrangeOrange>();
		Register<IsaacPillWhiteWhite>();
		Register<IsaacPillRedDotsRed>();
		Register<IsaacPillPinkRed>();
		Register<IsaacPillBlueCadetBlue>();
		Register<IsaacPillYellowOrange>();
		Register<IsaacPillOrangeDotsWhite>();
		Register<IsaacPillWhiteAzure>();
		Register<IsaacPillBlackYellow>();
		Register<IsaacPillWhiteBlack>();
		Register<IsaacPillWhiteYellow>();

		// 13 Horse Pill Variants
		Register<IsaacHorsePillBlueBlue>();
		Register<IsaacHorsePillWhiteBlue>();
		Register<IsaacHorsePillOrangeOrange>();
		Register<IsaacHorsePillWhiteWhite>();
		Register<IsaacHorsePillRedDotsRed>();
		Register<IsaacHorsePillPinkRed>();
		Register<IsaacHorsePillBlueCadetBlue>();
		Register<IsaacHorsePillYellowOrange>();
		Register<IsaacHorsePillOrangeDotsWhite>();
		Register<IsaacHorsePillWhiteAzure>();
		Register<IsaacHorsePillBlackYellow>();
		Register<IsaacHorsePillWhiteBlack>();
		Register<IsaacHorsePillWhiteYellow>();

		// Gold Pill & Golden Horse Pill
		Register<IsaacPillGold>();
		Register<IsaacHorsePillGold>();

		// 11 Runes
		Register<IsaacRuneHagalaz>();
		Register<IsaacRuneJera>();
		Register<IsaacRuneEhwaz>();
		Register<IsaacRuneDagaz>();
		Register<IsaacRuneAnsuz>();
		Register<IsaacRunePerthro>();
		Register<IsaacRuneBerkano>();
		Register<IsaacRuneAlgiz>();
		Register<IsaacRuneBlank>();
		Register<IsaacRuneBlack>();
		Register<IsaacRuneShard>();

		// 17 Soul Stones
		Register<IsaacSoulOfIsaac>();
		Register<IsaacSoulOfMagdalene>();
		Register<IsaacSoulOfCain>();
		Register<IsaacSoulOfJudas>();
		Register<IsaacSoulOfBlueBaby>();
		Register<IsaacSoulOfEve>();
		Register<IsaacSoulOfSamson>();
		Register<IsaacSoulOfAzazel>();
		Register<IsaacSoulOfLazarus>();
		Register<IsaacSoulOfEden>();
		Register<IsaacSoulOfTheLost>();
		Register<IsaacSoulOfLilith>();
		Register<IsaacSoulOfTheKeeper>();
		Register<IsaacSoulOfApollyon>();
		Register<IsaacSoulOfTheForgotten>();
		Register<IsaacSoulOfBethany>();
		Register<IsaacSoulOfJacobAndEsau>();

		// 3 Other Special Consumables
		Register<IsaacSpecialDiceShard>();
		Register<IsaacSpecialEmergencyContact>();
		Register<IsaacSpecialCrackedKey>();

		// 10 Playing Cards
		Register<IsaacCardTwoOfClubs>();
		Register<IsaacCardTwoOfDiamonds>();
		Register<IsaacCardTwoOfSpades>();
		Register<IsaacCardTwoOfHearts>();
		Register<IsaacCardAceOfClubs>();
		Register<IsaacCardAceOfDiamonds>();
		Register<IsaacCardAceOfSpades>();
		Register<IsaacCardAceOfHearts>();
		Register<IsaacCardJoker>();
		Register<IsaacCardQueenOfHearts>();

		// 12 Special Cards
		Register<IsaacCardChaosCard>();
		Register<IsaacCardCreditCard>();
		Register<IsaacCardRulesCard>();
		Register<IsaacCardAgainstHumanity>();
		Register<IsaacCardSuicideKing>();
		Register<IsaacCardGetOutOfJail>();
		Register<IsaacCardQuestionMark>();
		Register<IsaacCardHolyCard>();
		Register<IsaacCardHugeGrowth>();
		Register<IsaacCardAncientRecall>();
		Register<IsaacCardEraWalk>();
		Register<IsaacCardWildCard>();
	}

	public static void Register<T>() where T : IsaacConsumable, new()
	{
		Type type = typeof(T);
		if (ByType.ContainsKey(type))
		{
			return;
		}
		ModHelper.AddModelToPool<SharedPotionPool, T>();
		T sample = new T();
		string idEntry = ModelDb.GetId(type).Entry;
		ConsumableDefinition def = new ConsumableDefinition(
			type,
			idEntry,
			sample.Category,
			sample.UsageScope,
			sample.Rarity,
			Math.Max(1, sample.DropWeight),
			sample.ConsumeOnUse,
			sample.CustomIconPath,
			sample.IsReversed);
		Definitions.Add(def);
		ByType[type] = def;
		ByIdEntry[idEntry] = def;
		Log.Info($"[IsaacPlugin] Registered consumable: {idEntry} ({def.Category}, {def.Rarity})");
	}

	public static ConsumableDefinition? GetDefinition(Type type)
	{
		return ByType.TryGetValue(type, out ConsumableDefinition? def) ? def : null;
	}

	public static ConsumableDefinition? GetDefinition(string idEntry)
	{
		return ByIdEntry.TryGetValue(idEntry, out ConsumableDefinition? def) ? def : null;
	}

	public static IEnumerable<ConsumableDefinition> GetByCategory(ConsumableCategory category)
	{
		return Definitions.Where((ConsumableDefinition d) => d.Category == category);
	}

	public static ConsumableDefinition? RollWeighted(Rng rng, ConsumableCategory? category = null, Func<ConsumableDefinition, bool>? filter = null)
	{
		List<ConsumableDefinition> candidates = Definitions
			.Where((ConsumableDefinition d) => (!category.HasValue || d.Category == category.Value) && (filter == null || filter(d)))
			.ToList();
		if (candidates.Count == 0)
		{
			return null;
		}
		int totalWeight = candidates.Sum((ConsumableDefinition d) => d.DropWeight);
		if (totalWeight <= 0)
		{
			return rng.NextItem(candidates);
		}
		int roll = rng.NextInt(0, totalWeight);
		int cumulative = 0;
		foreach (ConsumableDefinition candidate in candidates)
		{
			cumulative += candidate.DropWeight;
			if (roll < cumulative)
			{
				return candidate;
			}
		}
		return candidates[candidates.Count - 1];
	}
}
