using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Canonical identifiers for Isaac weapon-override items that can participate in future
/// pairwise or multi-item Repentance synergies (e.g., Brimstone + Mom's Knife barrage,
/// C Section + Mom's Knife/Brimstone/Tech X, Dr. Fetus + Ipecac).
/// </summary>
public enum IsaacWeaponTag
{
	Brimstone,
	MomsKnife,
	CSection,
	Ipecac,
	DrFetus,
	Technology,
	TechX,
	SpiritSword,
	Godhead,
	Trisagion,
	Haemolacria
}

public sealed class WeaponAttackContext
{
	public WeaponAttackContext(
		Player owner,
		CardModel sourceCard,
		CardPlay cardPlay,
		PlayerChoiceContext choiceContext,
		IsaacWeaponTag primaryWeapon,
		IReadOnlySet<IsaacWeaponTag> ownedWeapons,
		Creature? primaryTarget,
		int shotCount)
	{
		Owner = owner;
		SourceCard = sourceCard;
		CardPlay = cardPlay;
		ChoiceContext = choiceContext;
		PrimaryWeapon = primaryWeapon;
		OwnedWeapons = ownedWeapons;
		PrimaryTarget = primaryTarget;
		ShotCount = shotCount;
	}

	public Player Owner { get; }
	public CardModel SourceCard { get; }
	public CardPlay CardPlay { get; }
	public PlayerChoiceContext ChoiceContext { get; }
	public IsaacWeaponTag PrimaryWeapon { get; }
	public IReadOnlySet<IsaacWeaponTag> OwnedWeapons { get; }
	public Creature? PrimaryTarget { get; }
	public int ShotCount { get; }

	public bool HasWeapon(IsaacWeaponTag tag) => OwnedWeapons.Contains(tag);
}

public delegate Task<bool> WeaponSynergyHandler(WeaponAttackContext context);

/// <summary>
/// Extensible foundation for Isaac weapon synergies. Special weapon cards invoke
/// <see cref="TryResolveSynergyAsync"/> before running their default attack behavior.
/// No composite synergies are registered yet; future updates can plug handlers in here
/// without rewriting individual card classes.
/// </summary>
public static class IsaacWeaponSynergyResolver
{
	private sealed record SynergyEntry(
		string Id,
		int Priority,
		Func<WeaponAttackContext, bool> Predicate,
		WeaponSynergyHandler Handler);

	private static readonly List<SynergyEntry> Entries = new();

	public static IReadOnlySet<IsaacWeaponTag> GetOwnedWeapons(Player? player)
	{
		HashSet<IsaacWeaponTag> tags = new();
		if (player?.Relics == null)
		{
			return tags;
		}
		foreach (RelicModel relic in player.Relics)
		{
			switch (relic)
			{
				case BrimstoneRelic: tags.Add(IsaacWeaponTag.Brimstone); break;
				case MomsKnife: tags.Add(IsaacWeaponTag.MomsKnife); break;
				case CSection: tags.Add(IsaacWeaponTag.CSection); break;
				case Ipecac: tags.Add(IsaacWeaponTag.Ipecac); break;
				case DrFetus: tags.Add(IsaacWeaponTag.DrFetus); break;
				case Technology: tags.Add(IsaacWeaponTag.Technology); break;
				case TechX: tags.Add(IsaacWeaponTag.TechX); break;
				case SpiritSword: tags.Add(IsaacWeaponTag.SpiritSword); break;
				case Godhead: tags.Add(IsaacWeaponTag.Godhead); break;
				case Trisagion: tags.Add(IsaacWeaponTag.Trisagion); break;
				case Haemolacria: tags.Add(IsaacWeaponTag.Haemolacria); break;
			}
		}
		return tags;
	}

	public static void RegisterSynergy(
		string id,
		Func<WeaponAttackContext, bool> predicate,
		WeaponSynergyHandler handler,
		int priority = 0)
	{
		if (string.IsNullOrWhiteSpace(id) || predicate == null || handler == null)
		{
			return;
		}
		Entries.RemoveAll(e => string.Equals(e.Id, id, StringComparison.Ordinal));
		Entries.Add(new SynergyEntry(id, priority, predicate, handler));
		Entries.Sort((a, b) => b.Priority.CompareTo(a.Priority));
	}

	public static void UnregisterSynergy(string id)
	{
		Entries.RemoveAll(e => string.Equals(e.Id, id, StringComparison.Ordinal));
	}

	public static async Task<bool> TryResolveSynergyAsync(
		Player owner,
		CardModel sourceCard,
		CardPlay cardPlay,
		PlayerChoiceContext choiceContext,
		IsaacWeaponTag primaryWeapon,
		Creature? primaryTarget,
		int shotCount)
	{
		if (Entries.Count == 0 || owner == null)
		{
			return false;
		}
		WeaponAttackContext context = new(
			owner,
			sourceCard,
			cardPlay,
			choiceContext,
			primaryWeapon,
			GetOwnedWeapons(owner),
			primaryTarget,
			shotCount);
		foreach (SynergyEntry entry in Entries.ToList())
		{
			if (entry.Predicate(context) && await entry.Handler(context))
			{
				return true;
			}
		}
		return false;
	}
}
