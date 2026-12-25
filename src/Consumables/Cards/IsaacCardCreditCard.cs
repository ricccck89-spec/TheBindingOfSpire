using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Credit Card: Makes everything in the current Shop completely free until you leave the Shop.
/// </summary>
public sealed class IsaacCardCreditCard : IsaacStandardCardConsumable
{
	public override string IconFileName => "credit_card";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_CASH_REGISTER;

	protected override bool CanUseAdditionalCheck()
	{
		if (Owner.RunState?.CurrentRoom is not MerchantRoom)
		{
			return false;
		}
		ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(Owner.NetId, createIfMissing: false);
		return data == null || !data.CreditCardFreeShopActive;
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(Owner.NetId);
		data.CreditCardFreeShopActive = true;
		ConsumableManager.RefreshCurrentMerchantPrices();
		IsaacPlugin.BroadcastRunStateIfHost();
		return Task.FromResult(true);
	}
}
