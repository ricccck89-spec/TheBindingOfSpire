using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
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
		OwnerId = relicModel.Owner.NetId;
		_actionType = actionType;
		_inputEvent = inputEvent;
		_target = target;
	}

	protected override async Task ExecuteAction()
	{
		if (_inputEvent is not InputEventMouseButton mouseButtonEvent)
		{
			throw new InvalidOperationException("ActivateRelicCmdAction must have a input event!");
		}

		if (_relic is not IClickableRelic clickableRelic)
		{
			throw new InvalidOperationException("ActivateRelicCmdAction must have a clickable relic!");
		}

		PlayerChoiceContext = new GameActionPlayerChoiceContext(this);

		IChargeableRelic? chargeableRelic = _relic as IChargeableRelic;
		bool hasCarBattery = _relic.Owner?.Relics?.Any(relic => relic is CarBattery) ?? false;
		int chargeBeforeClick = chargeableRelic?.CurrentCharge ?? 0;

		await clickableRelic.OnClickWrapper(mouseButtonEvent, PlayerChoiceContext);

		if (mouseButtonEvent.Pressed && mouseButtonEvent.ButtonIndex == clickableRelic.MouseButton)
		{
			ConsumableManager.RecordLastUsedActiveRelic(_relic?.Owner, _relic);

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
			relicModel = _relic!,
			_target = _target!
		};
	}
}
