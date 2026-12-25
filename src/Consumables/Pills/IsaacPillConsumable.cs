using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace BindingOfTheSpire.Consumables.Pills;

/// <summary>
/// Unified base class for all Isaac color pills, horse pills, and gold pills.
/// Reuses STS2's PotionModel UI, procurement, saving, and action queue synchronization.
/// </summary>
public abstract class IsaacPillConsumable : IsaacConsumable
{
	public sealed override ConsumableCategory Category => ConsumableCategory.Pill;

	public sealed override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;

	public sealed override TargetType TargetType => TargetType.Self;

	public sealed override bool CanBeGeneratedInCombat => false;

	public abstract PillColorId PillColor { get; }

	public virtual bool IsHorsePill => false;

	public bool IsGoldPill => PillColor == PillColorId.Gold;

	protected override void AfterCloned()
	{
		base.AfterCloned();
		RuntimeState.PillColorId = PillSystemManager.GetColorKey(PillColor);
		RuntimeState.IsHorsePill = IsHorsePill;
		RuntimeState.IsIdentified = PillSystemManager.IsColorIdentified(PillColor);
	}

	protected override bool CanUseAdditionalCheck()
	{
		if (IsGoldPill)
		{
			return true;
		}
		if (!PillSystemManager.IsColorIdentified(PillColor))
		{
			return true;
		}
		PillEffectDefinition? def = PillSystemManager.GetEffectForColor(PillColor);
		if (def == null || def.Status != PillImplementationStatus.Implemented)
		{
			return false;
		}
		PillExecutionContext ctx = new PillExecutionContext(
			new ThrowingPlayerChoiceContext(),
			Owner,
			Owner.Creature,
			IsHorsePill,
			CombatManager.Instance.IsInProgress,
			sourcePill: this);
		return PillSystemManager.IsEffectAllowedInCurrentState(def, ctx);
	}

	public override LocString? GetCustomTitle()
	{
		if (IsGoldPill)
		{
			return new LocString("potions", IsHorsePill ? "ISAAC_HORSE_PILL_GOLD.title" : "ISAAC_PILL_GOLD.title");
		}
		if (!PillSystemManager.IsColorIdentified(PillColor))
		{
			return new LocString("potions", IsHorsePill ? "ISAAC_PILL_UNKNOWN_HORSE.title" : "ISAAC_PILL_UNKNOWN.title");
		}
		PillEffectDefinition? def = PillSystemManager.GetEffectForColor(PillColor);
		if (def == null)
		{
			return null;
		}
		string key = IsHorsePill ? $"PILL_EFFECT_{(int)def.Id}.horse_title" : $"PILL_EFFECT_{(int)def.Id}.title";
		return LocString.GetIfExists("potions", key) ?? new LocString("potions", $"PILL_EFFECT_{(int)def.Id}.title");
	}

	public override LocString? GetCustomDescription()
	{
		if (IsGoldPill)
		{
			string goldKey = IsHorsePill ? "ISAAC_HORSE_PILL_GOLD.description" : "ISAAC_PILL_GOLD.description";
			LocString goldLoc = new LocString("potions", goldKey);
			float pct = (IsHorsePill ? GoldPillConfig.HorseVanishChancePerUse : GoldPillConfig.VanishChancePerUse) * 100f;
			goldLoc.Add("VanishPct", (int)pct);
			goldLoc.Add("UsesCount", RuntimeState.GoldUsesCount);
			goldLoc.Add("MaxUses", GoldPillConfig.MaxConsecutiveUses);
			return goldLoc;
		}
		if (!PillSystemManager.IsColorIdentified(PillColor))
		{
			return new LocString("potions", base.Id.Entry + ".unknown_description");
		}
		PillEffectDefinition? def = PillSystemManager.GetEffectForColor(PillColor);
		if (def == null)
		{
			return null;
		}
		string key = IsHorsePill ? $"PILL_EFFECT_{(int)def.Id}.horse_description" : $"PILL_EFFECT_{(int)def.Id}.description";
		return LocString.GetIfExists("potions", key) ?? new LocString("potions", $"PILL_EFFECT_{(int)def.Id}.description");
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (IsGoldPill)
		{
			return await PillSystemManager.ExecuteGoldPillAsync(this, choiceContext, target);
		}
		return await PillSystemManager.ExecuteStandardPillAsync(this, choiceContext, target);
	}
}
