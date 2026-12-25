namespace BindingOfTheSpire.Consumables.Pills;

/// <summary>
/// Configurable balance parameters for Gold Pills and Golden Horse Pills.
/// </summary>
public static class GoldPillConfig
{
	/// <summary>
	/// Probability [0, 1] that a Gold Pill vanishes after a single use (once MinUsesBeforeVanish is met).
	/// </summary>
	public static float VanishChancePerUse { get; set; } = 0.35f;

	/// <summary>
	/// Probability [0, 1] that a Golden Horse Pill vanishes after a single use.
	/// </summary>
	public static float HorseVanishChancePerUse { get; set; } = 0.35f;

	/// <summary>
	/// Minimum guaranteed uses before the Gold Pill can roll to vanish (1 means even the 1st use can vanish).
	/// </summary>
	public static int MinUsesBeforeVanish { get; set; } = 1;

	/// <summary>
	/// Hard upper bound on consecutive uses of a single Gold Pill instance.
	/// </summary>
	public static int MaxConsecutiveUses { get; set; } = 8;
}
