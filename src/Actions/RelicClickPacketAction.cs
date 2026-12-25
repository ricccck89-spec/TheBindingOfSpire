using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Actions;

public struct RelicClickPacketAction : INetAction, IPacketSerializable
{
	public RelicModel relicModel;
	public GameActionType actionType;
	public InputEvent inputEvent;
	public Creature? _target;

	private int _targetIndex;

	public void Serialize(PacketWriter writer)
	{
		InputEventMouseButton mouseEvent = (InputEventMouseButton)inputEvent;
		writer.WriteInt(relicModel.Owner.Relics.IndexOf(relicModel));
		writer.WriteULong(relicModel.Owner.NetId);
		writer.WriteEnum(actionType);
		writer.WriteLongEnum(mouseEvent.ButtonIndex);
		writer.WriteBool(mouseEvent.Pressed);

		ICombatState? combatState = relicModel.Owner.Creature.CombatState;
		int enemyIndex = (_target != null && combatState != null) ? combatState.Enemies.IndexOf(_target) : -1;
		writer.WriteInt(enemyIndex);
	}

	public void Deserialize(PacketReader reader)
	{
		int relicIndex = reader.ReadInt();
		ulong ownerNetId = reader.ReadULong();
		Player owner = RunManager.Instance.DebugOnlyGetState()!.GetPlayer(ownerNetId)!;

		relicModel = owner.Relics[relicIndex];
		actionType = reader.ReadEnum<GameActionType>();

		MouseButton buttonIndex = reader.ReadLongEnum<MouseButton>();
		bool isPressed = reader.ReadBool();
		inputEvent = new InputEventMouseButton
		{
			ButtonIndex = buttonIndex,
			Pressed = isPressed
		};

		_targetIndex = reader.ReadInt();
	}

	public GameAction ToGameAction(Player player)
	{
		ICombatState? combatState = relicModel.Owner.Creature.CombatState;
		_target = (combatState != null && _targetIndex >= 0 && _targetIndex < combatState.Enemies.Count)
			? combatState.Enemies[_targetIndex]
			: null;

		return new ActivateRelicCmdAction(relicModel, actionType, inputEvent, _target);
	}
}
