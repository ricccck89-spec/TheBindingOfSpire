namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Base class for deterministic Isaac Card consumables (Tarot cards, Reverse cards, Playing cards, etc.).
/// </summary>
public abstract class IsaacCardConsumable : IsaacConsumable
{
	public override ConsumableCategory Category => ConsumableCategory.Card;
}
