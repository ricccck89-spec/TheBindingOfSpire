using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Dagaz: Gain 8 Soul Hearts, and in combat remove ALL Debuffs from yourself.
/// </summary>
public sealed class IsaacRuneDagaz : IsaacRuneConsumable
{
	public override string IconFileName => "rune_dagaz";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_HOLY;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHeart", 8)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (CombatManager.Instance.IsInProgress)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightSkyBlue);
		}
		await SoulShieldCommand.GainSoulHeart(Owner, base.DynamicVars["SoulHeart"].IntValue);
		IsaacPlugin.BroadcastRunStateIfHost();

		if (CombatManager.Instance.IsInProgress && Owner.Creature.IsAlive)
		{
			List<PowerModel> debuffs = Owner.Creature.Powers
				.Where((PowerModel p) => p.Type == PowerType.Debuff)
				.ToList();
			foreach (PowerModel debuff in debuffs)
			{
				await PowerCmd.Remove(debuff);
			}
		}
		return true;
	}
}
