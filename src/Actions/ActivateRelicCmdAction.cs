using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Actions;

public class ActivateRelicCmdAction : GameAction
{
	private RelicModel? _relic;
	private readonly int _relicIndex;
	private readonly ModelId _relicId;
	private readonly GameActionType _actionType;
	private readonly InputEvent _inputEvent;
	private readonly Creature? _target;

	public override ulong OwnerId { get; }

	public override GameActionType ActionType => _actionType;

	public PlayerChoiceContext? PlayerChoiceContext { get; private set; }

	public Creature? TargetCreature => _target;

	public ActivateRelicCmdAction(RelicModel relicModel, GameActionType actionType, InputEvent inputEvent, Creature? target)
	{
		if (actionType == GameActionType.Any)
		{
			bool isInCombat = (CombatManager.Instance?.IsInProgress ?? false)
				|| RunManager.Instance?.ActionQueueSynchronizer?.CombatState != ActionSynchronizerCombatState.NotInCombat;
			actionType = isInCombat ? GameActionType.CombatPlayPhaseOnly : GameActionType.NonCombat;
		}

		_relic = relicModel;
		_relicId = relicModel.Id;
		_relicIndex = relicModel.Owner?.Relics != null ? relicModel.Owner.Relics.IndexOf(relicModel) : -1;
		OwnerId = relicModel.Owner.NetId;
		_actionType = actionType;
		_inputEvent = inputEvent;
		_target = target;
	}

	/// <summary>
	/// Re-resolves the live RelicModel instance from the player's current Relics list at execution time.
	/// In multiplayer, CombatStateSynchronizer can replace Player.Relics with freshly deserialized instances
	/// while an ActivateRelicCmdAction is waiting in the queue; mutating the stale pre-sync instance causes StateDivergence.
	/// </summary>
	private RelicModel? ResolveLiveRelic()
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		Player? owner = runState?.GetPlayer(OwnerId);
		if (owner?.Relics != null)
		{
			if (_relic != null && owner.Relics.Contains(_relic))
			{
				return _relic;
			}
			if (_relicIndex >= 0 && _relicIndex < owner.Relics.Count && owner.Relics[_relicIndex].Id == _relicId)
			{
				return owner.Relics[_relicIndex];
			}
			RelicModel? byId = owner.Relics.FirstOrDefault(r => r.Id == _relicId);
			if (byId != null)
			{
				return byId;
			}
		}
		return _relic;
	}

	protected override async Task ExecuteAction()
	{
		if (_inputEvent is not InputEventMouseButton mouseButtonEvent)
		{
			throw new InvalidOperationException("ActivateRelicCmdAction must have a input event!");
		}

		RelicModel? liveRelic = ResolveLiveRelic();
		_relic = liveRelic;

		if (liveRelic is not IClickableRelic clickableRelic)
		{
			throw new InvalidOperationException("ActivateRelicCmdAction must have a clickable relic!");
		}

		PlayerChoiceContext = new GameActionPlayerChoiceContext(this);

		IChargeableRelic? chargeableRelic = liveRelic as IChargeableRelic;
		bool hasCarBattery = liveRelic.Owner?.Relics?.Any(relic => relic is CarBattery) ?? false;
		int chargeBeforeClick = chargeableRelic?.CurrentCharge ?? 0;

		await clickableRelic.OnClickWrapper(mouseButtonEvent, PlayerChoiceContext);

		if (mouseButtonEvent.Pressed && mouseButtonEvent.ButtonIndex == clickableRelic.MouseButton)
		{
			ConsumableManager.RecordLastUsedActiveRelic(liveRelic.Owner, liveRelic);

			// Car Battery (ID 356): trigger chargeable active relic effect a second time for free.
			if (chargeableRelic != null && hasCarBattery && chargeableRelic.CurrentCharge < chargeBeforeClick && chargeableRelic.Owner != null)
			{
				int remainingCharge = chargeableRelic.CurrentCharge;
				int maxCharge = (int)chargeableRelic.DynamicVars["Charge"].PreviewValue;
				chargeableRelic.CurrentCharge = maxCharge;
				await clickableRelic.OnClickWrapper(mouseButtonEvent, PlayerChoiceContext);
				chargeableRelic.CurrentCharge = remainingCharge;
			}
		}

		_relic = null;
	}

	public override INetAction ToNetAction()
	{
		return new RelicClickPacketAction
		{
			inputEvent = _inputEvent,
			actionType = ActionType,
			relicModel = ResolveLiveRelic()!,
			_target = _target!
		};
	}
}
