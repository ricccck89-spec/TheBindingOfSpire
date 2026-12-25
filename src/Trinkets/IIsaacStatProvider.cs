using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BindingOfTheSpire.Trinkets;

public interface IIsaacStatProvider
{
	int GetLuck(Player player);
}

/// <summary>
/// Unified stat aggregation entry point reserved for Luck / Damage / Tears modifiers across IsaacPlugin systems.
/// </summary>
public static class IsaacStatService
{
	private static readonly List<IIsaacStatProvider> _providers = new List<IIsaacStatProvider>();

	public static void RegisterProvider(IIsaacStatProvider provider)
	{
		if (!_providers.Contains(provider))
		{
			_providers.Add(provider);
		}
	}

	public static int GetLuck(Player? player)
	{
		if (player == null)
		{
			return 0;
		}
		int total = TrinketManager.GetTotalLuckBonus(player);
		foreach (IIsaacStatProvider provider in _providers)
		{
			total += provider.GetLuck(player);
		}
		return total;
	}
}
