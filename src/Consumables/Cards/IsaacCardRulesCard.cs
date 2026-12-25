using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Rules Card: Display a cryptic Isaac hint and gain 1 Energy.
/// </summary>
public sealed class IsaacCardRulesCard : IsaacStandardCardConsumable
{
	private static readonly string[] HintKeys = new[]
	{
		"ISAAC_RULES_HINT_0",
		"ISAAC_RULES_HINT_1",
		"ISAAC_RULES_HINT_2",
		"ISAAC_RULES_HINT_3",
		"ISAAC_RULES_HINT_4",
		"ISAAC_RULES_HINT_5"
	};

	public override string IconFileName => "rules_card";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(1)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightGray);
		string key = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(HintKeys);
		string hint = LocString.GetIfExists("potions", key)?.GetFormattedText()
			?? "CHUB DISLIKES SMOKE.";
		Log.Info($"[IsaacPlugin] Rules Card hint: {hint}");
		ShowFloatingHint(hint);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		return true;
	}

	private static void ShowFloatingHint(string text)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		try
		{
			Node? host = NCombatRoom.Instance?.CombatVfxContainer ?? (Node?)NGame.Instance;
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}
			Vector2 vp = NGame.Instance?.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
			Label label = new Label
			{
				Text = text,
				MouseFilter = Control.MouseFilterEnum.Ignore,
				HorizontalAlignment = HorizontalAlignment.Center,
				Position = new Vector2(vp.X * 0.5f - 320f, vp.Y * 0.25f),
				CustomMinimumSize = new Vector2(640f, 48f),
				ZIndex = 220
			};
			label.AddThemeFontSizeOverride("font_size", 24);
			label.AddThemeColorOverride("font_color", Colors.Khaki);
			label.AddThemeColorOverride("font_outline_color", Colors.Black);
			label.AddThemeConstantOverride("outline_size", 4);
			host.AddChild(label);

			Tween tween = label.CreateTween();
			tween.TweenProperty(label, "position:y", label.Position.Y - 36f, 2.2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			tween.Parallel().TweenProperty(label, "modulate:a", 0f, 1.0).SetDelay(1.2);
			tween.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(label))
				{
					label.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Rules Card toast failed: {ex.Message}");
		}
	}
}
