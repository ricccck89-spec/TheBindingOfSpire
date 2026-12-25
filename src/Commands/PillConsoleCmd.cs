using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Consumables.Pills;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Commands;

/// <summary>
/// Developer/QA console command for testing Isaac Mod pills.
/// Usage: pill verify | pill map | pill give &lt;color|gold&gt; [horse] | pill trigger &lt;0..49&gt; [horse]
/// </summary>
public class PillConsoleCmd : AbstractConsoleCmd
{
	public override string CmdName => "pill";

	public override string Args => "<verify|map|give|trigger> [arg1] [horse]";

	public override string Description => "Inspect or test Isaac Mod pill color mapping, effects, and registry.";

	public override bool IsNetworked => false;

	public override bool DebugOnly => false;

	public override CmdResult Process(Player? issuingPlayer, string[] args)
	{
		PillEffectRegistry.EnsureRegistered();
		if (args.Length == 0 || string.Equals(args[0], "verify", StringComparison.OrdinalIgnoreCase))
		{
			return VerifyRegistry();
		}

		string sub = args[0].ToLowerInvariant();
		switch (sub)
		{
		case "map":
		{
			PillSystemManager.EnsureRunMappingInitialized();
			List<string> lines = new List<string>();
			foreach (PillColorId color in PillSystemManager.StandardColors)
			{
				PillEffectDefinition? def = PillSystemManager.GetEffectForColor(color);
				bool id = PillSystemManager.IsColorIdentified(color);
				lines.Add($"{color}->{(def != null ? $"{(int)def.Id}:{def.EnglishName}" : "<null>")}[{(id ? "ID" : "?")}]");
			}
			return new CmdResult(success: true, string.Join(" | ", lines));
		}
		case "give":
		{
			if (issuingPlayer == null)
			{
				return new CmdResult(success: false, "A run is not in progress.");
			}
			if (args.Length < 2)
			{
				return new CmdResult(success: false, "Usage: pill give <color|gold> [horse]");
			}
			bool horse = args.Length >= 3 && args[2].Equals("horse", StringComparison.OrdinalIgnoreCase);
			if (!TryParseColor(args[1], out PillColorId color))
			{
				return new CmdResult(success: false, $"Unknown pill color '{args[1]}'.");
			}
			ConsumableDefinition? consDef = ConsumableRegistry.GetByCategory(ConsumableCategory.Pill)
				.FirstOrDefault(d =>
				{
					if (ModelDb.GetById<PotionModel>(ModelDb.GetId(d.ModelType)) is IsaacPillConsumable p)
					{
						return p.PillColor == color && p.IsHorsePill == horse;
					}
					return false;
				});
			if (consDef == null)
			{
				return new CmdResult(success: false, $"No pill model registered for {color} (horse={horse}).");
			}
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(consDef.ModelType)).ToMutable() is IsaacPillConsumable pill)
			{
				TaskHelper.RunSafely(ConsumableManager.TryGrantConsumableAsync(issuingPlayer, pill));
				return new CmdResult(success: true, $"Granted {pill.Id.Entry}.");
			}
			return new CmdResult(success: false, "Failed to instantiate pill.");
		}
		case "trigger":
		{
			if (issuingPlayer == null)
			{
				return new CmdResult(success: false, "A run is not in progress.");
			}
			if (args.Length < 2 || !int.TryParse(args[1], out int effectNum) || !Enum.IsDefined(typeof(PillEffectId), effectNum))
			{
				return new CmdResult(success: false, "Usage: pill trigger <0..49> [horse]");
			}
			bool horse = args.Length >= 3 && args[2].Equals("horse", StringComparison.OrdinalIgnoreCase);
			PillEffectDefinition? def = PillEffectRegistry.GetById((PillEffectId)effectNum);
			if (def == null)
			{
				return new CmdResult(success: false, $"PillEffectId {effectNum} not found.");
			}
			if (def.Status != PillImplementationStatus.Implemented)
			{
				return new CmdResult(success: false, $"PillEffect {effectNum} ({def.EnglishName}) is DEFERRED: {def.DeferredReason}");
			}
			PillExecutionContext ctx = new PillExecutionContext(
				new ThrowingPlayerChoiceContext(),
				issuingPlayer,
				issuingPlayer.Creature,
				horse,
				CombatManager.Instance.IsInProgress);
			if (!PillSystemManager.IsEffectAllowedInCurrentState(def, ctx))
			{
				return new CmdResult(success: false, $"PillEffect {effectNum} ({def.EnglishName}) cannot run in current state (scope={def.IdentifiedUsageScope}).");
			}
			TaskHelper.RunSafely(def.ExecuteAsync(ctx));
			PillSystemManager.RecordLastUsedPill(issuingPlayer, def.Id, horse);
			PillPresentationHelper.PlayPillUseFeedback(def, horse, issuingPlayer.Creature);
			return new CmdResult(success: true, $"Triggered {effectNum} ({def.EnglishName}, horse={horse}).");
		}
		default:
			return new CmdResult(success: false, $"Unknown subcommand '{args[0]}'. Usage: {Args}");
		}
	}

	private static CmdResult VerifyRegistry()
	{
		IReadOnlyList<PillEffectDefinition> all = PillEffectRegistry.All;
		HashSet<int> ids = new HashSet<int>();
		int deferred = 0;
		for (int i = 0; i < all.Count; i++)
		{
			ids.Add((int)all[i].Id);
			if (all[i].Status == PillImplementationStatus.Deferred)
			{
				if (string.IsNullOrWhiteSpace(all[i].DeferredReason))
				{
					return new CmdResult(success: false, $"Deferred pill {(int)all[i].Id} missing DeferredReason.");
				}
				deferred++;
			}
		}
		if (all.Count != 50 || ids.Count != 50)
		{
			return new CmdResult(success: false, $"Expected 50 unique PillEffects, found total={all.Count}, unique={ids.Count}.");
		}
		for (int id = 0; id < 50; id++)
		{
			if (!ids.Contains(id))
			{
				return new CmdResult(success: false, $"Missing PillEffectId {id}.");
			}
		}
		int pillModels = ConsumableRegistry.GetByCategory(ConsumableCategory.Pill).Count();
		return new CmdResult(success: true, $"Pill verify OK: 50 effects (active={50 - deferred}, deferred={deferred}), 28 capsule models={pillModels}.");
	}

	private static bool TryParseColor(string raw, out PillColorId color)
	{
		if (Enum.TryParse(raw, ignoreCase: true, out color) && Enum.IsDefined(typeof(PillColorId), color))
		{
			return true;
		}
		if (int.TryParse(raw, out int num) && Enum.IsDefined(typeof(PillColorId), num))
		{
			color = (PillColorId)num;
			return true;
		}
		return false;
	}
}
