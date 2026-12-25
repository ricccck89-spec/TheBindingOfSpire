using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Trinkets;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Rewards;

/// <summary>
/// Independent reward drop for Isaac Trinkets.
/// When the player already holds a trinket, selecting this reward swaps the equipped trinket
/// with the reward in place so the player can freely swap back and forth like in Isaac.
/// </summary>
public class TrinketReward : Reward
{
	private bool _justSwapped;

	public string TrinketId { get; private set; }

	public bool IsGolden { get; private set; }

	public Dictionary<string, int>? SavedCounters { get; private set; }

	protected override RewardType RewardType => RewardType.None;

	public override int RewardsSetIndex => 6;

	public override bool IsPopulated => !string.IsNullOrEmpty(TrinketId) && TrinketRegistry.TryGet(TrinketId, out _);

	public override LocString Description
	{
		get
		{
			LocString label = new LocString("relics", "ISAAC_TRINKET_REWARD.label");
			string name = TrinketRegistry.TryGet(TrinketId, out TrinketDefinition? def) && def != null
				? def.GetTitleLoc().GetFormattedText()
				: TrinketId;
			label.Add("Name", name);
			return label;
		}
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			if (!TrinketRegistry.TryGet(TrinketId, out TrinketDefinition? def) || def == null)
			{
				return Array.Empty<IHoverTip>();
			}

			LocString titleLoc = def.GetTitleLoc();
			LocString descLoc = def.GetDescriptionLoc();
			ITrinketEffect effect = def.EffectFactory();
			TrinketRuntimeState previewState = new TrinketRuntimeState(IsGolden, SavedCounters);
			effect.PopulateDescriptionVars(descLoc, base.Player, previewState);
			string descText = descLoc.GetFormattedText();

			TrinketSlotState? current = TrinketManager.GetEquippedTrinket(base.Player);
			if (current != null)
			{
				LocString replaceLoc = new LocString("relics", "ISAAC_TRINKET_REWARD.replace_notice");
				replaceLoc.Add("CurrentName", current.Definition.GetTitleLoc().GetFormattedText());
				descText += replaceLoc.GetFormattedText();
			}

			Texture2D? icon = EmbeddedAssetHelper.LoadTexture(def.IconFileName);
			return new IHoverTip[] { new HoverTip(titleLoc, descText, icon) };
		}
	}

	public TrinketReward(string trinketId, Player player, bool isGolden = false)
		: base(player)
	{
		TrinketId = trinketId;
		IsGolden = isGolden;
	}

	public bool ConsumeSwapFlag()
	{
		if (!_justSwapped)
		{
			return false;
		}
		_justSwapped = false;
		return true;
	}

	public override void Populate()
	{
	}

	public override Control? CreateIcon()
	{
		if (TestMode.IsOn)
		{
			return null;
		}
		Texture2D? tex = TrinketRegistry.TryGet(TrinketId, out TrinketDefinition? def) && def != null
			? EmbeddedAssetHelper.LoadTexture(def.IconFileName)
			: EmbeddedAssetHelper.LoadTexture("trinket_empty_slot.png");

		TextureRect rect = new TextureRect
		{
			Texture = tex,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		return rect;
	}

	protected override Task<bool> OnSelect()
	{
		Log.Info($"[IsaacPlugin.Trinkets] TrinketReward OnSelect '{TrinketId}' for player {base.Player.NetId}.");
		if (!TrinketManager.SwapTrinket(base.Player, TrinketId, IsGolden, SavedCounters, out SerializableTrinketSlot? displaced))
		{
			return Task.FromResult(false);
		}
		if (RunManager.Instance?.NetService?.Type == NetGameType.Host)
		{
			IsaacPlugin.BroadcastRunStateIfHost();
		}
		if (displaced != null)
		{
			TrinketId = displaced.TrinketId;
			IsGolden = displaced.IsGolden;
			SavedCounters = displaced.Counters;
			_justSwapped = true;
			Log.Info($"[IsaacPlugin.Trinkets] Placed displaced trinket '{TrinketId}' back into reward slot.");
			return Task.FromResult(false);
		}
		return Task.FromResult(true);
	}

	public override void MarkContentAsSeen()
	{
	}
}
