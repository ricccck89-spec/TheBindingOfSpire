using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Actions;

namespace BindingOfTheSpire.Relics;

public interface IClickableRelic
{
	GameActionType GameActionType { get; }

	TargetType TargetType { get; }

	MouseButton MouseButton => MouseButton.Right;

	bool Activated => true;

	Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton);

	Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton);

	async Task OnClickWrapper(InputEventMouseButton eventMouseButton, PlayerChoiceContext playerChoiceContext)
	{
		RelicModel relicModel = (RelicModel)this;
		playerChoiceContext.PushModel(relicModel);
		await CombatManager.Instance.WaitForUnpause();
		CombatId? effectCombatId = CombatManager.Instance.BeginCardOrPotionEffect(relicModel.Owner);

		switch (eventMouseButton.ButtonIndex)
		{
			case MouseButton.Left:
				await OnLeftClick(playerChoiceContext, eventMouseButton);
				break;
			case MouseButton.Right:
				await OnRightClick(playerChoiceContext, eventMouseButton);
				break;
			case MouseButton.None:
			case MouseButton.Middle:
			case MouseButton.WheelUp:
			case MouseButton.WheelDown:
			case MouseButton.WheelLeft:
			case MouseButton.WheelRight:
			case MouseButton.Xbutton1:
			case MouseButton.Xbutton2:
				break;
			default:
				throw new ArgumentOutOfRangeException();
		}

		relicModel.InvokeExecutionFinished();
		await CombatManager.Instance.EndCardOrPotionEffect(effectCombatId, relicModel.Owner);
		await CombatManager.Instance.CheckForEmptyHand(effectCombatId, playerChoiceContext, relicModel.Owner);
		playerChoiceContext.PopModel(relicModel);
	}

	void OnGuiInput(InputEvent inputEvent)
	{
		RelicModel relicModel = (RelicModel)this;
		if (!relicModel.IsMutable || relicModel.Owner == null || !LocalContext.IsMe(relicModel.Owner))
		{
			return;
		}

		if (inputEvent is not InputEventMouseButton mouseEvent || !mouseEvent.Pressed || !Activated || mouseEvent.ButtonIndex != MouseButton)
		{
			return;
		}

		ActionQueueSynchronizer? synchronizer = RunManager.Instance?.ActionQueueSynchronizer;
		if (synchronizer != null)
		{
			ActionSynchronizerCombatState combatState = synchronizer.CombatState;
			if (combatState != ActionSynchronizerCombatState.NotInCombat && combatState != ActionSynchronizerCombatState.PlayPhase)
			{
				return;
			}
		}

		bool requiresTargetSelection = TargetType is TargetType.AnyEnemy or TargetType.TargetedNoCreature;
		if (requiresTargetSelection || CanThrowAtAlly())
		{
			TaskHelper.RunSafely(SelectTarget(inputEvent));
			return;
		}

		ActionSynchronizerCombatState currentCombatState = RunManager.Instance.ActionQueueSynchronizer.CombatState;
		bool canEnqueue = GameActionType is GameActionType.Combat or GameActionType.CombatPlayPhaseOnly or GameActionType.Any
			? currentCombatState is ActionSynchronizerCombatState.PlayPhase
				or ActionSynchronizerCombatState.EndTurnPhaseOne
				or ActionSynchronizerCombatState.NotPlayPhase
				|| GameActionType == GameActionType.Any
			: currentCombatState == ActionSynchronizerCombatState.NotInCombat;

		if (canEnqueue)
		{
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new ActivateRelicCmdAction(relicModel, GameActionType, inputEvent, null));
		}
	}

	bool CanThrowAtAlly()
	{
		return TargetType == TargetType.AnyPlayer
			&& ((RelicModel)this).Owner.RunState.Players.Count > 1
			&& CombatManager.Instance.IsInProgress;
	}

	private async Task SelectTarget(InputEvent inputEvent)
	{
		RunManager.Instance.HoveredModelTracker.OnLocalRelicHovered((RelicModel)this);
		await TargetNode(inputEvent);
		RunManager.Instance.HoveredModelTracker.OnLocalRelicUnhovered();
	}

	private async Task TargetNode(InputEvent inputEvent)
	{
		RelicModel relicModel = (RelicModel)this;
		IReadOnlyList<NRelicInventoryHolder> relicNodes = NRun.Instance.GlobalUi.RelicInventory.RelicNodes;
		Vector2 startPosition = default;
		NRelicInventoryHolder? relicInventoryHolder = null;

		foreach (NRelicInventoryHolder relicNode in relicNodes)
		{
			if (relicModel.GetType().IsInstanceOfType(relicNode.Relic.Model))
			{
				startPosition = relicNode.Relic.GlobalPosition
					+ Vector2.Right * relicNode.Relic.Size.X * 0.5f
					+ Vector2.Down * relicNode.Relic.Size.Y * 0.5f;
				relicInventoryHolder = relicNode;
				break;
			}
		}

		NTargetManager targetManager = NTargetManager.Instance;
		targetManager.StartTargeting(TargetType, startPosition, TargetMode.ClickMouseToTarget, ShouldCancelTargeting, null);
		Node? selectedNode = await targetManager.SelectionFinished();

		NCombatRoom.Instance?.EnableControllerNavigation();
		NRun.Instance.GlobalUi.MultiplayerPlayerContainer.UnlockNavigation();

		if (selectedNode != null)
		{
			Creature? target = selectedNode switch
			{
				NCreature creatureNode => creatureNode.Entity,
				NMultiplayerPlayerState playerStateNode => playerStateNode.Player.Creature,
				NMerchantButton => null,
				_ => throw new ArgumentOutOfRangeException("targetNode", selectedNode, null)
			};

			Log.Info($"target == null ? {target == null}");
			if (target != null)
			{
				Log.Info($"target type: {target.GetType().FullName}");
			}

			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new ActivateRelicCmdAction(relicModel, GameActionType, inputEvent, target));
		}

		relicInventoryHolder?.TryGrabFocus();
	}

	private bool ShouldCancelTargeting()
	{
		if (!CombatManager.Instance.IsInProgress)
		{
			return false;
		}

		return NOverlayStack.Instance.ScreenCount > 0 || NCapstoneContainer.Instance.InUse;
	}
}
