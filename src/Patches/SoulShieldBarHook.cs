using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace BindingOfTheSpire.Patches;

public class SoulShieldBarHook
{
	[HarmonyPatch(typeof(NHealthBar), "RefreshText")]
	public static class PatchRefreshText
	{
		public static bool Prefix(NHealthBar __instance)
		{
			Creature creature = AccessTools.FieldRefAccess<NHealthBar, Creature>(__instance, "_creature");
			if (!creature.IsPlayer || creature.CurrentHp > 0)
			{
				return true;
			}

			IsaacPlugin.modSave.SoulHeart.TryGetValue(creature.Player.NetId, out int soulHearts);
			if (soulHearts <= 0)
			{
				return true;
			}

			MegaLabel hpLabel = AccessTools.FieldRefAccess<NHealthBar, MegaLabel>(__instance, "_hpLabel");
			hpLabel.Visible = true;

			int poisonDamage = creature.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0;
			int doomAmount = creature.GetPowerAmount<DoomPower>();
			(Color fontColor, Color outlineColor) = ResolveLabelColors(__instance, creature, poisonDamage, doomAmount);

			hpLabel.AddThemeColorOverride(ThemeConstants.Label.FontColor, fontColor);
			hpLabel.AddThemeColorOverride(ThemeConstants.Label.FontOutlineColor, outlineColor);
			hpLabel.SetTextAutoSize($"{creature.CurrentHp}/{creature.MaxHp}");
			return false;
		}

		private static (Color FontColor, Color OutlineColor) ResolveLabelColors(
			NHealthBar healthBar,
			Creature creature,
			int poisonDamage,
			int doomAmount)
		{
			if (IsPoisonLethal(creature, poisonDamage))
			{
				return (new Color("76FF40"), new Color("074700"));
			}

			if (IsDoomLethal(creature, doomAmount, poisonDamage))
			{
				return (new Color("FB8DFF"), new Color("2D1263"));
			}

			Creature? blockTrackingCreature = AccessTools.FieldRefAccess<NHealthBar, Creature>(healthBar, "_blockTrackingCreature");
			bool hasBlock = creature.Block > 0 || blockTrackingCreature is { Block: > 0 };

			Color defaultFontColor = AccessTools.StaticFieldRefAccess<NHealthBar, Color>("_defaultFontColor");
			Color outlineColor = hasBlock
				? AccessTools.StaticFieldRefAccess<NHealthBar, Color>("_blockOutlineColor")
				: AccessTools.StaticFieldRefAccess<NHealthBar, Color>("_defaultFontOutlineColor");

			return (defaultFontColor, outlineColor);
		}

		private static bool IsPoisonLethal(Creature creature, int poisonDamage)
		{
			return poisonDamage > 0 && creature.HasPower<PoisonPower>() && poisonDamage >= creature.CurrentHp;
		}

		private static bool IsDoomLethal(Creature creature, int doomAmount, int poisonDamage)
		{
			return doomAmount > 0 && creature.HasPower<DoomPower>() && doomAmount >= creature.CurrentHp - poisonDamage;
		}
	}
}
