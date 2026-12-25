using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Ensures Three-Eye / Four-Eye multi-shot attacks execute as ONE attack event:
/// plays attacker animation only once and triggers simultaneous tear volley VFX for standard attacks.
/// </summary>
public static class MultiShotAttackPatch
{
	[HarmonyPatch(typeof(AttackCommand), "ExecuteInternal")]
	private static class ExecuteInternalPrefixPatch
	{
		private static void Prefix(AttackCommand __instance)
		{
			if (!MultiShotHelper.IsEligibleAttack(__instance))
			{
				return;
			}
			int shotCount = MultiShotHelper.GetShotCount(__instance.Attacker?.Player);
			if (shotCount <= 1)
			{
				return;
			}

			__instance.OnlyPlayAnimOnce();

			if (__instance.ModelSource is not BrimstoneCard
				&& __instance.ModelSource is not MomsKnifeCard
				&& __instance.ModelSource is not CSectionCard
				&& __instance.ModelSource is not IpecacCard
				&& __instance.ModelSource is not DrFetusCard
				&& __instance.ModelSource is not EpicFetusCard
				&& __instance.ModelSource is not TechnologyCard
				&& __instance.ModelSource is not TechXCard
				&& __instance.ModelSource is not SpiritSwordCard
				&& __instance.ModelSource is not ReversedHighPriestess)
			{
				MultiShotHelper.PlaySimultaneousTearVolley(__instance, shotCount);
			}
		}
	}
}
