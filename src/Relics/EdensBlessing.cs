using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Consumables;

namespace BindingOfTheSpire.Relics;

public class EdensBlessing : RelicModel
{
	private const decimal MultiplayerBonusGold = 50m;
	private const decimal BlessingBlockAmount = 8m;

	private bool _grantFirstTurnEnergy;

	public override RelicRarity Rarity => RelicRarity.Common;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>(),
		HoverTipFactory.Static(StaticHoverTip.Block),
		HoverTipFactory.ForEnergy(this)
	];

	private bool IsMultiplayerRun()
	{
		NetGameType? netType = RunManager.Instance?.NetService?.Type;
		if (netType == NetGameType.Host || netType == NetGameType.Client)
		{
			return true;
		}

		return Owner?.RunState?.Players.Count > 1;
	}

	public override async Task AfterObtained()
	{
		if (IsMultiplayerRun())
		{
			Flash();
			await PlayerCmd.GainGold(MultiplayerBonusGold, Owner);

			ConsumableDefinition? def = ConsumableRegistry.RollWeighted(Owner.RunState.Rng.Niche);
			if (def != null
				&& ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType)).ToMutable() is IsaacConsumable consumable)
			{
				await ConsumableManager.TryGrantConsumableAsync(Owner, consumable);
			}
			return;
		}

		IsaacPlugin.modMetaData.EdenBlessingAvailable = true;
		IsaacPlugin.modMetaData.EdenBlessingThisRun = false;
		IsaacPlugin.PersistMetaState();
	}

	public override async Task BeforeCombatStart()
	{
		_grantFirstTurnEnergy = false;
		Flash();

		int roll = Owner.RunState.Rng.Niche.NextInt(0, 4);
		switch (roll)
		{
			case 0:
				await PowerCmd.Apply<StrengthPower>(
					new ThrowingPlayerChoiceContext(),
					Owner.Creature,
					1m,
					Owner.Creature,
					null);
				break;
			case 1:
				await PowerCmd.Apply<DexterityPower>(
					new ThrowingPlayerChoiceContext(),
					Owner.Creature,
					1m,
					Owner.Creature,
					null);
				break;
			case 2:
				await CreatureCmd.GainBlock(Owner.Creature, BlessingBlockAmount, ValueProp.Unpowered, null);
				break;
			default:
				_grantFirstTurnEnergy = true;
				break;
		}
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		return (player == Owner && Owner.Creature?.CombatState?.RoundNumber == 1)
			? count + 1m
			: count;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || !_grantFirstTurnEnergy)
		{
			return;
		}

		if (Owner.Creature?.CombatState?.RoundNumber == 1)
		{
			_grantFirstTurnEnergy = false;
			Flash();
			await PlayerCmd.GainEnergy(1m, Owner);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_grantFirstTurnEnergy = false;
		return Task.CompletedTask;
	}
}
