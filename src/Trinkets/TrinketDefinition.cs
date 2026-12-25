using System;
using System.Collections.Generic;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Localization;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Pure immutable static metadata for a trinket. Contains no per-player or per-run mutable state.
/// </summary>
public sealed class TrinketDefinition
{
	public string Id { get; }

	public string TitleLocKey { get; }

	public string DescriptionLocKey { get; }

	public string IconFileName { get; }

	public TrinketRarity Rarity { get; }

	public IReadOnlyCollection<string> Tags { get; }

	public bool IsEnabled { get; }

	public bool SupportsGolden { get; }

	public Func<ITrinketEffect> EffectFactory { get; }

	public TrinketDefinition(
		string id,
		string titleLocKey,
		string descriptionLocKey,
		string iconFileName,
		TrinketRarity rarity,
		IReadOnlyCollection<string>? tags,
		Func<ITrinketEffect> effectFactory,
		bool isEnabled = true,
		bool supportsGolden = true)
	{
		Id = id;
		TitleLocKey = titleLocKey;
		DescriptionLocKey = descriptionLocKey;
		IconFileName = iconFileName;
		Rarity = rarity;
		Tags = tags ?? Array.Empty<string>();
		EffectFactory = effectFactory;
		IsEnabled = isEnabled;
		SupportsGolden = supportsGolden;
	}

	public LocString GetTitleLoc()
	{
		return new LocString("relics", TitleLocKey);
	}

	public LocString GetDescriptionLoc()
	{
		return new LocString("relics", DescriptionLocKey);
	}

	public Texture2D? LoadIcon()
	{
		return EmbeddedAssetHelper.LoadTexture(IconFileName);
	}
}
