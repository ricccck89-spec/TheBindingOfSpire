using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class StarOfBethlehem : RelicModel
{
	private const int EarlyBuffAmount = 1;
	private const int ExpandBonusAmount = 2;
	private const int FullBuffAmount = EarlyBuffAmount + ExpandBonusAmount;
	private const int ArrivalRound = 3;

	private static readonly Color BeaconTint = new(0f, 1f, 1f);
	private static readonly FieldInfo? PathsFieldInfo = AccessTools.Field(typeof(NMapScreen), "_paths");

	private bool _fullyExpanded;
	private readonly HashSet<ulong> _firstCardPlayedByPlayerThisTurn = new();

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 240;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<StrengthPower>(FullBuffAmount),
		new PowerVar<DexterityPower>(FullBuffAmount)
	];

	[SavedProperty]
	private int[] CoordCols { get; set; } = [];

	[SavedProperty]
	private int[] CoordRows { get; set; } = [];

	[SavedProperty]
	private bool CoordsSet { get; set; }

	public override Task AfterObtained()
	{
		if (Owner?.RunState?.Map != null)
		{
			ComputeGuidancePath(Owner.RunState, Owner.RunState.Map, Owner.RunState.CurrentActIndex, fromCurrentPoint: true);
			TintGuidanceSegments();
		}

		return Task.CompletedTask;
	}

	public override ActMap ModifyGeneratedMapLate(IRunState runState, ActMap map, int actIndex)
	{
		return ComputeGuidancePath(runState, map, actIndex, fromCurrentPoint: false);
	}

	public IReadOnlyList<MapCoord> ResolvePathNodes()
	{
		if (!CoordsSet)
		{
			return [];
		}

		var nodes = new MapCoord[CoordCols.Length];
		for (int i = 0; i < CoordCols.Length; i++)
		{
			nodes[i] = new MapCoord { col = CoordCols[i], row = CoordRows[i] };
		}

		return nodes;
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		TintGuidanceSegments();
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		_fullyExpanded = false;
		_firstCardPlayedByPlayerThisTurn.Clear();

		MapPoint? activeNode = Owner?.RunState?.CurrentMapPoint;
		bool onBeaconTrail = activeNode != null
			&& ((CoordsSet && ResolvePathNodes().Contains(activeNode.coord))
				|| activeNode.PointType == MapPointType.Boss);

		IReadOnlyList<Creature> allies = Owner.Creature.CombatState.GetTeammatesOf(Owner.Creature);
		var ctx = new ThrowingPlayerChoiceContext();

		if (onBeaconTrail)
		{
			_fullyExpanded = true;
			Status = RelicStatus.Active;
			Flash(allies);
			IsaacAttackVfx.PlayFamiliarAuraPulse(
				Owner?.Creature,
				"StarOfBethlehem",
				new Color(0.25f, 0.95f, 1.0f, 0.72f),
				maxScale: 3.0f,
				duration: 0.55f,
				AudioClipIds.RELIC_HOLY,
				0.50f);

			foreach (Creature ally in allies)
			{
				if (ally.IsAlive)
				{
					await PowerCmd.Apply<StrengthPower>(ctx, ally, FullBuffAmount, Owner.Creature, null);
					await PowerCmd.Apply<DexterityPower>(ctx, ally, FullBuffAmount, Owner.Creature, null);
				}
			}
		}
		else
		{
			Status = RelicStatus.Normal;
			Flash(allies);
			foreach (Creature ally in allies)
			{
				if (ally.IsAlive)
				{
					await PowerCmd.Apply<StrengthPower>(ctx, ally, EarlyBuffAmount, Owner.Creature, null);
					await PowerCmd.Apply<DexterityPower>(ctx, ally, EarlyBuffAmount, Owner.Creature, null);
				}
			}
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != null)
		{
			_firstCardPlayedByPlayerThisTurn.Remove(player.NetId);
		}

		if (player != Owner
			|| _fullyExpanded
			|| Owner.Creature.CombatState is not { RoundNumber: >= ArrivalRound })
		{
			return;
		}

		_fullyExpanded = true;
		Status = RelicStatus.Active;
		IReadOnlyList<Creature> allies = Owner.Creature.CombatState.GetTeammatesOf(Owner.Creature);
		Flash(allies);
		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner?.Creature,
			"StarOfBethlehemArrive",
			new Color(0.25f, 0.95f, 1.0f, 0.75f),
			maxScale: 3.2f,
			duration: 0.55f,
			AudioClipIds.RELIC_SUPERHOLY,
			0.52f);

		foreach (Creature ally in allies)
		{
			if (ally.IsAlive)
			{
				await PowerCmd.Apply<StrengthPower>(choiceContext, ally, ExpandBonusAmount, Owner.Creature, null);
				await PowerCmd.Apply<DexterityPower>(choiceContext, ally, ExpandBonusAmount, Owner.Creature, null);
			}
		}
	}

	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		if (_fullyExpanded
			&& CombatManager.Instance.IsInProgress
			&& card.Owner != null
			&& !_firstCardPlayedByPlayerThisTurn.Contains(card.Owner.NetId)
			&& originalCost > 0m)
		{
			modifiedCost = Math.Max(0m, originalCost - 1m);
			return true;
		}

		modifiedCost = originalCost;
		return false;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (_fullyExpanded
			&& CombatManager.Instance.IsInProgress
			&& cardPlay.IsFirstInSeries
			&& cardPlay.Card.Owner != null)
		{
			_firstCardPlayedByPlayerThisTurn.Add(cardPlay.Card.Owner.NetId);
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_fullyExpanded = false;
		_firstCardPlayedByPlayerThisTurn.Clear();
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	private ActMap ComputeGuidancePath(IRunState runState, ActMap map, int actIndex, bool fromCurrentPoint)
	{
		MapPoint? cursor = fromCurrentPoint
			? (runState.CurrentMapPoint ?? map.StartingMapPoint)
			: map.StartingMapPoint;

		if (cursor == null)
		{
			return map;
		}

		// Use runState.Rng.Seed (shared across all multiplayer clients) so every teammate sees the exact same star trail.
		string streamName = fromCurrentPoint
			? $"star_of_bethlehem_act_{actIndex}_from_{cursor.coord.col}_{cursor.coord.row}"
			: $"star_of_bethlehem_act_{actIndex}";

		var rng = new Rng(runState.Rng.Seed, streamName);
		List<int> cols = [cursor.coord.col];
		List<int> rows = [cursor.coord.row];

		while (cursor.Children.Count > 0)
		{
			List<MapPoint> branches = cursor.Children.OrderBy(p => p).ToList();
			cursor = branches[rng.NextInt(branches.Count)];
			rows.Add(cursor.coord.row);
			cols.Add(cursor.coord.col);
		}

		CoordCols = [.. cols];
		CoordRows = [.. rows];
		CoordsSet = true;
		return map;
	}

	private void TintGuidanceSegments()
	{
		try
		{
			if (!CoordsSet || NMapScreen.Instance is not { } screen || PathsFieldInfo == null)
			{
				return;
			}

			if (PathsFieldInfo.GetValue(screen) is not Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> edges)
			{
				return;
			}

			for (int i = 0; i < CoordRows.Length - 1; i++)
			{
				var from = new MapCoord { row = CoordRows[i], col = CoordCols[i] };
				var to = new MapCoord { row = CoordRows[i + 1], col = CoordCols[i + 1] };
				if (!edges.TryGetValue((from, to), out IReadOnlyList<TextureRect>? sprites) || sprites == null)
				{
					continue;
				}

				foreach (TextureRect sprite in sprites)
				{
					if (sprite != null)
					{
						sprite.Modulate = BeaconTint;
					}
				}
			}
		}
		catch
		{
			// Fallback safely if map screen internals are unavailable.
		}
	}
}
