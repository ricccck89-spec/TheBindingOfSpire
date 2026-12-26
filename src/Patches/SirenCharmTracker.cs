using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Tracks Isaac familiar relics temporarily charmed by The Siren boss during combat.
/// While charmed, the familiar relic's combat hooks are suppressed via CombatState.IterateHookListeners,
/// its player-side sprite is hidden in CharacterCostumeOverlay, and its sprite orbits Siren instead.
/// </summary>
internal static class SirenCharmTracker
{
	private static readonly HashSet<RelicModel> CharmedRelics = [];
	private static readonly Dictionary<RelicModel, Player> CharmedOwners = [];

	public static bool HasAnyCharmed => CharmedRelics.Count > 0;

	public static bool IsCharmed(RelicModel? relic) => relic != null && CharmedRelics.Contains(relic);

	public static bool IsPetSpawningRelic(RelicModel? relic)
	{
		if (relic == null)
		{
			return false;
		}
		return relic is BloodPuppy
			or Relics.GuppysHairball
			or Relics.PunchingBag
			or Relics.RottenBaby
			or FamiliarTankRelic
			or PokeGo
			or MegaCrit.Sts2.Core.Models.Relics.Byrdpip
			or MegaCrit.Sts2.Core.Models.Relics.PaelsLegion;
	}

	public static bool TryGetFamiliarRelicVisual(
		RelicModel? relic,
		out string embeddedTexture,
		out Rect2 regionRect,
		out float scale)
	{
		embeddedTexture = string.Empty;
		regionRect = new Rect2(0, 0, 32, 32);
		scale = 2.85f;
		if (relic == null)
		{
			return false;
		}

		if (relic is FamiliarShooterRelic fsr)
		{
			embeddedTexture = fsr.EmbeddedTextureFile;
			regionRect = new Rect2(0, 0, 32, 32);
			scale = 2.75f;
			return !string.IsNullOrEmpty(embeddedTexture);
		}

		switch (relic)
		{
			case Incubus:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_INCUBUS;
				return true;
			case Seraphim:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_SERAPHIM;
				return true;
			case DarkBum:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_DARK_BUM;
				return true;
			case UrnOfSouls:
				embeddedTexture = AudioClipIds.VFX_ISAAC_URN_OF_SOULS;
				return true;
			case BrotherBobby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_BROTHER_BOBBY;
				return true;
			case SisterMaggy:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_SISTER_MAGGY;
				return true;
			case RoboBaby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_ROBO_BABY;
				return true;
			case LittleGish:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_LITTLE_GISH;
				return true;
			case LittleSteven:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_LITTLE_STEVEN;
				return true;
			case DemonBaby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_DEMON_BABY;
				return true;
			case GhostBaby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_GHOST_BABY;
				return true;
			case RainbowBaby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_RAINBOW_BABY;
				return true;
			case LilBrimstone:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_LIL_BRIMSTONE;
				return true;
			case DryBaby:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_DRY_BABY;
				return true;
			case TwistedPair:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_TWISTED_1;
				regionRect = new Rect2(64, 0, 32, 32);
				scale = 2.65f;
				return true;
			case GuardianAngel:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_GUARDIAN_ANGEL;
				return true;
			case SwornProtector:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_SWORN_PROTECTOR;
				return true;
			case SacrificialDagger:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_SACRIFICIAL_DAGGER;
				return true;
			case Censer:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_CENSER;
				return true;
			case Succubus:
				embeddedTexture = AudioClipIds.VFX_FAMILIAR_SUCCUBUS;
				return true;
			default:
				return false;
		}
	}

	public static bool IsCharmableFamiliarRelic(RelicModel? relic) =>
		relic != null && !IsCharmed(relic) && TryGetFamiliarRelicVisual(relic, out _, out _, out _);

	public static void Charm(Player owner, RelicModel relic)
	{
		if (owner == null || relic == null)
		{
			return;
		}
		if (CharmedRelics.Add(relic))
		{
			CharmedOwners[relic] = owner;
			CharacterCostumeOverlay.RefreshPlayerVisuals(owner);
		}
	}

	public static void Release(RelicModel? relic)
	{
		if (relic == null)
		{
			return;
		}
		bool removed = CharmedRelics.Remove(relic);
		CharmedOwners.Remove(relic, out Player? owner);
		if (removed && owner != null)
		{
			CharacterCostumeOverlay.RefreshPlayerVisuals(owner);
		}
	}

	public static void ClearAll()
	{
		if (CharmedRelics.Count == 0 && CharmedOwners.Count == 0)
		{
			return;
		}
		List<Player> affectedOwners = CharmedOwners.Values.Distinct().ToList();
		CharmedRelics.Clear();
		CharmedOwners.Clear();
		foreach (Player owner in affectedOwners)
		{
			CharacterCostumeOverlay.RefreshPlayerVisuals(owner);
		}
	}

	[HarmonyPatch(typeof(CombatState), nameof(CombatState.IterateHookListeners))]
	private static class FilterCharmedRelicsPatch
	{
		private static void Postfix(ref IEnumerable<AbstractModel> __result)
		{
			if (CharmedRelics.Count == 0)
			{
				return;
			}
			__result = Filter(__result);
		}

		private static IEnumerable<AbstractModel> Filter(IEnumerable<AbstractModel> source)
		{
			foreach (AbstractModel model in source)
			{
				if (model is RelicModel relic && CharmedRelics.Contains(relic))
				{
					continue;
				}
				yield return model;
			}
		}
	}

	[HarmonyPatch(typeof(CombatRoom), "OnCombatEnded")]
	private static class ClearOnCombatEndPatch
	{
		private static void Prefix()
		{
			ClearAll();
		}
	}
}
