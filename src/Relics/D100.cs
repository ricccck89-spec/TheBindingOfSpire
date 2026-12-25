using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class D100 : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;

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

	public D100()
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
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.78f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_D100);

		List<RelicModel> toReroll = base.Owner.Relics.Where((RelicModel r) => !(r is D100)).ToList();
		foreach (RelicModel r in toReroll)
		{
			RelicRarity rarity = r.Rarity;
			await RelicCmd.Remove(r);
			RelicModel next = RelicFactory.PullNextRelicFromFront(base.Owner, rarity);
			if (!next.IsMutable)
			{
				next = next.ToMutable();
			}
			await RelicCmd.Obtain(next, base.Owner);
		}
		// Recharge any newly rolled chargeable relics slightly as a D100 bonus
		foreach (RelicModel r in base.Owner.Relics)
		{
			if (r is IChargeableRelic cr && r != this)
			{
				cr.CurrentCharge += 1;
			}
		}
	}
}
