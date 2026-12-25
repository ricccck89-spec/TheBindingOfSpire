using MegaCrit.Sts2.Core.Entities.Cards;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Base class for all 11 Isaac Rune consumables.
/// </summary>
public abstract class IsaacRuneConsumable : IsaacConsumable
{
	public sealed override ConsumableCategory Category => ConsumableCategory.Rune;

	public abstract string IconFileName { get; }

	public virtual string? VoiceoverFileName => IconFileName;

	public sealed override string CustomIconPath => $"res://BindingOfTheSpire/consumables/runes/{IconFileName}.png";

	public sealed override string? VoiceoverPckPath =>
		string.IsNullOrEmpty(VoiceoverFileName) ? null : $"res://BindingOfTheSpire/audio/runes/{VoiceoverFileName}.wav";

	public override TargetType TargetType => TargetType.Self;
}
