using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class D20 : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new RelicChargeVar(6m) };

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public D20()
	{
		_currentCharge = 6;
	}

	public async Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}
		ConsumeCharge();
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);

		int gold = base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(20, 61);
		await PlayerCmd.GainGold(gold, base.Owner);

		List<ConsumableDefinition> pool = ConsumableRegistry.All
			.Where((ConsumableDefinition d) => d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Pill)
			.ToList();
		if (pool.Count > 0)
		{
			ConsumableDefinition picked = pool[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(pool.Count)];
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
			{
				await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
			}
		}
	}
}
