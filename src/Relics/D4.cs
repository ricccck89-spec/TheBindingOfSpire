using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class D4 : IChargeableRelic, IClickableRelic
{
	private const float CommonUpgradeChance = 0.50f;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("RerollCount", 4m),
		new IntVar("UpgradeChance", 50m),
		new IntVar("HealPerRelic", 3m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			if (!IsMutable || Owner == null)
			{
				return Array.Empty<IHoverTip>();
			}

			List<RelicModel> targets = GetRerollTargets();
			string targetNames = targets.Count > 0
				? string.Join("、", targets.Select(SafeRelicTitle))
				: new LocString("relics", "D4.previewEmpty").GetFormattedText();

			LocString titleLoc = new("relics", "D4.previewTitle");
			LocString descLoc = new("relics", "D4.previewDesc");
			descLoc.Add(new StringVar("Targets", targetNames));
			return [new HoverTip(titleLoc, descLoc, Icon)];
		}
	}

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public D4()
	{
		_currentCharge = 4;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		List<RelicModel> relicsToReroll = GetRerollTargets();
		if (relicsToReroll.Count == 0)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);
		RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_D4);

		int rerolledCount = 0;
		foreach (RelicModel oldRelic in relicsToReroll)
		{
			RelicRarity targetRarity = oldRelic.Rarity;
			if (targetRarity == RelicRarity.Common && Owner.PlayerRng.Transformations.NextFloat() < CommonUpgradeChance)
			{
				targetRarity = RelicRarity.Uncommon;
			}

			await RelicCmd.Remove(oldRelic);
			RelicModel replacement = RelicFactory.PullNextRelicFromFront(Owner, targetRarity);
			if (!replacement.IsMutable)
			{
				replacement = replacement.ToMutable();
			}
			await RelicCmd.Obtain(replacement, Owner);
			rerolledCount++;
		}

		if (rerolledCount > 0 && Owner.Creature.IsAlive)
		{
			await CreatureCmd.Heal(Owner.Creature, rerolledCount * DynamicVars["HealPerRelic"].BaseValue);
		}
	}

	private List<RelicModel> GetRerollTargets()
	{
		int maxTargets = DynamicVars["RerollCount"].IntValue;
		List<RelicModel> targets = new(maxTargets);
		if (Owner?.Relics == null)
		{
			return targets;
		}

		for (int i = Owner.Relics.Count - 1; i >= 0 && targets.Count < maxTargets; i--)
		{
			RelicModel relic = Owner.Relics[i];
			if (relic == this
				|| relic is D4
				|| relic.Rarity == RelicRarity.Starter
				|| relic.Rarity == RelicRarity.Ancient
				|| relic.Rarity == RelicRarity.None)
			{
				continue;
			}

			targets.Add(relic);
		}

		return targets;
	}

	private static string SafeRelicTitle(RelicModel relic)
	{
		try
		{
			return relic.Title.GetFormattedText();
		}
		catch
		{
			return relic.Id.Entry;
		}
	}
}
