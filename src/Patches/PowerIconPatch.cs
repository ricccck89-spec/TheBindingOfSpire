using System;
using System.Collections.Generic;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Patches;

internal static class PowerIconPatch
{
	private readonly record struct PowerIconSpec(string PackedPath, string BigPath, string? FallbackPath = null);

	private static readonly Dictionary<Type, PowerIconSpec> IconSpecs = new Dictionary<Type, PowerIconSpec>
	{
		{ typeof(MucormycosisPower), Same("res://images/relics/mucormycosis.png") },
		{ typeof(SacredHeartPower), Same("res://images/relics/sacred_heart.png") },
		{ typeof(ImmaculateHeartPower), Same("res://images/relics/immaculate_heart.png") },
		{ typeof(FlightPower), Same("res://images/relics/holy_grail.png") },
		{ typeof(BloodPuppyPower), Same("res://images/relics/blood_puppy.png") },
		{ typeof(ScapegoatPower), Same("res://images/relics/punching_bag.png") },
		{
			typeof(TheBombMonsterPower),
			new PowerIconSpec(
				"res://images/atlases/power_atlas.sprites/the_bomb_power.tres",
				"res://images/powers/the_bomb_power.png",
				"res://images/relics/anarchist_cookbook.png")
		},
		{ typeof(ReversedChariotPower), Same("res://BindingOfTheSpire/cards/reversed_chariot.png") },
		{ typeof(ReversedHangedManPower), Same("res://BindingOfTheSpire/cards/reversed_hanged_man.png") },
		{ typeof(ReversedStarPower), Same("res://BindingOfTheSpire/cards/reversed_star.png") },
		{ typeof(BarrageBlockadePower), Same("res://BindingOfTheSpire/map/placeholder/baby_plum_boss_icon.png") },
		{
			typeof(FranticPower),
			new PowerIconSpec(
				"res://images/atlases/power_atlas.sprites/confused_power.tres",
				"res://images/powers/confused_power.png",
				"res://BindingOfTheSpire/map/placeholder/baby_plum_boss_icon.png")
		},
		{ typeof(PlayTimePower), Same("res://images/relics/plum_flute.png") },
		{ typeof(TarotMagicianPower), Same("res://BindingOfTheSpire/consumables/tarot/the_magician.png") },
		{ typeof(TarotTempMaxHpPower), Same("res://BindingOfTheSpire/consumables/tarot/strength.png") },
		{ typeof(TarotFlightPower), Same("res://BindingOfTheSpire/consumables/tarot/the_hanged_man.png") },
		{ typeof(TarotDevilDebtPower), Same("res://BindingOfTheSpire/consumables/tarot/the_devil.png") },
		{ typeof(TarotCounterPower), Same("res://BindingOfTheSpire/consumables/tarot/the_magician_reversed.png") },
		{ typeof(TarotEmpressReversedPower), Same("res://BindingOfTheSpire/consumables/tarot/the_empress_reversed.png") },
		{ typeof(TarotHangedManReversedPower), Same("res://BindingOfTheSpire/consumables/tarot/the_hanged_man_reversed.png") },
		{ typeof(TarotDeathReversedPower), Same("res://BindingOfTheSpire/consumables/tarot/death_reversed.png") },
		{ typeof(TarotDevilReversedPower), Same("res://BindingOfTheSpire/consumables/tarot/the_devil_reversed.png") },
		{ typeof(PillRangeDamagePower), Same("res://BindingOfTheSpire/consumables/pills/pill_white_azure.png") },
		{ typeof(PillTearsDownPower), Same("res://BindingOfTheSpire/consumables/pills/pill_white_blue.png") },
		{ typeof(PillLuckDownPower), Same("res://BindingOfTheSpire/consumables/pills/pill_black_yellow.png") },
		{ typeof(PillWizardPower), Same("res://BindingOfTheSpire/consumables/pills/pill_blue_cadetblue.png") },
		{ typeof(PillLargerVulnerabilityPower), Same("res://BindingOfTheSpire/consumables/pills/pill_reddots_red.png") },
		{ typeof(PillShotSpeedUpPower), Same("res://BindingOfTheSpire/consumables/pills/pill_yellow_orange.png") },
		{ typeof(PillShotSpeedDownPower), Same("res://BindingOfTheSpire/consumables/pills/pill_orange_orange.png") },
		{ typeof(PillPercsPower), Same("res://BindingOfTheSpire/consumables/pills/pill_white_white.png") },
		{ typeof(PillAddictedPower), Same("res://BindingOfTheSpire/consumables/pills/pill_pink_red.png") },
		{ typeof(PillTempStatTrackerPower), Same("res://BindingOfTheSpire/consumables/pills/pill_white_yellow.png") },
		{ typeof(PillAmnesiaPower), Same("res://BindingOfTheSpire/consumables/pills/pill_white_black.png") },
		{ typeof(SoulOfSamsonPower), Same("res://BindingOfTheSpire/consumables/souls/soul_samson.png") },
		{ typeof(SoulOfLazarusPower), Same("res://BindingOfTheSpire/consumables/souls/soul_lazarus.png") },
		{ typeof(SoulOfTheLostVulnPower), Same("res://BindingOfTheSpire/consumables/souls/soul_lost.png") },
		{ typeof(SoulOfBethanyPower), Same("res://BindingOfTheSpire/consumables/souls/soul_bethany.png") },
		{ typeof(GetOutOfJailBossDebuffPower), Same("res://BindingOfTheSpire/consumables/cards/get_out_of_jail.png") },
		{ typeof(CardAgainstHumanityDrawPower), Same("res://BindingOfTheSpire/consumables/cards/card_against_humanity.png") },
		{ typeof(SoulOfJudasExtraTurnPower), Same("res://BindingOfTheSpire/consumables/souls/soul_judas.png") },
		{ typeof(DogmaBroadcastPower), Same("res://BindingOfTheSpire/map/placeholder/dogma_boss_icon.png") },
		{ typeof(DogmaCommandmentGreedPower), Same("res://BindingOfTheSpire/cards/dogma_static.png") },
		{ typeof(DogmaCommandmentCowardicePower), Same("res://BindingOfTheSpire/cards/dogma_static.png") },
		{ typeof(DogmaCommandmentVanityPower), Same("res://BindingOfTheSpire/cards/dogma_static.png") },
		{ typeof(DogmaAfterimagePower), Same("res://images/relics/holy_grail.png") },
		{ typeof(DogmaHolyChargePower), Same("res://images/relics/crown_of_light_activated.png") },
		{ typeof(BoogerTearPower), Same("res://images/relics/sinus_infection.png") },
		{ typeof(CSectionFetusPower), Same("res://images/relics/c_section.png") },
		{ typeof(BurnPower), Same("res://images/relics/fire_mind.png") },
		{ typeof(BumbinoGreedPower), Same("res://BindingOfTheSpire/map/placeholder/bumbino_boss_icon.png") },
		{ typeof(HereticRitualPower), Same("res://BindingOfTheSpire/map/placeholder/heretic_boss_icon.png") },
		{ typeof(HereticIntangiblePower), Same("res://images/relics/holy_grail.png") },
		{ typeof(MonstroAirbornePower), Same("res://images/relics/holy_grail.png") },
		{ typeof(FlySwarmShieldPower), Same("res://BindingOfTheSpire/pets/fly_01.png") },
		{ typeof(GeminiCordPower), Same("res://images/relics/blood_puppy.png") },
		{ typeof(GeminiSeveredRagePower), Same("res://BindingOfTheSpire/consumables/tarot/strength.png") },
		{ typeof(BelialFuryPower), Same("res://images/relics/book_of_belial.png") },
		{ typeof(AirstrikeTargetPower), Same("res://images/relics/doctors_remote.png") },
		{ typeof(CrownOfLightPower), Same("res://images/relics/crown_of_light_activated.png") },
		{ typeof(TheWaferPower), Same("res://images/relics/the_wafer.png") },
		{ typeof(VenusCharmPower), Same("res://images/relics/venus.png") },
		{ typeof(CamoStealthPower), Same("res://images/relics/camo_undies.png") },
		{ typeof(ChampionEnemyPower), Same("res://images/relics/champion_belt.png") },
		{ typeof(HemoptysisCursePower), Same("res://images/relics/hemoptysis.png") },
		{ typeof(SirenEscortWardPower), Same("res://BindingOfTheSpire/map/placeholder/siren_boss_icon.png") },
		{ typeof(SirenSubmergedPower), Same("res://images/relics/spirit_of_the_night.png") }
	};

	private static PowerIconSpec Same(string path) => new PowerIconSpec(path, path);

	private static bool TryResolvePackedPath(PowerModel? power, out string path)
	{
		if (power != null && IconSpecs.TryGetValue(power.GetType(), out PowerIconSpec spec))
		{
			if (spec.FallbackPath != null && !ResourceLoader.Exists(spec.PackedPath))
			{
				path = spec.FallbackPath;
				return true;
			}
			path = spec.PackedPath;
			return true;
		}
		path = string.Empty;
		return false;
	}

	private static bool TryResolveBigPath(PowerModel? power, out string path)
	{
		if (power != null && IconSpecs.TryGetValue(power.GetType(), out PowerIconSpec spec))
		{
			if (spec.FallbackPath != null && !ResourceLoader.Exists(spec.BigPath))
			{
				path = spec.FallbackPath;
				return true;
			}
			path = spec.BigPath;
			return true;
		}
		path = string.Empty;
		return false;
	}

	[HarmonyPatch(typeof(PowerModel), "PackedIconPath", MethodType.Getter)]
	private static class PackedIconPathPatch
	{
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(PowerModel __instance, ref string __result)
		{
			if (TryResolvePackedPath(__instance, out string path))
			{
				__result = path;
			}
		}
	}

	[HarmonyPatch(typeof(PowerModel), "BigIconPath", MethodType.Getter)]
	private static class BigIconPathPatch
	{
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(PowerModel __instance, ref string __result)
		{
			if (TryResolveBigPath(__instance, out string path))
			{
				__result = path;
			}
		}
	}

	[HarmonyPatch(typeof(PowerModel), "Icon", MethodType.Getter)]
	private static class IconGetterPatch
	{
		[HarmonyPriority(Priority.Last)]
		private static void Postfix(PowerModel __instance, ref Texture2D? __result)
		{
			if (__result == null && TryResolvePackedPath(__instance, out string path))
			{
				__result = EmbeddedAssetHelper.LoadConsumableTexture(path)
					?? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
			}
		}
	}
}
