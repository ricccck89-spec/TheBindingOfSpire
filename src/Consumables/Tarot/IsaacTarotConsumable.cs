using BindingOfTheSpire.Consumables.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace BindingOfTheSpire.Consumables.Tarot;

/// <summary>
/// Base class for all 44 Isaac Tarot cards (22 upright + 22 reversed).
/// Reuses the existing IsaacCardConsumable / PotionModel slot architecture.
/// </summary>
public abstract class IsaacTarotConsumable : IsaacCardConsumable
{
	public sealed override ConsumableCategory Category => ConsumableCategory.Tarot;

	public abstract int ArcanaNumber { get; }

	public abstract string TarotId { get; }

	public abstract string IconFileName { get; }

	public sealed override string CustomIconPath => $"res://BindingOfTheSpire/consumables/tarot/{IconFileName}.png";

	public override TargetType TargetType => TargetType.Self;
}
