using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BindingOfTheSpire.Entities;

public class SanctumOfferBoard(Player player) : MerchantInventory(player)
{
	private readonly List<PactRelicOffer> _relicEntries = [];

	public IReadOnlyList<PactRelicOffer> DevilRelicEntries => _relicEntries;

	public void AddDevilRelicEntry(PactRelicOffer entry)
	{
		_relicEntries.Add(entry);
	}
}
