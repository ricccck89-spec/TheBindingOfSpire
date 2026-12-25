using Godot;
using HarmonyLib;
using MegaCrit.sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches;

public class TopBarVitalityHook
{
	private const string SoulLabelNodeName = "SoulLabel";

	[HarmonyPatch(typeof(NTopBarHp), "_Ready")]
	public static class PatchReady
	{
		public static void Prefix(NTopBarHp __instance)
		{
			TextureRect soulHeartIcon = new()
			{
				CustomMinimumSize = new Vector2(53f, 80f),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				LayoutMode = 2,
				Texture = ResourceLoader.Load<Texture2D>("res://BindingOfTheSpire/ui/soul_heart.png", null, ResourceLoader.CacheMode.Reuse),
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			__instance.AddChild(soulHeartIcon, forceReadableName: false, Node.InternalMode.Disabled);

			MegaLabel soulHeartLabel = new()
			{
				UniqueNameInOwner = true,
				CustomMinimumSize = new Vector2(120f, 80f),
				LayoutMode = 2,
				VerticalAlignment = VerticalAlignment.Center,
				AutoSizeEnabled = false,
				Name = SoulLabelNodeName
			};
			soulHeartLabel.AddThemeColorOverride("font_color", new Color(0.4f, 0.4f, 0.7f));
			soulHeartLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.12549f));
			soulHeartLabel.AddThemeColorOverride("font_outline_color", new Color(0.0980392f, 0.160784f, 0.188235f));
			soulHeartLabel.AddThemeConstantOverride("shadow_offset_x", 5);
			soulHeartLabel.AddThemeConstantOverride("shadow_offset_y", 4);
			soulHeartLabel.AddThemeConstantOverride("outline_size", 12);
			soulHeartLabel.AddThemeConstantOverride("shadow_outline_size", 0);

			Font labelFont = ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres", "Font", ResourceLoader.CacheMode.Reuse);
			soulHeartLabel.AddThemeFontOverride("font", labelFont);
			soulHeartLabel.AddThemeFontSizeOverride("font_size", 32);

			__instance.AddChild(soulHeartLabel, forceReadableName: false, Node.InternalMode.Disabled);
		}
	}

	[HarmonyPatch(typeof(NTopBarHp), "UpdateHealth")]
	public static class PatchUpdateHealth
	{
		public static void Postfix(NTopBarHp __instance)
		{
			ulong localNetId = LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState().Players).NetId;
			IsaacPlugin.modSave.SoulHeart.TryGetValue(localNetId, out int soulHearts);
			MegaLabel soulHeartLabel = __instance.GetNode<MegaLabel>(SoulLabelNodeName);
			soulHeartLabel.SetTextAutoSize($"{soulHearts}");
		}
	}
}
