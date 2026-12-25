using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Commands;

/// <summary>
/// Developer/QA console command for verifying and spawning all registered Isaac consumables.
/// Usage: consumable verify | consumable list [category] | consumable give &lt;id_entry&gt;
/// </summary>
public class ConsumableConsoleCmd : AbstractConsoleCmd
{
	public override string CmdName => "consumable";

	public override string Args => "<verify|list|give> [arg]";

	public override string Description => "Inspect, verify, or grant any registered IsaacPlugin consumable.";

	public override bool IsNetworked => false;

	public override bool DebugOnly => false;

	public override CmdResult Process(Player? issuingPlayer, string[] args)
	{
		ConsumableRegistry.Initialize();
		if (args.Length == 0 || string.Equals(args[0], "verify", StringComparison.OrdinalIgnoreCase))
		{
			Dictionary<ConsumableCategory, int> counts = Enum.GetValues<ConsumableCategory>()
				.ToDictionary((ConsumableCategory c) => c, (ConsumableCategory c) => ConsumableRegistry.GetByCategory(c).Count());
			string summary = string.Join(", ", counts.Select((KeyValuePair<ConsumableCategory, int> kv) => $"{kv.Key}={kv.Value}"));
			return new CmdResult(success: true, $"ConsumableRegistry total={ConsumableRegistry.All.Count} ({summary})");
		}

		string sub = args[0].ToLowerInvariant();
		switch (sub)
		{
		case "list":
		{
			IEnumerable<ConsumableDefinition> items = ConsumableRegistry.All;
			if (args.Length >= 2 && Enum.TryParse(args[1], ignoreCase: true, out ConsumableCategory cat))
			{
				items = ConsumableRegistry.GetByCategory(cat);
			}
			string listText = string.Join(", ", items.Select((ConsumableDefinition d) => d.IdEntry));
			return new CmdResult(success: true, listText);
		}
		case "give":
		{
			if (issuingPlayer == null)
			{
				return new CmdResult(success: false, "A run is not in progress.");
			}
			if (args.Length < 2)
			{
				return new CmdResult(success: false, "Usage: consumable give <id_entry>");
			}
			string targetId = args[1].Trim().ToUpperInvariant();
			ConsumableDefinition? def = ConsumableRegistry.GetDefinition(targetId);
			if (def == null)
			{
				return new CmdResult(success: false, $"Consumable '{targetId}' not found.");
			}
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType)).ToMutable() is IsaacConsumable inst)
			{
				TaskHelper.RunSafely(ConsumableManager.TryGrantConsumableAsync(issuingPlayer, inst));
				return new CmdResult(success: true, $"Granted {inst.Id.Entry}.");
			}
			return new CmdResult(success: false, $"Failed to instantiate '{targetId}'.");
		}
		default:
			return new CmdResult(success: false, $"Unknown subcommand '{args[0]}'. Usage: {Args}");
		}
	}
}
