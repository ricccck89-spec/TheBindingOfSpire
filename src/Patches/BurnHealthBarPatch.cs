using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Renders an orange-gold Burn damage preview segment on NHealthBar alongside vanilla Poison and Doom.
/// </summary>
internal static class BurnHealthBarPatch
{
	private sealed record HealthBarMembers(
		FieldInfo Creature,
		FieldInfo HpForeground,
		FieldInfo PoisonForeground,
		FieldInfo DoomForeground,
		FieldInfo HpLabel,
		Func<NHealthBar, float> MaxFgWidth,
		Func<NHealthBar, int, float> GetFgWidth)
	{
		internal static HealthBarMembers? TryResolve()
		{
			Type type = typeof(NHealthBar);
			FieldInfo? creature = AccessTools.Field(type, "_creature");
			FieldInfo? hpFg = AccessTools.Field(type, "_hpForeground");
			FieldInfo? poisonFg = AccessTools.Field(type, "_poisonForeground");
			FieldInfo? doomFg = AccessTools.Field(type, "_doomForeground");
			FieldInfo? hpLabel = AccessTools.Field(type, "_hpLabel");
			MethodInfo? maxFgWidth = AccessTools.PropertyGetter(type, "MaxFgWidth");
			MethodInfo? getFgWidth = AccessTools.Method(type, "GetFgWidth", new[] { typeof(int) });
			if (creature == null || hpFg == null || poisonFg == null || doomFg == null || hpLabel == null || maxFgWidth == null || getFgWidth == null)
			{
				return null;
			}
			return new HealthBarMembers(
				creature,
				hpFg,
				poisonFg,
				doomFg,
				hpLabel,
				maxFgWidth.CreateDelegate<Func<NHealthBar, float>>(),
				getFgWidth.CreateDelegate<Func<NHealthBar, int, float>>());
		}
	}

	private static readonly HealthBarMembers? Members = HealthBarMembers.TryResolve();
	private static readonly ConditionalWeakTable<NHealthBar, Control> BurnForegrounds = new();

	private static readonly Color BurnForegroundColor = new Color(1f, 0.58f, 0.08f, 1f);
	private static readonly Color BurnLethalFontColor = new Color("FFC233");
	private static readonly Color BurnLethalOutlineColor = new Color("3A1E00");
	private static readonly Color DoomLethalFontColor = new Color("FB8DFF");
	private static readonly Color DoomLethalOutlineColor = new Color("2D1263");

	[HarmonyPatch(typeof(NHealthBar), "RefreshForeground")]
	private static class RefreshForegroundPatch
	{
		[HarmonyPrepare]
		private static bool Prepare() => Members != null;

		[HarmonyPrefix]
		[HarmonyPriority(Priority.High)]
		private static bool Prefix(NHealthBar __instance)
		{
			if (Members == null)
			{
				return true;
			}
			try
			{
				return !TryRenderForeground(Members, __instance);
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] BurnHealthBar foreground render failed: {ex.Message}");
				return true;
			}
		}
	}

	[HarmonyPatch(typeof(NHealthBar), "RefreshText")]
	private static class RefreshTextPatch
	{
		[HarmonyPrepare]
		private static bool Prepare() => Members != null;

		[HarmonyPostfix]
		private static void Postfix(NHealthBar __instance)
		{
			if (Members == null)
			{
				return;
			}
			try
			{
				if (Members.Creature.GetValue(__instance) is not Creature creature || creature.CurrentHp <= 0)
				{
					return;
				}
				int burnDamage = PredictBurnDamage(creature, creature.CurrentHp);
				if (burnDamage <= 0)
				{
					return;
				}
				int poisonDamage = creature.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0;
				if (poisonDamage >= creature.CurrentHp)
				{
					return;
				}
				int totalDot = poisonDamage + burnDamage;
				Color fontColor;
				Color outlineColor;
				if (totalDot >= creature.CurrentHp)
				{
					fontColor = BurnLethalFontColor;
					outlineColor = BurnLethalOutlineColor;
				}
				else
				{
					int doomAmount = creature.GetPowerAmount<DoomPower>();
					bool doomLethalWithBurn = creature.HasPower<DoomPower>() && doomAmount > 0 && doomAmount >= creature.CurrentHp - totalDot;
					bool doomLethalWithoutBurn = doomAmount >= creature.CurrentHp - poisonDamage;
					if (!doomLethalWithBurn || doomLethalWithoutBurn)
					{
						return;
					}
					fontColor = DoomLethalFontColor;
					outlineColor = DoomLethalOutlineColor;
				}

				if (Members.HpLabel.GetValue(__instance) is MegaLabel hpLabel)
				{
					hpLabel.AddThemeColorOverride(ThemeConstants.Label.FontColor, fontColor);
					hpLabel.AddThemeColorOverride(ThemeConstants.Label.FontOutlineColor, outlineColor);
				}
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] BurnHealthBar text recolor failed: {ex.Message}");
			}
		}
	}

	private static bool TryRenderForeground(HealthBarMembers members, NHealthBar instance)
	{
		if (members.Creature.GetValue(instance) is not Creature creature)
		{
			return false;
		}
		if (members.PoisonForeground.GetValue(instance) is not Control poisonFg
			|| members.HpForeground.GetValue(instance) is not Control hpFg
			|| members.DoomForeground.GetValue(instance) is not Control doomFg)
		{
			return false;
		}

		BurnForegrounds.TryGetValue(instance, out Control? existingBurnFg);
		int currentHp = creature.CurrentHp;
		int burnDamage = currentHp > 0 ? PredictBurnDamage(creature, currentHp) : 0;
		if (burnDamage <= 0)
		{
			if (existingBurnFg != null && GodotObject.IsInstanceValid(existingBurnFg))
			{
				existingBurnFg.Visible = false;
			}
			return false;
		}

		Control burnFg = GetOrCreateBurnForeground(instance, poisonFg);
		float maxWidth = members.MaxFgWidth(instance);
		hpFg.Visible = true;
		hpFg.OffsetRight = members.GetFgWidth(instance, currentHp) - maxWidth;

		int poisonDamage = creature.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0;
		var segments = new List<(int Damage, Control Control)>(2);
		if (poisonDamage <= 0)
		{
			segments.Add((burnDamage, burnFg));
			poisonFg.Visible = false;
			poisonFg.OffsetLeft = 0f;
		}
		else if (PoisonResolvesBeforeBurn(creature))
		{
			segments.Add((poisonDamage, poisonFg));
			segments.Add((burnDamage, burnFg));
		}
		else
		{
			segments.Add((burnDamage, burnFg));
			segments.Add((poisonDamage, poisonFg));
		}

		int remainingHp = currentHp;
		foreach ((int dmg, Control seg) in segments)
		{
			if (remainingHp <= 0)
			{
				seg.Visible = false;
				continue;
			}
			int nextHp = Math.Max(0, remainingHp - dmg);
			seg.Visible = true;
			if (nextHp <= 0)
			{
				seg.OffsetLeft = 0f;
			}
			else
			{
				int patchLeft = seg is NinePatchRect ninePatch ? ninePatch.PatchMarginLeft : 0;
				seg.OffsetLeft = Math.Max(0f, members.GetFgWidth(instance, nextHp) - patchLeft);
			}
			seg.OffsetRight = members.GetFgWidth(instance, remainingHp) - maxWidth;
			remainingHp = nextHp;
		}

		int totalDotDamage = poisonDamage + burnDamage;
		hpFg.OffsetRight = members.GetFgWidth(instance, remainingHp) - maxWidth;
		hpFg.Visible = remainingHp > 0;
		RenderDoom(members, instance, creature, hpFg, doomFg, maxWidth, currentHp, totalDotDamage);
		return true;
	}

	private static void RenderDoom(
		HealthBarMembers members,
		NHealthBar instance,
		Creature creature,
		Control hpFg,
		Control doomFg,
		float maxWidth,
		int currentHp,
		int totalDotDamage)
	{
		int doomAmount = creature.GetPowerAmount<DoomPower>();
		if (!creature.HasPower<DoomPower>() || doomAmount <= 0)
		{
			doomFg.Visible = false;
			return;
		}
		doomFg.Visible = true;
		float rightEdge = members.GetFgWidth(instance, doomAmount) - maxWidth;
		bool doomLethal = doomAmount >= currentHp - totalDotDamage;
		bool dotLethal = totalDotDamage >= currentHp;
		if (doomLethal)
		{
			if (!dotLethal)
			{
				doomFg.OffsetRight = hpFg.OffsetRight;
				hpFg.Visible = false;
			}
			else
			{
				hpFg.Visible = false;
				doomFg.Visible = false;
			}
		}
		else
		{
			int patchRight = doomFg is NinePatchRect ninePatch ? ninePatch.PatchMarginRight : 0;
			doomFg.OffsetRight = Math.Min(0f, rightEdge + patchRight);
			hpFg.Visible = true;
		}
	}

	private static int PredictBurnDamage(Creature creature, int currentHp)
	{
		int stacks = creature.GetPowerAmount<BurnPower>();
		return stacks > 0 ? BurnPower.CalculateHpLoss(currentHp, stacks) : 0;
	}

	private static bool PoisonResolvesBeforeBurn(Creature creature)
	{
		if (creature.Side == CombatSide.Enemy)
		{
			return true;
		}
		return IndexOfPower<PoisonPower>(creature) <= IndexOfPower<BurnPower>(creature);
	}

	private static int IndexOfPower<TPower>(Creature creature) where TPower : PowerModel
	{
		IReadOnlyList<PowerModel> powers = creature.Powers;
		for (int i = 0; i < powers.Count; i++)
		{
			if (powers[i] is TPower)
			{
				return i;
			}
		}
		return int.MaxValue;
	}

	private static Control GetOrCreateBurnForeground(NHealthBar instance, Control poisonFg)
	{
		if (BurnForegrounds.TryGetValue(instance, out Control? cached) && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}
		Control copy = (Control)poisonFg.Duplicate((int)Node.DuplicateFlags.UseInstantiation | (int)Node.DuplicateFlags.Signals | (int)Node.DuplicateFlags.Groups | (int)Node.DuplicateFlags.Scripts);
		copy.Name = "IsaacBurnForeground";
		copy.SelfModulate = BurnForegroundColor;
		copy.Visible = false;
		poisonFg.GetParent().AddChild(copy);
		BurnForegrounds.AddOrUpdate(instance, copy);
		return copy;
	}
}
