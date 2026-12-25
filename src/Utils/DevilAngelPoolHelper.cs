using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Centralizes official Binding of Isaac: Repentance item quality tiers (Q0-Q4),
/// weighted selection, slot counts, effective Devil/Angel room open rates,
/// and Max HP pricing for Devil and Angel rooms.
/// </summary>
public static class DevilAngelPoolHelper
{
	public enum QualityTier
	{
		Q0,
		Q1,
		Q2,
		Q3,
		Q4
	}

	private static readonly HashSet<ModelId> Q4Relics = new HashSet<ModelId>
	{
		// Angel Q4 (Repentance official)
		ModelDb.GetId<SacredHeart>(),
		ModelDb.GetId<CrownOfLight>(),
		ModelDb.GetId<TheWafer>(),
		ModelDb.GetId<Godhead>(),
		ModelDb.GetId<Revelation>(),
		ModelDb.GetId<HolyMantle>(),
		ModelDb.GetId<SacredOrb>(),
		// Devil Q4 (Repentance official)
		ModelDb.GetId<BrimstoneRelic>(),
		ModelDb.GetId<MomsKnife>(),
		ModelDb.GetId<TwistedPair>(),
		ModelDb.GetId<MawOfTheVoid>(),
		ModelDb.GetId<Incubus>(),
		ModelDb.GetId<OcularRift>()
	};

	private static readonly HashSet<ModelId> Q3Relics = new HashSet<ModelId>
	{
		// Angel Q3 (Repentance official)
		ModelDb.GetId<ImmaculateHeart>(),
		ModelDb.GetId<StarOfBethlehem>(),
		ModelDb.GetId<TheRelic>(),
		ModelDb.GetId<HolyGrail>(),
		ModelDb.GetId<Eucharist>(),
		ModelDb.GetId<Genesis>(),
		ModelDb.GetId<TheStairway>(),
		ModelDb.GetId<Trisagion>(),
		ModelDb.GetId<SpiritSword>(),
		// Devil Q3 (Repentance official)
		ModelDb.GetId<DeadCat>(),
		ModelDb.GetId<Damocles>(),
		ModelDb.GetId<VoidRelic>(),
		ModelDb.GetId<GuppysPaw>(),
		ModelDb.GetId<RottenBaby>(),
		ModelDb.GetId<Abaddon>(),
		ModelDb.GetId<Pentagram>(),
		ModelDb.GetId<GoatHead>(),
		ModelDb.GetId<ThePact>(),
		ModelDb.GetId<DeathsTouch>(),
		ModelDb.GetId<SatanicBible>(),
		ModelDb.GetId<LumpOfCoal>(),
		ModelDb.GetId<SpiritOfTheNight>(),
		ModelDb.GetId<CeremonialRobes>(),
		ModelDb.GetId<TheMark>(),
		ModelDb.GetId<DarkBum>(),
		ModelDb.GetId<ContractFromBelow>(),
		ModelDb.GetId<Mitre>(),
		ModelDb.GetId<DeadDove>(),
		ModelDb.GetId<SwornProtector>(),
		ModelDb.GetId<UrnOfSouls>(),
		ModelDb.GetId<ActOfContrition>(),
		ModelDb.GetId<Succubus>(),
		ModelDb.GetId<DemonBaby>(),
		ModelDb.GetId<LilBrimstone>(),
		ModelDb.GetId<DarkMatter>(),
		ModelDb.GetId<SacrificialDagger>(),
		ModelDb.GetId<Abyss>()
	};

	private static readonly HashSet<ModelId> Q2Relics = new HashSet<ModelId>
	{
		// Angel Q2 (Repentance official)
		ModelDb.GetId<Habit>(),
		ModelDb.GetId<GuardianAngel>(),
		ModelDb.GetId<Censer>(),
		ModelDb.GetId<TrinityShield>(),
		ModelDb.GetId<Rosary>(),
		ModelDb.GetId<CircleOfProtection>(),
		ModelDb.GetId<SpearOfDestiny>(),
		ModelDb.GetId<Seraphim>(),
		ModelDb.GetId<LordOfThePit>(),
		ModelDb.GetId<Vengeance>(),
		ModelDb.GetId<SanguineBond>(),
		// Devil Q2 (Repentance official)
		ModelDb.GetId<Sulfur>(),
		ModelDb.GetId<GuppysHead>(),
		ModelDb.GetId<MagicSkin>(),
		ModelDb.GetId<BookOfBelial>(),
		ModelDb.GetId<WhoreOfBabylon>()
	};

	private static readonly HashSet<ModelId> Q1Relics = new HashSet<ModelId>
	{
		// Angel Q1 (Repentance official)
		ModelDb.GetId<TheBible>(),
		// Devil Q1 (Repentance official)
		ModelDb.GetId<BloodOath>(),
		ModelDb.GetId<GuppysCollar>(),
		ModelDb.GetId<GuppysHairball>(),
		ModelDb.GetId<Necronomicon>(),
		ModelDb.GetId<BreathOfLife>(),
		ModelDb.GetId<RazorBlade>()
	};

	private static readonly HashSet<ModelId> Q0Relics = new HashSet<ModelId>();

	public static QualityTier GetQualityTier(ModelId id)
	{
		if (Q4Relics.Contains(id))
		{
			return QualityTier.Q4;
		}
		if (Q3Relics.Contains(id))
		{
			return QualityTier.Q3;
		}
		if (Q2Relics.Contains(id))
		{
			return QualityTier.Q2;
		}
		if (Q1Relics.Contains(id))
		{
			return QualityTier.Q1;
		}
		if (Q0Relics.Contains(id))
		{
			return QualityTier.Q0;
		}
		return QualityTier.Q2;
	}

	public static float GetSelectionWeight(ModelId id)
	{
		return GetQualityTier(id) switch
		{
			QualityTier.Q4 => 0.25f,
			QualityTier.Q3 => 0.60f,
			QualityTier.Q2 => 1.00f,
			QualityTier.Q1 => 1.15f,
			QualityTier.Q0 => 1.25f,
			_ => 1.00f
		};
	}

	/// <summary>
	/// Returns whether any player in the current run owns a relic of type <typeparamref name="TRelic"/>.
	/// </summary>
	public static bool AnyPlayerHasRelic<TRelic>(IRunState? runState) where TRelic : RelicModel
	{
		if (runState == null)
		{
			return false;
		}
		foreach (Player player in runState.Players)
		{
			if (player?.Relics != null && player.Relics.Any((RelicModel r) => r is TRelic))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Computes effective Devil and Angel room open probabilities after applying
	/// Goat Head (guaranteed 100%) and Pentagram (+20% bonus, capped at 100%).
	/// </summary>
	public static void GetEffectiveRoomRates(
		IRunState? runState,
		float baseDevilRate,
		float baseAngelRate,
		out float effectiveDevilRate,
		out float effectiveAngelRate)
	{
		float d = Math.Max(0f, baseDevilRate);
		float a = Math.Max(0f, baseAngelRate);
		float total = d + a;
		bool hasDeal = IsaacPlugin.modSave?.DealWithDevil != null
			&& IsaacPlugin.modSave.DealWithDevil.Values.Any((bool v) => v);

		if (AnyPlayerHasRelic<Eucharist>(runState))
		{
			effectiveDevilRate = 0f;
			effectiveAngelRate = 100f;
			return;
		}

		if (AnyPlayerHasRelic<GoatHead>(runState))
		{
			if (total > 0.01f)
			{
				effectiveDevilRate = 100f * (d / total);
				effectiveAngelRate = 100f * (a / total);
			}
			else if (hasDeal)
			{
				effectiveDevilRate = 100f;
				effectiveAngelRate = 0f;
			}
			else
			{
				effectiveDevilRate = 50f;
				effectiveAngelRate = 50f;
			}
			return;
		}

		float bonusChance = 0f;
		if (AnyPlayerHasRelic<Pentagram>(runState))
		{
			bonusChance += Pentagram.RoomChanceBonus;
		}
		if (AnyPlayerHasRelic<BookOfBelial>(runState))
		{
			bonusChance += BookOfBelial.RoomChanceBonus;
		}

		if (bonusChance > 0.01f)
		{
			float targetTotal = Math.Min(100f, total + bonusChance);
			if (total > 0.01f)
			{
				effectiveDevilRate = targetTotal * (d / total);
				effectiveAngelRate = targetTotal * (a / total);
			}
			else if (hasDeal)
			{
				effectiveDevilRate = targetTotal;
				effectiveAngelRate = 0f;
			}
			else
			{
				effectiveDevilRate = targetTotal * 0.5f;
				effectiveAngelRate = targetTotal * 0.5f;
			}
		}
		else
		{
			effectiveDevilRate = Math.Clamp(d, 0f, 100f);
			effectiveAngelRate = Math.Clamp(a, 0f, 100f);
		}

		// Act of Contrition: even after a Devil Deal, preserve a 50% Angel Room conversion chance.
		if (AnyPlayerHasRelic<ActOfContrition>(runState) && effectiveDevilRate > 0.01f && effectiveAngelRate < 0.01f)
		{
			float half = effectiveDevilRate * 0.5f;
			effectiveDevilRate = half;
			effectiveAngelRate = half;
		}
	}

	/// <summary>
	/// Devil Room spawns 2-3 pedestals (65% = 2, 35% = 3).
	/// </summary>
	public static int RollDevilSlotCount(Rng rng)
	{
		return rng.NextInt(0, 100) < 65 ? 2 : 3;
	}

	/// <summary>
	/// Angel Room spawns mostly 1-2 pedestals (60% = 1, 30% = 2, 10% = 3).
	/// </summary>
	public static int RollAngelSlotCount(Rng rng)
	{
		int roll = rng.NextInt(0, 100);
		if (roll < 60)
		{
			return 1;
		}
		if (roll < 90)
		{
			return 2;
		}
		return 3;
	}

	/// <summary>
	/// Picks <paramref name="count"/> distinct items without replacement using quality weights
	/// while capping the number of Q4 relics per room to <paramref name="maxQ4PerRoom"/>
	/// (unless only Q4 candidates remain).
	/// </summary>
	public static List<ModelId> PickWeightedRelics(IReadOnlyList<ModelId> candidates, int count, Rng rng, int maxQ4PerRoom = 1)
	{
		List<ModelId> remaining = new List<ModelId>(candidates);
		List<ModelId> picked = new List<ModelId>(Math.Max(0, count));
		int q4Count = 0;

		while (picked.Count < count && remaining.Count > 0)
		{
			bool restrictQ4 = q4Count >= maxQ4PerRoom;
			List<int> eligibleIndices = new List<int>(remaining.Count);
			for (int i = 0; i < remaining.Count; i++)
			{
				if (!restrictQ4 || GetQualityTier(remaining[i]) != QualityTier.Q4)
				{
					eligibleIndices.Add(i);
				}
			}

			// Fallback if all remaining items are Q4
			if (eligibleIndices.Count == 0)
			{
				for (int i = 0; i < remaining.Count; i++)
				{
					eligibleIndices.Add(i);
				}
			}

			float totalWeight = 0f;
			for (int i = 0; i < eligibleIndices.Count; i++)
			{
				totalWeight += GetSelectionWeight(remaining[eligibleIndices[i]]);
			}

			int chosenRemainingIdx = eligibleIndices[eligibleIndices.Count - 1];
			if (totalWeight > 0f)
			{
				float roll = rng.NextFloat(0f, totalWeight);
				float cumulative = 0f;
				for (int i = 0; i < eligibleIndices.Count; i++)
				{
					int candidateIdx = eligibleIndices[i];
					cumulative += GetSelectionWeight(remaining[candidateIdx]);
					if (roll <= cumulative)
					{
						chosenRemainingIdx = candidateIdx;
						break;
					}
				}
			}

			ModelId chosen = remaining[chosenRemainingIdx];
			remaining.RemoveAt(chosenRemainingIdx);
			picked.Add(chosen);
			if (GetQualityTier(chosen) == QualityTier.Q4)
			{
				q4Count++;
			}
		}

		return picked;
	}

	/// <summary>
	/// Calculates Devil Room Max HP price scaled by official quality tier and player's current Max HP.
	/// Q4: ~25% Max HP (min 18), Q3: ~16% Max HP (min 12), Q2: ~10% Max HP (min 8),
	/// Q1: ~8% Max HP (min 6), Q0: ~6% Max HP (min 5).
	/// Goat Head applies a 25% discount (min 5).
	/// </summary>
	public static int CalculateDevilMaxHpCost(RelicModel? model, Player player)
	{
		if (model == null)
		{
			return 8;
		}
		QualityTier tier = GetQualityTier(model.Id);
		float ratio;
		int minCost;
		switch (tier)
		{
			case QualityTier.Q4:
				ratio = 0.25f;
				minCost = 18;
				break;
			case QualityTier.Q3:
				ratio = 0.16f;
				minCost = 12;
				break;
			case QualityTier.Q2:
				ratio = 0.10f;
				minCost = 8;
				break;
			case QualityTier.Q1:
				ratio = 0.08f;
				minCost = 6;
				break;
			default:
				ratio = 0.06f;
				minCost = 5;
				break;
		}
		float variance = player.PlayerRng.Shops.NextFloat(0.90f, 1.10f);
		int scaled = (int)Math.Round(player.Creature.MaxHp * ratio * variance);
		int cost = Math.Max(minCost, scaled);
		if (player.Relics != null && player.Relics.Any((RelicModel r) => r is GoatHead))
		{
			cost = Math.Max(5, (int)Math.Round(cost * GoatHead.DevilCostDiscountFactor));
		}
		return cost;
	}
}
