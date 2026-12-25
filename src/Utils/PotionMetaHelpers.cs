using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Utils;

public class PotionMetaHelpers
{
	private static readonly MethodInfo PotionOnUseMethod = AccessTools.Method(
		typeof(PotionModel),
		"OnUse",
		[typeof(PlayerChoiceContext), typeof(Creature)]
	);

	public static async Task AutoUsePotion(PotionModel potion, PlayerChoiceContext choiceContext, Creature? target)
	{
		ICombatState? combatState = potion.Owner.Creature.CombatState;
		choiceContext.PushModel(potion);
		await CombatManager.Instance.WaitForUnpause();
		await Hook.BeforePotionUsed(potion.Owner.RunState, combatState, potion, target);

		if (TestMode.IsOff && combatState != null)
		{
			NCreature? ownerNode = NCombatRoom.Instance?.GetCreatureNode(potion.Owner.Creature);
			Vector2 targetPosition;

			if (potion.TargetType.IsSingleTarget())
			{
				targetPosition = NCombatRoom.Instance?.GetCreatureNode(target)?.GetBottomOfHitbox() ?? Vector2.Zero;
			}
			else
			{
				CombatSide targetSide = potion.TargetType == TargetType.AllEnemies ? CombatSide.Enemy : CombatSide.Player;
				List<Creature> hittableTargets = combatState
					.GetCreaturesOnSide(targetSide)
					.Where(creature => creature.IsHittable)
					.ToList();

				Vector2 positionSum = Vector2.Zero;
				foreach (Creature creature in hittableTargets)
				{
					positionSum += NCombatRoom.Instance?.GetCreatureNode(creature)?.VfxSpawnPosition ?? Vector2.Zero;
				}

				targetPosition = hittableTargets.Count > 0 ? positionSum / hittableTargets.Count : Vector2.Zero;
			}

			NItemThrowVfx? throwVfx = NItemThrowVfx.Create(ownerNode?.VfxSpawnPosition ?? Vector2.Zero, targetPosition, potion.Image);
			GodotTreeExtensions.AddChildSafely(NCombatRoom.Instance?.CombatVfxContainer, throwVfx);
			await Cmd.Wait(0.5f);
		}

		CombatId? effectCombatId = CombatManager.Instance.BeginCardOrPotionEffect(potion.Owner);
		try
		{
			BranchingPlayerChoiceContext branchingContext = new(potion, LocalContext.NetId!.Value, choiceContext);
			branchingContext.PushModel(potion);
			Task onUseTask = (Task)PotionOnUseMethod.Invoke(potion, [choiceContext, target])!;
			await branchingContext.AssignTaskAndWaitForPauseOrCompletion(onUseTask);
		}
		finally
		{
			await CombatManager.Instance.EndCardOrPotionEffect(effectCombatId, potion.Owner);
		}

		if (potion.Owner.Creature.IsDead)
		{
			return;
		}

		potion.InvokeExecutionFinished();
		if (combatState != null && CombatManager.Instance.IsCurrentLiveCombat(effectCombatId))
		{
			CombatManager.Instance.History.PotionUsed(combatState, potion, target);
		}

		await Hook.AfterPotionUsed(potion.Owner.RunState, combatState, potion, target);
		potion.Owner.RunState.CurrentMapPointHistoryEntry?.GetEntry(potion.Owner.NetId).PotionUsed.Add(potion.Id);
		await CombatManager.Instance.CheckForEmptyHand(effectCombatId, choiceContext, potion.Owner);
		choiceContext.PopModel(potion);
	}
}
