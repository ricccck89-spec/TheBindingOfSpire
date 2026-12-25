using MegaCrit.Sts2.Core.Entities.Cards;

namespace BindingOfTheSpire.Consumables.Special;

/// <summary>
/// Base class for Special Isaac consumables (Dice Shard, Emergency Contact, Cracked Key).
/// </summary>
public abstract class IsaacSpecialConsumable : IsaacConsumable
{
	public sealed override ConsumableCategory Category => ConsumableCategory.Special;

	public abstract string IconFileName { get; }

	public virtual string VoiceoverFileName => IconFileName;

	public sealed override string CustomIconPath => $"res://BindingOfTheSpire/consumables/special/{IconFileName}.png";

	public sealed override string? VoiceoverPckPath => $"res://BindingOfTheSpire/audio/special/{VoiceoverFileName}.wav";

	public override TargetType TargetType => TargetType.Self;
}
