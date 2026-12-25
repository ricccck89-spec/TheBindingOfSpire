using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Base class for Playing Cards (10) and Special Cards (12).
/// Leaves existing Tarot cards completely untouched.
/// </summary>
public abstract class IsaacStandardCardConsumable : IsaacCardConsumable
{
	public abstract string IconFileName { get; }

	public virtual string VoiceoverFileName => IconFileName;

	public sealed override string CustomIconPath => $"res://BindingOfTheSpire/consumables/cards/{IconFileName}.png";

	public override string? EmbeddedUseSfx => AudioClipIds.TAROT_CARD_USE;

	public sealed override string? VoiceoverPckPath => $"res://BindingOfTheSpire/audio/cards/{VoiceoverFileName}.wav";

	public override TargetType TargetType => TargetType.Self;
}
