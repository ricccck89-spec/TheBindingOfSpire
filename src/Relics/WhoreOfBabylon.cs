using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class WhoreOfBabylon : RelicModel
{
	private bool _rageActive;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(4m),
		new EnergyVar(1)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>()
	};

	private bool IsLowHp()
	{
		Creature? creature = base.Owner?.Creature;
		if (creature == null)
		{
			return false;
		}
		return creature.CurrentHp <= 1 || (creature.MaxHp > 0 && creature.CurrentHp * 2 <= creature.MaxHp);
	}

	private async Task SyncRageAsync(PlayerChoiceContext context)
	{
		if (!CombatManager.Instance.IsInProgress || base.Owner?.Creature == null || !base.Owner.Creature.IsAlive)
		{
			return;
		}
		bool shouldActivate = IsLowHp();
		decimal bonus = base.DynamicVars["StrengthPower"].BaseValue;
		if (shouldActivate && !_rageActive)
		{
			_rageActive = true;
			base.Status = RelicStatus.Active;
			Flash();
			BindingOfTheSpire.Utils.RelicPresentationHelper.PlayEmbeddedSfx(BindingOfTheSpire.Utils.AudioClipIds.SFX_BERSERK_START, 0.66f);
			BindingOfTheSpire.Utils.RelicPresentationHelper.PlayGiantBookOverlay(BindingOfTheSpire.Utils.AudioClipIds.VFX_GIANTBOOK_WHOREOFBABYLON);
			BindingOfTheSpire.UI.CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
			await PowerCmd.Apply<StrengthPower>(context, base.Owner.Creature, bonus, base.Owner.Creature, null);
		}
		else if (!shouldActivate && _rageActive)
		{
			_rageActive = false;
			base.Status = RelicStatus.Normal;
			await PowerCmd.Apply<StrengthPower>(context, base.Owner.Creature, -bonus, base.Owner.Creature, null);
		}
	}

	public override async Task AfterObtained()
	{
		if (base.Owner?.Creature?.CombatState != null)
		{
			await SyncRageAsync(new ThrowingPlayerChoiceContext());
		}
	}

	public override async Task BeforeCombatStart()
	{
		_rageActive = false;
		base.Status = RelicStatus.Normal;
		await SyncRageAsync(new ThrowingPlayerChoiceContext());
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner)
		{
			return;
		}
		await SyncRageAsync(choiceContext);
		if (_rageActive)
		{
			Flash();
			await PlayerCmd.GainEnergy(base.DynamicVars.Energy.BaseValue, base.Owner);
		}
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == base.Owner?.Creature)
		{
			await SyncRageAsync(choiceContext);
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == base.Owner)
		{
			await SyncRageAsync(context);
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side == CombatSide.Player)
		{
			await SyncRageAsync(choiceContext);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_rageActive = false;
		base.Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}
}
