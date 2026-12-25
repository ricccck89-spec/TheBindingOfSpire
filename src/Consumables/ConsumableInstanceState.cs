namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Per-instance mutable runtime state for an <see cref="IsaacConsumable"/>.
/// Kept separate from canonical model definitions so instances never pollute static data.
/// </summary>
public sealed class ConsumableInstanceState
{
	public int RemainingUses { get; set; } = 1;

	public string? BoundEffectId { get; set; }

	public string? PillColorId { get; set; }

	public bool IsIdentified { get; set; } = true;

	public bool IsHorsePill { get; set; }

	public int GoldUsesCount { get; set; }

	public ConsumableInstanceState Clone()
	{
		return new ConsumableInstanceState
		{
			RemainingUses = RemainingUses,
			BoundEffectId = BoundEffectId,
			PillColorId = PillColorId,
			IsIdentified = IsIdentified,
			IsHorsePill = IsHorsePill,
			GoldUsesCount = GoldUsesCount
		};
	}
}
