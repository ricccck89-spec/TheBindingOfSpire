using System;
using System.Collections.Generic;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Deterministic multiplayer-safe probability evaluator for Binding of Isaac tear-effect relics.
/// Tracks per-card-play proc guards so multi-hit cards and MultiShot volleys roll at most once
/// per played Attack card against each target, preventing balance exploits.
/// </summary>
internal static class TearProcHelper
{
	public sealed class PerCardGuard
	{
		private readonly HashSet<Creature> _rolledTargets = new();

		public void Reset()
		{
			_rolledTargets.Clear();
		}

		public bool TryClaimTarget(Creature target)
		{
			return _rolledTargets.Add(target);
		}
	}

	/// <summary>
	/// Evaluates a tear proc chance once per card play per target using the deterministic combat RNG
	/// and the player's Luck stat via <see cref="LuckService"/>.
	/// </summary>
	public static bool TryRollOncePerCard(
		Player? owner,
		PerCardGuard guard,
		Creature? target,
		CardModel? cardSource,
		float baseChance,
		float luckScale,
		float maxChance = 1f)
	{
		if (owner == null || target == null || cardSource == null || !target.IsEnemy || !target.IsAlive)
		{
			return false;
		}
		if (!guard.TryClaimTarget(target))
		{
			return false;
		}
		Rng? rng = owner.RunState?.Rng?.CombatTargets;
		if (rng == null)
		{
			return false;
		}
		return LuckService.EvaluateChance(owner, rng, baseChance, luckScale, minChance: 0f, maxChance: maxChance);
	}

	/// <summary>
	/// Evaluates a standalone kill/event chance using the deterministic combat RNG and LuckService.
	/// </summary>
	public static bool RollChance(Player? owner, float baseChance, float luckScale = 0f, float maxChance = 1f)
	{
		if (owner == null)
		{
			return false;
		}
		Rng? rng = owner.RunState?.Rng?.CombatTargets;
		if (rng == null)
		{
			return false;
		}
		if (Math.Abs(luckScale) < 0.0001f)
		{
			return rng.NextFloat() < Math.Clamp(baseChance, 0f, maxChance);
		}
		return LuckService.EvaluateChance(owner, rng, baseChance, luckScale, minChance: 0f, maxChance: maxChance);
	}
}
