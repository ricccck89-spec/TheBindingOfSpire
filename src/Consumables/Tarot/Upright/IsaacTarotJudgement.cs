using System.Threading.Tasks;
using BindingOfTheSpire.Events;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XX - Judgement: Outside combat, summon a Beggar Merchant event to exchange Gold for escalating rewards.
/// </summary>
public sealed class IsaacTarotJudgement : IsaacTarotConsumable
{
	public override int ArcanaNumber => 20;
	public override string TarotId => "judgement";
	public override string IconFileName => "judgement";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;
	public override bool CanBeGeneratedInCombat => false;

	protected override bool CanUseAdditionalCheck()
	{
		if (!ConsumableHelpers.CanEnterSubEvent(Owner))
		{
			return false;
		}
		if (Owner.RunState?.CurrentRoom is EventRoom ev && ev.CanonicalEvent is IsaacBeggarEvent)
		{
			return false;
		}
		return true;
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		ConsumableHelpers.ScheduleDeferredEnterEvent(ModelDb.Event<IsaacBeggarEvent>());
		return Task.FromResult(true);
	}
}
