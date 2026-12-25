using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Base class for all 17 Isaac Soul Stone consumables.
/// </summary>
public abstract class IsaacSoulStoneConsumable : IsaacConsumable
{
	public sealed override ConsumableCategory Category => ConsumableCategory.SoulStone;

	public abstract string IconFileName { get; }

	public virtual string VoiceoverFileName => IconFileName;

	public sealed override string CustomIconPath => $"res://BindingOfTheSpire/consumables/souls/{IconFileName}.png";

	public override string? EmbeddedUseSfx => AudioClipIds.SOUL_STONE_USE;

	public sealed override string? VoiceoverPckPath => $"res://BindingOfTheSpire/audio/souls/{VoiceoverFileName}.wav";

	public override TargetType TargetType => TargetType.Self;
}
