using System;
using MegaCrit.Sts2.Core.Entities.Potions;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Static metadata describing a registered Isaac consumable model.
/// Runtime mutable state lives in <see cref="ConsumableInstanceState"/>, never here.
/// </summary>
public sealed class ConsumableDefinition
{
	public Type ModelType { get; }

	public string IdEntry { get; }

	public ConsumableCategory Category { get; }

	public ConsumableUsageScope UsageScope { get; }

	public PotionRarity Rarity { get; }

	public int DropWeight { get; }

	public bool ConsumeOnUse { get; }

	public string IconPath { get; }

	public bool IsReversed { get; }

	public ConsumableDefinition(
		Type modelType,
		string idEntry,
		ConsumableCategory category,
		ConsumableUsageScope usageScope,
		PotionRarity rarity,
		int dropWeight,
		bool consumeOnUse,
		string iconPath,
		bool isReversed = false)
	{
		ModelType = modelType;
		IdEntry = idEntry;
		Category = category;
		UsageScope = usageScope;
		Rarity = rarity;
		DropWeight = dropWeight;
		ConsumeOnUse = consumeOnUse;
		IconPath = iconPath;
		IsReversed = isReversed;
	}
}
