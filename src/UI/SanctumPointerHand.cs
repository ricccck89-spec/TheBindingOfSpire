using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Inert merchant hand stub for Devil/Angel Room inventory compatibility.
/// </summary>
public sealed class SanctumPointerHand : NMerchantHand
{
	public SanctumPointerHand()
	{
		Name = "DevilHand";
		AccessTools.Field(typeof(NMerchantHand), "_startPos")?.SetValue(this, Vector2.Zero);
		AccessTools.Field(typeof(NMerchantHand), "_targetPos")?.SetValue(this, Vector2.Zero);
	}

	public override void _Ready()
	{
		// Avoid base NMerchantHand._Ready() casting Control parent (SanctumStockView) to Node2D
		SetProcess(false);
		SetPhysicsProcess(false);
	}

	public override void _Process(double delta)
	{
	}
}
