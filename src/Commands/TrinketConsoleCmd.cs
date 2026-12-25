using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Rewards;
using BindingOfTheSpire.Trinkets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Commands;

/// <summary>
/// Developer/QA console command for testing trinket equip, replace, remove, and reward drops in-game.
/// Usage: trinket list | trinket give &lt;id&gt; | trinket remove | trinket drop [id]
/// </summary>
public class TrinketConsoleCmd : AbstractConsoleCmd
{
	public override string CmdName => "trinket";

	public override string Args => "<list|give|remove|drop> [trinket-id]";

	public override string Description => "Manage or drop Isaac Mod trinkets (list, give <id>, remove, drop [id]).";

	public override bool IsNetworked => false;

	public override bool DebugOnly => false;

	public override CmdResult Process(Player? issuingPlayer, string[] args)
	{
		TrinketRegistry.RegisterBuiltInTrinkets();

		if (args.Length == 0 || string.Equals(args[0], "list", StringComparison.OrdinalIgnoreCase))
		{
			IReadOnlyList<TrinketDefinition> all = TrinketRegistry.GetAll();
			string equipped = issuingPlayer != null
				? (TrinketManager.GetEquippedTrinket(issuingPlayer)?.Definition.Id ?? "<empty>")
				: "<no-run>";
			string ids = string.Join(", ", all.Select((TrinketDefinition d) => d.Id));
			return new CmdResult(success: true, $"Equipped: {equipped} | Registered ({all.Count}): {ids}");
		}

		if (issuingPlayer == null)
		{
			return new CmdResult(success: false, "A run is currently not in progress!");
		}

		string sub = args[0].ToLowerInvariant();
		switch (sub)
		{
		case "give":
		case "equip":
		{
			if (args.Length < 2)
			{
				return new CmdResult(success: false, "Usage: trinket give <id>");
			}
			string? resolved = ResolveId(args[1]);
			if (resolved == null)
			{
				return new CmdResult(success: false, $"Unknown trinket '{args[1]}'. Use 'trinket list' to inspect IDs.");
			}
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new EquipTrinketAction(issuingPlayer, resolved));
			return new CmdResult(success: true, $"Equipped trinket '{resolved}'.");
		}
		case "remove":
		case "clear":
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new EquipTrinketAction(issuingPlayer, string.Empty));
			return new CmdResult(success: true, "Cleared equipped trinket slot.");
		case "drop":
		{
			string? resolved = args.Length >= 2 ? ResolveId(args[1]) : TrinketDropService.PickTrinket(issuingPlayer, issuingPlayer.PlayerRng.Rewards)?.Id;
			if (resolved == null)
			{
				return new CmdResult(success: false, "Unable to resolve a trinket to drop.");
			}
			TaskHelper.RunSafely(RewardsCmd.OfferCustom(issuingPlayer, new List<Reward> { new TrinketReward(resolved, issuingPlayer) }));
			return new CmdResult(success: true, $"Offered TrinketReward '{resolved}'.");
		}
		default:
			return new CmdResult(success: false, $"Unknown subcommand '{args[0]}'. Usage: {Args}");
		}
	}

	private static string? ResolveId(string raw)
	{
		string norm = raw.Trim().ToLowerInvariant();
		if (TrinketRegistry.TryGet(norm, out _))
		{
			return norm;
		}
		return TrinketRegistry.GetAll()
			.FirstOrDefault((TrinketDefinition d) => d.Id.Contains(norm, StringComparison.OrdinalIgnoreCase))?.Id;
	}

	public override CompletionResult GetArgumentCompletions(Player? player, string[] args)
	{
		string[] subcommands = new[] { "list", "give", "remove", "drop" };
		if (args.Length == 0 || (args.Length == 1 && string.IsNullOrWhiteSpace(args[0])))
		{
			return CompleteArgument(subcommands, Array.Empty<string>(), string.Empty, CompletionType.Subcommand);
		}
		if (args.Length == 1)
		{
			return CompleteArgument(subcommands, Array.Empty<string>(), args[0], CompletionType.Subcommand);
		}
		if (args.Length == 2 && (args[0].Equals("give", StringComparison.OrdinalIgnoreCase) || args[0].Equals("drop", StringComparison.OrdinalIgnoreCase)))
		{
			TrinketRegistry.RegisterBuiltInTrinkets();
			IEnumerable<string> ids = TrinketRegistry.GetAll().Select((TrinketDefinition d) => d.Id);
			return CompleteArgument(ids, new[] { args[0] }, args[1], CompletionType.Argument, (c, p) => c.Contains(p, StringComparison.OrdinalIgnoreCase));
		}
		return base.GetArgumentCompletions(player, args);
	}
}
