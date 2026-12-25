using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace BindingOfTheSpire.Consumables.Pills;

public sealed class PillExecutionContext
{
	public PlayerChoiceContext ChoiceContext { get; }

	public Player Player { get; }

	public Creature? Target { get; }

	public bool IsHorsePill { get; }

	public bool IsInCombat { get; }

	public bool IsFromGoldPill { get; }

	public bool IsFromVurp { get; }

	public IsaacPillConsumable? SourcePill { get; }

	/// <summary>
	/// Optional override for the top-of-screen Isaac banner text when an effect
	/// conditionally resolves to a different outcome (e.g. lethal Bad Trip -> Full Health).
	/// </summary>
	public string? EffectiveBannerTextOverride { get; set; }

	public PillExecutionContext(
		PlayerChoiceContext choiceContext,
		Player player,
		Creature? target,
		bool isHorsePill,
		bool isInCombat,
		bool isFromGoldPill = false,
		bool isFromVurp = false,
		IsaacPillConsumable? sourcePill = null)
	{
		ChoiceContext = choiceContext;
		Player = player;
		Target = target;
		IsHorsePill = isHorsePill;
		IsInCombat = isInCombat;
		IsFromGoldPill = isFromGoldPill;
		IsFromVurp = isFromVurp;
		SourcePill = sourcePill;
	}
}

/// <summary>
/// Full metadata and execution definition for one of the 50 standard Repentance pill effects.
/// </summary>
public sealed class PillEffectDefinition
{
	public PillEffectId Id { get; }

	public string Key { get; }

	public string EnglishName { get; }

	public string ChineseName { get; }

	public string OriginalEffect { get; }

	public string NormalSts2Summary { get; }

	public string HorseSts2Summary { get; }

	public PillPolarity Polarity { get; }

	public bool HasHorseEnhancement { get; }

	public PillImplementationStatus Status { get; }

	public string? DeferredReason { get; }

	public ConsumableUsageScope IdentifiedUsageScope { get; }

	public string RequiredStats { get; }

	public string TriggerTiming { get; }

	public string MultiplayerSyncNote { get; }

	public Func<PillExecutionContext, bool>? CanExecuteIdentified { get; }

	public Func<PillExecutionContext, Task<bool>> ExecuteAsync { get; }

	public PillEffectDefinition(
		PillEffectId id,
		string key,
		string englishName,
		string chineseName,
		string originalEffect,
		string normalSts2Summary,
		string horseSts2Summary,
		PillPolarity polarity,
		bool hasHorseEnhancement,
		PillImplementationStatus status,
		ConsumableUsageScope identifiedUsageScope,
		string requiredStats,
		string triggerTiming,
		string multiplayerSyncNote,
		Func<PillExecutionContext, Task<bool>> executeAsync,
		Func<PillExecutionContext, bool>? canExecuteIdentified = null,
		string? deferredReason = null)
	{
		Id = id;
		Key = key;
		EnglishName = englishName;
		ChineseName = chineseName;
		OriginalEffect = originalEffect;
		NormalSts2Summary = normalSts2Summary;
		HorseSts2Summary = horseSts2Summary;
		Polarity = polarity;
		HasHorseEnhancement = hasHorseEnhancement;
		Status = status;
		IdentifiedUsageScope = identifiedUsageScope;
		RequiredStats = requiredStats;
		TriggerTiming = triggerTiming;
		MultiplayerSyncNote = multiplayerSyncNote;
		ExecuteAsync = executeAsync;
		CanExecuteIdentified = canExecuteIdentified;
		DeferredReason = deferredReason;
	}
}
