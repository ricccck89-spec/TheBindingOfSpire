using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Utils;

public static class AttackBuilderHelpers
{
	private static readonly MethodInfo AttackerSetter = AccessTools.PropertySetter(typeof(AttackCommand), "Attacker");
	private static readonly MethodInfo ModelSourceSetter = AccessTools.PropertySetter(typeof(AttackCommand), "ModelSource");
	private static readonly FieldInfo AttackerAnimNameField = AccessTools.Field(typeof(AttackCommand), "_attackerAnimName");
	private static readonly FieldInfo AttackerAnimDelayField = AccessTools.Field(typeof(AttackCommand), "_attackerAnimDelay");
	private static readonly FieldInfo SourceTypeField = AccessTools.Field(typeof(AttackCommand), "_sourceType");
	private static readonly object DefaultSourceType = Enum.GetValues(
		typeof(AttackCommand).GetNestedType("SourceType", BindingFlags.NonPublic)!
	).GetValue(0)!;

	public static AttackCommand FromRelic(this AttackCommand attackCommand, RelicModel relicModel)
	{
		if (attackCommand.Attacker != null)
		{
			throw new InvalidOperationException("Attacker has already been set.");
		}

		if (attackCommand.ModelSource != null)
		{
			throw new InvalidOperationException("ModelSource has already been set.");
		}

		Player owner = relicModel.Owner;
		AttackerSetter.Invoke(attackCommand, [owner.Creature]);
		AttackerAnimNameField.SetValue(attackCommand, "Attack");
		AttackerAnimDelayField.SetValue(attackCommand, owner.Character.AttackAnimDelay);
		ModelSourceSetter.Invoke(attackCommand, [relicModel]);
		SourceTypeField.SetValue(attackCommand, DefaultSourceType);

		return attackCommand;
	}
}
