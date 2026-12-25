using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Silent dialogue stub for Devil/Angel Room merchant base class compatibility.
/// </summary>
public sealed class SanctumCaptionBox : NMerchantDialogue
{
	public SanctumCaptionBox()
	{
		Name = "DevilDialogue";
		Visible = false;
		AccessTools.Field(typeof(NMerchantDialogue), "_dialogueSet")
			?.SetValue(this, MerchantDialogueSet.CreateFromLocStrings(Array.Empty<LocString>()));
	}
}
