using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Berkano: Summon 3 Blue Flies to fight alongside you.
/// </summary>
public sealed class IsaacRuneBerkano : IsaacRuneConsumable
{
	public override string IconFileName => "rune_berkano";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_SUMMONSOUND;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Flies", 3)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DeepSkyBlue);
		int count = base.DynamicVars["Flies"].IntValue;
		for (int i = 0; i < count; i++)
		{
			Creature fly = await PlayerCmd.AddPet<Fly>(Owner);
			await fly.Monster.AfterAddedToRoom();
		}
		return true;
	}
}
