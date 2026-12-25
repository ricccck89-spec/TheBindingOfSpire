using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of the Keeper: Gain 60 Gold (+20 Block in combat) and grant a 25% Shop discount for your next Shop visit.
/// </summary>
public sealed class IsaacSoulOfTheKeeper : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_keeper";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_CASH_REGISTER;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new GoldVar(60),
		new BlockVar(20m, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		if (CombatManager.Instance.IsInProgress)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
			await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		}
		ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(Owner.NetId);
		data.KeeperDiscountShopsRemaining++;
		ConsumableManager.RefreshCurrentMerchantPrices();
		IsaacPlugin.BroadcastRunStateIfHost();
		return true;
	}
}
