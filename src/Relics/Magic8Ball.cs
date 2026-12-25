using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Magic8Ball : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => "res://images/relics/magic_8_ball.png";

	protected override string PackedIconOutlinePath => "res://images/relics/magic_8_ball.png";

	protected override string BigIconPath => "res://images/relics/magic_8_ball.png";

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.TAROT_CARD_USE, 0.58f);
		List<ConsumableDefinition> tarots = ConsumableRegistry.All
			.Where((ConsumableDefinition d) => d.Category == ConsumableCategory.Tarot)
			.ToList();
		if (tarots.Count > 0)
		{
			ConsumableDefinition picked = tarots[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(tarots.Count)];
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
			{
				await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
			}
		}
	}

	public override decimal ModifyHandDraw(Player player, decimal cardsToDraw)
	{
		if (player == base.Owner && base.Owner.Creature?.CombatState?.RoundNumber == 1)
		{
			return cardsToDraw + 1m;
		}
		return cardsToDraw;
	}
}
